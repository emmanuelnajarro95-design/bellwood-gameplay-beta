using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace AlienGenesis
{
    /// <summary>Carga el mapa por trozos (chunks) desde map_chunks.bytes segun la distancia al jugador.</summary>
    public sealed class MapStreamer : MonoBehaviour
    {
        sealed class Chunk
        {
            public int nv, ns, wide, total;
            public int posOff, nrmOff, uvOff, subOff, idxOff;
            public Vector3 bmin, bmax;
            public GameObject go;
            public Mesh mesh;
            public MeshCollider col;
            public Task bake;
            public bool Loaded { get { return go != null; } }
        }

        NativeArray<byte> data;
        Chunk[] chunks;
        Material[] mats;
        Transform target;
        byte[] raw = new byte[1];
        float timer;
        int maxNv, maxRaw;
        Vector3[] sv, sn; Vector2[] suv;
        float meshRadius = 250f, colliderRadius = 120f;
        readonly List<Chunk> toBuild = new List<Chunk>();
        readonly List<Chunk> toCollide = new List<Chunk>();
        readonly List<Chunk> baking = new List<Chunk>();
        public int LoadedCount { get; private set; }
        public int TotalChunks { get { return chunks == null ? 0 : chunks.Length; } }
        public bool Enabled = true;

        int ReadInt(int o) { return data[o] | (data[o + 1] << 8) | (data[o + 2] << 16) | (data[o + 3] << 24); }
        float ReadFloat(int o) { return BitConverter.Int32BitsToSingle(ReadInt(o)); }

        public void Init(GameAssets assets, Transform followTarget)
        {
            target = followTarget;
            mats = assets.mapMaterials;
            meshRadius = GameSettings.MapRadius;
            colliderRadius = GameSettings.ColliderRadius;
            data = assets.mapChunks.GetData<byte>();
            if (ReadInt(0) != 0x4D303142) { Debug.LogError("[AlienGenesis] map_chunks.bytes invalido"); return; } // "B10M"
            int nch = ReadInt(20);
            chunks = new Chunk[nch];
            int o = 24;
            for (int i = 0; i < nch; i++)
            {
                var c = new Chunk();
                c.nv = ReadInt(o + 8); c.ns = ReadInt(o + 12); c.wide = ReadInt(o + 16);
                o += 20;
                c.bmin = new Vector3(ReadFloat(o), ReadFloat(o + 4), ReadFloat(o + 8));
                c.bmax = new Vector3(ReadFloat(o + 12), ReadFloat(o + 16), ReadFloat(o + 20));
                o += 24;
                c.posOff = o; o += c.nv * 6;
                c.nrmOff = o; o += c.nv * 3;
                c.uvOff = o; o += c.nv * 8;
                c.subOff = o;
                int total = 0;
                for (int s = 0; s < c.ns; s++) total += ReadInt(o + s * 8 + 4);
                o += c.ns * 8;
                c.idxOff = o; o += total * (c.wide != 0 ? 4 : 2);
                c.total = total;
                chunks[i] = c;
                if (c.nv > maxNv) maxNv = c.nv;
                int need = Math.Max(c.nv * 8, total * (c.wide != 0 ? 4 : 2));
                if (need > maxRaw) maxRaw = need;
            }
            raw = new byte[maxRaw + 16];
            sv = new Vector3[maxNv]; sn = new Vector3[maxNv]; suv = new Vector2[maxNv];
        }

        /// <summary>Vuelve a leer los radios segun la calidad actual.</summary>
        public void Refresh() { meshRadius = GameSettings.MapRadius; colliderRadius = GameSettings.ColliderRadius; }

        static float DistXZ(Vector3 p, Vector3 bmin, Vector3 bmax)
        {
            float dx = Mathf.Max(Mathf.Max(bmin.x - p.x, 0f), p.x - bmax.x);
            float dz = Mathf.Max(Mathf.Max(bmin.z - p.z, 0f), p.z - bmax.z);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        void BuildChunk(Chunk c)
        {
            if (c.Loaded) return;
            int nv = c.nv;
            Vector3 ext = c.bmax - c.bmin;

            NativeArray<byte>.Copy(data, c.posOff, raw, 0, nv * 6);
            var q = new ushort[nv * 3];
            Buffer.BlockCopy(raw, 0, q, 0, nv * 6);
            float k = 1f / 65535f;
            for (int i = 0; i < nv; i++)
                sv[i] = new Vector3(c.bmin.x + q[i * 3] * k * ext.x, c.bmin.y + q[i * 3 + 1] * k * ext.y, c.bmin.z + q[i * 3 + 2] * k * ext.z);

            NativeArray<byte>.Copy(data, c.nrmOff, raw, 0, nv * 3);
            for (int i = 0; i < nv; i++)
            {
                var n = new Vector3((sbyte)raw[i * 3], (sbyte)raw[i * 3 + 1], (sbyte)raw[i * 3 + 2]);
                float m = n.magnitude;
                sn[i] = m > 1e-4f ? n / m : Vector3.up;
            }

            NativeArray<byte>.Copy(data, c.uvOff, raw, 0, nv * 8);
            var uf = new float[nv * 2];
            Buffer.BlockCopy(raw, 0, uf, 0, nv * 8);
            for (int i = 0; i < nv; i++) suv[i] = new Vector2(uf[i * 2], uf[i * 2 + 1]);

            var mesh = new Mesh();
            mesh.name = "Chunk";
            if (c.wide != 0) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(sv, 0, nv);
            mesh.SetNormals(sn, 0, nv);
            mesh.SetUVs(0, suv, 0, nv);
            mesh.subMeshCount = c.ns;

            int esz = c.wide != 0 ? 4 : 2;
            NativeArray<byte>.Copy(data, c.idxOff, raw, 0, c.total * esz);
            var sub = new Material[c.ns];
            int cursor = 0;
            for (int s = 0; s < c.ns; s++)
            {
                int mat = ReadInt(c.subOff + s * 8);
                int cnt = ReadInt(c.subOff + s * 8 + 4);
                var tri = new int[cnt];
                if (c.wide != 0)
                {
                    Buffer.BlockCopy(raw, cursor * 4, tri, 0, cnt * 4);
                }
                else
                {
                    var us = new ushort[cnt];
                    Buffer.BlockCopy(raw, cursor * 2, us, 0, cnt * 2);
                    for (int i = 0; i < cnt; i++) tri[i] = us[i];
                }
                cursor += cnt;
                mesh.SetTriangles(tri, s, false);
                sub[s] = (mats != null && mat >= 0 && mat < mats.Length) ? mats[mat] : null;
            }
            mesh.bounds = new Bounds((c.bmin + c.bmax) * 0.5f, ext);

            var go = new GameObject("MapChunk");
            go.transform.SetParent(transform, false);
            go.isStatic = true;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = sub;
            mr.shadowCastingMode = GameSettings.Quality >= 1 ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            c.go = go; c.mesh = mesh;
            LoadedCount++;
        }

        void StartBake(Chunk c)
        {
            if (c.bake != null || c.col != null || !c.Loaded) return;
            int id = c.mesh.GetInstanceID();
            try { c.bake = Task.Run(() => Physics.BakeMesh(id, false)); }
            catch (Exception) { c.bake = null; AttachCollider(c); return; }
            baking.Add(c);
        }

        void AttachCollider(Chunk c)
        {
            if (!c.Loaded || c.col != null) return;
            c.col = c.go.AddComponent<MeshCollider>();
            c.col.sharedMesh = c.mesh;
        }

        void Unload(Chunk c)
        {
            if (!c.Loaded) return;
            baking.Remove(c);
            Destroy(c.mesh);
            Destroy(c.go);
            c.go = null; c.mesh = null; c.col = null; c.bake = null;
            LoadedCount--;
        }

        void RemoveCollider(Chunk c)
        {
            if (c.col != null) { Destroy(c.col); c.col = null; }
            c.bake = null;
            baking.Remove(c);
        }

        /// <summary>Carga el area inicial con colisiones listas. progress va de 0 a 1.</summary>
        public IEnumerator LoadInitial(Vector3 center, Action<float> progress)
        {
            if (chunks == null) yield break;
            var list = new List<Chunk>();
            var near = new List<Chunk>();
            foreach (var c in chunks)
            {
                float d = DistXZ(center, c.bmin, c.bmax);
                if (d < meshRadius * 0.55f) list.Add(c);
                if (d < Mathf.Min(colliderRadius, 90f)) near.Add(c);
            }
            list.Sort((a, b) => DistXZ(center, a.bmin, a.bmax).CompareTo(DistXZ(center, b.bmin, b.bmax)));
            int total = list.Count + near.Count;
            int done = 0;
            for (int i = 0; i < list.Count; i++)
            {
                BuildChunk(list[i]);
                done++;
                if (progress != null) progress(done / (float)Mathf.Max(1, total));
                yield return null;
            }
            for (int i = 0; i < near.Count; i++) StartBake(near[i]);
            float guard = 0f;
            while (baking.Count > 0 && guard < 20f)
            {
                PumpBakes();
                done = Mathf.Min(total, list.Count + (near.Count - baking.Count));
                if (progress != null) progress(done / (float)Mathf.Max(1, total));
                guard += Time.unscaledDeltaTime;
                yield return null;
            }
            // lo que no termino a tiempo se coloca de forma directa
            for (int i = 0; i < near.Count; i++) AttachCollider(near[i]);
            baking.Clear();
            if (progress != null) progress(1f);
        }

        void PumpBakes()
        {
            for (int i = baking.Count - 1; i >= 0; i--)
            {
                var c = baking[i];
                if (c.bake == null || c.bake.IsCompleted)
                {
                    baking.RemoveAt(i);
                    AttachCollider(c);
                }
            }
        }

        /// <summary>true si bajo el punto ya hay colision cargada (o no hay mapa).</summary>
        public bool GroundReady(Vector3 p)
        {
            if (chunks == null) return true;
            bool covered = false;
            foreach (var c in chunks)
            {
                if (p.x < c.bmin.x || p.x > c.bmax.x || p.z < c.bmin.z || p.z > c.bmax.z) continue;
                covered = true;
                if (c.Loaded && c.col != null) return true;
            }
            return !covered;
        }

        void Update()
        {
            if (chunks == null || target == null || !Enabled) return;
            PumpBakes();
            if (toBuild.Count > 0)
            {
                var c = toBuild[0]; toBuild.RemoveAt(0);
                if (!c.Loaded) BuildChunk(c);
            }
            else if (toCollide.Count > 0)
            {
                var c = toCollide[0]; toCollide.RemoveAt(0);
                StartBake(c);
            }
            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer = 0.4f;
            Vector3 p = target.position;
            toBuild.Clear(); toCollide.Clear();
            var cand = new List<KeyValuePair<float, Chunk>>();
            foreach (var c in chunks)
            {
                float d = DistXZ(p, c.bmin, c.bmax);
                if (c.Loaded)
                {
                    if (d > meshRadius + 80f) { Unload(c); continue; }
                    if (c.col == null && c.bake == null && d < colliderRadius) toCollide.Add(c);
                    else if (c.col != null && d > colliderRadius + 70f) RemoveCollider(c);
                }
                else if (d < meshRadius) cand.Add(new KeyValuePair<float, Chunk>(d, c));
            }
            cand.Sort((a, b) => a.Key.CompareTo(b.Key));
            foreach (var kv in cand) toBuild.Add(kv.Value);
        }

        void OnDestroy()
        {
            if (chunks == null) return;
            foreach (var c in chunks) if (c.Loaded) Destroy(c.mesh);
        }
    }
}

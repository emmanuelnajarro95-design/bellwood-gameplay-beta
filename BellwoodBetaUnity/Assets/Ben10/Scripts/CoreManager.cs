using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace AlienGenesis
{
    /// <summary>Nucleos Omnitrix coleccionables: 44 en tierra y 12 en el agua.</summary>
    public sealed class CoreManager : MonoBehaviour
    {
        sealed class Core
        {
            public Transform root, solid, glow;
            public bool water, taken;
            public Vector3 basePos;
            public float phase;
        }

        readonly List<Core> cores = new List<Core>();
        Material additive;
        ParticleSystem burst;
        MaterialPropertyBlock mpbLand, mpbWater;
        static readonly Color LandColor = new Color(0.3f, 1f, 0.4f), WaterColor = new Color(0.35f, 0.85f, 1f);

        public int Total { get { return cores.Count; } }
        public int Collected { get; private set; }
        public event Action<int, int, bool> Picked;     // recogidos, total, esDeAgua

        public void Init(GameAssets assets, MapMetaData meta, string mask)
        {
            additive = assets.additive;
            mpbLand = new MaterialPropertyBlock(); mpbWater = new MaterialPropertyBlock();
            mpbLand.SetColor("_BaseColor", LandColor * 0.5f); mpbLand.SetColor("_EmissionColor", LandColor * 2.4f);
            mpbWater.SetColor("_BaseColor", WaterColor * 0.5f); mpbWater.SetColor("_EmissionColor", WaterColor * 2.4f);
            var octa = MakeOcta();
            var beamMesh = MakeBeam();
            burst = Fx.Make("ExplosionNucleo", transform, additive, new Color(0.7f, 1f, 0.8f), 0.35f, 0.8f, 4.5f, 0.2f, 0f);

            int idx = 0;
            if (meta.cores != null) foreach (var v in meta.cores) AddCore(assets, octa, beamMesh, v.ToVector(), false, idx++, mask);
            if (meta.waterCores != null) foreach (var v in meta.waterCores) AddCore(assets, octa, beamMesh, new Vector3(v.x, Game.Sea, v.z), true, idx++, mask);
            if (Picked != null) Picked(Collected, Total, false);
        }

        void AddCore(GameAssets assets, Mesh octa, Mesh beamMesh, Vector3 pos, bool water, int idx, string mask)
        {
            var c = new Core();
            c.water = water; c.phase = idx * 0.7f;
            c.basePos = pos + Vector3.up * (water ? 0.95f : 1.15f);
            var root = new GameObject("Nucleo_" + idx).transform;
            root.SetParent(transform, false);
            root.position = c.basePos;
            c.root = root;
            var solid = new GameObject("Solido");
            solid.transform.SetParent(root, false);
            solid.transform.localScale = new Vector3(0.38f, 0.38f, 0.38f);
            solid.AddComponent<MeshFilter>().sharedMesh = octa;
            var mr = solid.AddComponent<MeshRenderer>();
            mr.sharedMaterial = assets.coreSolid;
            mr.SetPropertyBlock(water ? mpbWater : mpbLand);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            c.solid = solid.transform;
            Color col = water ? WaterColor : LandColor;
            var glow = Fx.GlowQuad("Brillo", root, additive, new Color(col.r, col.g, col.b, 0.7f), 2.2f);
            c.glow = glow.transform;
            var beam = new GameObject("Haz");
            beam.transform.SetParent(root, false);
            beam.transform.localPosition = new Vector3(0f, 14f, 0f);
            beam.transform.localScale = new Vector3(1.6f, 28f, 1.6f);
            var beamFilter = beam.AddComponent<MeshFilter>();
            var br = beam.AddComponent<MeshRenderer>();
            br.sharedMaterial = additive;
            br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            br.receiveShadows = false;
            var beamMesh2 = Instantiate(beamMesh);
            var verts = beamMesh2.vertices;
            var cols = new Color[beamMesh2.vertexCount];
            for (int i = 0; i < cols.Length; i++)
            {
                // abajo (y=-0.5) brillante, arriba (y=+0.5) transparente
                float a = Mathf.Clamp01(0.5f - verts[i].y) * 0.55f;
                cols[i] = new Color(col.r, col.g, col.b, a);
            }
            beamMesh2.colors = cols;
            beamFilter.sharedMesh = beamMesh2;
            if (idx < mask.Length && mask[idx] == '1') { c.taken = true; Collected++; root.gameObject.SetActive(false); }
            cores.Add(c);
        }

        static Mesh MakeOcta()
        {
            Vector3[] p = { Vector3.up * 1.35f, Vector3.down * 1.35f, Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
            int[][] f = {
                new[] {0, 4, 2}, new[] {0, 2, 5}, new[] {0, 5, 3}, new[] {0, 3, 4},
                new[] {1, 2, 4}, new[] {1, 5, 2}, new[] {1, 3, 5}, new[] {1, 4, 3} };
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            foreach (var tri in f)
            {
                Vector3 a = p[tri[0]], b = p[tri[1]], c = p[tri[2]];
                Vector3 nn = Vector3.Cross(b - a, c - a).normalized;
                Vector3 cen = (a + b + c) / 3f;
                if (Vector3.Dot(nn, cen) < 0f) { Vector3 tmp = b; b = c; c = tmp; nn = -nn; }
                int s = v.Count;
                v.Add(a); v.Add(b); v.Add(c); n.Add(nn); n.Add(nn); n.Add(nn);
                t.Add(s); t.Add(s + 1); t.Add(s + 2);
            }
            var m = new Mesh();
            m.name = "Octaedro";
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        static Mesh MakeBeam()
        {
            // dos planos cruzados de 1x1 (la escala los estira)
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int k = 0; k < 2; k++)
            {
                Vector3 right = k == 0 ? Vector3.right : Vector3.forward;
                int s = v.Count;
                v.Add(-right * 0.5f + Vector3.down * 0.5f); v.Add(right * 0.5f + Vector3.down * 0.5f);
                v.Add(right * 0.5f + Vector3.up * 0.5f); v.Add(-right * 0.5f + Vector3.up * 0.5f);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
                // visibles por ambos lados
                t.Add(s); t.Add(s + 3); t.Add(s + 1); t.Add(s + 1); t.Add(s + 3); t.Add(s + 2);
                t.Add(s); t.Add(s + 1); t.Add(s + 3); t.Add(s + 1); t.Add(s + 2); t.Add(s + 3);
            }
            var m = new Mesh();
            m.name = "Haz";
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        public string Mask()
        {
            var sb = new StringBuilder(cores.Count);
            foreach (var c in cores) sb.Append(c.taken ? '1' : '0');
            return sb.ToString();
        }

        public bool Nearest(Vector3 from, out Vector3 pos)
        {
            float best = float.MaxValue; pos = Vector3.zero; bool found = false;
            foreach (var c in cores)
            {
                if (c.taken) continue;
                float d = (c.basePos - from).sqrMagnitude;
                if (d < best) { best = d; pos = c.basePos; found = true; }
            }
            return found;
        }

        void Update()
        {
            if (Game.Paused) return;
            var pl = Game.Player;
            var cam = Game.Cam != null ? Game.Cam.transform : null;
            Vector3 pp = pl != null ? pl.transform.position + Vector3.up * 0.9f : Vector3.zero;
            float t = Time.time;
            for (int i = 0; i < cores.Count; i++)
            {
                var c = cores[i];
                if (c.taken) continue;
                c.root.position = c.basePos + Vector3.up * (Mathf.Sin(t * 2f + c.phase) * 0.18f);
                c.solid.Rotate(0f, 90f * Time.deltaTime, 0f, Space.Self);
                if (cam != null) c.glow.rotation = cam.rotation;
                if (pl != null)
                {
                    Vector3 d = c.root.position - pp;
                    if (Mathf.Abs(d.y) < 2.6f && d.x * d.x + d.z * d.z < 1.9f * 1.9f) Pick(c);
                }
            }
        }

        void Pick(Core c)
        {
            c.taken = true; Collected++;
            c.root.gameObject.SetActive(false);
            burst.transform.position = c.root.position;
            Fx.SetColor(burst, c.water ? WaterColor : LandColor);
            burst.Emit(26);
            AudioBank.Sfx(c.water ? "pickup_water" : "pickup", 1f);
            if (Picked != null) Picked(Collected, Total, c.water);
        }
    }
}

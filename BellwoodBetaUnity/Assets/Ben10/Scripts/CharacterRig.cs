using System.Collections.Generic;
using UnityEngine;

namespace AlienGenesis
{
    /// <summary>Personaje con esqueleto construido en tiempo de ejecucion y animaciones por fotogramas clave.</summary>
    public sealed class CharacterRig : MonoBehaviour
    {
        public Transform[] Bones;
        public string Who;
        /// <summary>Velocidad de reproduccion (1 = normal).</summary>
        public float Speed = 1f;
        public bool Finished { get; private set; }
        /// <summary>0..1: cuanto de la animacion actual esta anclada a la pelvis (nadar).</summary>
        public float PelvisBlend { get; private set; }
        public SkinnedMeshRenderer Renderer { get; private set; }

        RigClipSet clips;
        Quaternion[] qa, qb;
        Dictionary<string, Transform> byName = new Dictionary<string, Transform>();
        int curClip = -1, prevClip = -1;
        float curTime, prevTime, fade = 1f, fadeDur = 0.15f;

        public string Current { get { return curClip < 0 ? "" : clips.clips[curClip].name; } }

        public static CharacterRig Create(string who, Transform parent)
        {
            var meshAsset = Resources.Load<TextAsset>("Ben10/Characters/" + who + "_mesh");
            var animAsset = Resources.Load<TextAsset>("Ben10/Characters/" + who + "_anims");
            if (meshAsset == null || animAsset == null)
            {
                Debug.LogError("[AlienGenesis] Faltan los archivos del personaje: " + who);
                return null;
            }
            var go = new GameObject("Personaje_" + who);
            if (parent != null) go.transform.SetParent(parent, false);
            var rig = go.AddComponent<CharacterRig>();
            rig.Who = who;
            rig.Build(RigMeshData.Parse(meshAsset.bytes), RigClipSet.Parse(animAsset.bytes));
            return rig;
        }

        void Build(RigMeshData d, RigClipSet clipSet)
        {
            clips = clipSet;
            int nb = d.boneNames.Length;
            Bones = new Transform[nb];
            var armature = new GameObject("Armature").transform;
            armature.SetParent(transform, false);
            for (int i = 0; i < nb; i++)
            {
                var t = new GameObject(d.boneNames[i]).transform;
                Bones[i] = t;
                t.SetParent(d.parent[i] < 0 ? armature : Bones[d.parent[i]], false);
                t.localPosition = d.parent[i] < 0 ? d.bindPos[i] : d.bindPos[i] - d.bindPos[d.parent[i]];
                t.localRotation = Quaternion.identity;
                byName[d.boneNames[i]] = t;
            }

            var mesh = new Mesh();
            mesh.name = Who + "_malla";
            mesh.vertices = d.verts;
            mesh.normals = d.normals;
            mesh.uv = d.uv;
            mesh.boneWeights = d.weights;
            mesh.subMeshCount = d.subIndices.Length;
            for (int s = 0; s < d.subIndices.Length; s++) mesh.SetTriangles(d.subIndices[s], s);

            var bodyGo = new GameObject("Cuerpo");
            bodyGo.transform.SetParent(transform, false);
            var bind = new Matrix4x4[nb];
            for (int i = 0; i < nb; i++) bind[i] = Bones[i].worldToLocalMatrix * bodyGo.transform.localToWorldMatrix;
            mesh.bindposes = bind;

            var smr = bodyGo.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = mesh;
            smr.bones = Bones;
            smr.rootBone = Bones[0];
            var mats = new Material[d.subIndices.Length];
            for (int s = 0; s < mats.Length; s++)
                mats[s] = Resources.Load<Material>("Ben10/Characters/" + Who + "_mat" + d.subMaterial[s]);
            smr.sharedMaterials = mats;
            smr.localBounds = new Bounds(new Vector3(0f, 0.9f, 0f), new Vector3(4f, 4f, 4f));
            smr.updateWhenOffscreen = false;
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            smr.receiveShadows = true;
            Renderer = smr;

            qa = new Quaternion[nb]; qb = new Quaternion[nb];
            for (int i = 0; i < nb; i++) { qa[i] = Quaternion.identity; qb[i] = Quaternion.identity; }
        }

        public Transform FindBone(string boneName)
        {
            Transform t;
            return byName.TryGetValue(boneName, out t) ? t : null;
        }

        public float ClipSpeed(string clip)
        {
            int i;
            return clips.TryGet(clip, out i) ? clips.clips[i].speed : 0f;
        }

        public float ClipDuration(string clip)
        {
            int i;
            return clips.TryGet(clip, out i) ? clips.clips[i].Duration : 0f;
        }

        public bool Has(string clip) { int i; return clips.TryGet(clip, out i); }

        public void Play(string clip, float fadeTime = 0.15f, bool restart = false)
        {
            int idx;
            if (!clips.TryGet(clip, out idx)) return;
            if (idx == curClip)
            {
                if (restart) { curTime = 0f; Finished = false; }
                return;
            }
            prevClip = curClip; prevTime = curTime;
            curClip = idx; curTime = 0f; Finished = false;
            fadeDur = fadeTime;
            fade = (prevClip >= 0 && fadeTime > 0f) ? 0f : 1f;
            if (fade >= 1f) prevClip = -1;
        }

        void Sample(RigClip c, float time, Quaternion[] q, out Vector3 root)
        {
            int nf = c.frames;
            float f = time * c.fps;
            int f0, f1; float a;
            if (c.loop)
            {
                f = Mathf.Repeat(f, nf);
                f0 = Mathf.Min((int)f, nf - 1); a = f - f0; f1 = (f0 + 1) % nf;
            }
            else
            {
                f = Mathf.Clamp(f, 0f, nf - 1);
                f0 = Mathf.Min((int)f, nf - 1); a = f - f0; f1 = Mathf.Min(f0 + 1, nf - 1);
            }
            for (int i = 0; i < q.Length; i++) q[i] = Quaternion.identity;
            for (int t = 0; t < c.trackBone.Length; t++)
                q[c.trackBone[t]] = Quaternion.Slerp(c.rot[t][f0], c.rot[t][f1], a);
            root = Vector3.zero;
            if (c.rootPos.Length > 0) root = Vector3.Lerp(c.rootPos[0][f0], c.rootPos[0][f1], a);
        }

        void LateUpdate()
        {
            if (curClip < 0 || clips == null) return;
            float dt = Time.deltaTime;
            var c = clips.clips[curClip];
            curTime += dt * Speed;
            float dur = c.Duration;
            if (c.loop) { if (curTime >= dur) curTime = Mathf.Repeat(curTime, dur); }
            else if (curTime >= dur) { curTime = dur; Finished = true; }

            Vector3 ra;
            Sample(c, curTime, qa, out ra);
            float pel = c.anchor == 1 ? 1f : 0f;
            if (fade < 1f && prevClip >= 0)
            {
                fade = fadeDur > 0f ? Mathf.Min(1f, fade + dt / fadeDur) : 1f;
                var p = clips.clips[prevClip];
                prevTime += dt * Speed;
                if (p.loop) prevTime = Mathf.Repeat(prevTime, p.Duration); else prevTime = Mathf.Min(prevTime, p.Duration);
                Vector3 rb;
                Sample(p, prevTime, qb, out rb);
                float s = fade * fade * (3f - 2f * fade);
                for (int i = 0; i < qa.Length; i++) qa[i] = Quaternion.Slerp(qb[i], qa[i], s);
                ra = Vector3.Lerp(rb, ra, s);
                pel = Mathf.Lerp(p.anchor == 1 ? 1f : 0f, pel, s);
                if (fade >= 1f) prevClip = -1;
            }
            PelvisBlend = pel;
            for (int i = 0; i < qa.Length; i++) Bones[i].localRotation = qa[i];
            if (c.rootBone.Length > 0) Bones[c.rootBone[0]].localPosition = ra;
        }
    }
}

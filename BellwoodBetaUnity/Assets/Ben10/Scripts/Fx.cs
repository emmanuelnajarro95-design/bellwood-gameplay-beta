using UnityEngine;

namespace AlienGenesis
{
    /// <summary>Efectos de particulas creados desde codigo (usan el material aditivo del proyecto).</summary>
    public static class Fx
    {
        public static ParticleSystem Make(string name, Transform parent, Material additive, Color color, float size, float life, float speed, float radius, float rate)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.duration = 1f;
            main.startLifetime = life;
            main.startSpeed = speed;
            main.startSize = size;
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;
            main.gravityModifier = 0f;
            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = rate;
            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = radius;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            if (additive != null) r.sharedMaterial = additive;
            ps.Play();
            return ps;
        }

        public static void SetRate(ParticleSystem ps, float rate)
        {
            if (ps == null) return;
            var em = ps.emission;
            em.rateOverTime = rate;
        }

        public static void SetColor(ParticleSystem ps, Color c)
        {
            if (ps == null) return;
            var m = ps.main;
            m.startColor = c;
        }

        /// <summary>Quad que siempre mira a la camara, con el material aditivo.</summary>
        public static GameObject GlowQuad(string name, Transform parent, Material additive, Color color, float size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localScale = new Vector3(size, size, size);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = additive;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            // color por vertice (el shader aditivo lo multiplica)
            var mf = go.GetComponent<MeshFilter>();
            var mesh = Object.Instantiate(mf.sharedMesh);
            var cols = new Color[mesh.vertexCount];
            for (int i = 0; i < cols.Length; i++) cols[i] = color;
            mesh.colors = cols;
            mf.sharedMesh = mesh;
            return go;
        }

        public static void SetQuadColor(GameObject quad, Color color)
        {
            var mf = quad.GetComponent<MeshFilter>();
            var mesh = mf.sharedMesh;
            var cols = new Color[mesh.vertexCount];
            for (int i = 0; i < cols.Length; i++) cols[i] = color;
            mesh.colors = cols;
        }
    }
}

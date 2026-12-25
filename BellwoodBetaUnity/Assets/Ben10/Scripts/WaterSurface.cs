using UnityEngine;
using UnityEngine.Rendering;

namespace AlienGenesis
{
    /// <summary>Plano de agua infinito (malla polar) que sigue al jugador. UV = posicion mundial / metersPerUv.</summary>
    public sealed class WaterSurface : MonoBehaviour
    {
        const int Rings = 44, Segs = 96;
        const float RMax = 2600f, Snap = 8f;

        public float MetersPerUv = 10f;
        Transform follow;
        float sea;
        Mesh mesh;
        Vector3[] local;
        Vector2[] uv;
        Vector2 center = new Vector2(float.MaxValue, 0f);
        MeshRenderer mr;

        public void Init(Transform followTarget, float seaLevel, Material material)
        {
            follow = followTarget; sea = seaLevel;
            int n = (Rings + 1) * Segs;
            local = new Vector3[n]; uv = new Vector2[n];
            for (int k = 0; k <= Rings; k++)
            {
                float r = RMax * Mathf.Pow(k / (float)Rings, 2.4f);
                for (int s = 0; s < Segs; s++)
                {
                    float a = s * Mathf.PI * 2f / Segs;
                    local[k * Segs + s] = new Vector3(r * Mathf.Cos(a), 0f, r * Mathf.Sin(a));
                }
            }
            var tris = new int[Rings * Segs * 6];
            int t = 0;
            for (int k = 0; k < Rings; k++)
                for (int s = 0; s < Segs; s++)
                {
                    int s1 = (s + 1) % Segs;
                    int a = k * Segs + s, b = (k + 1) * Segs + s, c = k * Segs + s1, d = (k + 1) * Segs + s1;
                    // sentido horario visto desde arriba = cara frontal en Unity
                    tris[t++] = a; tris[t++] = c; tris[t++] = b;
                    tris[t++] = c; tris[t++] = d; tris[t++] = b;
                }
            mesh = new Mesh();
            mesh.name = "Agua";
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = local;
            mesh.uv = uv;
            mesh.triangles = tris;
            mesh.normals = NormalsUp(n);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(RMax * 2f, 400f, RMax * 2f));
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            mr = gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            Recenter(true);
        }

        public void SetMaterial(Material m) { if (mr != null) mr.sharedMaterial = m; }

        static Vector3[] NormalsUp(int n)
        {
            var a = new Vector3[n];
            for (int i = 0; i < n; i++) a[i] = Vector3.up;
            return a;
        }

        void Recenter(bool force)
        {
            if (follow == null) return;
            Vector3 p = follow.position;
            var c = new Vector2(Mathf.Round(p.x / Snap) * Snap, Mathf.Round(p.z / Snap) * Snap);
            if (!force && c == center) return;
            center = c;
            transform.position = new Vector3(c.x, sea, c.y);
            float inv = 1f / MetersPerUv;
            for (int i = 0; i < local.Length; i++)
                uv[i] = new Vector2((c.x + local[i].x) * inv, (c.y + local[i].z) * inv);
            mesh.uv = uv;
        }

        void LateUpdate() { Recenter(false); }
    }
}

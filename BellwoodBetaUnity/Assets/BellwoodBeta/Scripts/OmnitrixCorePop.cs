using UnityEngine;

/// <summary>
/// Builds a compact 3D Omnitrix wrist device. On activation its cover opens,
/// the green core rises out of the housing, and a short holographic pulse appears.
/// The effect is intentionally lightweight for Android.
/// </summary>
public sealed class OmnitrixCorePop : MonoBehaviour
{
    private Transform corePivot;
    private Transform coverPivot;
    private Transform halo;
    private Material coreMaterial;
    private ParticleSystem pulseParticles;
    private Light coreLight;
    private Vector3 coreClosedPosition;
    private Quaternion coverClosedRotation;
    private float activationTimer = -1f;

    public static OmnitrixCorePop AttachToRobot(Transform modelRoot)
    {
        if (modelRoot == null) return null;

        Transform wrist = FindLeftWrist(modelRoot);
        if (wrist == null)
        {
            Debug.LogWarning("GALVAN: no se encontró la muñeca izquierda del robot; no se pudo colocar el Omnitrix.");
            return null;
        }

        GameObject watch = new GameObject("GALVAN Omnitrix - Core Eject");
        watch.transform.SetParent(wrist, false);
        watch.transform.localPosition = new Vector3(0f, -0.025f, 0.035f);
        watch.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        watch.transform.localScale = Vector3.one * 0.72f;

        OmnitrixCorePop effect = watch.AddComponent<OmnitrixCorePop>();
        effect.BuildDevice();
        return effect;
    }

    private static Transform FindLeftWrist(Transform root)
    {
        Transform forearm = null;
        Transform hand = null;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            string name = t.name.ToLowerInvariant().Replace("_", "").Replace("-", "").Replace(":", "");
            if (name.Contains("lefthand")) hand = t;
            if (name.Contains("leftforearm")) forearm = t;
        }
        return hand != null ? hand : forearm;
    }

    private void BuildDevice()
    {
        Material strap = MakeMaterial("Omnitrix strap", new Color(0.018f, 0.025f, 0.03f), false);
        Material shell = MakeMaterial("Omnitrix titanium shell", new Color(0.12f, 0.16f, 0.17f), false);
        Material metal = MakeMaterial("Omnitrix rim", new Color(0.37f, 0.44f, 0.43f), false);
        Material black = MakeMaterial("Omnitrix inset", new Color(0.008f, 0.018f, 0.018f), false);
        coreMaterial = MakeMaterial("Omnitrix energy core", new Color(0.08f, 1f, 0.20f), true);
        Material hologram = MakeHologramMaterial();

        CreatePart("Strap upper", PrimitiveType.Cube, new Vector3(0f, -0.02f, 0.22f), new Vector3(0.23f, 0.075f, 0.22f), strap);
        CreatePart("Strap lower", PrimitiveType.Cube, new Vector3(0f, -0.02f, -0.22f), new Vector3(0.23f, 0.075f, 0.22f), strap);
        CreatePart("Side clasp", PrimitiveType.Cube, new Vector3(0.135f, -0.005f, 0f), new Vector3(0.045f, 0.105f, 0.11f), metal);

        CreatePart("Main armored housing", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.32f, 0.07f, 0.32f), shell);
        CreatePart("Inner dark bezel", PrimitiveType.Cylinder, new Vector3(0f, 0.073f, 0f), new Vector3(0.275f, 0.024f, 0.275f), black);
        CreateTorus("Outer titanium ring", 0.145f, 0.018f, new Vector3(0f, 0.10f, 0f), metal);
        CreateTorus("Energy ring", 0.105f, 0.012f, new Vector3(0f, 0.125f, 0f), hologram);

        coreClosedPosition = new Vector3(0f, 0.095f, 0f);
        GameObject core = new GameObject("Pop-out green core");
        core.transform.SetParent(transform, false);
        core.transform.localPosition = coreClosedPosition;
        corePivot = core.transform;
        CreateChildPart(core.transform, "Core face", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.18f, 0.025f, 0.18f), coreMaterial);
        CreateChildPart(core.transform, "Core emblem", PrimitiveType.Sphere, new Vector3(0f, 0.035f, 0f), new Vector3(0.12f, 0.045f, 0.12f), coreMaterial);

        GameObject cover = new GameObject("Hinged outer cover");
        cover.transform.SetParent(transform, false);
        cover.transform.localPosition = new Vector3(0f, 0.105f, -0.145f);
        coverPivot = cover.transform;
        coverClosedRotation = Quaternion.identity;
        CreateChildPart(cover.transform, "Cover plate", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.145f), new Vector3(0.31f, 0.025f, 0.31f), shell);
        CreateChildPart(cover.transform, "Cover symbol", PrimitiveType.Cylinder, new Vector3(0f, 0.028f, 0.145f), new Vector3(0.19f, 0.012f, 0.19f), metal);

        GameObject haloObject = CreateTorus("Core hologram halo", 0.205f, 0.009f, new Vector3(0f, 0.19f, 0f), hologram);
        halo = haloObject.transform;
        halo.localScale = Vector3.one * 0.45f;

        GameObject lightObject = new GameObject("Omnitrix green pulse light");
        lightObject.transform.SetParent(transform, false);
        lightObject.transform.localPosition = new Vector3(0f, 0.23f, 0f);
        coreLight = lightObject.AddComponent<Light>();
        coreLight.type = LightType.Point;
        coreLight.color = new Color(0.12f, 1f, 0.28f);
        coreLight.range = 2.2f;
        coreLight.intensity = 0.35f;

        GameObject particles = new GameObject("Omnitrix activation particles");
        particles.transform.SetParent(transform, false);
        particles.transform.localPosition = new Vector3(0f, 0.16f, 0f);
        pulseParticles = particles.AddComponent<ParticleSystem>();
        var main = pulseParticles.main;
        main.duration = 0.45f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.65f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 1.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.045f);
        main.startColor = new Color(0.20f, 1f, 0.35f, 0.9f);
        main.maxParticles = 28;
        var emission = pulseParticles.emission;
        emission.enabled = false;
        var shape = pulseParticles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.12f;
        var particleRenderer = pulseParticles.GetComponent<ParticleSystemRenderer>();
        Shader particleShader = Shader.Find("Particles/Standard Unlit");
        if (particleShader == null) particleShader = Shader.Find("Unlit/Color");
        if (particleShader != null) particleRenderer.sharedMaterial = new Material(particleShader);
    }

    public void PlayActivation()
    {
        activationTimer = 0f;
        if (pulseParticles != null)
        {
            pulseParticles.Play(true);
            pulseParticles.Emit(18);
        }
    }

    private void Update()
    {
        if (activationTimer < 0f) return;

        activationTimer += Time.deltaTime;
        float open = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(activationTimer / 0.18f));
        float close = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((activationTimer - 0.58f) / 0.24f));
        float amount = open * (1f - close);

        if (corePivot != null)
        {
            corePivot.localPosition = coreClosedPosition + Vector3.up * (0.19f * amount);
            corePivot.localRotation = Quaternion.Euler(0f, activationTimer * 230f, 0f);
        }
        if (coverPivot != null)
            coverPivot.localRotation = coverClosedRotation * Quaternion.Euler(-78f * amount, 0f, 0f);
        if (halo != null)
        {
            halo.localScale = Vector3.one * Mathf.Lerp(0.45f, 1.12f, amount);
            halo.Rotate(Vector3.up, 210f * Time.deltaTime, Space.Self);
        }
        if (coreLight != null)
            coreLight.intensity = 0.35f + 3.3f * amount;
        if (coreMaterial != null && coreMaterial.HasProperty("_EmissionColor"))
            coreMaterial.SetColor("_EmissionColor", new Color(0.08f, 1f, 0.2f) * (1.5f + 3.5f * amount));

        if (activationTimer > 0.95f)
        {
            activationTimer = -1f;
            if (corePivot != null) corePivot.localPosition = coreClosedPosition;
            if (coverPivot != null) coverPivot.localRotation = coverClosedRotation;
            if (halo != null) halo.localScale = Vector3.one * 0.45f;
            if (coreLight != null) coreLight.intensity = 0.35f;
        }
    }

    private GameObject CreatePart(string partName, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = partName;
        part.transform.SetParent(transform, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        ApplyMaterial(part, material);
        RemoveCollider(part);
        return part;
    }

    private static GameObject CreateChildPart(Transform parent, string partName, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = partName;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        ApplyMaterial(part, material);
        RemoveCollider(part);
        return part;
    }

    private GameObject CreateTorus(string partName, float majorRadius, float minorRadius, Vector3 position, Material material)
    {
        const int segments = 36;
        const int sides = 8;
        Mesh mesh = new Mesh { name = partName + " mesh" };
        Vector3[] vertices = new Vector3[(segments + 1) * (sides + 1)];
        Vector3[] normals = new Vector3[vertices.Length];
        Vector2[] uv = new Vector2[vertices.Length];
        int[] triangles = new int[segments * sides * 6];

        for (int i = 0; i <= segments; i++)
        {
            float u = i / (float)segments * Mathf.PI * 2f;
            for (int j = 0; j <= sides; j++)
            {
                float v = j / (float)sides * Mathf.PI * 2f;
                int index = i * (sides + 1) + j;
                Vector3 normal = new Vector3(Mathf.Cos(u) * Mathf.Cos(v), Mathf.Sin(v), Mathf.Sin(u) * Mathf.Cos(v));
                vertices[index] = new Vector3(Mathf.Cos(u) * (majorRadius + minorRadius * Mathf.Cos(v)), minorRadius * Mathf.Sin(v), Mathf.Sin(u) * (majorRadius + minorRadius * Mathf.Cos(v)));
                normals[index] = normal;
                uv[index] = new Vector2(i / (float)segments, j / (float)sides);
            }
        }

        int tri = 0;
        for (int i = 0; i < segments; i++)
        {
            for (int j = 0; j < sides; j++)
            {
                int a = i * (sides + 1) + j;
                int b = (i + 1) * (sides + 1) + j;
                triangles[tri++] = a;
                triangles[tri++] = b;
                triangles[tri++] = a + 1;
                triangles[tri++] = b;
                triangles[tri++] = b + 1;
                triangles[tri++] = a + 1;
            }
        }

        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.uv = uv;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        GameObject ring = new GameObject(partName);
        ring.transform.SetParent(transform, false);
        ring.transform.localPosition = position;
        MeshFilter filter = ring.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        MeshRenderer renderer = ring.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        return ring;
    }

    private static void ApplyMaterial(GameObject go, Material material)
    {
        Renderer renderer = go.GetComponent<Renderer>();
        if (renderer != null && material != null) renderer.sharedMaterial = material;
    }

    private static void RemoveCollider(GameObject go)
    {
        Collider collider = go.GetComponent<Collider>();
        if (collider == null) return;
        if (Application.isPlaying) UnityEngine.Object.Destroy(collider);
        else UnityEngine.Object.DestroyImmediate(collider);
    }

    private static Material MakeMaterial(string name, Color color, bool emission)
    {
        Shader shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Diffuse");
        Material material = new Material(shader) { name = name };
        if (material.HasProperty("_Color")) material.color = color;
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", emission ? 0.2f : 0.82f);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.78f);
        if (emission && material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 2.5f);
        }
        return material;
    }

    private static Material MakeHologramMaterial()
    {
        Shader shader = Shader.Find("GALVAN/Hologram");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
        Material material = new Material(shader) { name = "Omnitrix hologram green" };
        if (material.HasProperty("_Tint")) material.SetColor("_Tint", new Color(0.1f, 1f, 0.25f, 0.85f));
        if (material.HasProperty("_Color")) material.color = new Color(0.1f, 1f, 0.25f, 0.85f);
        return material;
    }
}

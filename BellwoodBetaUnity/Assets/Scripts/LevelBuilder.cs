using UnityEngine;

/// Construye el campo de pruebas: piso con cuadricula gris (como la muestra de Unreal),
/// paredes con altura marcada, escalera, rampa, plataformas con huecos y muñecos de practica.
public static class LevelBuilder
{
    static Shader shader;
    static Texture2D gridTex;
    static Font font;

    public static Transform Build()
    {
        shader = Resources.Load<Shader>("Shaders/Stylized");
        gridTex = MakeGrid();
        font = Font.CreateDynamicFontFromOSFont(new string[] { "Arial", "Helvetica", "Roboto", "Liberation Sans", "DejaVu Sans" }, 64);

        GameObject root = new GameObject("Nivel");

        // piso
        Box(root.transform, "Piso", new Vector3(0f, -0.5f, 0f), new Vector3(160f, 1f, 160f), new Color(0.56f, 0.57f, 0.60f), 160f, 160f);

        // paredes con altura (hay que saltarlas)
        float z = 9f;
        Wall(root.transform, "0.5 M", new Vector3(-7.5f, 0f, z), 0.5f);
        Wall(root.transform, "1 M", new Vector3(-4.5f, 0f, z), 1.0f);
        Wall(root.transform, "1.4 M", new Vector3(-1.5f, 0f, z), 1.4f);

        // torre de 2.5 M con escalera
        Transform tower = new GameObject("Torre 2.5 M").transform;
        tower.SetParent(root.transform, false);
        for (int i = 0; i < 9; i++)
        {
            float h = 0.28f * (i + 1);
            Box(tower, "Escalon", new Vector3(10f + i * 0.7f, h * 0.5f, 3f), new Vector3(0.7f, h, 2.6f), new Color(0.72f, 0.74f, 0.77f), 1f, 1f);
        }
        Box(tower, "Cima", new Vector3(10f + 9 * 0.7f + 1.6f, 1.25f, 3f), new Vector3(3.6f, 2.5f, 3.6f), new Color(0.78f, 0.80f, 0.83f), 3.6f, 2.5f);
        Label(tower, "2.5 M", new Vector3(10f + 9 * 0.7f + 1.6f, 1.25f, 3f - 1.83f), 2.2f);

        // rampa
        GameObject ramp = Box(root.transform, "Rampa", new Vector3(-13f, 0.9f, 2f), new Vector3(3f, 0.3f, 8f), new Color(0.70f, 0.72f, 0.75f), 3f, 8f);
        ramp.transform.rotation = Quaternion.Euler(-14f, 0f, 0f);

        // plataformas con huecos (salto largo)
        float[] gaps = { 1.4f, 1.9f, 2.4f };
        float x = -6f;
        Box(root.transform, "Plataforma 0", new Vector3(x, 0.4f, -8f), new Vector3(3f, 0.8f, 3f), new Color(0.74f, 0.76f, 0.79f), 3f, 3f);
        for (int i = 0; i < gaps.Length; i++)
        {
            x += 3f + gaps[i];
            Box(root.transform, "Plataforma " + (i + 1), new Vector3(x, 0.4f, -8f), new Vector3(3f, 0.8f, 3f), new Color(0.74f, 0.76f, 0.79f), 3f, 3f);
            Label(root.transform, gaps[i].ToString("0.0") + " M", new Vector3(x - 1.5f - gaps[i] * 0.5f, 1.3f, -8f), 1.5f, 90f);
        }

        // pilares de decoracion
        Box(root.transform, "Pilar", new Vector3(-16f, 3f, 14f), new Vector3(1.6f, 6f, 1.6f), new Color(0.66f, 0.68f, 0.72f), 1.6f, 6f);
        Box(root.transform, "Pilar", new Vector3(18f, 4f, -10f), new Vector3(2f, 8f, 2f), new Color(0.66f, 0.68f, 0.72f), 2f, 8f);
        Box(root.transform, "Pilar", new Vector3(0f, 2.5f, 26f), new Vector3(10f, 5f, 1.2f), new Color(0.66f, 0.68f, 0.72f), 10f, 5f);

        // muñecos
        MakeDummy(root.transform, new Vector3(4f, 0f, 6f));
        MakeDummy(root.transform, new Vector3(6.5f, 0f, 8f));
        MakeDummy(root.transform, new Vector3(-3.5f, 0f, 4.5f));

        return root.transform;
    }

    static Material Mat(Color c, float tx, float ty)
    {
        Material m = new Material(shader);
        m.SetTexture("_MainTex", gridTex);
        m.SetTextureScale("_MainTex", new Vector2(tx, ty));
        m.SetColor("_Color", c);
        m.SetFloat("_Gloss", 0.05f);
        m.SetFloat("_OutlineScale", 0.6f);
        return m;
    }

    static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Color c, float tx, float ty)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        g.transform.localScale = size;
        g.GetComponent<Renderer>().sharedMaterial = Mat(c, tx, ty);
        return g;
    }

    static void Wall(Transform parent, string label, Vector3 basePos, float h)
    {
        Vector3 size = new Vector3(2.6f, h, 0.6f);
        GameObject w = Box(parent, "Pared " + label, new Vector3(basePos.x, h * 0.5f, basePos.z), size, new Color(0.80f, 0.82f, 0.85f), 2.6f, h);
        Label(parent, label, new Vector3(basePos.x, h + 0.35f, basePos.z - 0.32f), 1.2f);
    }

    static void Label(Transform parent, string text, Vector3 pos, float size, float yaw = 0f)
    {
        GameObject g = new GameObject("Texto " + text);
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        g.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        TextMesh tm = g.AddComponent<TextMesh>();
        tm.text = text;
        tm.font = font;
        tm.fontSize = 64;
        tm.characterSize = 0.045f * size;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = new Color(0.12f, 0.13f, 0.18f);
        MeshRenderer mr = g.GetComponent<MeshRenderer>();
        if (font != null) mr.sharedMaterial = font.material;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }

    static void MakeDummy(Transform parent, Vector3 pos)
    {
        GameObject root = new GameObject("Muñeco");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        Color orange = new Color(0.95f, 0.55f, 0.18f);
        Color dark = new Color(0.25f, 0.25f, 0.28f);

        GameObject baseObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        baseObj.transform.SetParent(root.transform, false);
        baseObj.transform.localScale = new Vector3(0.7f, 0.06f, 0.7f);
        baseObj.transform.localPosition = new Vector3(0f, 0.06f, 0f);
        baseObj.GetComponent<Renderer>().sharedMaterial = FlatMat(dark);
        Object.Destroy(baseObj.GetComponent<Collider>());

        GameObject pivot = new GameObject("Pivote");
        pivot.transform.SetParent(root.transform, false);
        pivot.transform.localPosition = new Vector3(0f, 0.1f, 0f);

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.transform.SetParent(pivot.transform, false);
        body.transform.localScale = new Vector3(0.5f, 0.75f, 0.5f);
        body.transform.localPosition = new Vector3(0f, 0.85f, 0f);
        Renderer rb = body.GetComponent<Renderer>();
        rb.sharedMaterial = FlatMat(orange);
        Object.Destroy(body.GetComponent<Collider>());

        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.transform.SetParent(pivot.transform, false);
        head.transform.localScale = new Vector3(0.38f, 0.38f, 0.38f);
        head.transform.localPosition = new Vector3(0f, 1.82f, 0f);
        Renderer rh = head.GetComponent<Renderer>();
        rh.sharedMaterial = FlatMat(orange);
        Object.Destroy(head.GetComponent<Collider>());

        GameObject arms = GameObject.CreatePrimitive(PrimitiveType.Cube);
        arms.transform.SetParent(pivot.transform, false);
        arms.transform.localScale = new Vector3(1.05f, 0.14f, 0.14f);
        arms.transform.localPosition = new Vector3(0f, 1.45f, 0f);
        Renderer ra = arms.GetComponent<Renderer>();
        ra.sharedMaterial = FlatMat(dark);
        Object.Destroy(arms.GetComponent<Collider>());

        CapsuleCollider cap = root.AddComponent<CapsuleCollider>();
        cap.center = new Vector3(0f, 1.0f, 0f);
        cap.height = 2.0f;
        cap.radius = 0.38f;

        Dummy d = root.AddComponent<Dummy>();
        d.pivot = pivot.transform;
        d.flashRenderers = new Renderer[] { rb, rh };
    }

    static Material FlatMat(Color c)
    {
        Material m = new Material(shader);
        m.SetColor("_Color", c);
        m.SetFloat("_Gloss", 0.2f);
        return m;
    }

    static Texture2D MakeGrid()
    {
        int n = 256;
        Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, true);
        Color32[] px = new Color32[n * n];
        System.Random rnd = new System.Random(7);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float v = 0.86f + (float)rnd.NextDouble() * 0.04f;
                bool line = x < 3 || y < 3;
                if (line) v = 0.58f;
                byte b = (byte)(Mathf.Clamp01(v) * 255f);
                px[y * n + x] = new Color32(b, b, (byte)Mathf.Min(255, b + 4), 255);
            }
        t.SetPixels32(px);
        t.wrapMode = TextureWrapMode.Repeat;
        t.filterMode = FilterMode.Trilinear;
        t.anisoLevel = 8;
        t.Apply(true);
        return t;
    }
}

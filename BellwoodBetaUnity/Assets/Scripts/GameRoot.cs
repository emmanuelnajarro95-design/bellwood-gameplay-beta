using System.Collections.Generic;
using UnityEngine;

/// Arma toda la escena por codigo: plano vacio, luz, Homelander (modelo + animaciones), camara,
/// controles y muñecos de practica. Tambien lleva el contador de golpes, los "POW!" y el hit-stop.
public class GameRoot : MonoBehaviour
{
    public static GameRoot I;

    PlayerController player;
    ThirdPersonCamera tpc;
    HomelanderAnimator animator;
    string error;
    GUIStyle hud, hudSmall, hudBig, errStyle;

    int totalHits, combo;
    float comboUntil;
    float hitStopUntil;

    struct Popup { public Vector3 pos; public float t0; public string text; public bool big; }
    readonly List<Popup> popups = new List<Popup>();
    static readonly string[] JAB_WORDS = { "¡PAF!", "¡PUM!", "¡TOMA!" };
    static readonly string[] CROSS_WORDS = { "¡POW!", "¡BAM!", "¡CRASH!" };

    static readonly Color SKY = new Color(0.62f, 0.72f, 0.85f);

    void Awake() { I = this; }

    void OnDestroy()
    {
        Time.timeScale = 1f;
        if (I == this) I = null;
    }

    void Start()
    {
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
        QualitySettings.shadowDistance = 45f;
        QualitySettings.shadowCascades = 2;
        QualitySettings.antiAliasing = 4;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Screen.autorotateToPortrait = false;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = true;
        Screen.autorotateToLandscapeRight = true;
        Screen.orientation = ScreenOrientation.AutoRotation;

        ClearDefaults();
        gameObject.AddComponent<InputHub>();

        BuildArena();

        // ---------- jugador ----------
        GameObject hero = new GameObject("Homelander");
        hero.transform.position = new Vector3(0f, 0.05f, 0f);
        hero.AddComponent<CharacterController>();
        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(hero.transform, false);
        player = hero.AddComponent<PlayerController>();
        player.visual = visual.transform;

        // ---------- camara ----------
        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.08f;
        cam.farClipPlane = 300f;
        cam.allowHDR = false;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = SKY;
        camGo.AddComponent<AudioListener>();
        tpc = camGo.AddComponent<ThirdPersonCamera>();
        tpc.target = hero.transform;
        tpc.player = player;
        player.cam = tpc;

        // ---------- muñecos ----------
        BuildDummies();

        // ---------- modelo ----------
        GameObject prefab = Resources.Load<GameObject>("Homelander");
        if (prefab == null)
        {
            error = "No se pudo cargar Homelander.glb.\n\n1) Abre Window > Package Manager y mira que \"glTFast\" este instalado.\n2) Luego Assets > Reimport All.\n3) Dale Play otra vez.";
            return;
        }

        GameObject model = Instantiate(prefab, visual.transform);
        model.name = "Modelo";
        model.transform.localPosition = new Vector3(0f, -0.02f, 0f);
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;
        StyleModel(model);

        // el .glb ya no trae animaciones; por si el importador pone componentes de animacion, se quitan
        foreach (Animator an in model.GetComponentsInChildren<Animator>(true)) Destroy(an);
        foreach (Animation an in model.GetComponentsInChildren<Animation>(true)) Destroy(an);

        animator = hero.AddComponent<HomelanderAnimator>();
        animator.player = player;
        string problem = animator.Init(model);
        if (problem != null)
            error = "Homelander cargo, pero no se pudo preparar su animacion:\n" + problem + "\n\nProba: Assets > Reimport All y Play otra vez.";
    }

    // ------------------------------------------------------------ escena
    void BuildArena()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.65f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = SKY;
        RenderSettings.fogStartDistance = 50f;
        RenderSettings.fogEndDistance = 190f;

        GameObject sunGo = new GameObject("Sol");
        sunGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
        Light sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.96f, 0.9f);
        sun.intensity = 1.15f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.85f;
        RenderSettings.sun = sun;

        // ---------- suelo: un plano enorme con cuadricula de 1 m ----------
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Plano";
        floor.transform.position = new Vector3(0f, -0.5f, 0f);
        floor.transform.localScale = new Vector3(600f, 1f, 600f);
        Material fm = MakeMat(Color.white, 0f, 0f);
        Texture2D grid = MakeGridTexture();
        fm.mainTexture = grid;
        fm.mainTextureScale = new Vector2(600f, 600f);
        floor.GetComponent<Renderer>().sharedMaterial = fm;
    }

    static Texture2D MakeGridTexture()
    {
        const int N = 256;
        Texture2D t = new Texture2D(N, N, TextureFormat.RGBA32, true);
        Color32 baseC = new Color32(199, 199, 201, 255);
        Color32 lineC = new Color32(158, 158, 162, 255);
        Color32[] px = new Color32[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
                px[y * N + x] = (x < 3 || y < 3) ? lineC : baseC;
        t.SetPixels32(px);
        t.wrapMode = TextureWrapMode.Repeat;
        t.filterMode = FilterMode.Trilinear;
        t.anisoLevel = 8;
        t.Apply(true);
        return t;
    }

    void BuildDummies()
    {
        MakeDummy(new Vector3(0f, 0.02f, 6f), 22f, new Color(0.95f, 0.55f, 0.18f));
        MakeDummy(new Vector3(-3f, 0.02f, 8f), 28f, new Color(0.25f, 0.55f, 0.9f));
        MakeDummy(new Vector3(3f, 0.02f, 8f), 18f, new Color(0.9f, 0.25f, 0.3f));
        MakeDummy(new Vector3(-6.5f, 0.02f, 10.5f), 34f, new Color(0.3f, 0.75f, 0.4f));
        MakeDummy(new Vector3(6.5f, 0.02f, 10.5f), 24f, new Color(0.7f, 0.4f, 0.85f));
        MakeDummy(new Vector3(0f, 0.02f, 13f), 40f, new Color(0.95f, 0.85f, 0.25f));
    }

    void MakeDummy(Vector3 pos, float mass, Color color)
    {
        GameObject root = new GameObject("Muneco");
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, 180f, 0f);   // mira hacia el jugador
        root.AddComponent<Rigidbody>();

        BoxCollider bc = root.AddComponent<BoxCollider>();   // caja (no capsula): una capsula se cae sola
        bc.center = new Vector3(0f, 0.9f, 0f);
        bc.size = new Vector3(0.6f, 1.8f, 0.4f);
#if UNITY_6000_0_OR_NEWER
        PhysicsMaterial pm = new PhysicsMaterial("Muneco");
#else
        PhysicMaterial pm = new PhysicMaterial("Muneco");
#endif
        pm.dynamicFriction = 0.6f;
        pm.staticFriction = 0.7f;
        pm.bounciness = 0.12f;
        bc.sharedMaterial = pm;

        Material body = MakeMat(color, 0.3f, 0f);
        Material skin = MakeMat(new Color(0.93f, 0.8f, 0.62f), 0.2f, 0f);
        Material dark = MakeMat(new Color(0.22f, 0.22f, 0.25f), 0.2f, 0f);

        Renderer torso = Part(root.transform, PrimitiveType.Capsule, new Vector3(0f, 1.0f, 0f), new Vector3(0.5f, 0.45f, 0.3f), Quaternion.identity, body);
        Renderer head = Part(root.transform, PrimitiveType.Sphere, new Vector3(0f, 1.67f, 0f), new Vector3(0.32f, 0.32f, 0.32f), Quaternion.identity, skin);
        Renderer arms = Part(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 1.3f, 0f), new Vector3(0.09f, 0.42f, 0.09f), Quaternion.Euler(0f, 0f, 90f), body);
        Part(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.3f, 0f), new Vector3(0.14f, 0.3f, 0.14f), Quaternion.identity, dark);
        Part(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0f), new Vector3(0.6f, 0.02f, 0.4f), Quaternion.identity, dark);

        Dummy d = root.AddComponent<Dummy>();
        d.Setup(mass);
        d.flashRenderers = new Renderer[] { torso, head, arms };
    }

    static Renderer Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Quaternion rot, Material m)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        Collider c = g.GetComponent<Collider>();
        if (c != null) DestroyImmediate(c);   // solo la caja del muñeco colisiona
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = rot;
        g.transform.localScale = scale;
        Renderer r = g.GetComponent<Renderer>();
        r.sharedMaterial = m;
        return r;
    }

    // ------------------------------------------------------------ materiales
    static Shader FindShader(params string[] names)
    {
        foreach (string n in names)
        {
            Shader s = Shader.Find(n);
            if (s != null && s.isSupported) return s;
        }
        return null;
    }

    static Material MakeMat(Color col, float smooth, float metal)
    {
        Shader sh = FindShader("Standard", "Legacy Shaders/Diffuse", "Unlit/Color");
        Material m = new Material(sh);
        m.color = col;
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        return m;
    }

    /// Reemplaza los materiales que trae el .glb por uno propio de doble cara con la textura de Homelander.
    void StyleModel(GameObject model)
    {
        Shader ds = Resources.Load<Shader>("Shaders/DoubleSided");
        if (ds == null || !ds.isSupported) ds = FindShader("Standard", "Legacy Shaders/Diffuse");
        Texture2D atlas = Resources.Load<Texture2D>("Textures/Homelander_Atlas");
        if (atlas == null) Debug.LogWarning("[Homelander] Falta Resources/Textures/Homelander_Atlas.jpg");

        foreach (SkinnedMeshRenderer r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            Material[] src = r.sharedMaterials;
            Material[] dst = new Material[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                string n = src[i] != null ? src[i].name.ToLowerInvariant() : "";
                float gloss = 0.28f, metal = 0f;
                if (n.Contains("gold")) { gloss = 0.55f; metal = 0.65f; }
                else if (n.Contains("boots")) { gloss = 0.4f; metal = 0.1f; }

                Material m = new Material(ds);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", atlas);
                if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
                if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", gloss);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
                dst[i] = m;
            }
            r.sharedMaterials = dst;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            r.receiveShadows = true;
            r.updateWhenOffscreen = true;   // evita que el modelo desaparezca por cajas de colision mal calculadas
        }
    }

    static void ClearDefaults()
    {
#if UNITY_2023_1_OR_NEWER
        Camera[] cams = FindObjectsByType<Camera>(FindObjectsSortMode.None);
        Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
#else
        Camera[] cams = FindObjectsOfType<Camera>();
        Light[] lights = FindObjectsOfType<Light>();
#endif
        foreach (Camera c in cams) Destroy(c.gameObject);
        foreach (Light l in lights) Destroy(l.gameObject);
    }

    // ------------------------------------------------------------ golpes: contador, popups y hit-stop
    public void RegisterHit(Vector3 pos, int count, int punchIndex)
    {
        totalHits += count;
        combo += 1;
        comboUntil = Time.unscaledTime + 1.6f;

        string[] words = punchIndex == 0 ? JAB_WORDS : CROSS_WORDS;
        Popup p = new Popup();
        p.pos = pos;
        p.t0 = Time.unscaledTime;
        p.text = words[Random.Range(0, words.Length)];
        p.big = punchIndex == 1;
        popups.Add(p);

        // pausa cortita al impactar: da sensacion de fuerza
        Time.timeScale = 0.07f;
        hitStopUntil = Time.realtimeSinceStartup + (punchIndex == 1 ? 0.09f : 0.055f);
    }

    void Update()
    {
        if (Time.timeScale < 1f && Time.realtimeSinceStartup >= hitStopUntil) Time.timeScale = 1f;
        if (combo > 0 && Time.unscaledTime > comboUntil) combo = 0;
        for (int i = popups.Count - 1; i >= 0; i--)
            if (Time.unscaledTime - popups[i].t0 > 0.9f) popups.RemoveAt(i);
    }

    // ------------------------------------------------------------ HUD
    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (hud == null)
        {
            hud = new GUIStyle(GUI.skin.label);
            hud.fontStyle = FontStyle.Bold;
            hud.alignment = TextAnchor.MiddleCenter;
            hud.normal.textColor = Color.white;
            hudSmall = new GUIStyle(hud);
            hudSmall.fontStyle = FontStyle.Normal;
            hudBig = new GUIStyle(hud);
            errStyle = new GUIStyle(GUI.skin.box);
            errStyle.alignment = TextAnchor.MiddleCenter;
            errStyle.wordWrap = true;
            errStyle.normal.textColor = Color.white;
        }
        float u = Mathf.Min(Screen.width, Screen.height) / 100f;
        hud.fontSize = Mathf.RoundToInt(3.6f * u);
        hudSmall.fontSize = Mathf.RoundToInt(2.2f * u);
        errStyle.fontSize = Mathf.RoundToInt(2.6f * u);

        if (error != null)
        {
            GUI.Box(new Rect(Screen.width * 0.1f, Screen.height * 0.25f, Screen.width * 0.8f, Screen.height * 0.5f), error, errStyle);
            return;
        }

        // contador de golpes (arriba al centro)
        Label(new Rect(0f, 3f * u, Screen.width, 6f * u), "GOLPES: " + totalHits, hud);
        DebugLine(u);
        if (combo > 1)
            Label(new Rect(0f, 9f * u, Screen.width, 6f * u), "COMBO x" + combo, hud);

        // "POW!" flotando sobre el muñeco golpeado
        Camera cam = tpc != null ? tpc.Cam : null;
        if (cam != null)
        {
            for (int i = 0; i < popups.Count; i++)
            {
                Popup p = popups[i];
                float age = Time.unscaledTime - p.t0;
                Vector3 sp = cam.WorldToScreenPoint(p.pos + Vector3.up * (age * 1.1f));
                if (sp.z <= 0f) continue;
                float pop = 1f + 0.6f * Mathf.Clamp01(1f - age / 0.15f);
                float size = (p.big ? 7f : 5.5f) * u * pop;
                hudBig.fontSize = Mathf.RoundToInt(size);
                float alpha = Mathf.Clamp01((0.9f - age) / 0.35f);
                Rect rc = new Rect(sp.x - 20f * u, Screen.height - sp.y - size, 40f * u, size * 2f);
                Color old = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, alpha);
                hudBig.normal.textColor = Color.black;
                GUI.Label(new Rect(rc.x + 0.35f * u, rc.y + 0.35f * u, rc.width, rc.height), p.text, hudBig);
                hudBig.normal.textColor = p.big ? new Color(1f, 0.85f, 0.15f) : Color.white;
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.Label(rc, p.text, hudBig);
                GUI.color = old;
            }
        }

        InputHub inp = InputHub.I;
        if (inp != null && !inp.UsingTouch)
        {
            Label(new Rect(0f, Screen.height - 8.5f * u, Screen.width, 4f * u),
                "WASD mover  ·  Shift correr  ·  Espacio saltar  ·  F o J golpear  ·  clic derecho = camara", hudSmall);
        }
    }

    /// Linea chiquita abajo a la izquierda con datos utiles para saber que esta pasando.
    void DebugLine(float u)
    {
        InputHub inp = InputHub.I;
        string t = "v2";
        if (inp != null)
            t += " | entrada " + inp.InputPath + " | dedos " + inp.TouchCount
               + " | mover " + inp.Move.x.ToString("0.0") + "," + inp.Move.y.ToString("0.0");
        if (player != null)
            t += " | suelo " + (player.Grounded ? "si" : "no") + " | vel " + player.HSpeed.ToString("0.0");
        if (animator != null)
            t += " | anim " + animator.Current + " | " + animator.Status;
        hudSmall.alignment = TextAnchor.MiddleLeft;
        hudSmall.fontSize = Mathf.RoundToInt(1.6f * u);
        hudSmall.normal.textColor = new Color(1f, 1f, 1f, 0.7f);
        GUI.Label(new Rect(1.5f * u, Screen.height - 3.2f * u, Screen.width, 2.6f * u), t, hudSmall);
        hudSmall.alignment = TextAnchor.MiddleCenter;
        hudSmall.normal.textColor = Color.white;
    }

    static void Label(Rect r, string text, GUIStyle st)
    {
        Color c = st.normal.textColor;
        st.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
        float o = Mathf.Max(1f, st.fontSize * 0.06f);
        GUI.Label(new Rect(r.x + o, r.y + o, r.width, r.height), text, st);
        st.normal.textColor = c;
        GUI.Label(r, text, st);
    }
}

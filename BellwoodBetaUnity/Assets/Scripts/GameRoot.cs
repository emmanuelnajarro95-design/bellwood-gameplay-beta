using UnityEngine;

/// Arma la escena completa por codigo: nivel, luz, Ben (modelo + animaciones + capa de vida + Omnitrix),
/// camara con post-proceso, controles y estilos.
public class GameRoot : MonoBehaviour
{
    PlayerController player;
    AliveLayer alive;
    BenAnimator animator;
    string error;
    GUIStyle hud, hudSmall, errStyle;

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

        // ---------- nivel y luz ----------
        LevelBuilder.Build();

        GameObject sunGo = new GameObject("Sol");
        Light sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;

        // ---------- jugador ----------
        GameObject ben = new GameObject("Ben");
        ben.transform.position = new Vector3(0f, 0.05f, 0f);
        ben.AddComponent<CharacterController>();
        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(ben.transform, false);
        player = ben.AddComponent<PlayerController>();
        player.visual = visual.transform;

        // ---------- camara ----------
        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.08f;
        cam.farClipPlane = 220f;
        cam.allowHDR = false;
        camGo.AddComponent<AudioListener>();
        ThirdPersonCamera tpc = camGo.AddComponent<ThirdPersonCamera>();
        PostStyle post = camGo.AddComponent<PostStyle>();
        tpc.target = ben.transform;
        tpc.player = player;
        player.cam = tpc;

        // ---------- estilos ----------
        StyleManager styles = gameObject.AddComponent<StyleManager>();
        styles.Init(sun, tpc, post, player);

        // ---------- modelo de Ben ----------
        GameObject prefab = Resources.Load<GameObject>("Ben");
        if (prefab == null)
        {
            error = "No se pudo cargar Ben.glb.\n\n1) Abre Window > Package Manager y mira que \"glTFast\" este instalado.\n2) Luego Assets > Reimport All.\n3) Dale Play otra vez.";
            return;
        }

        GameObject model = Instantiate(prefab, visual.transform);
        model.name = "Modelo";
        model.transform.localPosition = Vector3.zero;
        BenRig rig = BenRig.Build(model, visual.transform);
        StyleBen(model);

        // ---------- Omnitrix ----------
        GameObject omniPrefab = Resources.Load<GameObject>("Omnitrix");
        OmnitrixController omni = OmnitrixController.Attach(rig, omniPrefab);
        if (omni == null) Debug.LogWarning("[Ben10] No se pudo poner el Omnitrix (falta Omnitrix.glb o el hueso LeftForeArm).");

        // ---------- capa de vida ----------
        alive = ben.AddComponent<AliveLayer>();
        alive.player = player;
        alive.Setup(rig);
        alive.camTransform = camGo.transform;

        // ---------- animacion ----------
        Animation a = rig.anim;
        if (a == null)
        {
            Debug.LogWarning("[Ben10] El modelo no trae el componente Animation. Selecciona Ben.glb > Animation Type: Legacy > Apply.");
            a = model.AddComponent<Animation>();
        }
        AnimationClip[] clips = Resources.LoadAll<AnimationClip>("Ben");
        animator = ben.AddComponent<BenAnimator>();
        animator.player = player;
        animator.alive = alive;
        animator.omni = omni;
        animator.Init(a, clips);
        if (!animator.Ready)
        {
            error = "Ben cargo, pero no se encontraron sus animaciones.\n\nSelecciona Assets/Resources/Ben.glb, en el Inspector elige\nAnimation > Legacy y pulsa Apply. Luego Play otra vez.";
        }
    }

    void Update()
    {
        InputHub inp = InputHub.I;
        if (inp != null && inp.FacePressed && alive != null) alive.NextExpression();
    }

    // ------------------------------------------------------------ materiales de Ben (shader estilizado)
    void StyleBen(GameObject model)
    {
        Shader sh = Resources.Load<Shader>("Shaders/Stylized");
        Texture2D skin = Resources.Load<Texture2D>("Textures/body");
        Texture2D clothes = Resources.Load<Texture2D>("Textures/T_BiomeHose_Body_CL");
        Texture2D headTex = Resources.Load<Texture2D>("Textures/facex");
        Texture2D accTex = Resources.Load<Texture2D>("Textures/T_BiomeHose_FaceAcc_CL");

        foreach (SkinnedMeshRenderer r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            Material[] src = r.sharedMaterials;
            Material[] dst = new Material[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                string n = src[i] != null ? src[i].name.ToLowerInvariant() : "";
                Material m = new Material(sh);
                Texture2D tex = clothes;
                float gloss = 0.2f;
                if (n.Contains("neck") || n.Contains("upperbody")) { tex = skin; gloss = 0.08f; }
                else if (n.Contains("head")) { tex = headTex; gloss = 0.08f; }
                else if (n.Contains("faceacc")) { tex = accTex; gloss = 0.1f; }
                else if (n.Contains("jacket")) gloss = 0.3f;
                else if (n.Contains("shoes")) gloss = 0.45f;
                else if (n.Contains("pants")) gloss = 0.12f;
                m.SetTexture("_MainTex", tex);
                m.SetColor("_Color", Color.white);
                m.SetFloat("_Gloss", gloss);
                m.SetFloat("_OutlineScale", n.Contains("faceacc") ? 0f : 1f);
                dst[i] = m;
            }
            r.sharedMaterials = dst;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            r.receiveShadows = true;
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

    // ------------------------------------------------------------ HUD
    void OnGUI()
    {
        if (hud == null)
        {
            hud = new GUIStyle(GUI.skin.label);
            hud.fontStyle = FontStyle.Bold;
            hud.alignment = TextAnchor.MiddleCenter;
            hud.normal.textColor = Color.white;
            hudSmall = new GUIStyle(hud);
            hudSmall.fontStyle = FontStyle.Normal;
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

        StyleManager sm = StyleManager.I;
        if (sm != null && Time.time - sm.ChangedAt < 2.0f)
            GUI.Label(new Rect(0f, 4f * u, Screen.width, 6f * u), "ESTILO: " + sm.Name, hud);

        InputHub inp = InputHub.I;
        if (inp != null && !inp.UsingTouch)
        {
            GUI.Label(new Rect(0f, Screen.height - 5f * u, Screen.width, 4f * u),
                "WASD mover  ·  Shift correr  ·  Espacio saltar  ·  F golpear  ·  E cara  ·  R reloj  ·  V estilo  ·  clic derecho = camara", hudSmall);
        }
    }
}

using UnityEngine;

/// Tres estilos graficos (boton ESTILO o tecla V):
///  CINE  = como el video de muestra de Unreal (tonos lima/amarillo, bloom, niebla, viñeta, grano, barras de cine)
///  ANIME = como el otro video (luz dorada de atardecer, cel shading con bandas, contorno, sombras moradas,
///          lineas de velocidad al correr y destello al golpear)
///  NORMAL = sin estilizar
public class StyleManager : MonoBehaviour
{
    public enum Style { Cine, Anime, Normal }

    public static StyleManager I;

    public Style Current = Style.Cine;
    public Light sun;
    public ThirdPersonCamera tpc;
    public PostStyle post;
    public PlayerController player;

    public float ChangedAt = -10f;

    float flash;
    float speedLines;

    class Preset
    {
        public string name;
        public Color sky, fog, sunColor, ambient;
        public float fogStart, fogEnd, sunIntensity, shadowStrength;
        public Vector3 sunEuler;
        public float toon, bands, ambientMul, rim, outline, fov;
        public Color rimColor, shadowTint, outlineColor;
        public float thr, bloom, sat, contrast, vig, grain, letter, chroma;
        public Color tint;
    }

    Preset cine, anime, normal;

    public string Name
    {
        get { return GetPreset(Current).name; }
    }

    void Awake()
    {
        I = this;

        cine = new Preset
        {
            name = "CINE",
            sky = new Color(0.70f, 0.76f, 0.52f), fog = new Color(0.70f, 0.76f, 0.52f), fogStart = 16f, fogEnd = 85f,
            sunColor = new Color(1f, 0.96f, 0.80f), sunIntensity = 1.1f, sunEuler = new Vector3(48f, -30f, 0f), shadowStrength = 0.85f,
            ambient = new Color(0.52f, 0.58f, 0.46f), ambientMul = 1f,
            toon = 0f, bands = 3f, rim = 0.35f, rimColor = new Color(0.85f, 1f, 0.55f),
            shadowTint = new Color(0.10f, 0.12f, 0.05f, 0f), outline = 0f, outlineColor = new Color(0.05f, 0.06f, 0.03f),
            fov = 52f,
            thr = 0.68f, bloom = 0.55f, tint = new Color(1.05f, 1.07f, 0.90f), sat = 1.08f, contrast = 1.08f,
            vig = 0.42f, grain = 0.045f, letter = 0.07f, chroma = 0.35f
        };
        anime = new Preset
        {
            name = "ANIME",
            sky = new Color(0.97f, 0.70f, 0.45f), fog = new Color(0.98f, 0.78f, 0.58f), fogStart = 26f, fogEnd = 110f,
            sunColor = new Color(1f, 0.80f, 0.52f), sunIntensity = 1.35f, sunEuler = new Vector3(24f, -48f, 0f), shadowStrength = 0.7f,
            ambient = new Color(0.62f, 0.52f, 0.68f), ambientMul = 0.9f,
            toon = 1f, bands = 3f, rim = 0.7f, rimColor = new Color(1f, 0.88f, 0.55f),
            shadowTint = new Color(0.40f, 0.28f, 0.62f, 0.55f), outline = 0.0045f, outlineColor = new Color(0.10f, 0.05f, 0.14f),
            fov = 56f,
            thr = 0.78f, bloom = 0.35f, tint = new Color(1.06f, 1.0f, 0.94f), sat = 1.22f, contrast = 1.1f,
            vig = 0.22f, grain = 0f, letter = 0f, chroma = 0f
        };
        normal = new Preset
        {
            name = "NORMAL",
            sky = new Color(0.55f, 0.72f, 0.92f), fog = new Color(0.70f, 0.80f, 0.90f), fogStart = 40f, fogEnd = 140f,
            sunColor = new Color(1f, 0.97f, 0.90f), sunIntensity = 1.1f, sunEuler = new Vector3(50f, -30f, 0f), shadowStrength = 0.8f,
            ambient = new Color(0.50f, 0.55f, 0.60f), ambientMul = 1f,
            toon = 0f, bands = 3f, rim = 0.15f, rimColor = new Color(0.8f, 0.9f, 1f),
            shadowTint = new Color(0f, 0f, 0f, 0f), outline = 0f, outlineColor = new Color(0.05f, 0.05f, 0.05f),
            fov = 60f,
            thr = 0.8f, bloom = 0.15f, tint = Color.white, sat = 1f, contrast = 1f,
            vig = 0.10f, grain = 0f, letter = 0f, chroma = 0f
        };
    }

    Preset GetPreset(Style s)
    {
        if (s == Style.Cine) return cine;
        if (s == Style.Anime) return anime;
        return normal;
    }

    public void Init(Light sunLight, ThirdPersonCamera cam, PostStyle p, PlayerController pl)
    {
        sun = sunLight; tpc = cam; post = p; player = pl;
        Apply(Current, false);
    }

    public void Cycle()
    {
        Style next = (Style)(((int)Current + 1) % 3);
        Apply(next, true);
    }

    public void Apply(Style s, bool announce)
    {
        Current = s;
        if (announce) ChangedAt = Time.time;
        Preset p = GetPreset(s);

        // luz y ambiente
        if (sun != null)
        {
            sun.color = p.sunColor;
            sun.intensity = p.sunIntensity;
            sun.transform.rotation = Quaternion.Euler(p.sunEuler);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = p.shadowStrength;
        }
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = p.ambient;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = p.fog;
        RenderSettings.fogStartDistance = p.fogStart;
        RenderSettings.fogEndDistance = p.fogEnd;
        RenderSettings.skybox = null;

        if (tpc != null)
        {
            Camera c = tpc.Cam;
            if (c != null) { c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = p.sky; }
            tpc.baseFov = p.fov;
        }

        // variables globales para el shader "Ben10/Stylized"
        Shader.SetGlobalFloat("_B10_Toon", p.toon);
        Shader.SetGlobalFloat("_B10_Bands", p.bands);
        Shader.SetGlobalColor("_B10_ShadowTint", p.shadowTint);
        Shader.SetGlobalFloat("_B10_Ambient", p.ambientMul);
        Shader.SetGlobalFloat("_B10_Rim", p.rim);
        Shader.SetGlobalColor("_B10_RimColor", p.rimColor);
        Shader.SetGlobalFloat("_B10_Outline", p.outline);
        Shader.SetGlobalColor("_B10_OutlineColor", p.outlineColor);

        // post proceso
        if (post != null)
        {
            post.threshold = p.thr; post.bloom = p.bloom; post.tint = p.tint; post.saturation = p.sat;
            post.contrast = p.contrast; post.vignette = p.vig; post.grain = p.grain; post.letterbox = p.letter;
            post.chroma = p.chroma;
        }
    }

    public void Flash(float amount)
    {
        flash = Mathf.Max(flash, amount);
    }

    void Update()
    {
        InputHub inp = InputHub.I;
        if (inp != null && inp.StylePressed) Cycle();

        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 2.2f);
        if (post == null) return;

        // el destello de golpe se ve mas en ANIME
        float fl = Current == Style.Anime ? flash : flash * 0.4f;
        post.flash = fl * 0.55f;
        post.flashColor = Current == Style.Anime ? new Color(1f, 0.95f, 0.75f) : Color.white;

        // lineas de velocidad solo en ANIME y corriendo
        float want = 0f;
        if (Current == Style.Anime && player != null) want = Mathf.Clamp01((player.HSpeed - 3.3f) / 0.9f) * 0.85f;
        speedLines = Mathf.Lerp(speedLines, want, 1f - Mathf.Exp(-6f * Time.deltaTime));
        post.speed = speedLines;
    }
}

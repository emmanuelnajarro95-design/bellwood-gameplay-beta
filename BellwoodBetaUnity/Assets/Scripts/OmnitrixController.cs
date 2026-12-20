using UnityEngine;

/// Omnitrix 3D (classic-omnitrix.zip convertido a Omnitrix.glb) pegado al antebrazo izquierdo de Ben.
/// El nucleo sale y se vuelve a meter en sincronia con el clip "idle_omnitrix"
/// (sale entre 4.25 y 4.50 s, la otra mano lo empuja de vuelta entre 6.54 y 6.64 s).
public class OmnitrixController : MonoBehaviour
{
    // medidas del reloj en el modelo de Ben (espacio glTF, hueso LeftForeArm en pose de reposo)
    static readonly Vector3 DIAL_N = new Vector3(0.7066f, 0.7070f, -0.0299f);   // normal del dial
    static readonly Vector3 FORE_DIR = new Vector3(0.7070f, -0.7070f, 0.0600f);  // hacia la mano
    const float AXIS_T = 0.185f;      // posicion a lo largo del antebrazo (m)
    const float SCALE = 0.12f;        // tamaño del modelo (anillo ~ muñeca)
    const float POP = 0.40f;          // cuanto sale el nucleo (unidades del modelo)

    const float OUT0 = 4.25f, OUT1 = 4.50f, IN0 = 6.54f, IN1 = 6.64f;

    Transform root, body, core;
    Light glow;
    Material glowMat;
    float ext;
    Color glowEmission = new Color(0.35f, 1f, 0.08f);

    public static OmnitrixController Attach(BenRig rig, GameObject prefab)
    {
        if (prefab == null) return null;
        Transform fore = rig.B("LeftForeArm");
        if (fore == null) return null;

        GameObject go = Instantiate(prefab);
        go.name = "Omnitrix";
        go.transform.SetParent(fore, false);

        // eje del antebrazo y normal del dial en el espacio local del hueso (Unity)
        Vector3 fd = rig.V(FORE_DIR).normalized;
        Vector3 n = rig.V(DIAL_N).normalized;
        n = (n - fd * Vector3.Dot(n, fd)).normalized;     // ortogonal al antebrazo

        // el eje de la correa del modelo es X (en Unity glTFast lo invierte -> -X) y apunta a la mano.
        // Buscamos R tal que R*(modelo X) = fd y R*(modelo Y) = n.
        float sx = rig.flipX ? -1f : 1f;
        Vector3 zPrime = Vector3.Cross(sx * fd, n);
        go.transform.localRotation = Quaternion.LookRotation(zPrime, n);
        go.transform.localPosition = fd * AXIS_T;
        go.transform.localScale = Vector3.one * SCALE;

        OmnitrixController oc = go.AddComponent<OmnitrixController>();
        oc.Setup();
        return oc;
    }

    void Setup()
    {
        root = transform;
        body = FindDeep(root, "Omnitrix_Body");
        core = FindDeep(root, "Omnitrix_Core");
        ApplyMaterials();

        if (core != null)
        {
            GameObject lg = new GameObject("LuzNucleo");
            lg.transform.SetParent(core, false);
            lg.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            glow = lg.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(0.4f, 1f, 0.15f);
            glow.range = 0.9f;
            glow.intensity = 0f;
            glow.shadows = LightShadows.None;
        }
        SetClipTime(-1f);
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        for (int i = 0; i < t.childCount; i++)
        {
            Transform r = FindDeep(t.GetChild(i), name);
            if (r != null) return r;
        }
        return null;
    }

    void ApplyMaterials()
    {
        Shader st = Resources.Load<Shader>("Shaders/Stylized");
        Shader gl = Resources.Load<Shader>("Shaders/Glass");
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            Material[] src = r.sharedMaterials;
            Material[] dst = new Material[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                string n = src[i] != null ? src[i].name : "";
                dst[i] = MakeMat(n, st, gl);
            }
            r.sharedMaterials = dst;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    Material MakeMat(string n, Shader st, Shader gl)
    {
        string k = n.ToLowerInvariant();
        Material m;
        if (k.Contains("glass"))
        {
            m = new Material(gl);
            m.SetColor("_Color", new Color(0.65f, 0.95f, 0.75f, 0.25f));
            return m;
        }
        m = new Material(st);
        m.SetFloat("_OutlineScale", 0.25f);
        if (k.Contains("glow"))
        {
            m.SetColor("_Color", new Color(0.25f, 0.9f, 0.06f));
            m.SetColor("_Emission", glowEmission * 1.4f);
            m.SetFloat("_Gloss", 0.3f);
            glowMat = m;
        }
        else if (k.Contains("silver"))
        {
            m.SetColor("_Color", new Color(0.82f, 0.84f, 0.86f));
            m.SetFloat("_Gloss", 0.9f);
        }
        else if (k.Contains("leather"))
        {
            m.SetColor("_Color", new Color(0.07f, 0.07f, 0.075f));
            m.SetFloat("_Gloss", 0.1f);
        }
        else if (k.Contains("metalblack"))
        {
            m.SetColor("_Color", new Color(0.05f, 0.05f, 0.055f));
            m.SetFloat("_Gloss", 0.7f);
        }
        else
        {
            m.SetColor("_Color", new Color(0.11f, 0.11f, 0.12f));   // body / Material.001
            m.SetFloat("_Gloss", 0.5f);
        }
        return m;
    }

    /// t = tiempo del clip idle_omnitrix, o -1 si no se esta reproduciendo.
    public void SetClipTime(float t)
    {
        float e = 0f;
        if (t >= 0f)
        {
            if (t < OUT0) e = 0f;
            else if (t < OUT1)
            {
                float u = (t - OUT0) / (OUT1 - OUT0);
                if (u < 0.75f) e = 1.12f * Smooth(u / 0.75f);
                else e = 1.12f - 0.12f * Smooth((u - 0.75f) / 0.25f);   // rebote
            }
            else if (t < IN0) e = 1f;
            else if (t < IN1) e = 1f - Smooth((t - IN0) / (IN1 - IN0));
            else e = 0f;
        }
        ext = e;
        if (core != null)
        {
            core.localPosition = new Vector3(0f, e * POP, 0f);
        }
        if (glow != null) glow.intensity = 1.6f * Mathf.Clamp01(e);
    }

    static float Smooth(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * (3f - 2f * x);
    }

    void Update()
    {
        // el verde palpita suave
        if (glowMat != null)
        {
            float p = 1.1f + 0.35f * Mathf.Sin(Time.time * 3.2f) + ext * 0.8f;
            glowMat.SetColor("_Emission", glowEmission * p);
        }
    }
}

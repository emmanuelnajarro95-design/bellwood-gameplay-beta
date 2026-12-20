using UnityEngine;

/// Efecto de pantalla (Built-in RP): bloom + color + viñeta + grano + barras + lineas de velocidad + destello.
[RequireComponent(typeof(Camera))]
public class PostStyle : MonoBehaviour
{
    public float threshold = 0.7f;
    public float bloom = 0.5f;
    public Color tint = Color.white;
    public float saturation = 1f;
    public float contrast = 1f;
    public float vignette = 0.3f;
    public float grain = 0.03f;
    public float letterbox = 0f;
    public float speed = 0f;
    public float chroma = 0f;
    public float flash = 0f;
    public Color flashColor = new Color(1f, 1f, 1f);

    Material mat;

    void OnEnable()
    {
        Shader s = Resources.Load<Shader>("Shaders/PostStyle");
        if (s != null) mat = new Material(s);
    }

    void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (mat == null) { Graphics.Blit(src, dst); return; }

        int w = Mathf.Max(8, src.width / 2);
        int h = Mathf.Max(8, src.height / 2);
        RenderTexture a = RenderTexture.GetTemporary(w, h, 0, src.format);
        RenderTexture b = RenderTexture.GetTemporary(w, h, 0, src.format);

        mat.SetFloat("_Threshold", threshold);
        Graphics.Blit(src, a, mat, 0);

        mat.SetVector("_BlurDir", new Vector4(1.6f, 0f, 0f, 0f));
        Graphics.Blit(a, b, mat, 1);
        mat.SetVector("_BlurDir", new Vector4(0f, 1.6f, 0f, 0f));
        Graphics.Blit(b, a, mat, 1);
        mat.SetVector("_BlurDir", new Vector4(2.6f, 0f, 0f, 0f));
        Graphics.Blit(a, b, mat, 1);
        mat.SetVector("_BlurDir", new Vector4(0f, 2.6f, 0f, 0f));
        Graphics.Blit(b, a, mat, 1);

        mat.SetTexture("_BloomTex", a);
        mat.SetFloat("_BloomIntensity", bloom);
        mat.SetColor("_Tint", tint);
        mat.SetFloat("_Saturation", saturation);
        mat.SetFloat("_Contrast", contrast);
        mat.SetFloat("_Vignette", vignette);
        mat.SetFloat("_Grain", grain);
        mat.SetFloat("_Letterbox", letterbox);
        mat.SetFloat("_Speed", speed);
        mat.SetFloat("_Chroma", chroma);
        mat.SetColor("_FlashColor", flashColor);
        mat.SetFloat("_Flash", flash);
        Graphics.Blit(src, dst, mat, 2);

        RenderTexture.ReleaseTemporary(a);
        RenderTexture.ReleaseTemporary(b);
    }
}

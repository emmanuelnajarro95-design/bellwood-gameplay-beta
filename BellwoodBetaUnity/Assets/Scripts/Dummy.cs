using System.Collections.Generic;
using UnityEngine;

/// Muñeco de practica: se tambalea cuando Ben lo golpea.
public class Dummy : MonoBehaviour
{
    public static readonly List<Dummy> All = new List<Dummy>();

    public Transform pivot;
    public Renderer[] flashRenderers;

    Vector3 axis = Vector3.right;
    float amp, t = 99f;
    Color[] baseColors;
    MaterialPropertyBlock mpb;

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Start()
    {
        mpb = new MaterialPropertyBlock();
        if (flashRenderers != null)
        {
            baseColors = new Color[flashRenderers.Length];
            for (int i = 0; i < flashRenderers.Length; i++)
                baseColors[i] = flashRenderers[i].sharedMaterial.GetColor("_Color");
        }
    }

    public void Hit(Vector3 dir, float power)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
        axis = Vector3.Cross(Vector3.up, dir.normalized);   // cae en la direccion del golpe
        amp = 26f * power;
        t = 0f;
    }

    void Update()
    {
        if (pivot == null) return;
        if (t < 2.5f)
        {
            t += Time.deltaTime;
            float a = amp * Mathf.Exp(-3.4f * t) * Mathf.Sin(15f * t);
            pivot.localRotation = Quaternion.AngleAxis(a, axis);

            float f = Mathf.Clamp01(1f - t * 6f);
            if (flashRenderers != null && baseColors != null)
            {
                for (int i = 0; i < flashRenderers.Length; i++)
                {
                    Color c = Color.Lerp(baseColors[i], Color.white, f);
                    flashRenderers[i].GetPropertyBlock(mpb);
                    mpb.SetColor("_Color", c);
                    flashRenderers[i].SetPropertyBlock(mpb);
                }
            }
        }
        else if (t < 99f)
        {
            pivot.localRotation = Quaternion.identity;
            t = 99f;
        }
    }
}

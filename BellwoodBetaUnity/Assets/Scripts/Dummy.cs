using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// Muñeco de practica con fisica: sale volando y rueda cuando lo golpeas, y despues de unos segundos
/// se levanta solo y vuelve a su lugar.
[RequireComponent(typeof(Rigidbody))]
public class Dummy : MonoBehaviour
{
    public static readonly List<Dummy> All = new List<Dummy>();

    public Renderer[] flashRenderers;

    Rigidbody rb;
    Vector3 spawnPos;
    Quaternion spawnRot;
    float resetAt = -1f;
    bool resetting;
    float flash;
    Color[] baseColors;
    MaterialPropertyBlock mpb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        spawnPos = transform.position;
        spawnRot = transform.rotation;
        mpb = new MaterialPropertyBlock();
    }

    // en Unity 6 "velocity" se llama "linearVelocity"
    Vector3 Vel
    {
#if UNITY_6000_0_OR_NEWER
        get { return rb.linearVelocity; }
        set { rb.linearVelocity = value; }
#else
        get { return rb.velocity; }
        set { rb.velocity = value; }
#endif
    }

    /// Ajustes de fisica (masa y frenado); se llama al crear el muñeco.
    public void Setup(float mass)
    {
        rb = GetComponent<Rigidbody>();
        rb.mass = mass;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
#if UNITY_6000_0_OR_NEWER
        rb.linearDamping = 0.15f;
        rb.angularDamping = 0.5f;
#else
        rb.drag = 0.15f;
        rb.angularDrag = 0.5f;
#endif
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Start()
    {
        if (flashRenderers != null)
        {
            baseColors = new Color[flashRenderers.Length];
            for (int i = 0; i < flashRenderers.Length; i++)
                baseColors[i] = flashRenderers[i].sharedMaterial.GetColor("_Color");
        }
    }

    /// Devuelve true si el golpe conecto (no cuenta si el muñeco se esta levantando).
    public bool Hit(Vector3 dir, float power)
    {
        if (resetting) return false;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
        dir.Normalize();

        rb.isKinematic = false;
        rb.AddForce((dir * 7.5f + Vector3.up * 3.5f) * power * rb.mass, ForceMode.Impulse);
        Vector3 axis = Vector3.Cross(Vector3.up, dir);
        rb.AddTorque(axis * 26f * power + Random.insideUnitSphere * 4f, ForceMode.Impulse);

        resetAt = Time.time + 3.0f;
        flash = 1f;
        return true;
    }

    void Update()
    {
        if (transform.position.y < -6f && !resetting) StartCoroutine(Reset());

        bool settled = Vel.sqrMagnitude < 1.2f && rb.angularVelocity.sqrMagnitude < 3f;
        if (resetAt > 0f && Time.time > resetAt && !resetting && (settled || Time.time > resetAt + 6f))
        {
            StartCoroutine(Reset());
        }

        if (flash > 0f && flashRenderers != null && baseColors != null)
        {
            flash = Mathf.MoveTowards(flash, 0f, Time.unscaledDeltaTime * 5f);
            for (int i = 0; i < flashRenderers.Length; i++)
            {
                flashRenderers[i].GetPropertyBlock(mpb);
                mpb.SetColor("_Color", Color.Lerp(baseColors[i], Color.white, flash));
                flashRenderers[i].SetPropertyBlock(mpb);
            }
        }
    }

    IEnumerator Reset()
    {
        resetting = true;
        resetAt = -1f;
        rb.isKinematic = true;
        Vector3 p0 = transform.position;
        Quaternion r0 = transform.rotation;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.7f;
            float k = Mathf.SmoothStep(0f, 1f, t);
            transform.position = Vector3.Lerp(p0, spawnPos, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.4f;
            transform.rotation = Quaternion.Slerp(r0, spawnRot, k);
            yield return null;
        }
        transform.position = spawnPos;
        transform.rotation = spawnRot;
        rb.isKinematic = false;
        Vel = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        resetting = false;
    }
}

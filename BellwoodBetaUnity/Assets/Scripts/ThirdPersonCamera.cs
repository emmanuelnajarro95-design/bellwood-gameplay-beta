using UnityEngine;

/// Camara en tercera persona sobre el hombro (como el video de muestra): orbita con el dedo derecho,
/// no atraviesa paredes y abre el FOV al correr.
[DefaultExecutionOrder(100)]
public class ThirdPersonCamera : MonoBehaviour
{
    public Transform target;
    public PlayerController player;
    public float distance = 4.3f;
    public float height = 1.6f;
    public float shoulder = 0.38f;
    public float baseFov = 60f;
    public float runFovKick = 9f;

    public float Yaw;
    float pitch = 14f;
    Camera cam;
    Vector3 smoothPivot, pivotVel;
    float curDist;
    float fov;
    float shakeAmt;
    bool first = true;

    public Camera Cam { get { return cam; } }

    void Awake()
    {
        cam = GetComponent<Camera>();
        fov = baseFov;
    }

    public void Shake(float amount)
    {
        shakeAmt = Mathf.Max(shakeAmt, amount);
    }

    void LateUpdate()
    {
        if (target == null || cam == null) return;
        float dt = Time.deltaTime;
        InputHub inp = InputHub.I;

        if (float.IsNaN(Yaw) || float.IsInfinity(Yaw)) Yaw = 0f;
        if (float.IsNaN(pitch) || float.IsInfinity(pitch)) pitch = 14f;
        if (inp != null)
        {
            Yaw += inp.LookDelta.x;
            pitch = Mathf.Clamp(pitch - inp.LookDelta.y, -28f, 62f);
        }

        Quaternion rot = Quaternion.Euler(pitch, Yaw, 0f);
        Vector3 pivot = target.position + Vector3.up * height + rot * Vector3.right * shoulder;
        if (first) { smoothPivot = pivot; curDist = distance; first = false; }
        smoothPivot = Vector3.SmoothDamp(smoothPivot, pivot, ref pivotVel, 0.045f);

        // colision con el mundo (ignora al jugador: capa 2)
        Vector3 back = rot * Vector3.back;
        float want = distance;
        RaycastHit hit;
        int mask = ~((1 << 2) | (1 << 5));
        if (Physics.SphereCast(smoothPivot, 0.22f, back, out hit, distance, mask, QueryTriggerInteraction.Ignore))
            want = Mathf.Max(0.55f, hit.distance - 0.04f);
        if (want < curDist) curDist = Mathf.Lerp(curDist, want, 1f - Mathf.Exp(-30f * dt));
        else curDist = Mathf.Lerp(curDist, want, 1f - Mathf.Exp(-4f * dt));

        Vector3 pos = smoothPivot + back * curDist;

        if (shakeAmt > 0.001f)
        {
            pos += Random.insideUnitSphere * shakeAmt * 0.08f;
            shakeAmt = Mathf.MoveTowards(shakeAmt, 0f, dt * 1.6f);
        }

        transform.position = pos;
        transform.rotation = rot;

        float kick = player != null ? Mathf.Clamp01((player.HSpeed - 4f) / 4f) * runFovKick : 0f;
        fov = Mathf.Lerp(fov, baseFov + kick, 1f - Mathf.Exp(-4f * dt));
        cam.fieldOfView = fov;
    }
}

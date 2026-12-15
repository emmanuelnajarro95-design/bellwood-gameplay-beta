using UnityEngine;

public class HeroAnimationController : MonoBehaviour
{
    [Header("Rig pivots")]
    public Transform body;
    public Transform leftArm;
    public Transform rightArm;
    public Transform leftLeg;
    public Transform rightLeg;
    public Transform head;
    public Transform leftForearm;
    public Transform rightForearm;

    private float speed;
    private bool running;
    private bool grounded = true;
    private bool falling;
    private float verticalSpeed;
    private float landingPulse;
    private float activationPulse;
    private float jumpPulse;

    public void SetMotion(float moveSpeed, bool isRunning, bool isGrounded, bool isFalling, float ySpeed)
    {
        speed = moveSpeed;
        running = isRunning;
        grounded = isGrounded;
        falling = isFalling;
        verticalSpeed = ySpeed;
    }

    public void PlayLanding() => landingPulse = 1f;
    public void PlayJumpStart() => jumpPulse = 1f;
    public void PlayOmnitrixActivation() => activationPulse = 1f;

    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        float gait = Mathf.Clamp01(speed / 7.2f);
        float cycleSpeed = running ? 12.5f : 8.2f;
        float phase = Time.time * cycleSpeed;
        float legSwing = Mathf.Sin(phase) * 42f * gait;
        float armSwing = Mathf.Sin(phase + Mathf.PI) * 34f * gait;

        if (leftLeg != null) SetX(leftLeg, grounded ? legSwing : -12f);
        if (rightLeg != null) SetX(rightLeg, grounded ? -legSwing : 12f);
        if (leftArm != null) SetX(leftArm, grounded ? armSwing : (falling ? -25f : -55f));
        if (rightArm != null) SetX(rightArm, grounded ? -armSwing : (falling ? -25f : -55f));

        float bob = grounded ? Mathf.Sin(phase * 2f) * 0.025f * gait : 0f;
        if (body != null)
        {
            Vector3 p = body.localPosition;
            p.y = 0.99f + bob;
            body.localPosition = p;
            Vector3 e = body.localEulerAngles;
            e.z = Mathf.LerpAngle(e.z, grounded && gait > 0.1f ? Mathf.Sin(phase) * (running ? 5f : 2f) : 0f, dt * 8f);
            body.localEulerAngles = e;
        }
        if (head != null)
        {
            Vector3 e = head.localEulerAngles;
            e.x = Mathf.LerpAngle(e.x, falling ? 8f : 0f, dt * 5f);
            head.localEulerAngles = e;
        }

        landingPulse = Mathf.MoveTowards(landingPulse, 0f, dt * 3.8f);
        jumpPulse = Mathf.MoveTowards(jumpPulse, 0f, dt * 2.6f);
        activationPulse = Mathf.MoveTowards(activationPulse, 0f, dt * 1.7f);

        if (jumpPulse > 0f)
        {
            if (leftArm != null) SetX(leftArm, Mathf.Lerp(-55f, -115f, jumpPulse));
            if (rightArm != null) SetX(rightArm, Mathf.Lerp(-55f, -115f, jumpPulse));
        }
        if (landingPulse > 0f && body != null)
        {
            Vector3 p = body.localPosition;
            p.y = 0.99f - 0.12f * landingPulse;
            body.localPosition = p;
        }
        if (activationPulse > 0f && leftArm != null)
        {
            SetX(leftArm, Mathf.Lerp(armSwing, -72f, activationPulse));
            if (leftForearm != null) SetX(leftForearm, Mathf.Lerp(0f, -36f, activationPulse));
        }
    }

    private static void SetX(Transform t, float x)
    {
        if (t == null) return;
        Vector3 e = t.localEulerAngles;
        e.x = x;
        t.localEulerAngles = e;
    }
}

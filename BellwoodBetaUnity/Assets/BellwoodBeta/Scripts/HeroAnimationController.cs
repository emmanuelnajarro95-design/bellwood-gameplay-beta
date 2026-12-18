using UnityEngine;

[RequireComponent(typeof(Animation))]
public class HeroAnimationController : MonoBehaviour
{
    public Transform body;
    public Transform leftArm;
    public Transform rightArm;
    public Transform leftLeg;
    public Transform rightLeg;
    public Transform head;
    public Transform leftForearm;
    public Transform rightForearm;

    private Animation legacyAnimation;
    private float speed;
    private bool running;
    private bool grounded = true;
    private float verticalSpeed;
    private float landingTimer;
    private float jumpTimer;
    private float activationTimer;
    private float punchTimer;
    private string currentClip;

    private void Awake()
    {
        legacyAnimation = GetComponent<Animation>();
    }

    public void SetMotion(float moveSpeed, bool isRunning, bool isGrounded, bool isFalling, float ySpeed)
    {
        speed = moveSpeed;
        running = isRunning;
        grounded = isGrounded;
        verticalSpeed = ySpeed;
    }

    public void PlayLanding() => landingTimer = 0.32f;
    public void PlayJumpStart() => jumpTimer = 0.28f;
    public void PlayOmnitrixActivation() => activationTimer = 0.78f;
    public void PlayPunch() => punchTimer = 0.42f;

    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        landingTimer = Mathf.Max(0f, landingTimer - dt);
        jumpTimer = Mathf.Max(0f, jumpTimer - dt);
        activationTimer = Mathf.Max(0f, activationTimer - dt);
        punchTimer = Mathf.Max(0f, punchTimer - dt);

        string desired;
        if (activationTimer > 0f) desired = "Omnitrix";
        else if (punchTimer > 0f) desired = "Punch";
        else if (landingTimer > 0f) desired = "Land";
        else if (!grounded && (jumpTimer > 0f || verticalSpeed > 0.15f)) desired = "Jump";
        else if (!grounded) desired = "Fall";
        else if (speed > 0.1f && running) desired = "Run";
        else if (speed > 0.1f) desired = "Walk";
        else desired = "Idle";

        if (legacyAnimation != null && desired != currentClip && legacyAnimation.GetClip(desired) != null)
        {
            currentClip = desired;
            legacyAnimation.CrossFade(desired, desired == "Land" || desired == "Omnitrix" || desired == "Punch" ? 0.08f : 0.16f, PlayMode.StopSameLayer);
        }
    }
}
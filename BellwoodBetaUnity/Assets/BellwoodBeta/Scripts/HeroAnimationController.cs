using UnityEngine;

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

    public void Configure(Animation animationToDrive)
    {
        legacyAnimation = animationToDrive;
    }

    private void Awake()
    {
        if (legacyAnimation == null)
            legacyAnimation = GetComponent<Animation>();
        if (legacyAnimation == null)
            legacyAnimation = GetComponentInChildren<Animation>(true);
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
        // The procedural fallback creates its Animation component after this component's Awake.
        // Resolve it lazily so both the imported robot and the fallback character animate.
        if (legacyAnimation == null)
        {
            legacyAnimation = GetComponent<Animation>();
            if (legacyAnimation == null)
                legacyAnimation = GetComponentInChildren<Animation>(true);
            if (legacyAnimation == null) return;
        }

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

        if (desired == currentClip) return;

        string clipName = ResolveClipName(desired);
        if (string.IsNullOrEmpty(clipName)) return;

        currentClip = desired;
        float fade = desired == "Land" || desired == "Omnitrix" || desired == "Punch" ? 0.08f : 0.16f;
        legacyAnimation.CrossFade(clipName, fade, PlayMode.StopSameLayer);
    }

    private string ResolveClipName(string desired)
    {
        string[] aliases;
        switch (desired)
        {
            case "Idle": aliases = new[] { "idle" }; break;
            case "Walk": aliases = new[] { "walk" }; break;
            case "Run": aliases = new[] { "run", "sprint" }; break;
            case "Jump": aliases = new[] { "jump" }; break;
            case "Fall": aliases = new[] { "fall" }; break;
            case "Land": aliases = new[] { "land", "idle" }; break;
            case "Punch": aliases = new[] { "punch" }; break;
            case "Omnitrix": aliases = new[] { "omnitrix", "wave" }; break;
            default: aliases = new[] { desired.ToLowerInvariant() }; break;
        }

        foreach (AnimationState state in legacyAnimation)
        {
            if (state == null) continue;
            string stateName = state.name.ToLowerInvariant();
            foreach (string alias in aliases)
            {
                if (stateName.Contains(alias))
                    return state.name;
            }
        }

        return null;
    }
}

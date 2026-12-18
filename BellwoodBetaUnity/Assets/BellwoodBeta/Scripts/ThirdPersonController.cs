using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class ThirdPersonController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 4.2f;
    [SerializeField] private float runSpeed = 7.2f;
    [SerializeField] private float rotationSpeed = 14f;
    [SerializeField] private float jumpHeight = 1.45f;
    [SerializeField] private float gravity = -22f;

    [Header("References")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private HeroAnimationController heroAnimation;

    private CharacterController controller;
    private Vector3 verticalVelocity;
    private Vector3 planarVelocity;
    private bool wasGrounded;

    public Vector3 PlanarVelocity => planarVelocity;

    public void SetAnimationReference(HeroAnimationController animationController)
    {
        heroAnimation = animationController;
    }

    public bool IsGrounded => controller != null && controller.isGrounded;
    public bool IsRunning { get; private set; }
    public bool IsMoving => planarVelocity.sqrMagnitude > 0.05f;
    public bool IsFalling => !IsGrounded && verticalVelocity.y < -0.5f;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
        wasGrounded = controller.isGrounded;
    }

    private void Update()
    {
        if (controller == null) return;

        HandleMovement();

        if ((Input.GetKeyDown(KeyCode.F) || MobileControls.AttackPressed) && heroAnimation != null)
            heroAnimation.PlayPunch();

        if (heroAnimation != null)
            heroAnimation.SetMotion(planarVelocity.magnitude, IsRunning, IsGrounded, IsFalling, verticalVelocity.y);

        if (!wasGrounded && IsGrounded && heroAnimation != null)
            heroAnimation.PlayLanding();

        wasGrounded = IsGrounded;
    }

    private void HandleMovement()
    {
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        Vector2 mobileInput = MobileControls.MoveInput;
        if (mobileInput.sqrMagnitude > 0.001f)
        {
            h = mobileInput.x;
            v = mobileInput.y;
        }

        Vector3 input = Vector3.ClampMagnitude(new Vector3(h, 0f, v), 1f);
        Vector3 forward = cameraTransform != null ? cameraTransform.forward : transform.forward;
        Vector3 right = cameraTransform != null ? cameraTransform.right : transform.right;
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        Vector3 desiredDirection = Vector3.ClampMagnitude(forward * input.z + right * input.x, 1f);
        IsRunning = (Input.GetKey(KeyCode.LeftShift) || MobileControls.RunHeld) && desiredDirection.sqrMagnitude > 0.01f;
        float speed = IsRunning ? runSpeed : walkSpeed;
        planarVelocity = desiredDirection * speed;

        if (desiredDirection.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(desiredDirection, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        if (controller.isGrounded && verticalVelocity.y < 0f)
            verticalVelocity.y = -2f;

        if (controller.isGrounded && (Input.GetKeyDown(KeyCode.Space) || MobileControls.JumpPressed))
        {
            verticalVelocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            if (heroAnimation != null) heroAnimation.PlayJumpStart();
        }

        verticalVelocity.y += gravity * Time.deltaTime;
        controller.Move((planarVelocity + Vector3.up * verticalVelocity.y) * Time.deltaTime);
    }

    public void SetCamera(Transform cameraRef)
    {
        cameraTransform = cameraRef;
    }
}

using UnityEngine;

public class ThirdPersonCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.45f, 0f);
    [SerializeField] private float distance = 4.6f;
    [SerializeField] private float sensitivity = 2.2f;
    [SerializeField] private float minPitch = -25f;
    [SerializeField] private float maxPitch = 68f;
    [SerializeField] private float followSharpness = 18f;\n    [SerializeField] private float mobileTouchSensitivity = 0.22f;
    [SerializeField] private LayerMask collisionMask = ~0;

    private float yaw;
    private float pitch = 13f;
    private bool cursorLocked = true;

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        if (target != null) yaw = target.eulerAngles.y;
    }

    public void SetCursorLocked(bool locked)
    {
        LockCursor(locked);
    }

    private void Start()
    {
        LockCursor(!MainMenuOverlay.IsMenuOpen && !Application.isMobilePlatform);
    }

    private void LateUpdate()
    {
        if (target == null) return;

        if (Input.GetKeyDown(KeyCode.Escape) && !MainMenuOverlay.IsMenuOpen)
            LockCursor(!cursorLocked);

        if (Application.isMobilePlatform || Input.touchSupported)
        {
            Vector2 touchLook = MobileControls.CameraDelta;
            yaw += touchLook.x * 0.16f;
            pitch -= touchLook.y * 0.13f;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }
        else if (cursorLocked)
        {
            yaw += Input.GetAxis("Mouse X") * sensitivity * 3.2f;
            pitch -= Input.GetAxis("Mouse Y") * sensitivity * 2.2f;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 focus = target.position + targetOffset;
        Vector3 desiredPosition = focus - rotation * Vector3.forward * distance;

        if (Physics.SphereCast(focus, 0.22f, (desiredPosition - focus).normalized, out RaycastHit hit,
                distance, collisionMask, QueryTriggerInteraction.Ignore))
        {
            desiredPosition = focus - (desiredPosition - focus).normalized * Mathf.Max(0.35f, hit.distance - 0.12f);
        }

        float blend = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, desiredPosition, blend);
        transform.rotation = Quaternion.Slerp(transform.rotation, rotation, blend);
    }

    private void LockCursor(bool locked)
    {
        cursorLocked = locked;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}

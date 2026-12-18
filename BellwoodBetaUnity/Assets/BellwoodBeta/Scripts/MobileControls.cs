using UnityEngine;

[DefaultExecutionOrder(-100)]
public class MobileControls : MonoBehaviour
{
    public static Vector2 MoveInput { get; private set; }
    public static Vector2 CameraDelta { get; private set; }
    public static bool RunHeld { get; private set; }
    public static bool JumpPressed { get; private set; }
    public static bool AttackPressed { get; private set; }
    public static bool OmnitrixPressed { get; private set; }
    public static bool MenuPressed { get; private set; }

    private const float JoystickRadius = 68f;
    private const float ButtonRadius = 43f;
    private int joystickFingerId = -1;
    private int cameraFingerId = -1;
    private Vector2 joystickOrigin;
    private static GUIStyle controlStyle;

    private static Vector2 JumpButton => new Vector2(Screen.width - 105f, 150f);
    private static Vector2 RunButton => new Vector2(Screen.width - 205f, 92f);
    private static Vector2 AttackButton => new Vector2(Screen.width - 205f, 198f);
    private static Vector2 OmnitrixButton => new Vector2(Screen.width - 105f, 255f);
    private static Vector2 MenuButton => new Vector2(Screen.width - 86f, Screen.height - 42f);

    private void Update()
    {
        JumpPressed = false;
        OmnitrixPressed = false;
        MenuPressed = false;
        CameraDelta = Vector2.zero;
        RunHeld = false;

        if (Input.touchCount == 0)
        {
            MoveInput = Vector2.zero;
            joystickFingerId = -1;
            cameraFingerId = -1;
            return;
        }

        bool joystickFound = false;
        bool cameraFound = false;

        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            Vector2 point = touch.position;

            if (touch.phase == TouchPhase.Began)
            {
                if (Inside(point, MenuButton, 34f))
                {
                    MenuPressed = true;
                    continue;
                }

                if (Inside(point, JumpButton, ButtonRadius))
                {
                    JumpPressed = true;
                    continue;
                }

                if (Inside(point, AttackButton, ButtonRadius))\n                {\n                    AttackPressed = true;\n                    continue;\n                }\n\n                if (Inside(point, OmnitrixButton, ButtonRadius))
                {
                    OmnitrixPressed = true;
                    continue;
                }

                if (Inside(point, RunButton, ButtonRadius))
                {
                    RunHeld = true;
                    continue;
                }

                if (point.x < Screen.width * 0.46f && joystickFingerId == -1)
                {
                    joystickFingerId = touch.fingerId;
                    joystickOrigin = point;
                }
                else if (point.x >= Screen.width * 0.46f && cameraFingerId == -1)
                {
                    cameraFingerId = touch.fingerId;
                }
            }

            if (touch.fingerId == joystickFingerId)
            {
                joystickFound = true;
                MoveInput = Vector2.ClampMagnitude((point - joystickOrigin) / JoystickRadius, 1f);
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    joystickFingerId = -1;
                    MoveInput = Vector2.zero;
                }
            }

            if (touch.fingerId == cameraFingerId)
            {
                cameraFound = true;
                if (touch.phase == TouchPhase.Moved)
                    CameraDelta = touch.deltaPosition;
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    cameraFingerId = -1;
            }

            if (Inside(point, RunButton, ButtonRadius) && touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled)
                RunHeld = true;
        }

        if (!joystickFound && joystickFingerId == -1)
            MoveInput = Vector2.zero;
        if (!cameraFound && cameraFingerId == -1)
            CameraDelta = Vector2.zero;
    }

    private void OnGUI()
    {
        if ((!Application.isMobilePlatform && !Input.touchSupported) || MainMenuOverlay.IsMenuOpen)
            return;

        if (controlStyle == null)
        {
            controlStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
        }

        Vector2 basePoint = joystickFingerId == -1 ? new Vector2(112f, 112f) : joystickOrigin;
        Vector2 knobPoint = basePoint + MoveInput * 42f;
        DrawControl(basePoint, 66f, "", new Color(0.05f, 0.05f, 0.05f, 0.35f));
        DrawControl(knobPoint, 28f, "", new Color(0.28f, 0.75f, 0.28f, 0.65f));
        DrawControl(JumpButton, ButtonRadius, "SALTAR", new Color(0.10f, 0.48f, 0.18f, 0.78f));
        DrawControl(RunButton, ButtonRadius, "CORRER", new Color(0.12f, 0.24f, 0.48f, 0.78f));\n        DrawControl(AttackButton, ButtonRadius, "GOLPE", new Color(0.62f, 0.25f, 0.08f, 0.84f));
        DrawControl(OmnitrixButton, ButtonRadius, "OMNI", new Color(0.04f, 0.58f, 0.22f, 0.85f));
        DrawControl(MenuButton, 32f, "MENU", new Color(0.08f, 0.18f, 0.22f, 0.82f));
    }

    private static void DrawControl(Vector2 center, float radius, string label, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.Box(new Rect(center.x - radius, Screen.height - center.y - radius, radius * 2f, radius * 2f), label, controlStyle);
        GUI.color = previous;
    }

    private static bool Inside(Vector2 point, Vector2 center, float radius)
    {
        return (point - center).sqrMagnitude <= radius * radius;
    }
}

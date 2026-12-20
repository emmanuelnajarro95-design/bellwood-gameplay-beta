using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

/// Controles: joystick flotante (izquierda), arrastrar para la camara (derecha) y botones en pantalla.
/// Tambien funciona con teclado y mouse en el editor (WASD, Shift, Espacio, F, E, R, V).
/// Funciona con el Input Manager viejo o con el Input System nuevo.
[DefaultExecutionOrder(-200)]
public class InputHub : MonoBehaviour
{
    public static InputHub I;

    // ---- salidas ----
    public Vector2 Move;          // -1..1 (x = derecha, y = adelante)
    public Vector2 LookDelta;     // grados este frame (x = yaw, y = arriba)
    public bool Run;
    public bool JumpPressed, JumpHeld, AttackPressed, FacePressed, StylePressed, WatchPressed;
    public bool UsingTouch;       // se ha tocado la pantalla alguna vez

    struct TP { public int id; public Vector2 pos; public int phase; }   // 0 empieza, 1 sigue, 2 termina

    class Finger { public int role; public int button; public Vector2 last; }

    const int ROLE_STICK = 1, ROLE_LOOK = 2, ROLE_BUTTON = 3;
    const int NONE = int.MinValue;
    const int MOUSE_ID = 9999;

    static readonly string[] BtnNames = { "SALTO", "GOLPE", "CARA", "RELOJ", "ESTILO" };

    readonly List<TP> tps = new List<TP>();
    readonly Dictionary<int, Finger> fingers = new Dictionary<int, Finger>();
    readonly bool[] btnDown = new bool[5];

    int stickId = NONE;
    Vector2 stickCenter, stickPos;

    // teclado
    float kx, ky;
    bool kRun, kJumpDown, kJumpHeld, kAttackDown, kFaceDown, kStyleDown, kWatchDown;
    Vector2 kLook;

    Texture2D disc, ring;
    GUIStyle label;

    void Awake()
    {
        I = this;
#if ENABLE_LEGACY_INPUT_MANAGER
        Input.simulateMouseWithTouches = false;
        Input.multiTouchEnabled = true;
#endif
        disc = MakeCircle(128, false);
        ring = MakeCircle(128, true);
    }

    // ---------------------------------------------------------------- unidad de pantalla
    float U { get { return Mathf.Min(Screen.width, Screen.height) / 100f; } }

    Vector2 BtnCenter(int i)
    {
        float u = U; float w = Screen.width; float h = Screen.height;
        switch (i)
        {
            case 0: return new Vector2(w - 15f * u, 18f * u);   // SALTO
            case 1: return new Vector2(w - 32f * u, 10f * u);   // GOLPE
            case 2: return new Vector2(w - 11f * u, 41f * u);   // CARA
            case 3: return new Vector2(w - 28f * u, 31f * u);   // RELOJ
            default: return new Vector2(w - 8f * u, h - 8f * u); // ESTILO
        }
    }

    float BtnRadius(int i)
    {
        float u = U;
        switch (i)
        {
            case 0: return 9.5f * u;
            case 1: return 8f * u;
            case 2: return 6f * u;
            case 3: return 6f * u;
            default: return 5.5f * u;
        }
    }

    int HitButton(Vector2 p)
    {
        for (int i = 0; i < 5; i++)
            if ((p - BtnCenter(i)).magnitude <= BtnRadius(i) * 1.15f) return i;
        return -1;
    }

    // ---------------------------------------------------------------- bucle
    void Update()
    {
        JumpPressed = AttackPressed = FacePressed = StylePressed = WatchPressed = false;
        LookDelta = Vector2.zero;

        GatherTouches();
        ReadKeys();

        float u = U;
        float stickR = 11f * u;

        for (int n = 0; n < tps.Count; n++)
        {
            TP tp = tps[n];
            Finger f;
            if (tp.phase == 0)
            {
                UsingTouch = true;
                f = new Finger();
                f.last = tp.pos;
                fingers[tp.id] = f;
                int b = HitButton(tp.pos);
                if (b >= 0)
                {
                    f.role = ROLE_BUTTON; f.button = b; btnDown[b] = true;
                    ButtonDown(b);
                }
                else if (tp.pos.x < Screen.width * 0.45f && tp.pos.y < Screen.height * 0.8f && stickId == NONE)
                {
                    f.role = ROLE_STICK; stickId = tp.id; stickCenter = tp.pos; stickPos = tp.pos;
                }
                else f.role = ROLE_LOOK;
            }
            else if (fingers.TryGetValue(tp.id, out f))
            {
                if (tp.phase == 1)
                {
                    if (f.role == ROLE_STICK) stickPos = tp.pos;
                    else if (f.role == ROLE_LOOK)
                    {
                        Vector2 d = (tp.pos - f.last) / u * 0.9f;
                        LookDelta += d;
                        f.last = tp.pos;
                    }
                }
                else
                {
                    if (f.role == ROLE_BUTTON) btnDown[f.button] = false;
                    if (f.role == ROLE_STICK) stickId = NONE;
                    fingers.Remove(tp.id);
                }
            }
        }

        // joystick
        Vector2 stick = Vector2.zero;
        if (stickId != NONE)
        {
            Vector2 d = stickPos - stickCenter;
            if (d.magnitude > stickR)
            {
                stickCenter += d.normalized * (d.magnitude - stickR);   // la base sigue al dedo
                d = stickPos - stickCenter;
            }
            stick = d / stickR;
            float m = stick.magnitude;
            if (m < 0.12f) stick = Vector2.zero;
            else stick = stick.normalized * Mathf.Clamp01((m - 0.12f) / 0.88f);
        }

        Vector2 kv = new Vector2(kx, ky);
        Move = Vector2.ClampMagnitude(stick + kv, 1f);
        Run = kRun || stick.magnitude > 0.82f;
        JumpHeld = btnDown[0] || kJumpHeld;
        if (kJumpDown) JumpPressed = true;
        if (kAttackDown) AttackPressed = true;
        if (kFaceDown) FacePressed = true;
        if (kStyleDown) StylePressed = true;
        if (kWatchDown) WatchPressed = true;
        LookDelta += kLook;
    }

    void ButtonDown(int b)
    {
        switch (b)
        {
            case 0: JumpPressed = true; break;
            case 1: AttackPressed = true; break;
            case 2: FacePressed = true; break;
            case 3: WatchPressed = true; break;
            case 4: StylePressed = true; break;
        }
    }

    // ---------------------------------------------------------------- entrada: Input Manager viejo
#if ENABLE_LEGACY_INPUT_MANAGER
    Vector3 lastMouse;

    void GatherTouches()
    {
        tps.Clear();
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);
            int ph = 1;
            if (t.phase == TouchPhase.Began) ph = 0;
            else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) ph = 2;
            TP tp; tp.id = t.fingerId; tp.pos = t.position; tp.phase = ph;
            tps.Add(tp);
        }
        if (Input.touchCount == 0)
        {
            TP m; m.id = MOUSE_ID; m.pos = Input.mousePosition; m.phase = 1;
            if (Input.GetMouseButtonDown(0)) { m.phase = 0; tps.Add(m); }
            else if (Input.GetMouseButtonUp(0)) { m.phase = 2; tps.Add(m); }
            else if (Input.GetMouseButton(0)) tps.Add(m);
        }
    }

    void ReadKeys()
    {
        kx = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
           - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
        ky = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
           - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
        kRun = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        kJumpDown = Input.GetKeyDown(KeyCode.Space);
        kJumpHeld = Input.GetKey(KeyCode.Space);
        kAttackDown = Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.J);
        kFaceDown = Input.GetKeyDown(KeyCode.E);
        kWatchDown = Input.GetKeyDown(KeyCode.R);
        kStyleDown = Input.GetKeyDown(KeyCode.V);
        kLook = Vector2.zero;
        if (Input.GetMouseButton(1))
        {
            Vector3 d = Input.mousePosition - lastMouse;
            kLook = new Vector2(d.x, d.y) * 0.18f;
        }
        lastMouse = Input.mousePosition;
    }

    // ---------------------------------------------------------------- entrada: Input System nuevo
#elif ENABLE_INPUT_SYSTEM
    void GatherTouches()
    {
        tps.Clear();
        bool any = false;
        Touchscreen ts = Touchscreen.current;
        if (ts != null)
        {
            for (int i = 0; i < ts.touches.Count; i++)
            {
                var t = ts.touches[i];
                var ph = t.phase.ReadValue();
                if (ph == UnityEngine.InputSystem.TouchPhase.None) continue;
                any = true;
                int p = 1;
                if (ph == UnityEngine.InputSystem.TouchPhase.Began) p = 0;
                else if (ph == UnityEngine.InputSystem.TouchPhase.Ended || ph == UnityEngine.InputSystem.TouchPhase.Canceled) p = 2;
                TP tp; tp.id = t.touchId.ReadValue(); tp.pos = t.position.ReadValue(); tp.phase = p;
                tps.Add(tp);
            }
        }
        Mouse ms = Mouse.current;
        if (!any && ms != null)
        {
            TP m; m.id = MOUSE_ID; m.pos = ms.position.ReadValue(); m.phase = 1;
            if (ms.leftButton.wasPressedThisFrame) { m.phase = 0; tps.Add(m); }
            else if (ms.leftButton.wasReleasedThisFrame) { m.phase = 2; tps.Add(m); }
            else if (ms.leftButton.isPressed) tps.Add(m);
        }
    }

    void ReadKeys()
    {
        Keyboard k = Keyboard.current;
        kx = ky = 0f; kRun = kJumpDown = kJumpHeld = kAttackDown = kFaceDown = kStyleDown = kWatchDown = false;
        kLook = Vector2.zero;
        if (k != null)
        {
            kx = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f);
            ky = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f);
            kRun = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
            kJumpDown = k.spaceKey.wasPressedThisFrame;
            kJumpHeld = k.spaceKey.isPressed;
            kAttackDown = k.fKey.wasPressedThisFrame || k.jKey.wasPressedThisFrame;
            kFaceDown = k.eKey.wasPressedThisFrame;
            kWatchDown = k.rKey.wasPressedThisFrame;
            kStyleDown = k.vKey.wasPressedThisFrame;
        }
        Mouse ms = Mouse.current;
        if (ms != null && ms.rightButton.isPressed)
        {
            Vector2 d = ms.delta.ReadValue();
            kLook = d * 0.18f;
        }
    }
#else
    void GatherTouches() { tps.Clear(); }
    void ReadKeys() { }
#endif

    // ---------------------------------------------------------------- dibujo (IMGUI)
    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (label == null)
        {
            label = new GUIStyle(GUI.skin.label);
            label.alignment = TextAnchor.MiddleCenter;
            label.fontStyle = FontStyle.Bold;
            label.normal.textColor = Color.white;
            label.wordWrap = false;
        }
        float u = U; float H = Screen.height;
        label.fontSize = Mathf.RoundToInt(2.3f * u);

        // joystick
        float R = 11f * u;
        Vector2 c = stickId != NONE ? stickCenter : new Vector2(18f * u, 20f * u);
        float a = stickId != NONE ? 1f : 0.45f;
        DrawTex(ring, c, R, new Color(1f, 1f, 1f, 0.55f * a));
        DrawTex(disc, c, R, new Color(1f, 1f, 1f, 0.10f * a));
        Vector2 knob = stickId != NONE ? stickPos : c;
        if (stickId != NONE)
        {
            Vector2 d = Vector2.ClampMagnitude(stickPos - stickCenter, R);
            knob = stickCenter + d;
        }
        DrawTex(disc, knob, 4.6f * u, new Color(1f, 1f, 1f, stickId != NONE ? 0.65f : 0.3f));

        // botones
        for (int i = 0; i < 5; i++)
        {
            Vector2 p = BtnCenter(i); float r = BtnRadius(i);
            bool dn = btnDown[i];
            DrawTex(disc, p, r, dn ? new Color(1f, 0.92f, 0.4f, 0.55f) : new Color(1f, 1f, 1f, 0.16f));
            DrawTex(ring, p, r, new Color(1f, 1f, 1f, dn ? 0.9f : 0.5f));
            Rect rr = new Rect(p.x - r, H - p.y - r * 0.5f, r * 2f, r);
            GUI.Label(rr, BtnNames[i], label);
        }
    }

    void DrawTex(Texture2D t, Vector2 center, float radius, Color col)
    {
        GUI.color = col;
        GUI.DrawTexture(new Rect(center.x - radius, Screen.height - center.y - radius, radius * 2f, radius * 2f), t);
        GUI.color = Color.white;
    }

    static Texture2D MakeCircle(int size, bool ringOnly)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        float c = (size - 1) * 0.5f;
        Color32[] px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;   // 0..1 en el borde
                float al;
                if (ringOnly) al = Mathf.Clamp01((1f - Mathf.Abs(d - 0.94f) / 0.045f));
                else al = Mathf.Clamp01((1f - d) / 0.03f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(al * 255f));
            }
        t.SetPixels32(px);
        t.Apply();
        return t;
    }
}

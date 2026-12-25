using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace AlienGenesis
{
    /// <summary>Entrada unificada: controles tactiles (UI) + teclado/raton/mando si existen.</summary>
    public static class GameInput
    {
        // Escritos por los controles tactiles
        public static Vector2 TouchMove;
        public static bool TouchJumpHeld;
        public static Vector2 TouchLook;     // grados acumulados
        static bool touchJumpEdge, touchPowerEdge, touchPauseEdge;

        // Leidos por el juego (valores de este frame)
        public static Vector2 Move { get; private set; }
        public static bool JumpPressed { get; private set; }
        public static bool JumpHeld { get; private set; }
        public static bool PowerPressed { get; private set; }
        public static bool PausePressed { get; private set; }
        static Vector2 padLook, mouseLook;
        static int lastTick = -1;

        public static void TouchJumpDown() { touchJumpEdge = true; TouchJumpHeld = true; }
        public static void TouchJumpUp() { TouchJumpHeld = false; }
        public static void TouchPower() { touchPowerEdge = true; }
        public static void TouchPause() { touchPauseEdge = true; }

        public static void ResetAll()
        {
            TouchMove = Vector2.zero; TouchJumpHeld = false; TouchLook = Vector2.zero;
            touchJumpEdge = touchPowerEdge = touchPauseEdge = false;
        }

        /// <summary>Se puede llamar varias veces por frame: solo actualiza una vez.</summary>
        public static void Tick()
        {
            if (lastTick == Time.frameCount) return;
            lastTick = Time.frameCount;

            Vector2 mv = TouchMove;
            bool jumpEdge = touchJumpEdge, jumpHeld = TouchJumpHeld, power = touchPowerEdge, pause = touchPauseEdge;
            touchJumpEdge = touchPowerEdge = touchPauseEdge = false;
            padLook = Vector2.zero; mouseLook = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                float x = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
                float y = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
                mv += new Vector2(x, y);
                if (kb.spaceKey.wasPressedThisFrame) jumpEdge = true;
                if (kb.spaceKey.isPressed) jumpHeld = true;
                if (kb.eKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame) power = true;
                if (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame) pause = true;
            }
            var pad = Gamepad.current;
            if (pad != null)
            {
                mv += pad.leftStick.ReadValue();
                padLook = pad.rightStick.ReadValue() * 140f * Time.unscaledDeltaTime;
                if (pad.buttonSouth.wasPressedThisFrame) jumpEdge = true;
                if (pad.buttonSouth.isPressed) jumpHeld = true;
                if (pad.buttonNorth.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame) power = true;
                if (pad.startButton.wasPressedThisFrame) pause = true;
            }
            var ms = Mouse.current;
            if (ms != null && ms.rightButton.isPressed) mouseLook = ms.delta.ReadValue() * 0.12f;
#elif ENABLE_LEGACY_INPUT_MANAGER
            mv += new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (Input.GetKeyDown(KeyCode.Space)) jumpEdge = true;
            if (Input.GetKey(KeyCode.Space)) jumpHeld = true;
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Tab)) power = true;
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)) pause = true;
            if (Input.GetMouseButton(1)) mouseLook = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 2.2f;
#endif
            if (mv.sqrMagnitude > 1f) mv.Normalize();
            Move = mv;
            JumpPressed = jumpEdge; JumpHeld = jumpHeld; PowerPressed = power; PausePressed = pause;
        }

        /// <summary>Giro de camara acumulado (grados) desde la ultima llamada.</summary>
        public static Vector2 ConsumeLook()
        {
            Tick();
            Vector2 l = TouchLook + padLook + mouseLook;
            TouchLook = Vector2.zero;
            return l;
        }
    }
}

using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace LastVisitor
{
    /// <summary>
    /// Thin input facade. Works with the new Input System (Unity 6 default) and the legacy manager.
    /// Keys: WASD move, Shift run, Mouse look, E interact, Tab notebook, F flashlight, H hint, Esc pause.
    /// </summary>
    public static class GameInput
    {
        public static float Sensitivity = 1f;

#if ENABLE_INPUT_SYSTEM
        static Keyboard K => Keyboard.current;
        static Mouse M => Mouse.current;

        public static Vector2 Move()
        {
            if (K == null) return Vector2.zero;
            float x = (K.dKey.isPressed ? 1 : 0) - (K.aKey.isPressed ? 1 : 0);
            float y = (K.wKey.isPressed ? 1 : 0) - (K.sKey.isPressed ? 1 : 0);
            x += (K.rightArrowKey.isPressed ? 1 : 0) - (K.leftArrowKey.isPressed ? 1 : 0);
            y += (K.upArrowKey.isPressed ? 1 : 0) - (K.downArrowKey.isPressed ? 1 : 0);
            return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
        }

        /// <summary>Degrees per frame.</summary>
        public static Vector2 Look()
        {
            if (M == null) return Vector2.zero;
            return M.delta.ReadValue() * 0.08f * Sensitivity;
        }

        public static bool Run => K != null && K.leftShiftKey.isPressed;
        public static bool Crouch => K != null && (K.leftCtrlKey.isPressed || K.cKey.isPressed);
        public static bool FieldLog => K != null && K.lKey.wasPressedThisFrame;
        public static bool Interact => (K != null && K.eKey.wasPressedThisFrame);
        public static bool Notebook => K != null && K.tabKey.wasPressedThisFrame;
        public static bool Flashlight => K != null && K.fKey.wasPressedThisFrame;
        public static bool Hint => K != null && K.hKey.wasPressedThisFrame;
        public static bool Pause => K != null && K.escapeKey.wasPressedThisFrame;
        public static bool Advance => (K != null && (K.eKey.wasPressedThisFrame || K.spaceKey.wasPressedThisFrame || K.enterKey.wasPressedThisFrame))
                                      || (M != null && M.leftButton.wasPressedThisFrame);
#else
        public static Vector2 Move() => Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
        public static Vector2 Look() => new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 2f * Sensitivity;
        public static bool Run => Input.GetKey(KeyCode.LeftShift);
        public static bool Crouch => Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
        public static bool FieldLog => Input.GetKeyDown(KeyCode.L);
        public static bool Interact => Input.GetKeyDown(KeyCode.E);
        public static bool Notebook => Input.GetKeyDown(KeyCode.Tab);
        public static bool Flashlight => Input.GetKeyDown(KeyCode.F);
        public static bool Hint => Input.GetKeyDown(KeyCode.H);
        public static bool Pause => Input.GetKeyDown(KeyCode.Escape);
        public static bool Advance => Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0);
#endif

        // ---- global input lock (UI / cutscenes push, release pops)
        static int lockCount;
        public static bool Locked => lockCount > 0;
        public static void PushLock() { lockCount++; UpdateCursor(); }
        public static void PopLock() { lockCount = Mathf.Max(0, lockCount - 1); UpdateCursor(); }
        public static void ResetLocks() { lockCount = 0; UpdateCursor(); }

        /// <summary>Cursor is free while any UI that needs the mouse is open.</summary>
        static int cursorCount;
        public static void PushCursor() { cursorCount++; UpdateCursor(); }
        public static void PopCursor() { cursorCount = Mathf.Max(0, cursorCount - 1); UpdateCursor(); }

        static void UpdateCursor()
        {
            bool free = cursorCount > 0;
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = free;
        }

        public static void ResetAll() { lockCount = 0; cursorCount = 0; UpdateCursor(); }
    }
}

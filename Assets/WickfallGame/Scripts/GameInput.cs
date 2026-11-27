using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Wickfall.Gameplay
{
    /// <summary>
    /// One place for all keyboard/mouse input. Works with the new Input System (if it is the active handler)
    /// and with the legacy Input Manager, so it compiles whichever your project uses.
    /// </summary>
    public static class GameInput
    {
#if ENABLE_INPUT_SYSTEM
        public static Vector2 Move
        {
            get
            {
                Keyboard k = Keyboard.current;
                if (k == null) return Vector2.zero;
                float x = 0f, y = 0f;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) x += 1f;
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) x -= 1f;
                if (k.wKey.isPressed || k.upArrowKey.isPressed) y += 1f;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) y -= 1f;
                Vector2 v = new Vector2(x, y);
                return v.sqrMagnitude > 1f ? v.normalized : v;
            }
        }

        public static bool Sprint
        {
            get { Keyboard k = Keyboard.current; return k != null && (k.leftShiftKey.isPressed || k.rightShiftKey.isPressed); }
        }

        public static bool AttackPressed
        {
            get
            {
                Keyboard k = Keyboard.current;
                Mouse m = Mouse.current;
                bool key = k != null && (k.spaceKey.wasPressedThisFrame || k.jKey.wasPressedThisFrame);
                bool click = m != null && m.leftButton.wasPressedThisFrame;
                return key || click;
            }
        }

        public static bool PausePressed
        {
            get { Keyboard k = Keyboard.current; return k != null && (k.escapeKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame); }
        }
#else
        public static Vector2 Move
        {
            get
            {
                float x = 0f, y = 0f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) y += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y -= 1f;
                Vector2 v = new Vector2(x, y);
                return v.sqrMagnitude > 1f ? v.normalized : v;
            }
        }

        public static bool Sprint { get { return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift); } }

        public static bool AttackPressed
        {
            get { return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.J) || Input.GetMouseButtonDown(0); }
        }

        public static bool PausePressed { get { return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P); } }
#endif
    }
}

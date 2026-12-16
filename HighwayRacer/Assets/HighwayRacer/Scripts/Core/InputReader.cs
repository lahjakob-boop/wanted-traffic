using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HighwayRacer
{
    /// <summary>
    /// Thin input layer. Works with the legacy Input Manager and with the new Input System package,
    /// so the project runs no matter which "Active Input Handling" option the Unity project uses.
    /// Every gameplay script reads input only through this class, so rebinding later is one place.
    /// </summary>
    public static class InputReader
    {
        public static bool Accelerate => Held(KeyId.W) || Held(KeyId.Up);
        public static bool Brake => Held(KeyId.S) || Held(KeyId.Down);
        public static bool Left => Held(KeyId.A) || Held(KeyId.Left);
        public static bool Right => Held(KeyId.D) || Held(KeyId.Right);
        public static bool Nitro => Held(KeyId.LeftShift);
        public static bool Drift => Held(KeyId.Space);
        public static bool SettingsPressed => Pressed(KeyId.Tab) || Pressed(KeyId.Escape);
        public static bool AcceleratePressed => Pressed(KeyId.W) || Pressed(KeyId.Up);
        public static bool BrakePressed => Pressed(KeyId.S) || Pressed(KeyId.Down);
        public static bool ConfirmPressed => Pressed(KeyId.Enter);
        public static bool LeftPressed => Pressed(KeyId.A) || Pressed(KeyId.Left);
        public static bool RightPressed => Pressed(KeyId.D) || Pressed(KeyId.Right);
        public static bool BackPressed => Pressed(KeyId.Escape);

        /// <summary>-1 = left, +1 = right, 0 = none (or both).</summary>
        public static float Steer => (Right ? 1f : 0f) - (Left ? 1f : 0f);

        private enum KeyId { W, A, S, D, Up, Down, Left, Right, LeftShift, Space, Tab, Escape, Enter }

#if ENABLE_INPUT_SYSTEM
        private static Key Map(KeyId k)
        {
            switch (k)
            {
                case KeyId.W: return Key.W;
                case KeyId.A: return Key.A;
                case KeyId.S: return Key.S;
                case KeyId.D: return Key.D;
                case KeyId.Up: return Key.UpArrow;
                case KeyId.Down: return Key.DownArrow;
                case KeyId.Left: return Key.LeftArrow;
                case KeyId.Right: return Key.RightArrow;
                case KeyId.LeftShift: return Key.LeftShift;
                case KeyId.Space: return Key.Space;
                case KeyId.Tab: return Key.Tab;
                case KeyId.Escape: return Key.Escape;
                default: return Key.Enter;
            }
        }

        private static bool Held(KeyId k)
        {
            var kb = Keyboard.current;
            return kb != null && kb[Map(k)].isPressed;
        }

        private static bool Pressed(KeyId k)
        {
            var kb = Keyboard.current;
            return kb != null && kb[Map(k)].wasPressedThisFrame;
        }
#else
        private static KeyCode Map(KeyId k)
        {
            switch (k)
            {
                case KeyId.W: return KeyCode.W;
                case KeyId.A: return KeyCode.A;
                case KeyId.S: return KeyCode.S;
                case KeyId.D: return KeyCode.D;
                case KeyId.Up: return KeyCode.UpArrow;
                case KeyId.Down: return KeyCode.DownArrow;
                case KeyId.Left: return KeyCode.LeftArrow;
                case KeyId.Right: return KeyCode.RightArrow;
                case KeyId.LeftShift: return KeyCode.LeftShift;
                case KeyId.Space: return KeyCode.Space;
                case KeyId.Tab: return KeyCode.Tab;
                case KeyId.Escape: return KeyCode.Escape;
                default: return KeyCode.Return;
            }
        }

        private static bool Held(KeyId k) => Input.GetKey(Map(k));
        private static bool Pressed(KeyId k) => Input.GetKeyDown(Map(k));
#endif
    }
}

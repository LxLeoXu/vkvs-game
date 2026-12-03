using UnityEngine;
using UnityEngine.InputSystem;
namespace Breakwater.Combat
{
    // PC adapter: touch controls can later call the same manager command methods.
    public static class CombatInput
    {
        public static Vector2 Pointer => Mouse.current == null ? Vector2.zero : Mouse.current.position.ReadValue();
        public static Vector2 Axis => new Vector2((Held(Key.D)?1:0)-(Held(Key.A)?1:0), (Held(Key.W)?1:0)-(Held(Key.S)?1:0));
        public static bool Held(Key key) => Keyboard.current != null && Keyboard.current[key].isPressed;
        public static bool Down(Key key) => Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;
        public static bool Fire => Mouse.current != null && Mouse.current.leftButton.isPressed;
        public static bool LeftDown => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        public static bool LeftUp => Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame;
        public static bool RightDown => Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
        public static bool MiddleDown => Mouse.current != null && Mouse.current.middleButton.wasPressedThisFrame;
        public static bool MiddleHeld => Mouse.current != null && Mouse.current.middleButton.isPressed;
        public static float Scroll => Mouse.current == null ? 0 : Mouse.current.scroll.ReadValue().y / 120;
        public static bool Shift => Held(Key.LeftShift) || Held(Key.RightShift);
        public static bool Ctrl => Held(Key.LeftCtrl) || Held(Key.RightCtrl);
    }
}

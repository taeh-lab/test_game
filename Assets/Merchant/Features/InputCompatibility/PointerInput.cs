using UnityEngine;
namespace Shop2D
{
    // Keep the project's existing input setting; adapt imported legacy samples.
    public static class PointerInput
    {
        public static Vector3 Position {
            get {
#if ENABLE_INPUT_SYSTEM
                return UnityEngine.InputSystem.Mouse.current == null ? Vector3.zero : (Vector3)UnityEngine.InputSystem.Mouse.current.position.ReadValue();
#else
                return Input.mousePosition;
#endif
            }
        }
        public static bool CancelPressed {
            get {
#if ENABLE_INPUT_SYSTEM
                return UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.Escape);
#endif
            }
        }
    }
}

// Stand-ins for the few Input System members the game uses, so these calls are NOT verified.
namespace UnityEngine.InputSystem
{
    public enum TouchPhase { None, Began, Moved, Ended, Canceled, Stationary }
    public class Value<T> { public T ReadValue() => default; }
    public class Button { public bool isPressed => false; public bool wasPressedThisFrame => false; }
    public class Touch
    {
        public Value<TouchPhase> phase; public Value<int> touchId; public Value<Vector2> position; public Button press;
    }
    public class Touchscreen { public static Touchscreen current => null; public Touch[] touches => null; }
    public class Keyboard
    {
        public static Keyboard current => null;
        public Button aKey, dKey, upArrowKey, downArrowKey, tabKey, spaceKey;
    }
    public class Mouse
    {
        public static Mouse current => null;
        public Value<Vector2> position, delta; public Button leftButton, rightButton;
    }
}

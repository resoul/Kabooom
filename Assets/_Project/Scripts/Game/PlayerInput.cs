using UnityEngine;
using UnityEngine.InputSystem;

public static class PlayerInput
{
    public static Vector2 Move;
    public static bool UseTouch;

    public static Vector2 GetMove()
    {
        if (UseTouch) return Vector2.ClampMagnitude(Move, 1f);

        var kb = Keyboard.current;
        if (kb == null) return Vector2.zero;

        float h = (kb[GameSettings.KeyRight].isPressed || kb.rightArrowKey.isPressed ? 1f : 0f)
                  - (kb[GameSettings.KeyLeft].isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
        float v = (kb[GameSettings.KeyUp].isPressed || kb.upArrowKey.isPressed ? 1f : 0f)
                  - (kb[GameSettings.KeyDown].isPressed || kb.downArrowKey.isPressed ? 1f : 0f);

        return Vector2.ClampMagnitude(new Vector2(h, v), 1f);
    }
}

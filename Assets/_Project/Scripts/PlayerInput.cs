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

        float h = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f)
                  - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
        float v = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f)
                  - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);

        return Vector2.ClampMagnitude(new Vector2(h, v), 1f);
    }
}

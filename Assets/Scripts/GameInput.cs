using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Small input wrapper that works with BOTH the new Input System package
/// (default in Unity 6) and the legacy Input Manager, so the project compiles
/// whatever "Active Input Handling" is set to.
/// Controls: WASD / arrows = move (relative to where you face), mouse = turn / look,
/// left click / space = fire, Esc = release the mouse, B = report a bug, R = restart.
/// </summary>
public static class GameInput
{
    public static Vector2 Move()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return Vector2.zero;
        float x = 0f, y = 0f;
        if (k.aKey.isPressed || k.leftArrowKey.isPressed) x -= 1f;
        if (k.dKey.isPressed || k.rightArrowKey.isPressed) x += 1f;
        if (k.sKey.isPressed || k.downArrowKey.isPressed) y -= 1f;
        if (k.wKey.isPressed || k.upArrowKey.isPressed) y += 1f;
        return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
#else
        return Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
#endif
    }

    /// <summary>True on the frame the fire button goes down.</summary>
    public static bool FirePressed()
    {
#if ENABLE_INPUT_SYSTEM
        var m = Mouse.current;
        var k = Keyboard.current;
        return (m != null && m.leftButton.wasPressedThisFrame) || (k != null && k.spaceKey.wasPressedThisFrame);
#else
        return Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space);
#endif
    }

    /// <summary>True every frame the fire button is held.</summary>
    public static bool FireHeld()
    {
#if ENABLE_INPUT_SYSTEM
        var m = Mouse.current;
        var k = Keyboard.current;
        return (m != null && m.leftButton.isPressed) || (k != null && k.spaceKey.isPressed);
#else
        return Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space);
#endif
    }

    public static Vector2 PointerPosition()
    {
#if ENABLE_INPUT_SYSTEM
        var m = Mouse.current;
        return m != null ? m.position.ReadValue() : Vector2.zero;
#else
        return Input.mousePosition;
#endif
    }

    /// <summary>Mouse movement this frame, in pixels (used for over-the-shoulder looking).</summary>
    public static Vector2 LookDelta()
    {
#if ENABLE_INPUT_SYSTEM
        var m = Mouse.current;
        return m != null ? m.delta.ReadValue() : Vector2.zero;
#else
        // Legacy axes are pixels * 0.1 by default; scale back to roughly pixels.
        return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 10f;
#endif
    }

    /// <summary>B: report a bug (pauses the game and opens the bug tracker).</summary>
    public static bool ReportPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        return k != null && k.bKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.B);
#endif
    }

    /// <summary>Left mouse button went down this frame (used for on-screen buttons).</summary>
    public static bool ClickPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var m = Mouse.current;
        return m != null && m.leftButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }

    public static bool RestartPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        return k != null && k.rKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.R);
#endif
    }
}

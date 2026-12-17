using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Small input wrapper so the game works with BOTH the old Input Manager
/// and the new Input System package (Unity 6 default).
/// </summary>
public static class GInput
{
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
    static bool Held(Key k) { var kb = Keyboard.current; return kb != null && kb[k].isPressed; }
    static bool Down(Key k) { var kb = Keyboard.current; return kb != null && kb[k].wasPressedThisFrame; }

    public static Vector2 Move()
    {
        float x = 0f, y = 0f;
        if (Held(Key.W) || Held(Key.UpArrow)) y += 1f;
        if (Held(Key.S) || Held(Key.DownArrow)) y -= 1f;
        if (Held(Key.D) || Held(Key.RightArrow)) x += 1f;
        if (Held(Key.A) || Held(Key.LeftArrow)) x -= 1f;
        return new Vector2(x, y);
    }

    public static Vector2 Look()
    {
        var m = Mouse.current;
        if (m == null) return Vector2.zero;
        return m.delta.ReadValue() * 0.1f;
    }

    public static bool Sprint() { return Held(Key.LeftShift) || Held(Key.RightShift); }
    public static bool Crouch() { return Held(Key.C) || Held(Key.LeftCtrl); }
    public static bool Interact() { return Down(Key.E); }
    public static bool Heal() { return Down(Key.H); }
    public static bool Pause() { return Down(Key.Escape) || Down(Key.P); }
#else
    public static Vector2 Move()
    {
        float x = 0f, y = 0f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) y += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
        return new Vector2(x, y);
    }

    public static Vector2 Look()
    {
        return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
    }

    public static bool Sprint() { return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift); }
    public static bool Crouch() { return Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftControl); }
    public static bool Interact() { return Input.GetKeyDown(KeyCode.E); }
    public static bool Heal() { return Input.GetKeyDown(KeyCode.H); }
    public static bool Pause() { return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P); }
#endif
}

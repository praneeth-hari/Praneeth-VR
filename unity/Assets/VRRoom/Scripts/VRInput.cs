using UnityEngine;
#if VRROOM_INPUTSYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>Small input layer: headset button / screen tap on the phone, mouse and keys in the Unity Editor.</summary>
public static class VRInput
{
    /// <summary>True while the Google Cardboard plugin drives the display (the older head-turn-only mode).</summary>
    public static bool CardboardActive;

    static int tapFrame = -1;
    static float lastTapTime = -10f;
    static bool doubleTap;

    /// <summary>True on the frame the headset button (or a screen tap) is pressed.</summary>
    public static bool ClickPressed
    {
        get
        {
#if VRROOM_CARDBOARD && UNITY_ANDROID && !UNITY_EDITOR
            if (CardboardActive && Google.XR.Cardboard.Api.IsTriggerPressed) return true;
#endif
#if VRROOM_INPUTSYSTEM
            if (TouchPressed()) return true;
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) return true;
            return false;
#else
            return Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space);
#endif
        }
    }

    /// <summary>True on the frame of a second tap within 0.4 s of the first (opens the menu in front of you).</summary>
    public static bool DoubleTap
    {
        get
        {
            TouchPressed();
            return doubleTap && tapFrame == Time.frameCount;
        }
    }

    // The headset button presses the screen, so it arrives as a touch.
    static bool TouchPressed()
    {
#if VRROOM_INPUTSYSTEM
        if (tapFrame == Time.frameCount) return true;
        var ts = Touchscreen.current;
        if (ts == null || !ts.primaryTouch.press.wasPressedThisFrame) return false;
        tapFrame = Time.frameCount;
        doubleTap = Time.unscaledTime - lastTapTime < 0.4f;
        lastTapTime = doubleTap ? -10f : Time.unscaledTime;
        return true;
#else
        return false;
#endif
    }

    /// <summary>True on the frame a keyboard key is pressed (Editor testing shortcuts).</summary>
    public static bool KeyDown(char key)
    {
#if VRROOM_INPUTSYSTEM
        var k = Keyboard.current;
        if (k == null) return false;
        var ctrl = k.FindKeyOnCurrentKeyboardLayout(key.ToString());
        return ctrl != null && ctrl.wasPressedThisFrame;
#else
        return Input.GetKeyDown(key.ToString().ToLowerInvariant());
#endif
    }

    /// <summary>Editor-only walking input (W A S D), metres per second along x (right) and y (forward).</summary>
    public static Vector2 EditorMove()
    {
        Vector2 m = Vector2.zero;
#if VRROOM_INPUTSYSTEM
        var k = Keyboard.current;
        if (k == null) return m;
        if (k.wKey.isPressed) m.y += 1f;
        if (k.sKey.isPressed) m.y -= 1f;
        if (k.aKey.isPressed) m.x -= 1f;
        if (k.dKey.isPressed) m.x += 1f;
#else
        if (Input.GetKey(KeyCode.W)) m.y += 1f;
        if (Input.GetKey(KeyCode.S)) m.y -= 1f;
        if (Input.GetKey(KeyCode.A)) m.x -= 1f;
        if (Input.GetKey(KeyCode.D)) m.x += 1f;
#endif
        return m * 1.4f;
    }

    /// <summary>Editor-only look input in degrees for this frame (hold right mouse button and move, or use arrow keys).</summary>
    public static Vector2 EditorLookDelta()
    {
        Vector2 d = Vector2.zero;
#if VRROOM_INPUTSYSTEM
        if (Mouse.current != null && Mouse.current.rightButton.isPressed)
            d += Mouse.current.delta.ReadValue() * 0.15f;
        var k = Keyboard.current;
        if (k != null)
        {
            if (k.leftArrowKey.isPressed) d.x -= 90f * Time.deltaTime;
            if (k.rightArrowKey.isPressed) d.x += 90f * Time.deltaTime;
            if (k.upArrowKey.isPressed) d.y += 60f * Time.deltaTime;
            if (k.downArrowKey.isPressed) d.y -= 60f * Time.deltaTime;
        }
#else
        if (Input.GetMouseButton(1)) d += new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 3f;
#endif
        return d;
    }
}

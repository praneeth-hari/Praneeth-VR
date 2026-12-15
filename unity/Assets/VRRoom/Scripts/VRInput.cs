using UnityEngine;
#if VRROOM_INPUTSYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>Small input layer: Cardboard button / screen tap on the phone, mouse and keys in the Unity Editor.</summary>
public static class VRInput
{
    /// <summary>True on the frame the headset button (or a screen tap) is pressed.</summary>
    public static bool ClickPressed
    {
        get
        {
#if VRROOM_CARDBOARD && UNITY_ANDROID && !UNITY_EDITOR
            if (Google.XR.Cardboard.Api.IsTriggerPressed) return true;
#endif
#if VRROOM_INPUTSYSTEM
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) return true;
            return false;
#else
            return Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space);
#endif
        }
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
        d.x += Input.GetAxis("Horizontal") * 90f * Time.deltaTime;
#endif
        return d;
    }
}

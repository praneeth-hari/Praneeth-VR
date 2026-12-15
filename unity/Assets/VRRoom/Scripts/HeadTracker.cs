using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

/// <summary>Moves the camera with the phone's head tracking. In the Editor (no headset) you look around with the mouse.</summary>
public class HeadTracker : MonoBehaviour
{
    float yaw, pitch;
    readonly List<InputDevice> devices = new List<InputDevice>();

    void OnEnable() { Application.onBeforeRender += OnBeforeRender; }
    void OnDisable() { Application.onBeforeRender -= OnBeforeRender; }

    // Re-read the pose just before rendering so the view lags as little as possible.
    void OnBeforeRender() { TrackHead(); }

    void Update()
    {
        if (!TrackHead())
        {
            Vector2 d = VRInput.EditorLookDelta();
            yaw += d.x;
            pitch = Mathf.Clamp(pitch - d.y, -80f, 80f);
            transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
        }
    }

    bool TrackHead()
    {
        InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.HeadMounted, devices);
        if (devices.Count == 0) return false;
        var d = devices[0];
        bool ok = false;
        if (d.TryGetFeatureValue(CommonUsages.centerEyeRotation, out Quaternion q)) { transform.localRotation = q; ok = true; }
        if (d.TryGetFeatureValue(CommonUsages.centerEyePosition, out Vector3 p)) transform.localPosition = p;
        return ok;
    }
}

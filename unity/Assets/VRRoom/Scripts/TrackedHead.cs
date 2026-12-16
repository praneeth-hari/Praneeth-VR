using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using XRDevice = UnityEngine.XR.InputDevice;
#if VRROOM_INPUTSYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Moves the head camera with your real head.
/// Position comes from ARCore (the phone's back camera sees the room, so you can really walk around).
/// ARCore only updates 30 times a second, so turning uses the fast gyroscope, and ARCore slowly corrects its drift.
/// Without ARCore it falls back to the gyroscope alone (turning only). In the Unity Editor: right mouse to look, W A S D to walk.
/// </summary>
public class TrackedHead : MonoBehaviour
{
    public static TrackedHead Instance { get; private set; }

    /// <summary>True once ARCore has given at least one pose.</summary>
    public bool HasArPose { get; private set; }
    /// <summary>The latest ARCore camera pose, in ARCore space (the space of this object's parent).</summary>
    public Vector3 RawArPosition { get; private set; }
    public Quaternion RawArRotation { get; private set; } = Quaternion.identity;
    /// <summary>True when only the gyroscope works (no walking).</summary>
    public bool GyroOnly => !HasArPose && gyroSeen;

    public float positionSmoothing = 24f;

    readonly List<XRDevice> devices = new List<XRDevice>();
    XRDevice arDevice;
    bool hasDevice, gyroSeen, posInit;
    Vector3 lastSamplePos, pos;
    Quaternion lastSampleRot = Quaternion.identity, prevGyro = Quaternion.identity, rot = Quaternion.identity;
    float gyroSpeed;

    // The gyroscope reports the phone's rotation in its own axes. These are the four ways the screen can
    // be turned relative to them; we find the right one by comparing with ARCore while you look around.
    static readonly Quaternion[] Turns =
    {
        Quaternion.Euler(0f, 0f, -90f), Quaternion.Euler(0f, 0f, 90f), Quaternion.identity, Quaternion.Euler(0f, 0f, 180f)
    };
    int turn = -1;
    readonly Quaternion[] firstW = new Quaternion[4];
    readonly float[] turnError = new float[4];
    int calibSamples;
    Quaternion calibStartGyro;
    float calibMotion;
    Quaternion drift = Quaternion.identity; // gyro world → room world
    bool driftReady;

    float editorYaw, editorPitch;

    void Awake() { Instance = this; }
    void OnEnable() { Application.onBeforeRender += OnBeforeRender; }
    void OnDisable() { Application.onBeforeRender -= OnBeforeRender; }

    void OnBeforeRender() { Track(false); }
    void Update() { Track(true); }

    void Track(bool fullUpdate)
    {
        float dt = Mathf.Max(Time.deltaTime, 0.001f);
        bool ar = ReadArPose(out Vector3 p, out Quaternion r);
        Quaternion? gyro = ReadGyro();

        if (gyro.HasValue && fullUpdate)
        {
            gyroSpeed = Quaternion.Angle(prevGyro, gyro.Value) / dt;
            prevGyro = gyro.Value;
        }

        if (ar)
        {
            HasArPose = true;
            if (fullUpdate && (p != lastSamplePos || r != lastSampleRot))
            {
                lastSamplePos = p;
                lastSampleRot = r;
                RawArPosition = p;
                RawArRotation = r;
                if (gyro.HasValue) FuseSample(r, gyro.Value);
            }
        }

        // Rotation.
        if (HasArPose)
        {
            rot = gyro.HasValue && driftReady ? drift * gyro.Value * Turns[turn] : RawArRotation;
        }
        else if (gyro.HasValue)
        {
            // Gyro only: standard conversion for a phone held in landscape (home button on the right).
            rot = Quaternion.Euler(90f, 0f, 0f) * gyro.Value * Turns[turn < 0 ? 0 : turn];
        }
        else if (fullUpdate)
        {
            Vector2 d = VRInput.EditorLookDelta();
            editorYaw += d.x;
            editorPitch = Mathf.Clamp(editorPitch - d.y, -80f, 80f);
            rot = Quaternion.Euler(editorPitch, editorYaw, 0f);
        }

        // Position.
        if (HasArPose)
        {
            if (!posInit) { pos = RawArPosition; posInit = true; }
            if (fullUpdate) pos = Vector3.Lerp(pos, RawArPosition, Mathf.Clamp01(dt * positionSmoothing));
        }
        else if (!gyro.HasValue && fullUpdate)
        {
            Vector2 m = VRInput.EditorMove() * dt;
            var fwd = Quaternion.Euler(0f, editorYaw, 0f);
            pos += fwd * new Vector3(m.x, 0f, m.y);
        }

        transform.localPosition = pos;
        transform.localRotation = rot;
    }

    void FuseSample(Quaternion ar, Quaternion gyro)
    {
        bool slow = gyroSpeed < 25f; // ARCore's pose is a little older than the gyro, so only compare while you turn slowly.
        if (turn < 0)
        {
            if (calibSamples == 0)
            {
                for (int i = 0; i < 4; i++) { firstW[i] = ar * Quaternion.Inverse(gyro * Turns[i]); turnError[i] = 0f; }
                calibStartGyro = gyro;
                calibSamples = 1;
                return;
            }
            if (!slow) return;
            for (int i = 0; i < 4; i++)
                turnError[i] += Quaternion.Angle(ar * Quaternion.Inverse(gyro * Turns[i]), firstW[i]);
            calibMotion = Mathf.Max(calibMotion, Quaternion.Angle(calibStartGyro, gyro));
            calibSamples++;
            if (calibSamples >= 25 && calibMotion > 25f)
            {
                int best = 0;
                for (int i = 1; i < 4; i++) if (turnError[i] < turnError[best]) best = i;
                turn = best;
                drift = ar * Quaternion.Inverse(gyro * Turns[turn]);
                driftReady = true;
            }
            return;
        }

        Quaternion target = ar * Quaternion.Inverse(gyro * Turns[turn]);
        if (Quaternion.Angle(drift, target) > 25f) drift = target;       // big jump (tracking reset): snap
        else if (slow) drift = Quaternion.Slerp(drift, target, 0.04f);   // small drift: correct gently
    }

    bool ReadArPose(out Vector3 p, out Quaternion r)
    {
        p = Vector3.zero;
        r = Quaternion.identity;
        if (!hasDevice || !arDevice.isValid)
        {
            hasDevice = false;
            InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.TrackedDevice, devices);
            foreach (var d in devices)
            {
                if ((d.characteristics & InputDeviceCharacteristics.Controller) != 0) continue;
                if (TryPose(d, out p, out r)) { arDevice = d; hasDevice = true; break; }
            }
            if (!hasDevice) return false;
        }
        if (!TryPose(arDevice, out p, out r)) return false;
        // ARCore reports zeros until it is tracking.
        return !(p == Vector3.zero && r == Quaternion.identity) && r != new Quaternion(0f, 0f, 0f, 0f);
    }

    static bool TryPose(XRDevice d, out Vector3 p, out Quaternion r)
    {
        bool hp = d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.centerEyePosition, out p) || d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.colorCameraPosition, out p);
        bool hr = d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.centerEyeRotation, out r) || d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.colorCameraRotation, out r);
        return hp && hr;
    }

    Quaternion? ReadGyro()
    {
#if VRROOM_INPUTSYSTEM && !UNITY_EDITOR
        var s = AttitudeSensor.current;
        if (s == null) return null;
        if (!s.enabled) { InputSystem.EnableDevice(s); s.samplingFrequency = 100f; }
        Quaternion a = s.attitude.ReadValue();
        if (a.x == 0f && a.y == 0f && a.z == 0f && a.w == 0f) return null;
        gyroSeen = true;
        // Android gives a right-handed rotation; mirror the z axis to get Unity's left-handed one.
        return new Quaternion(-a.x, -a.y, a.z, a.w);
#else
        return null;
#endif
    }
}

using System;
using UnityEngine;
#if VRROOM_ARFOUNDATION
using Unity.Collections;
using Unity.XR.CoreUtils;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
#endif

/// <summary>
/// Starts ARCore (real-world tracking through the phone's back camera; open your headset's sliding cover),
/// finds your real floor, and hands small copies of the camera picture to hand tracking and the "camera view".
/// The camera picture itself is never shown in the room.
/// </summary>
public class ArSystem : MonoBehaviour
{
    public static ArSystem Instance { get; private set; }

    /// <summary>One small RGBA camera picture with the head pose at the moment it was taken.</summary>
    public class Frame
    {
        public byte[] rgba;
        public int width, height;
        public long timestampMs;
        public Vector3 camPos;        // ARCore space
        public Quaternion camRot;
        public Vector2 focal, principal; // in pixels of this small picture
        // Timing, for the on-screen delay check (HandLatency).
        public double grabTime, submitTime;   // Time.realtimeSinceStartupAsDouble
        public float grabMs, cameraAgeMs = -1f;
    }

    public event Action<Frame> FrameReady;

    /// <summary>Real floor height in ARCore space, once a floor has been seen.</summary>
    public float? FloorY { get; private set; }
    public bool Tracking { get; private set; }
    public string Status { get; private set; } = "Starting camera…";
    public int framesPerSecond = 20;
    /// <summary>How many camera pictures were taken for the hand finder (for the on-screen check).</summary>
    public int FramesGrabbed { get; private set; }

    float nextFrame, nextPlaneCheck;
    Frame frame = new Frame();
    Texture2D camTex;
    bool texWanted;

#if VRROOM_ARFOUNDATION
    ARSession session;
    ARCameraManager cameraManager;
    ARPlaneManager planeManager;
    NativeArray<byte> buffer;
#endif

    /// <summary>
    /// Puts ARCore under the player: the rig object becomes the AR origin and the head camera the AR camera.
    /// Call once, before the rig is activated.
    /// </summary>
    public static ArSystem Create(GameObject rig, GameObject cameraOffset, Camera head)
    {
#if VRROOM_ARFOUNDATION
        var sGo = new GameObject("AR Session");
        sGo.SetActive(false);
        var sys = sGo.AddComponent<ArSystem>();
        sys.session = sGo.AddComponent<ARSession>();
        sys.session.matchFrameRateRequested = false; // keep 60 fps, not the camera's 30
        sGo.AddComponent<ARInputManager>();
        sGo.SetActive(true);

        var origin = rig.AddComponent<XROrigin>();
        origin.Origin = rig;
        origin.CameraFloorOffsetObject = cameraOffset;
        origin.Camera = head;
        origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Device;
        origin.CameraYOffset = 0f;

        sys.cameraManager = head.gameObject.AddComponent<ARCameraManager>();
        sys.cameraManager.requestedFacingDirection = CameraFacingDirection.World;
        sys.planeManager = rig.AddComponent<ARPlaneManager>();
        sys.planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal;
        return sys;
#else
        return null;
#endif
    }

    void Awake() { Instance = this; }

    void OnDestroy()
    {
#if VRROOM_ARFOUNDATION
        if (buffer.IsCreated) buffer.Dispose();
#endif
    }

    /// <summary>Turns on the low-resolution colour picture used by the "camera view" (to see your real room).</summary>
    public Texture2D CameraTexture(bool wanted)
    {
        texWanted = wanted;
        return camTex;
    }

    void Update()
    {
#if VRROOM_ARFOUNDATION
        var st = ARSession.state;
        Tracking = st == ARSessionState.SessionTracking;
        switch (st)
        {
            case ARSessionState.Unsupported: Status = "This phone can't track the room (ARCore not supported). Turning only."; break;
            case ARSessionState.NeedsInstall:
            case ARSessionState.Installing: Status = "Installing Google Play Services for AR…"; break;
            case ARSessionState.SessionInitializing:
                Status = ARSession.notTrackingReason == NotTrackingReason.InsufficientLight ? "Too dark – turn on a real light"
                       : ARSession.notTrackingReason == NotTrackingReason.InsufficientFeatures ? "Open the headset's camera cover and look around slowly"
                       : ARSession.notTrackingReason == NotTrackingReason.ExcessiveMotion ? "Move a little slower"
                       : "Look around slowly…";
                break;
            case ARSessionState.SessionTracking: Status = "Tracking"; break;
            default: Status = "Starting camera…"; break;
        }

        if (Time.unscaledTime >= nextPlaneCheck) { nextPlaneCheck = Time.unscaledTime + 1f; FindFloor(); }
        if (Time.unscaledTime >= nextFrame && (FrameReady != null || texWanted) && Tracking)
        {
            nextFrame = Time.unscaledTime + 1f / framesPerSecond;
            GrabFrame();
        }
#endif
    }

#if VRROOM_ARFOUNDATION
    void FindFloor()
    {
        if (!planeManager || TrackedHead.Instance == null) return;
        float headY = TrackedHead.Instance.RawArPosition.y;
        float best = float.MaxValue;
        Transform space = planeManager.transform; // plane poses are reported relative to the AR origin
        foreach (var plane in planeManager.trackables)
        {
            if (plane.alignment != PlaneAlignment.HorizontalUp) continue;
            float y = space.InverseTransformPoint(plane.center).y;
            if (headY - y < 0.7f) continue;                        // a table, not the floor
            float area = plane.extents.x * plane.extents.y * 4f;
            if (area < 0.25f) continue;
            if (y < best) best = y;
        }
        if (best < float.MaxValue) FloorY = FloorY.HasValue ? Mathf.Min(FloorY.Value + 0.02f, best) : best;
    }

    void GrabFrame()
    {
        double t0 = Time.realtimeSinceStartupAsDouble;
        if (!cameraManager || !cameraManager.TryAcquireLatestCpuImage(out XRCpuImage image)) return;
        using (image)
        {
            long ts = (long)(image.timestamp * 1000.0);
            if (ts <= frame.timestampMs && frame.timestampMs != 0) return;
            float ageMs = HandLatency.CameraAgeMs(image.timestamp);

            // Shrink to about 320 pixels wide: plenty for hands, quick to send.
            int div = Mathf.Max(1, image.width / 320);
            var p = new XRCpuImage.ConversionParams(image, TextureFormat.RGBA32, XRCpuImage.Transformation.None);
            p.outputDimensions = new Vector2Int(image.width / div, image.height / div);
            int size = image.GetConvertedDataSize(p);
            if (!buffer.IsCreated || buffer.Length != size)
            {
                if (buffer.IsCreated) buffer.Dispose();
                buffer = new NativeArray<byte>(size, Allocator.Persistent);
            }
            image.Convert(p, buffer);

            var f = new Frame { width = p.outputDimensions.x, height = p.outputDimensions.y, timestampMs = ts, grabTime = t0, cameraAgeMs = ageMs };
            f.rgba = frame.rgba != null && frame.rgba.Length == size ? frame.rgba : new byte[size];
            buffer.CopyTo(f.rgba);
            f.grabMs = (float)((Time.realtimeSinceStartupAsDouble - t0) * 1000.0);
            var head = TrackedHead.Instance;
            f.camPos = head ? head.RawArPosition : Vector3.zero;
            f.camRot = head ? head.RawArRotation : Quaternion.identity;
            if (cameraManager.TryGetIntrinsics(out XRCameraIntrinsics k) && k.resolution.x > 0)
            {
                float s = f.width / (float)k.resolution.x;
                f.focal = k.focalLength * s;
                f.principal = k.principalPoint * s;
            }
            else
            {
                f.focal = new Vector2(f.width * 0.8f, f.width * 0.8f);
                f.principal = new Vector2(f.width * 0.5f, f.height * 0.5f);
            }
            frame = f;

            if (texWanted)
            {
                if (!camTex || camTex.width != f.width || camTex.height != f.height)
                    camTex = new Texture2D(f.width, f.height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                camTex.LoadRawTextureData(buffer);
                camTex.Apply(false);
            }
            FramesGrabbed++;
            FrameReady?.Invoke(f);
        }
    }
#endif

    /// <summary>The latest camera frame (for the camera view's size and position).</summary>
    public Frame Latest => frame;
}

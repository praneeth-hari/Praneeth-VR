using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Finds your real hands in the phone's camera picture (Google MediaPipe, running on the phone)
/// and turns them into 21 3D joints per hand, placed in the room where your real hands are.
/// </summary>
public class HandTracking : MonoBehaviour
{
    public static HandTracking Instance { get; private set; }

    public class Hand
    {
        public bool isRight;
        public bool visible;
        public float lastSeen = -10f;
        public readonly Vector3[] joints = new Vector3[21];   // room space
        public bool pinching;
        public Vector3 pinchPoint;
        public Vector3 palmNormal;   // points out of the palm
        public Vector3 palmCenter;
        public Quaternion rotation = Quaternion.identity; // forward = towards the fingers, up = back of the hand
        public Vector3 Tip(int finger) => joints[4 + finger * 4]; // 0 thumb, 1 index, 2 middle, 3 ring, 4 pinky
        internal readonly Vector3[] target = new Vector3[21];
        internal bool hasTarget;
    }

    public readonly Hand Left = new Hand { isRight = false };
    public readonly Hand Right = new Hand { isRight = true };
    public Hand[] Both => both ?? (both = new[] { Left, Right });
    Hand[] both;
    public bool Enabled = true;
    public bool SwapHands;
    /// <summary>How quickly the shown joints follow new results (per second). Higher = less lag, more jitter.</summary>
    public const float SmoothingRate = 18f;
    public string Status { get; private set; } = "Hands: starting…";
    // Counters for the on-screen check: pictures sent, answers back, hands found, hands placed in the room.
    int sent, answers, found, placed, tooFar;
    public string Stats => $"sent {sent}  answers {answers}  found {found}  placed {placed}  too far {tooFar}";

    Transform space; // the AR origin (rig): ARCore space → room
    readonly Dictionary<long, ArSystem.Frame> pending = new Dictionary<long, ArSystem.Frame>();
    readonly Queue<long> pendingOrder = new Queue<long>();
    sbyte[] sendBuf;
    long baseTs = -1;
    bool ready;
#if UNITY_ANDROID && !UNITY_EDITOR
    AndroidJavaClass bridge;
#endif

    static readonly int[,] RefBones = { { 0, 5 }, { 0, 17 }, { 5, 17 }, { 0, 9 }, { 5, 9 } };

    public void Init(Transform arSpace)
    {
        space = arSpace;
        SwapHands = PlayerPrefs.GetInt("vrroom.swapHands", 0) == 1;
    }

    void Awake() { Instance = this; }

    void Start()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            bridge = new AndroidJavaClass("com.praneeth.vrroom.HandBridge");
            AndroidJavaObject activity;
#if UNITY_2023_1_OR_NEWER
            activity = UnityEngine.Android.AndroidApplication.currentActivity;
#else
            activity = new AndroidJavaClass("com.unity3d.player.UnityPlayer").GetStatic<AndroidJavaObject>("currentActivity");
#endif
            bridge.CallStatic("startInit", activity, "hand_landmarker.task");
            Status = "Hands: loading…";
            loading = true;
        }
        catch (System.Exception e)
        {
            Status = "Hands: plugin missing (" + e.Message + ")";
            Debug.LogWarning("VR Room: " + Status);
        }
#else
        Status = "Hands: only on the phone";
#endif
        if (ArSystem.Instance) ArSystem.Instance.FrameReady += OnFrame;
    }

    bool loading;
    float nextStateCheck;

    void CheckLoading()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!loading || bridge == null || Time.unscaledTime < nextStateCheck) return;
        nextStateCheck = Time.unscaledTime + 0.5f;
        string st;
        try { st = bridge.CallStatic<string>("state"); }
        catch (System.Exception e) { loading = false; Status = "Hands: " + e.Message; return; }
        if (st == "loading" || st == "idle") return;
        loading = false;
        ready = st == "ready";
        Status = ready ? "Hands: ready – hold them in front of the camera" : "Hands: " + st;
        DebugOverlay.Step(Status);
#endif
    }

    void OnDestroy()
    {
        if (ArSystem.Instance) ArSystem.Instance.FrameReady -= OnFrame;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (bridge != null) { try { bridge.CallStatic("close"); } catch (System.Exception) { } }
#endif
    }

    void OnFrame(ArSystem.Frame f)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!ready || !Enabled) return;
        if (sendBuf == null || sendBuf.Length != f.rgba.Length) sendBuf = new sbyte[f.rgba.Length];
        System.Buffer.BlockCopy(f.rgba, 0, sendBuf, 0, f.rgba.Length);
        // Timestamps relative to the first frame, so they still fit exactly in the float the answer comes back in.
        if (baseTs < 0) baseTs = f.timestampMs - 1;
        long ts = f.timestampMs - baseTs;
        bool accepted = bridge.CallStatic<bool>("submit", sendBuf, f.width, f.height, ts);
        if (!accepted) { HandLatency.Busy(); return; }
        sent++;
        // Keep a copy of the frame's pose and lens data for when the answer comes back.
        var keep = new ArSystem.Frame { width = f.width, height = f.height, timestampMs = ts, camPos = f.camPos, camRot = f.camRot, focal = f.focal, principal = f.principal,
                                     grabTime = f.grabTime, grabMs = f.grabMs, cameraAgeMs = f.cameraAgeMs, submitTime = Time.realtimeSinceStartupAsDouble };
        pending[ts] = keep;
        pendingOrder.Enqueue(ts);
        while (pendingOrder.Count > 12) pending.Remove(pendingOrder.Dequeue());
#endif
    }

    void Update()
    {
        CheckLoading();
        HandLatency.Tick(Time.realtimeSinceStartupAsDouble);
#if UNITY_ANDROID && !UNITY_EDITOR
        if (ready && Enabled)
        {
            float[] res = bridge.CallStatic<float[]>("poll");
            if (res != null && res.Length >= 2) Apply(res);
        }
#endif
        float now = Time.time;
        foreach (var h in Both)
        {
            if (!Enabled || now - h.lastSeen > 0.35f) { h.visible = false; h.hasTarget = false; h.pinching = false; continue; }
            if (!h.hasTarget) continue;
            // Smooth the joints: quick when moving fast, steady when still.
            float k = Mathf.Clamp01(Time.deltaTime * SmoothingRate);
            for (int i = 0; i < 21; i++) h.joints[i] = h.visible ? Vector3.Lerp(h.joints[i], h.target[i], k) : h.target[i];
            h.visible = true;
            Derive(h);
        }
    }

    // res = [timestampMs, handCount, then per hand: isRightLabel, score, 21×(x,y,z) image, 21×(x,y,z) world]
    void Apply(float[] res)
    {
        long ts = (long)Mathf.Round(res[0]);
        int count = (int)res[1];
        answers++;
        found += count;
        if (!pending.TryGetValue(ts, out var f)) return;
        HandLatency.Result(f, count, Time.realtimeSinceStartupAsDouble);
        const int stride = 2 + 63 + 63;
        bool gotL = false, gotR = false;
        for (int hI = 0; hI < count && 2 + (hI + 1) * stride <= res.Length; hI++)
        {
            int o = 2 + hI * stride;
            // MediaPipe expects a mirrored selfie picture; the back camera isn't mirrored, so its left/right are swapped.
            bool isRight = res[o] < 0.5f;
            if (SwapHands) isRight = !isRight;
            if (isRight ? gotR : gotL) isRight = !isRight;
            if (isRight) gotR = true; else gotL = true;
            var h = isRight ? Right : Left;
            Place(res, o + 2, o + 2 + 63, f, h);
        }
    }

    void Place(float[] res, int img, int world, ArSystem.Frame f, Hand h)
    {
        // How far away is the hand? Compare its real size (metres) with its size in the picture (pixels).
        float depth = float.MaxValue;
        for (int b = 0; b < RefBones.GetLength(0); b++)
        {
            int a = RefBones[b, 0], c = RefBones[b, 1];
            Vector3 wa = W(res, world, a), wc = W(res, world, c);
            float real = (wa - wc).magnitude;
            Vector2 pa = P(res, img, a, f), pc = P(res, img, c, f);
            float px = (pa - pc).magnitude;
            if (px < 2f || real < 0.01f) continue;
            depth = Mathf.Min(depth, f.focal.x * real / px);
        }
        if (depth == float.MaxValue || depth > 1.5f) { tooFar++; return; }
        placed++;
        depth = Mathf.Max(depth, 0.12f);

        // Wrist position in front of the camera, then every joint relative to the wrist.
        Vector2 pw = P(res, img, 0, f);
        Vector3 wristCam = new Vector3((pw.x - f.principal.x) / f.focal.x, -(pw.y - f.principal.y) / f.focal.y, 1f) * depth;
        Vector3 w0 = W(res, world, 0);
        for (int i = 0; i < 21; i++)
        {
            Vector3 camLocal = wristCam + (W(res, world, i) - w0);
            Vector3 ar = f.camPos + f.camRot * camLocal;
            h.target[i] = space ? space.TransformPoint(ar) : ar;
        }
        if (!h.visible) for (int i = 0; i < 21; i++) h.joints[i] = h.target[i];
        h.hasTarget = true;
        h.lastSeen = Time.time;
        HandLatency.Sample(h.isRight, h.target[0], f.grabTime);
    }

    // Picture landmarks are 0..1 across the picture, y downwards.
    static Vector2 P(float[] r, int o, int i, ArSystem.Frame f) => new Vector2(r[o + i * 3] * f.width, r[o + i * 3 + 1] * f.height);
    // World landmarks are in metres with y down; Unity's camera has y up.
    static Vector3 W(float[] r, int o, int i) => new Vector3(r[o + i * 3], -r[o + i * 3 + 1], r[o + i * 3 + 2]);

    static void Derive(Hand h)
    {
        var j = h.joints;
        Vector3 along = (j[9] - j[0]).normalized;
        Vector3 back = Vector3.Cross(j[5] - j[0], j[17] - j[0]).normalized * (h.isRight ? 1f : -1f);
        h.palmNormal = -back;
        h.palmCenter = (j[0] + j[5] + j[9] + j[13] + j[17]) / 5f;
        if (along.sqrMagnitude > 0f && back.sqrMagnitude > 0f) h.rotation = Quaternion.LookRotation(along, back);
        float gap = (j[4] - j[8]).magnitude;
        float handSize = Mathf.Max(0.05f, (j[0] - j[9]).magnitude);
        // Pinch with a little hysteresis so it doesn't flicker.
        h.pinching = h.pinching ? gap < handSize * 0.55f : gap < handSize * 0.35f;
        h.pinchPoint = (j[4] + j[8]) * 0.5f;
    }

    // ---------- Editor test hands ----------
    /// <summary>Lets the Editor fake a hand (for testing without a phone).</summary>
    public void SetFake(Hand h, Vector3[] joints)
    {
        for (int i = 0; i < 21; i++) h.target[i] = joints[i];
        if (!h.visible) for (int i = 0; i < 21; i++) h.joints[i] = joints[i];
        h.hasTarget = true;
        h.lastSeen = Time.time;
    }
}

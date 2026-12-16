using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shows startup progress and any errors right on the phone screen, so a black screen can be explained
/// without a computer. It starts before the scene loads, so it works even if building the room fails.
/// Errors stay on screen; the normal status text hides after 20 seconds. Tap with 3 fingers to show or hide.
/// If no camera is drawing after a few seconds, it adds a plain fallback camera.
/// </summary>
public class DebugOverlay : MonoBehaviour
{
    static DebugOverlay instance;
    static readonly List<string> errors = new List<string>();
    static readonly List<string> steps = new List<string>();
    static readonly object gate = new object();

    bool visible = true;
    bool fallbackMade;
    GUIStyle style;
    float shownUntil = 20f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if (instance) return;
        var go = new GameObject("Debug overlay");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<DebugOverlay>();
        Application.logMessageReceivedThreaded += OnLog;
        Step("App started");
    }

    /// <summary>Record a startup step (shown on screen).</summary>
    public static void Step(string s)
    {
        lock (gate)
        {
            steps.Add($"{Time.realtimeSinceStartup:0.0}s  {s}");
            if (steps.Count > 8) steps.RemoveAt(0);
        }
    }

    static void OnLog(string msg, string stack, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        string first = string.IsNullOrEmpty(stack) ? "" : stack.Split('\n')[0];
        lock (gate)
        {
            errors.Add($"{msg}\n   at {first}");
            if (errors.Count > 5) errors.RemoveAt(0);
        }
    }

    void Update()
    {
        if (ThreeFingerTap())
        {
            visible = !visible;
            shownUntil = float.MaxValue;
        }

        // Nothing drawing at all? Add a plain camera so at least something shows.
        if (!fallbackMade && Time.realtimeSinceStartup > 6f && !AnyCameraDrawing())
        {
            fallbackMade = true;
            var go = new GameObject("Fallback camera");
            var c = go.AddComponent<Camera>();
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0.25f, 0.05f, 0.05f);
            c.depth = 100;
            go.transform.position = new Vector3(0f, 1.6f, -2.5f);
            Step("No camera was drawing - added fallback camera");
        }
    }

    int lastTouches;
    bool ThreeFingerTap()
    {
        int n = 0;
#if VRROOM_INPUTSYSTEM
        var ts = UnityEngine.InputSystem.Touchscreen.current;
        if (ts != null)
            foreach (var t in ts.touches)
                if (t.press.isPressed) n++;
#endif
        bool tap = n >= 3 && lastTouches < 3;
        lastTouches = n;
        return tap;
    }

    static bool AnyCameraDrawing()
    {
        foreach (var c in Camera.allCameras)
            if (c.isActiveAndEnabled && c.targetTexture == null && (c.cullingMask != 0 || c.clearFlags != CameraClearFlags.Nothing))
                return true;
        return false;
    }

    void OnGUI()
    {
        bool hasErrors;
        lock (gate) hasErrors = errors.Count > 0;
        if (!visible || (!hasErrors && Time.realtimeSinceStartup > shownUntil)) return;

        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(14, Screen.height / 45), wordWrap = true };
            style.normal.textColor = Color.white;
        }

        var sb = new System.Text.StringBuilder();
        sb.Append("VR Room  ").Append(Application.version).Append("   cams: ").Append(Camera.allCamerasCount)
          .Append("   fps: ").Append(Mathf.RoundToInt(1f / Mathf.Max(0.001f, Time.smoothDeltaTime))).Append('\n');
        if (ArSystem.Instance) sb.Append("AR: ").Append(ArSystem.Instance.Status).Append("   camera frames: ").Append(ArSystem.Instance.FramesGrabbed).Append('\n');
        if (HandTracking.Instance)
        {
            var ht = HandTracking.Instance;
            sb.Append(ht.Status).Append('\n').Append("Hands: ").Append(ht.Stats)
              .Append("   L ").Append(ht.Left.visible ? "seen" : "-").Append("  R ").Append(ht.Right.visible ? "seen" : "-").Append('\n');
            if (HandLatency.HasData) sb.Append(HandLatency.Summary(HandTracking.SmoothingRate)).Append('\n');
        }
        lock (gate)
        {
            foreach (var s in steps) sb.Append(s).Append('\n');
            if (errors.Count > 0)
            {
                sb.Append("\nERRORS (send a photo of this):\n");
                foreach (var e in errors) sb.Append(e).Append('\n');
            }
        }
        string text = sb.ToString();

        // Draw on both halves so it can be read in the headset too.
        float w = Screen.width * 0.5f - 40f, h = Screen.height - 40f;
        for (int i = 0; i < 2; i++)
        {
            var r = new Rect(20f + i * Screen.width * 0.5f, 20f, w, h);
            GUI.color = new Color(0f, 0f, 0f, 0.65f);
            GUI.DrawTexture(new Rect(r.x - 6f, r.y - 6f, w + 12f, style.CalcHeight(new GUIContent(text), w) + 12f), Texture2D.whiteTexture);
            GUI.color = hasErrors ? new Color(1f, 0.75f, 0.7f) : Color.white;
            GUI.Label(r, text, style);
        }
        GUI.color = Color.white;
    }
}

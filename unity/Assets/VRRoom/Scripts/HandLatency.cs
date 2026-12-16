using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Measures hand tracking on the phone and shows the numbers on the debug overlay:
/// how old each camera picture is, how long conversion and MediaPipe take, how many results arrive per second,
/// and a swing test (how many samples a fast hand movement gets, and how often the hand is lost mid-swing).
/// Only measures; it changes nothing about how hands are tracked.
/// </summary>
public static class HandLatency
{
    const int Window = 90;
    static readonly List<float> age = new List<float>(), convert = new List<float>(), infer = new List<float>(), total = new List<float>();
    static readonly Queue<double> answerTimes = new Queue<double>();
    static readonly Queue<bool> detections = new Queue<bool>();
    static int busy, ageUnknown;

    // Swing test, per hand (0 left, 1 right).
    class Track { public Vector3 pos; public double t = -1; public bool inSwing; public int samples; public float peak; }
    static readonly Track[] tracks = { new Track(), new Track() };
    static int swings, swingSamples, lostMidSwing, jumps;
    static float peakSpeed;
    const float SwingStart = 1.5f, SwingEnd = 0.8f, LostAfter = 0.15f, Impossible = 30f;

    public static bool HasData => answerTimes.Count > 0 || swings > 0;

#if UNITY_ANDROID && !UNITY_EDITOR
    static AndroidJavaClass clock;
#endif

    /// <summary>Age of a camera picture in ms (camera timestamp vs. the phone's boot clock), or -1 if the clocks don't match.</summary>
    public static float CameraAgeMs(double imageTimestampSeconds)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            if (clock == null) clock = new AndroidJavaClass("android.os.SystemClock");
            double now = clock.CallStatic<long>("elapsedRealtimeNanos") / 1e9;
            float ms = (float)((now - imageTimestampSeconds) * 1000.0);
            if (ms >= 0f && ms < 1000f) return ms;
        }
        catch (System.Exception) { }
#endif
        ageUnknown++;
        return -1f;
    }

    /// <summary>A picture was offered while MediaPipe was still busy with the previous one.</summary>
    public static void Busy() => busy++;

    /// <summary>A MediaPipe answer arrived for a picture grabbed at f.grabTime and submitted at f.submitTime.</summary>
    public static void Result(ArSystem.Frame f, int hands, double now)
    {
        answerTimes.Enqueue(now);
        while (answerTimes.Count > 0 && now - answerTimes.Peek() > 3.0) answerTimes.Dequeue();
        detections.Enqueue(hands > 0);
        while (detections.Count > 60) detections.Dequeue();
        if (f.grabTime <= 0) return;
        Add(convert, f.grabMs);
        Add(infer, (float)((now - f.submitTime) * 1000.0));
        if (f.cameraAgeMs >= 0f) Add(age, f.cameraAgeMs);
        Add(total, Mathf.Max(0f, f.cameraAgeMs) + (float)((now - f.grabTime) * 1000.0));
    }

    /// <summary>A hand was placed in the room: raw wrist position (no smoothing) at the time its picture was grabbed.</summary>
    public static void Sample(bool isRight, Vector3 wrist, double grabTime)
    {
        var k = tracks[isRight ? 1 : 0];
        if (k.t > 0 && grabTime > k.t && grabTime - k.t < 0.25)
        {
            float v = (wrist - k.pos).magnitude / (float)(grabTime - k.t);
            if (v > Impossible) jumps++; // a depth guess jumped, not a real movement
            else
            {
                if (!k.inSwing && v > SwingStart) { k.inSwing = true; k.samples = 1; k.peak = v; swings++; }
                else if (k.inSwing && v > SwingEnd) { k.samples++; k.peak = Mathf.Max(k.peak, v); }
                else if (k.inSwing) EndSwing(k);
                peakSpeed = Mathf.Max(peakSpeed, v);
            }
        }
        k.pos = wrist;
        k.t = grabTime;
    }

    /// <summary>Call every frame: notices a hand that vanished in the middle of a swing.</summary>
    public static void Tick(double now)
    {
        foreach (var k in tracks)
            if (k.inSwing && now - k.t > LostAfter) { lostMidSwing++; EndSwing(k); }
    }

    static void EndSwing(Track k)
    {
        k.inSwing = false;
        swingSamples += k.samples;
    }

    /// <summary>Clears every number (start a fresh test).</summary>
    public static void Reset()
    {
        age.Clear(); convert.Clear(); infer.Clear(); total.Clear(); answerTimes.Clear(); detections.Clear();
        busy = ageUnknown = swings = swingSamples = lostMidSwing = jumps = 0;
        peakSpeed = 0f;
        foreach (var k in tracks) { k.t = -1; k.inSwing = false; }
    }

    public static string Summary(float smoothingRate)
    {
        float rate = answerTimes.Count > 1 ? (answerTimes.Count - 1) / (float)(System.Linq.Enumerable.Last(answerTimes) - answerTimes.Peek()) : 0f;
        int seen = 0;
        foreach (bool d in detections) if (d) seen++;
        string ageText = age.Count > 0 ? $"{Median(age):0}" : (ageUnknown > 0 ? "?" : "-");
        var sb = new System.Text.StringBuilder();
        sb.Append($"Delay ms: camera {ageText}  convert {Median(convert):0}  MediaPipe {Median(infer):0}  total {Median(total):0} (worst 10%: {P90(total):0})")
          .Append($" + smoothing ~{1000f / smoothingRate:0}\n");
        sb.Append($"Results {rate:0.0}/s   hand found {(detections.Count > 0 ? 100 * seen / detections.Count : 0)}%   skipped (busy) {busy}\n");
        float perSwing = swings > 0 ? swingSamples / (float)swings : 0f;
        sb.Append($"Swing test: swings {swings}  samples/swing {perSwing:0.0}  lost mid-swing {lostMidSwing}  fastest {peakSpeed:0.0} m/s  jumps {jumps}");
        return sb.ToString();
    }

    static void Add(List<float> l, float v) { l.Add(v); if (l.Count > Window) l.RemoveAt(0); }
    static float Median(List<float> l) => Pick(l, 0.5f);
    static float P90(List<float> l) => Pick(l, 0.9f);
    static float Pick(List<float> l, float q)
    {
        if (l.Count == 0) return 0f;
        var s = new List<float>(l);
        s.Sort();
        return s[Mathf.Clamp(Mathf.RoundToInt(q * (s.Count - 1)), 0, s.Count - 1)];
    }
}

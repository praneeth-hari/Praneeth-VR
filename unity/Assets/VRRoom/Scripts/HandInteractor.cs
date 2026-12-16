using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// What one real hand can do in the room:
///  • press things with the index fingertip (switches, lamp, fire, radio, door, window, menu buttons)
///  • pinch to pick something up, let go while moving to throw it
///  • pinch the window handle and pull to slide it open
///  • stroke the cat with your palm
/// </summary>
public class HandInteractor : MonoBehaviour
{
    [System.NonSerialized] public HandTracking.Hand hand;

    readonly Collider[] hits = new Collider[16];
    readonly Dictionary<IPokeable, float> touching = new Dictionary<IPokeable, float>();
    readonly List<IPokeable> stillTouching = new List<IPokeable>();
    Grabbable held;
    IDraggable dragging;
    Vector3 heldPosOffset;
    Quaternion heldRotOffset;
    bool wasPinching;
    readonly Vector3[] histPos = new Vector3[6];
    readonly Quaternion[] histRot = new Quaternion[6];
    readonly float[] histTime = new float[6];
    int hist;
    Vector3 lastPalm;
    bool hadPalm;

    void Update()
    {
        if (hand == null) return;
        if (!hand.visible)
        {
            if (held) ReleaseHeld();
            if (dragging != null) { dragging.EndDrag(); dragging = null; }
            touching.Clear();
            wasPinching = false;
            hadPalm = false;
            return;
        }

        Poke();
        Pet();
        Grab();
    }

    void Poke()
    {
        stillTouching.Clear();
        if (!hand.pinching)
        {
            int n = Physics.OverlapSphereNonAlloc(hand.Tip(1), 0.016f, hits, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var p = hits[i].GetComponentInParent<IPokeable>();
                if (p == null || stillTouching.Contains(p)) continue;
                stillTouching.Add(p);
                if (!touching.ContainsKey(p))
                {
                    p.OnPoke(hand.Tip(1));
                    touching[p] = Time.time;
                }
            }
        }
        // Forget things the finger has left (after a short moment, so a shaky finger doesn't press twice).
        var gone = new List<IPokeable>();
        foreach (var kv in touching) if (!stillTouching.Contains(kv.Key) && Time.time - kv.Value > 0.35f) gone.Add(kv.Key);
        foreach (var g in gone) touching.Remove(g);
        foreach (var s in stillTouching) touching[s] = Time.time;
    }

    void Pet()
    {
        Vector3 palm = hand.palmCenter;
        float speed = hadPalm ? (palm - lastPalm).magnitude / Mathf.Max(Time.deltaTime, 0.001f) : 0f;
        lastPalm = palm;
        hadPalm = true;
        int n = Physics.OverlapSphereNonAlloc(palm - hand.palmNormal * 0.02f, 0.06f, hits, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < n; i++)
        {
            var p = hits[i].GetComponentInParent<IPettable>();
            if (p != null) { p.OnPet(palm, speed); break; }
        }
    }

    void Grab()
    {
        bool pinch = hand.pinching;
        Vector3 point = hand.pinchPoint;
        Quaternion rot = hand.rotation;

        if (pinch && !wasPinching)
        {
            // Find the closest thing within reach of the pinch.
            int n = Physics.OverlapSphereNonAlloc(point, 0.07f, hits, ~0, QueryTriggerInteraction.Collide);
            float best = float.MaxValue;
            Grabbable bestG = null;
            IDraggable bestD = null;
            for (int i = 0; i < n; i++)
            {
                float d = (hits[i].ClosestPoint(point) - point).sqrMagnitude;
                if (d >= best) continue;
                var g = hits[i].GetComponentInParent<Grabbable>();
                var dr = hits[i].GetComponentInParent<IDraggable>();
                if (g != null && !g.IsHeld) { best = d; bestG = g; bestD = null; }
                else if (dr != null) { best = d; bestD = dr; bestG = null; }
            }
            if (bestG)
            {
                held = bestG;
                held.Grab();
                heldPosOffset = Quaternion.Inverse(rot) * (held.transform.position - point);
                heldRotOffset = Quaternion.Inverse(rot) * held.transform.rotation;
                hist = 0;
            }
            else if (bestD != null)
            {
                dragging = bestD;
                dragging.BeginDrag(point);
            }
        }
        else if (!pinch && wasPinching)
        {
            if (held) ReleaseHeld();
            if (dragging != null) { dragging.EndDrag(); dragging = null; }
        }

        if (held)
        {
            Vector3 pos = point + rot * heldPosOffset;
            Quaternion r = rot * heldRotOffset;
            held.MoveHeld(pos, r);
            int k = hist % histPos.Length;
            histPos[k] = pos; histRot[k] = r; histTime[k] = Time.time;
            hist++;
        }
        if (dragging != null) dragging.Drag(point);
        wasPinching = pinch;
    }

    void ReleaseHeld()
    {
        Vector3 v = Vector3.zero, w = Vector3.zero;
        int count = Mathf.Min(hist, histPos.Length);
        if (count >= 2)
        {
            int newest = (hist - 1) % histPos.Length, oldest = (hist - count) % histPos.Length;
            float dt = histTime[newest] - histTime[oldest];
            if (dt > 0.001f)
            {
                v = (histPos[newest] - histPos[oldest]) / dt;
                (histRot[newest] * Quaternion.Inverse(histRot[oldest])).ToAngleAxis(out float ang, out Vector3 axis);
                if (ang > 180f) ang -= 360f;
                if (!float.IsNaN(axis.x)) w = axis * (ang * Mathf.Deg2Rad / dt);
            }
        }
        held.Release(Vector3.ClampMagnitude(v, 12f), Vector3.ClampMagnitude(w, 25f));
        held = null;
    }
}

using UnityEngine;

/// <summary>
/// An object you can pick up by pinching (thumb and index finger together) and throw by letting go while moving.
/// It thumps when it hits something and comes back to its place if it falls out of the room.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Grabbable : MonoBehaviour, IGazeTarget
{
    public static readonly System.Collections.Generic.List<Grabbable> All = new System.Collections.Generic.List<Grabbable>();
    public bool IsHeld { get; private set; }
    Rigidbody rb;
    Vector3 homePos;
    Quaternion homeRot;
    float lastSound;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        homePos = transform.position;
        homeRot = transform.rotation;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    public void Grab()
    {
        IsHeld = true;
        rb.isKinematic = true;
    }

    public void MoveHeld(Vector3 pos, Quaternion rot)
    {
        rb.MovePosition(pos);
        rb.MoveRotation(rot);
    }

    public void Release(Vector3 velocity, Vector3 angular)
    {
        IsHeld = false;
        rb.isKinematic = false;
        SetVelocity(velocity * 1.15f);       // a little boost: throwing in VR feels weak otherwise
        rb.angularVelocity = angular;
    }

    void SetVelocity(Vector3 v)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }

    /// <summary>Makes the current spot the one it goes back to (e.g. after being placed on the sofa).</summary>
    public void SetHome()
    {
        homePos = transform.position;
        homeRot = transform.rotation;
    }

    public void ResetHome()
    {
        IsHeld = false;
        rb.isKinematic = false;
        rb.position = homePos;
        rb.rotation = homeRot;
        transform.SetPositionAndRotation(homePos, homeRot);
        SetVelocity(Vector3.zero);
        rb.angularVelocity = Vector3.zero;
    }

    void Update()
    {
        // Thrown out of the window or through the floor: put it back.
        var p = transform.position;
        if (!IsHeld && (p.y < -1.5f || Mathf.Abs(p.x) > 12f || Mathf.Abs(p.z) > 14f)) ResetHome();
    }

    void OnCollisionEnter(Collision c)
    {
        float v = c.relativeVelocity.magnitude;
        if (v < 0.6f || Time.time - lastSound < 0.12f) return;
        lastSound = Time.time;
        ProceduralAudio.PlayAt(ProceduralAudio.Thump(), c.GetContact(0).point, Mathf.Clamp01(v / 5f) * 0.8f, Random.Range(0.85f, 1.3f) * Mathf.Clamp(0.25f / Mathf.Max(0.05f, rb.mass), 0.7f, 1.6f));
    }

    // Look at it and tap to give it a little hop (works without hands too).
    public void OnGazeEnter() { }
    public void OnGazeExit() { }
    public void OnGazeClick()
    {
        if (IsHeld) return;
        SetVelocity(Vector3.up * 2.5f + Random.insideUnitSphere * 0.5f);
        rb.angularVelocity = Random.insideUnitSphere * 5f;
    }
}

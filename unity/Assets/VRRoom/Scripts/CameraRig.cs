using UnityEngine;

/// <summary>The player's body. Teleport pads move it smoothly to a new spot on the floor.</summary>
public class CameraRig : MonoBehaviour
{
    public float moveSeconds = 0.6f;
    Vector3 from, to;
    float t = 1f;

    public void MoveTo(Vector3 floorPoint)
    {
        from = transform.position;
        to = new Vector3(floorPoint.x, transform.position.y, floorPoint.z);
        t = 0f;
    }

    void Update()
    {
        if (t >= 1f) return;
        t = Mathf.Min(1f, t + Time.deltaTime / moveSeconds);
        float e = t * t * (3f - 2f * t); // smooth start and stop
        transform.position = Vector3.Lerp(from, to, e);
    }
}

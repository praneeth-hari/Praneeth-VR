using UnityEngine;

/// <summary>
/// The white dot in the middle of your view. Look at something for a moment (it shrinks and turns orange),
/// or press the headset button / tap the screen, to click it.
/// </summary>
public class GazePointer : MonoBehaviour
{
    public float fuseSeconds = 1.2f;
    public float maxDistance = 20f;
    /// <summary>When your hands do the work, looking only "clicks" floor circles and menu buttons (tapping still clicks anything).</summary>
    public bool fuseOnlyPadsAndMenu;

    Transform dot;
    Material dotMat;
    IGazeTarget current;
    float timer;
    bool fired;
    static readonly Color Idle = Color.white, Active = new Color(1f, 0.54f, 0.24f);

    void Start()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Gaze dot";
        Destroy(go.GetComponent<Collider>());
        dot = go.transform;
        dot.SetParent(transform, false);
        var r = go.GetComponent<Renderer>();
        dotMat = RoomMaterials.Glow(Idle);
        r.sharedMaterial = dotMat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    void Update()
    {
        IGazeTarget target = null;
        float dist = 2.5f;
        if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, maxDistance, ~0, QueryTriggerInteraction.Collide))
        {
            dist = hit.distance;
            target = hit.collider.GetComponentInParent<IGazeTarget>();
        }

        if (!ReferenceEquals(target, current))
        {
            current?.OnGazeExit();
            current = target;
            current?.OnGazeEnter();
            timer = 0f;
            fired = false;
        }

        if (current != null)
        {
            bool fuse = !fuseOnlyPadsAndMenu || current is TeleportPad || current is MenuButton;
            if (!fired && fuse) timer += Time.deltaTime;
            if ((!fired && fuse && timer >= fuseSeconds) || VRInput.ClickPressed)
            {
                fired = true;
                current.OnGazeClick();
            }
        }

        // Keep the dot just in front of whatever you look at, at a constant on-screen size.
        float d = Mathf.Clamp(dist - 0.05f, 0.3f, 6f);
        float progress = current != null && !fired ? Mathf.Clamp01(timer / fuseSeconds) : 0f;
        float size = 0.011f * d * (current != null ? 1.8f - progress * 1.1f : 1f);
        dot.localPosition = new Vector3(0f, 0f, d);
        dot.localScale = Vector3.one * size;
        dotMat.color = current != null ? Active : Idle;
    }
}

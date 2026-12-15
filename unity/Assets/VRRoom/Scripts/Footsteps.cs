using UnityEngine;

/// <summary>Plays a footstep on the wooden floor (softer on the rug) for every step you really take.</summary>
public class Footsteps : MonoBehaviour
{
    public Transform rig;
    public float stride = 0.55f;
    /// <summary>Rug centre and half-size (an oval) – steps there sound soft.</summary>
    public Vector3 rugCenter = new Vector3(-1f, 0f, 0.4f);
    public Vector2 rugHalf = new Vector2(1.9f, 1.52f);

    Vector3 lastLocal;
    float travelled;
    int step;
    bool init;
    AudioSource src;

    void Start()
    {
        src = ProceduralAudio.Source(gameObject, false, 0.5f, false);
    }

    void Update()
    {
        if (!rig) return;
        // Measure real movement in the rig's space, so teleports don't count as steps.
        Vector3 local = rig.InverseTransformPoint(transform.position);
        local.y = 0f;
        if (!init) { lastLocal = local; init = true; return; }
        float moved = (local - lastLocal).magnitude;
        lastLocal = local;
        float speed = moved / Mathf.Max(Time.deltaTime, 0.001f);
        if (moved > 0.5f) return;                      // tracking jump, not a step
        if (speed < 0.15f) { travelled = Mathf.Max(0f, travelled - Time.deltaTime * 0.3f); return; }
        if (PlaySpace.Instance && PlaySpace.Instance.IsSitting) return;
        travelled += moved;
        if (travelled < stride) return;
        travelled = 0f;
        Vector3 p = transform.position;
        Vector2 r = new Vector2((p.x - rugCenter.x) / rugHalf.x, (p.z - rugCenter.z) / rugHalf.y);
        bool soft = r.sqrMagnitude < 1f;
        src.pitch = Random.Range(0.9f, 1.1f);
        src.PlayOneShot(ProceduralAudio.Footstep(step++ % 4, soft), soft ? 0.6f : 0.9f);
    }
}

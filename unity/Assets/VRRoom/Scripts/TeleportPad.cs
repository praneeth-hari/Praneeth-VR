using UnityEngine;

/// <summary>A glowing circle on the floor. Look at it to walk there.</summary>
public class TeleportPad : MonoBehaviour, IGazeTarget
{
    public CameraRig rig;
    Renderer rend;
    Collider col;
    Material mat;
    bool gazed;
    float phase;
    static readonly Color Base = new Color(1f, 0.54f, 0.24f);

    void Awake()
    {
        rend = GetComponent<Renderer>();
        col = GetComponent<Collider>();
        mat = rend.material;
        phase = Random.value * 6f;
    }

    void Update()
    {
        float pulse = 0.55f + 0.45f * Mathf.Sin(Time.time * 3.5f + phase);
        mat.color = Color.Lerp(Base * 0.45f, Base, gazed ? 1f : pulse);
    }

    public void SetAvailable(bool on)
    {
        rend.enabled = on;
        col.enabled = on;
    }

    public void OnGazeEnter() { gazed = true; transform.localScale = new Vector3(transform.localScale.x * 1.15f, transform.localScale.y, transform.localScale.z * 1.15f); }
    public void OnGazeExit() { gazed = false; transform.localScale = new Vector3(transform.localScale.x / 1.15f, transform.localScale.y, transform.localScale.z / 1.15f); }

    public void OnGazeClick()
    {
        foreach (var p in FindObjectsByType<TeleportPad>(FindObjectsSortMode.None)) p.SetAvailable(true);
        SetAvailable(false);
        rig.MoveTo(transform.position);
    }
}

using UnityEngine;

/// <summary>
/// The lower window panes. Pinch the handle and pull up (or touch the handle, or look and tap) to open the window:
/// you hear the birds or the rain outside more clearly and the curtains move in the breeze.
/// </summary>
public class WindowOpener : MonoBehaviour, IPokeable, IGazeTarget, IDraggable
{
    public Transform sash;          // moves up when opening
    public float openHeight = 0.95f;
    public Transform[] curtains;
    public System.Action<float> onOpenChanged; // 0 closed … 1 open
    public float Openness => open01;

    float open01, target, dragStartY, dragStartOpen;
    bool dragging;
    Vector3 sashClosed;
    Vector3[] curtainBase;
    float lastPress;

    void Start()
    {
        sashClosed = sash.localPosition;
        curtainBase = new Vector3[curtains.Length];
        for (int i = 0; i < curtains.Length; i++) curtainBase[i] = curtains[i].localEulerAngles;
    }

    public void Toggle()
    {
        if (Time.time - lastPress < 0.6f) return;
        lastPress = Time.time;
        target = target > 0.5f ? 0f : 1f;
        ProceduralAudio.PlayAt(ProceduralAudio.Creak(), transform.position, 0.4f, 1.4f);
    }

    void Update()
    {
        if (!dragging) open01 = Mathf.MoveTowards(open01, target, Time.deltaTime * 0.9f);
        sash.localPosition = sashClosed + Vector3.up * open01 * openHeight;
        onOpenChanged?.Invoke(open01);
        // Curtains sway in the breeze when the window is open.
        float t = Time.time;
        for (int i = 0; i < curtains.Length; i++)
        {
            float sway = open01 * (6f + 5f * Mathf.PerlinNoise(t * 0.7f, i * 3f)) * Mathf.Sin(t * (1.3f + i * 0.4f));
            curtains[i].localEulerAngles = curtainBase[i] + new Vector3(sway - open01 * 8f, 0f, 0f);
        }
    }

    public void OnPoke(Vector3 point) => Toggle();
    public void OnGazeEnter() { }
    public void OnGazeExit() { }
    public void OnGazeClick() => Toggle();

    public void BeginDrag(Vector3 point) { dragging = true; dragStartY = point.y; dragStartOpen = open01; }
    public void Drag(Vector3 point) { open01 = Mathf.Clamp01(dragStartOpen + (point.y - dragStartY) / openHeight); }
    public void EndDrag() { dragging = false; target = open01 > 0.5f ? 1f : 0f; if (open01 > 0.05f && open01 < 0.95f) target = open01; }
}

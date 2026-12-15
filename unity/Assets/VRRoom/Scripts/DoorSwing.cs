using UnityEngine;

/// <summary>The door: push it with your hand (or look and tap) and it swings open into the hallway, push again to close.</summary>
public class DoorSwing : MonoBehaviour, IPokeable, IGazeTarget
{
    public Transform hinge;
    public float openAngle = -100f;
    bool open;
    float angle, lastPress;

    public void Toggle()
    {
        if (Time.time - lastPress < 0.8f) return;
        lastPress = Time.time;
        open = !open;
        ProceduralAudio.PlayAt(ProceduralAudio.Creak(), transform.position, 0.6f, open ? 1f : 1.15f);
    }

    void Update()
    {
        float target = open ? openAngle : 0f;
        float before = angle;
        angle = Mathf.MoveTowards(angle, target, Time.deltaTime * 90f);
        hinge.localEulerAngles = new Vector3(0f, angle, 0f);
        if (!open && before != 0f && angle == 0f) ProceduralAudio.PlayAt(ProceduralAudio.Thump(), transform.position, 0.5f, 1.3f);
    }

    public void OnPoke(Vector3 point) => Toggle();
    public void OnGazeEnter() { }
    public void OnGazeExit() { }
    public void OnGazeClick() => Toggle();
}

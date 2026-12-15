using UnityEngine;

/// <summary>One button on the radio (power, next song, volume).</summary>
public class RadioButton : MonoBehaviour, IPokeable, IGazeTarget
{
    public enum Kind { Power, Next, VolumeUp, VolumeDown }
    public Kind kind;
    public Radio radio;
    float last;
    Vector3 rest;

    void Start() { rest = transform.localPosition; }

    public void Press()
    {
        if (Time.time - last < 0.4f) return;
        last = Time.time;
        switch (kind)
        {
            case Kind.Power: radio.Toggle(); break;
            case Kind.Next: radio.Next(); break;
            case Kind.VolumeUp: radio.Volume(0.15f); break;
            default: radio.Volume(-0.15f); break;
        }
        transform.localPosition = rest - transform.localRotation * Vector3.up * 0.004f;
        Invoke(nameof(Up), 0.15f);
    }

    void Up() => transform.localPosition = rest;

    public void OnPoke(Vector3 point) => Press();
    public void OnGazeEnter() { }
    public void OnGazeExit() { }
    public void OnGazeClick() => Press();
}

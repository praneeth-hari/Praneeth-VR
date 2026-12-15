using UnityEngine;

/// <summary>The light switch by the door: press it with your finger (or look and tap) to switch the ceiling light.</summary>
public class LightSwitch : MonoBehaviour, IPokeable, IGazeTarget
{
    public Light[] lights;
    public Renderer lampShade;
    public Color lampEmission = Color.white;
    public Transform rocker;
    public bool isOn = true;
    float[] baseIntensity;
    float lastPress;

    void Start()
    {
        baseIntensity = new float[lights.Length];
        for (int i = 0; i < lights.Length; i++) baseIntensity[i] = lights[i].intensity;
        Apply();
    }

    public void Toggle()
    {
        if (Time.time - lastPress < 0.4f) return;
        lastPress = Time.time;
        isOn = !isOn;
        Apply();
        ProceduralAudio.PlayAt(ProceduralAudio.Click(), transform.position, 0.7f, 0.8f);
    }

    void Apply()
    {
        for (int i = 0; i < lights.Length; i++) if (lights[i]) lights[i].intensity = isOn ? baseIntensity[i] : 0f;
        if (lampShade) lampShade.material.SetColor("_EmissionColor", isOn ? lampEmission : Color.black);
        if (rocker) rocker.localEulerAngles = new Vector3(isOn ? -12f : 12f, 0f, 0f);
    }

    public void OnPoke(Vector3 point) => Toggle();
    public void OnGazeEnter() { }
    public void OnGazeExit() { }
    public void OnGazeClick() => Toggle();
}

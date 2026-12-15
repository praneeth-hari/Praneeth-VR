using UnityEngine;

/// <summary>Look at it to switch a light (and its glow, flames and sound) on or off.</summary>
public class Switchable : MonoBehaviour, IGazeTarget
{
    public Light targetLight;
    public GameObject[] glowObjects;
    public Renderer emissiveRenderer;
    public Color emissionOn = Color.white;
    public AudioSource sound;
    public bool isOn = true;
    float baseIntensity;

    void Start()
    {
        if (targetLight) baseIntensity = targetLight.intensity;
        Apply();
    }

    public void OnGazeEnter() { }
    public void OnGazeExit() { }

    public void OnGazeClick()
    {
        isOn = !isOn;
        Apply();
    }

    void Apply()
    {
        if (targetLight)
        {
            var f = targetLight.GetComponent<Flicker>();
            if (f) f.enabled = isOn;
            targetLight.intensity = isOn ? baseIntensity : 0f;
        }
        if (glowObjects != null) foreach (var g in glowObjects) if (g) g.SetActive(isOn);
        if (emissiveRenderer) emissiveRenderer.material.SetColor("_EmissionColor", isOn ? emissionOn : Color.black);
        if (sound) { if (isOn && !sound.isPlaying) sound.Play(); else if (!isOn) sound.Stop(); }
    }
}

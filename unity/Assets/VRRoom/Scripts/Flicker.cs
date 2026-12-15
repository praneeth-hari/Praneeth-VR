using UnityEngine;

/// <summary>Makes a fire light (and its flame shapes) flicker.</summary>
[RequireComponent(typeof(Light))]
public class Flicker : MonoBehaviour
{
    public Transform[] flames;
    Light lt;
    float baseIntensity;
    Vector3[] baseScales;

    void Awake()
    {
        lt = GetComponent<Light>();
        baseIntensity = lt.intensity;
    }

    // Flames are assigned right after AddComponent, so read their sizes in Start.
    void Start()
    {
        if (flames != null)
        {
            baseScales = new Vector3[flames.Length];
            for (int i = 0; i < flames.Length; i++) baseScales[i] = flames[i].localScale;
        }
    }

    void Update()
    {
        float t = Time.time;
        lt.intensity = baseIntensity * (0.8f + 0.15f * Mathf.Sin(t * 12f) + 0.15f * Mathf.PerlinNoise(t * 8f, 0f));
        if (flames == null || baseScales == null) return;
        for (int i = 0; i < flames.Length; i++)
        {
            float s = 0.85f + 0.3f * Mathf.PerlinNoise(t * (3f + i), i * 10f);
            flames[i].localScale = new Vector3(baseScales[i].x, baseScales[i].y * s, baseScales[i].z);
        }
    }
}

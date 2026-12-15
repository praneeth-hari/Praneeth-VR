using UnityEngine;

/// <summary>Makes a crackling-fire sound in code (no audio file needed) and plays it in 3D from the fireplace.</summary>
[RequireComponent(typeof(AudioSource))]
public class FireSound : MonoBehaviour
{
    void Awake()
    {
        const int rate = 44100;
        int n = rate * 6;
        var data = new float[n];
        var rnd = new System.Random(7);
        float brown = 0f, lp = 0f;
        for (int i = 0; i < n; i++)
        {
            // Low rumble of the flames.
            brown = Mathf.Clamp(brown + ((float)rnd.NextDouble() * 2f - 1f) * 0.02f, -1f, 1f);
            float s = brown * 0.35f;
            // Random crackles and pops.
            if (rnd.NextDouble() < 0.00045)
            {
                int len = rnd.Next(80, 600);
                float amp = 0.25f + (float)rnd.NextDouble() * 0.55f;
                for (int j = 0; j < len && i + j < n; j++)
                    data[i + j] += ((float)rnd.NextDouble() * 2f - 1f) * amp * Mathf.Pow(1f - j / (float)len, 3f);
            }
            lp += (s - lp) * 0.08f;
            data[i] += lp;
        }
        // Fade the ends so the loop is seamless.
        int fade = rate / 10;
        for (int i = 0; i < fade; i++) { float k = i / (float)fade; data[i] *= k; data[n - 1 - i] *= k; }

        var clip = AudioClip.Create("Fire crackle", n, 1, rate, false);
        clip.SetData(data, 0);
        var src = GetComponent<AudioSource>();
        src.clip = clip;
        src.loop = true;
        src.spatialBlend = 1f;          // fully 3D: louder when you walk closer
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = 0.8f;
        src.maxDistance = 9f;
        src.volume = 0.8f;
        src.playOnAwake = false;
        src.Play();
    }
}

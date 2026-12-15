using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Every sound in the room is made in code, so no audio files are needed:
/// footsteps, clicks, thumps, the cat, rain, thunder, birds, crickets and three radio songs.
/// </summary>
public static class ProceduralAudio
{
    const int Rate = 44100;
    static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

    static AudioClip Make(string name, float[] d, int rate = Rate)
    {
        var c = AudioClip.Create(name, d.Length, 1, rate, false);
        c.SetData(d, 0);
        cache[name] = c;
        return c;
    }

    static bool Cached(string name, out AudioClip c) => cache.TryGetValue(name, out c) && c;

    static float Noise(System.Random r) => (float)r.NextDouble() * 2f - 1f;

    static void Normalize(float[] d, float peak)
    {
        float m = 0.0001f;
        foreach (var s in d) m = Mathf.Max(m, Mathf.Abs(s));
        float k = peak / m;
        for (int i = 0; i < d.Length; i++) d[i] *= k;
    }

    static void LoopFadeInPlace(ref float[] d, int fade)
    {
        for (int i = 0; i < fade; i++)
        {
            float k = i / (float)fade;
            d[i] = d[i] * k + d[d.Length - fade + i] * (1f - k);
        }
        System.Array.Resize(ref d, d.Length - fade);
    }

    // ---------- short effects ----------

    public static AudioClip Footstep(int variant, bool soft)
    {
        string key = "step" + variant + soft;
        if (Cached(key, out var c)) return c;
        var r = new System.Random(variant * 31 + (soft ? 7 : 0));
        int n = (int)(Rate * 0.16f);
        var d = new float[n];
        float lp = 0f, lp2 = 0f;
        float cut = soft ? 0.05f : 0.16f;
        float thumpF = 70f + variant * 12f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float env = Mathf.Exp(-t * (soft ? 38f : 30f)) * Mathf.Clamp01(t / 0.004f);
            lp += (Noise(r) - lp) * cut;
            lp2 += (lp - lp2) * cut;
            float thump = Mathf.Sin(2f * Mathf.PI * thumpF * t) * Mathf.Exp(-t * 45f) * (soft ? 0.5f : 0.9f);
            float creak = soft ? 0f : Mathf.Sin(2f * Mathf.PI * (380f + variant * 40f) * t) * Mathf.Exp(-t * 60f) * 0.08f;
            d[i] = (lp2 * 1.8f + thump + creak) * env;
        }
        Normalize(d, soft ? 0.45f : 0.7f);
        return Make(key, d);
    }

    public static AudioClip Click()
    {
        if (Cached("click", out var c)) return c;
        var r = new System.Random(5);
        int n = (int)(Rate * 0.05f);
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            d[i] = (Noise(r) * 0.5f + Mathf.Sin(2f * Mathf.PI * 2200f * t)) * Mathf.Exp(-t * 180f);
        }
        Normalize(d, 0.6f);
        return Make("click", d);
    }

    public static AudioClip Thump()
    {
        if (Cached("thump", out var c)) return c;
        var r = new System.Random(9);
        int n = (int)(Rate * 0.2f);
        var d = new float[n];
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            lp += (Noise(r) - lp) * 0.1f;
            d[i] = (Mathf.Sin(2f * Mathf.PI * (90f - 30f * t) * t) + lp * 1.5f) * Mathf.Exp(-t * 28f);
        }
        Normalize(d, 0.8f);
        return Make("thump", d);
    }

    public static AudioClip Whoosh()
    {
        if (Cached("whoosh", out var c)) return c;
        var r = new System.Random(2);
        int n = (int)(Rate * 0.45f);
        var d = new float[n];
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float cut = 0.02f + 0.18f * Mathf.Sin(t * Mathf.PI);
            lp += (Noise(r) - lp) * cut;
            d[i] = lp * Mathf.Sin(t * Mathf.PI);
        }
        Normalize(d, 0.35f);
        return Make("whoosh", d);
    }

    public static AudioClip Creak()
    {
        if (Cached("creak", out var c)) return c;
        var r = new System.Random(4);
        int n = (int)(Rate * 0.7f);
        var d = new float[n];
        float ph = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float f = 140f + 60f * Mathf.Sin(t * 9f) + 25f * Mathf.PerlinNoise(t * 30f, 0f);
            ph += f / Rate;
            float pulse = Mathf.Repeat(ph, 1f) < 0.08f ? 1f : 0f; // rough stick-slip squeak
            d[i] = (pulse * 0.6f + Noise(r) * 0.05f) * Mathf.Sin(Mathf.PI * t / 0.7f);
        }
        Normalize(d, 0.3f);
        return Make("creak", d);
    }

    public static AudioClip Meow(int variant)
    {
        string key = "meow" + variant;
        if (Cached(key, out var c)) return c;
        float len = 0.55f + variant * 0.12f;
        int n = (int)(Rate * len);
        var d = new float[n];
        float ph = 0f;
        float baseF = 560f + variant * 90f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            // Pitch rises then falls ("mee-ow"); the vowel opens and closes.
            float f = baseF * (1f + 0.45f * Mathf.Sin(t * Mathf.PI) - 0.25f * t);
            ph += f / Rate;
            float open = Mathf.Sin(t * Mathf.PI);
            float s = 0f;
            for (int h = 1; h <= 6; h++)
            {
                float hf = f * h;
                float formant = Mathf.Exp(-Mathf.Pow((hf - (900f + 900f * open)) / 700f, 2f)) + 0.4f * Mathf.Exp(-Mathf.Pow((hf - 2800f) / 900f, 2f));
                s += Mathf.Sin(2f * Mathf.PI * ph * h) * formant / h;
            }
            float env = Mathf.Clamp01(t / 0.08f) * Mathf.Clamp01((1f - t) / 0.25f);
            d[i] = s * env;
        }
        Normalize(d, 0.6f);
        return Make(key, d);
    }

    public static AudioClip Purr()
    {
        if (Cached("purr", out var c)) return c;
        var r = new System.Random(12);
        int n = Rate * 3;
        var d = new float[n];
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            lp += (Noise(r) - lp) * 0.03f;
            float breath = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * t / 1.5f); // in and out
            float flutter = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 26f * t);
            d[i] = (lp * 3f + 0.4f * Mathf.Sin(2f * Mathf.PI * 52f * t)) * flutter * breath;
        }
        Normalize(d, 0.5f);
        LoopFadeInPlace(ref d, Rate / 4);
        return Make("purr", d);
    }

    public static AudioClip Rain()
    {
        if (Cached("rain", out var c)) return c;
        var r = new System.Random(21);
        int n = Rate * 8;
        var d = new float[n];
        float lp = 0f, hp = 0f, prev = 0f;
        for (int i = 0; i < n; i++)
        {
            float x = Noise(r);
            lp += (x - lp) * 0.35f;
            hp = 0.97f * (hp + lp - prev);
            prev = lp;
            d[i] = hp * 0.5f;
            if (r.NextDouble() < 0.0018) // drops and drips
            {
                int len = r.Next(200, 900);
                float f = 1500f + (float)r.NextDouble() * 2500f, amp = 0.15f + (float)r.NextDouble() * 0.35f;
                for (int j = 0; j < len && i + j < n; j++)
                    d[i + j] += Mathf.Sin(2f * Mathf.PI * f * j / Rate * (1f - 0.3f * j / len)) * amp * Mathf.Exp(-j / (float)len * 5f);
            }
        }
        Normalize(d, 0.6f);
        LoopFadeInPlace(ref d, Rate / 2);
        return Make("rain", d);
    }

    public static AudioClip Thunder()
    {
        if (Cached("thunder", out var c)) return c;
        var r = new System.Random(33);
        int n = Rate * 4;
        var d = new float[n];
        float lp = 0f, lp2 = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            lp += (Noise(r) - lp) * 0.02f;
            lp2 += (lp - lp2) * 0.05f;
            float env = Mathf.Clamp01(t / 0.05f) * Mathf.Exp(-t * 1.1f) * (0.6f + 0.4f * Mathf.PerlinNoise(t * 6f, 1f));
            float crack = t < 0.25f ? Noise(r) * Mathf.Exp(-t * 18f) * 0.3f : 0f;
            d[i] = lp2 * 6f * env + crack;
        }
        Normalize(d, 0.9f);
        return Make("thunder", d);
    }

    public static AudioClip Birds()
    {
        if (Cached("birds", out var c)) return c;
        var r = new System.Random(44);
        int n = Rate * 12;
        var d = new float[n];
        float t0 = 0.3f;
        while (t0 < 11f)
        {
            int notes = r.Next(2, 7);
            float baseF = 2600f + (float)r.NextDouble() * 2200f;
            for (int k = 0; k < notes; k++)
            {
                float len = 0.05f + (float)r.NextDouble() * 0.12f;
                int s0 = (int)(t0 * Rate), sl = (int)(len * Rate);
                float f0 = baseF * (0.8f + (float)r.NextDouble() * 0.5f), f1 = f0 * (0.7f + (float)r.NextDouble() * 0.7f);
                float ph = 0f;
                for (int j = 0; j < sl && s0 + j < n; j++)
                {
                    float u = j / (float)sl;
                    ph += Mathf.Lerp(f0, f1, u) / Rate;
                    d[s0 + j] += Mathf.Sin(2f * Mathf.PI * ph) * Mathf.Sin(Mathf.PI * u) * 0.5f;
                }
                t0 += len + 0.03f + (float)r.NextDouble() * 0.08f;
            }
            t0 += 0.6f + (float)r.NextDouble() * 2.2f;
        }
        Normalize(d, 0.4f);
        LoopFadeInPlace(ref d, Rate / 2);
        return Make("birds", d);
    }

    public static AudioClip Crickets()
    {
        if (Cached("crickets", out var c)) return c;
        int n = Rate * 6;
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float chirp = Mathf.Repeat(t, 0.9f) < 0.32f ? 1f : 0f;          // chirp groups
            float pulse = Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * 30f * t));   // fast pulses
            float chirp2 = Mathf.Repeat(t + 0.37f, 1.3f) < 0.25f ? 0.6f : 0f;  // a second cricket
            d[i] = Mathf.Sin(2f * Mathf.PI * 4300f * t) * pulse * chirp * 0.5f
                 + Mathf.Sin(2f * Mathf.PI * 3900f * t) * Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * 34f * t)) * chirp2 * 0.4f;
        }
        Normalize(d, 0.25f);
        LoopFadeInPlace(ref d, Rate / 4);
        return Make("crickets", d);
    }

    // ---------- radio songs ----------

    public static readonly string[] SongNames = { "Lo-fi Evening", "Rainy Piano", "Slow Synth" };

    static float Midi(int note) => 440f * Mathf.Pow(2f, (note - 69) / 12f);

    /// <summary>Makes one of three looping songs (about 25 seconds each).</summary>
    public static AudioClip Song(int style)
    {
        string key = "song" + style;
        if (Cached(key, out var c)) return c;
        const int R = 22050;
        var r = new System.Random(100 + style);
        float bpm = style == 0 ? 78f : style == 1 ? 70f : 96f;
        float beat = 60f / bpm;
        int bars = 8;
        int n = (int)(bars * 4 * beat * R);
        var d = new float[n + R * 2];

        int[][] chords = style == 0
            ? new[] { new[] { 48, 52, 55, 59 }, new[] { 45, 48, 52, 55 }, new[] { 50, 53, 57, 60 }, new[] { 43, 47, 50, 53 } }   // Cmaj7 Am7 Dm7 G7
            : style == 1
            ? new[] { new[] { 45, 48, 52 }, new[] { 41, 45, 48 }, new[] { 48, 52, 55 }, new[] { 43, 47, 50 } }                 // Am F C G
            : new[] { new[] { 50, 53, 57, 60 }, new[] { 46, 50, 53, 57 }, new[] { 41, 45, 48, 52 }, new[] { 48, 52, 55, 58 } }; // Dm7 Bbmaj7 Fmaj7 C7

        for (int bar = 0; bar < bars; bar++)
        {
            var ch = chords[bar % 4];
            float t0 = bar * 4 * beat;
            if (style == 0)
            {
                foreach (int note in ch) AddNote(d, R, t0, beat * 3.6f, Midi(note + 12), 0.16f, 0);
                AddNote(d, R, t0 + beat * 2.5f, beat * 1.4f, Midi(ch[1] + 12), 0.08f, 0);
                AddNote(d, R, t0, beat * 1.8f, Midi(ch[0] - 12), 0.35f, 2);
                AddNote(d, R, t0 + beat * 2f, beat * 1.8f, Midi(ch[0] - 12 + (bar % 2 == 0 ? 7 : 0)), 0.3f, 2);
                for (int b = 0; b < 4; b++)
                {
                    float bt = t0 + b * beat;
                    if (b == 0 || b == 2 || (b == 3 && bar % 2 == 1)) AddDrum(d, R, bt + (b == 3 ? beat * 0.5f : 0f), 0, r);
                    if (b == 1 || b == 3) AddDrum(d, R, bt, 1, r);
                    AddDrum(d, R, bt, 2, r);
                    AddDrum(d, R, bt + beat * 0.55f, 2, r); // lazy swing
                }
            }
            else if (style == 1)
            {
                int[] pattern = { 0, 1, 2, 1, 0 + 3, 1, 2, 1 };
                for (int s = 0; s < 8; s++)
                {
                    int idx = pattern[s];
                    int note = idx < 3 ? ch[idx] + 12 : ch[0] + 24;
                    AddNote(d, R, t0 + s * beat * 0.5f, beat * 1.2f, Midi(note), 0.22f, 1);
                }
                AddNote(d, R, t0, beat * 4f, Midi(ch[0] - 12), 0.25f, 1);
                if (bar % 2 == 1)
                {
                    int[] scale = { 69, 72, 74, 76, 79, 81 };
                    for (int s = 0; s < 3; s++) AddNote(d, R, t0 + (1 + s) * beat, beat * 1.5f, Midi(scale[r.Next(scale.Length)]), 0.18f, 1);
                }
            }
            else
            {
                foreach (int note in ch) AddNote(d, R, t0, beat * 4.2f, Midi(note), 0.12f, 3);
                AddNote(d, R, t0, beat * 3.8f, Midi(ch[0] - 12), 0.3f, 2);
                int[] penta = { 62, 65, 67, 69, 72, 74 };
                for (int s = 0; s < 8; s++)
                    if (r.NextDouble() < 0.6) AddNote(d, R, t0 + s * beat * 0.5f, beat * 0.45f, Midi(penta[r.Next(penta.Length)] + 12), 0.12f, 4);
                for (int b = 0; b < 4; b++)
                {
                    AddDrum(d, R, t0 + b * beat, b % 2 == 0 ? 0 : 1, r);
                    AddDrum(d, R, t0 + b * beat + beat * 0.5f, 2, r);
                }
            }
        }

        // Soft echo, then fold the tail back into the start so the song loops smoothly.
        int delay = (int)(beat * 0.75f * R);
        for (int i = delay; i < d.Length; i++) d[i] += d[i - delay] * (style == 0 ? 0.18f : 0.3f);
        for (int i = 0; i < d.Length - n; i++) d[i] += d[n + i];
        System.Array.Resize(ref d, n);
        // Warm low-pass and a little vinyl crackle for the lo-fi song.
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            lp += (d[i] - lp) * 0.45f;
            d[i] = lp;
            if (style == 0 && r.NextDouble() < 0.0006) d[i] += Noise(r) * 0.08f;
        }
        Normalize(d, 0.75f);
        return Make(key, d, R);
    }

    // inst: 0 electric piano, 1 piano, 2 bass, 3 pad, 4 pluck
    static void AddNote(float[] d, int R, float start, float len, float f, float vel, int inst)
    {
        int s0 = (int)(start * R);
        float rel = inst == 3 ? 1.2f : 0.4f;
        int sl = (int)((len + rel) * R);
        float w = 2f * Mathf.PI * f / R;
        for (int j = 0; j < sl && s0 + j < d.Length; j++)
        {
            float t = j / (float)R;
            float off = t > len ? Mathf.Exp(-(t - len) * 8f) : 1f;
            float s;
            switch (inst)
            {
                case 0:
                    s = (Mathf.Sin(w * j) + 0.35f * Mathf.Sin(2f * w * j) * Mathf.Exp(-t * 4f) + 0.1f * Mathf.Sin(3f * w * j))
                        * Mathf.Exp(-t * 1.6f) * (1f + 0.15f * Mathf.Sin(2f * Mathf.PI * 4.5f * t)) * Mathf.Clamp01(t / 0.005f);
                    break;
                case 1:
                    s = 0f;
                    for (int h = 1; h <= 5; h++) s += Mathf.Sin(w * h * j * (1f + 0.0007f * h * h)) / Mathf.Pow(h, 1.6f) * Mathf.Exp(-t * (1.2f + h * 0.8f));
                    s *= Mathf.Clamp01(t / 0.003f);
                    break;
                case 2:
                    s = (Mathf.Sin(w * j) + 0.25f * Mathf.Sin(2f * w * j)) * Mathf.Exp(-t * 2.2f) * Mathf.Clamp01(t / 0.01f);
                    break;
                case 3:
                    s = 0f;
                    for (int k = -1; k <= 1; k++) s += Mathf.Repeat(f * (1f + 0.004f * k) * t, 1f) * 2f - 1f;
                    s *= 0.3f * Mathf.Clamp01(t / 0.6f);
                    break;
                default:
                    s = (Mathf.Sin(w * j) + 0.5f * Mathf.Sin(2f * w * j) * Mathf.Exp(-t * 12f)) * Mathf.Exp(-t * 7f);
                    break;
            }
            d[s0 + j] += s * vel * off;
        }
    }

    // kind: 0 kick, 1 snare, 2 hat
    static void AddDrum(float[] d, int R, float start, int kind, System.Random r)
    {
        int s0 = (int)(start * R);
        int sl = (int)((kind == 2 ? 0.05f : 0.3f) * R);
        float ph = 0f, lp = 0f;
        for (int j = 0; j < sl && s0 + j < d.Length; j++)
        {
            float t = j / (float)R;
            float s;
            if (kind == 0)
            {
                ph += (50f + 90f * Mathf.Exp(-t * 30f)) / R;
                s = Mathf.Sin(2f * Mathf.PI * ph) * Mathf.Exp(-t * 9f) * 0.55f;
            }
            else if (kind == 1)
            {
                lp += (Noise(r) - lp) * 0.5f;
                s = (lp * 0.6f + Mathf.Sin(2f * Mathf.PI * 190f * t) * 0.3f) * Mathf.Exp(-t * 18f) * 0.35f;
            }
            else
            {
                float x = Noise(r);
                s = (x - lp) * Mathf.Exp(-t * 70f) * 0.12f;
                lp = x;
            }
            d[s0 + j] += s;
        }
    }

    // ---------- playing ----------

    public static AudioSource Source(GameObject go, bool spatial, float volume, bool loop)
    {
        var s = go.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        s.volume = volume;
        s.spatialBlend = spatial ? 1f : 0f;
        s.rolloffMode = AudioRolloffMode.Linear;
        s.minDistance = 0.6f;
        s.maxDistance = 10f;
        s.dopplerLevel = 0f;
        return s;
    }

    /// <summary>Plays a one-off sound at a point in the room.</summary>
    public static void PlayAt(AudioClip clip, Vector3 pos, float volume, float pitch = 1f)
    {
        if (!clip) return;
        var go = new GameObject("Sound " + clip.name);
        go.transform.position = pos;
        var s = Source(go, true, volume, false);
        s.clip = clip;
        s.pitch = pitch;
        s.Play();
        Object.Destroy(go, clip.length / Mathf.Max(0.1f, pitch) + 0.1f);
    }
}

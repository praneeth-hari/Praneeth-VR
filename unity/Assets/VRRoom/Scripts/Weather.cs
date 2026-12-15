using UnityEngine;

/// <summary>
/// Outside the window: day, evening and night (sun, moon, stars, sky colour, birds or crickets),
/// and rain with thunder. Switch them from the hand menu. Sounds get louder when the window is open.
/// </summary>
public class Weather : MonoBehaviour
{
    public static Weather Instance { get; private set; }
    public enum TimeOfDay { Day, Evening, Night }

    public Light sun;
    public Renderer sky;
    public Renderer sunDisc;
    public GameObject moon, stars;
    public Renderer[] outdoorTinted;   // grass, trees, clouds: darker at night
    public ParticleSystem rain;
    public AudioSource rainSound, ambience, thunderSound;
    public WindowOpener window;

    public TimeOfDay Current { get; private set; } = TimeOfDay.Day;
    public bool Raining { get; private set; }

    Color[] tintBase;
    float dayT;           // 0 day, 1 evening, 2 night (smoothly moving)
    float rainT;          // 0 dry … 1 raining
    float flash, nextThunder, thunderAt = -1f;
    Vector3 sunDiscDay;

    static readonly Color[] SkyCols = { RoomMaterials.Hex("#7cc4f0"), RoomMaterials.Hex("#f0a070"), RoomMaterials.Hex("#0b1430") };
    static readonly Color[] RainSky = { RoomMaterials.Hex("#8995a2"), RoomMaterials.Hex("#6d6470"), RoomMaterials.Hex("#151a24") };
    static readonly Color[] SunCols = { RoomMaterials.Hex("#fff1d6"), RoomMaterials.Hex("#ffb27a"), RoomMaterials.Hex("#9fb4ff") };
    static readonly float[] SunPower = { 1.1f, 0.75f, 0.12f };
    static readonly float[] SunPitch = { 38f, 12f, 30f };
    static readonly Color[] Ambient = { new Color(0.42f, 0.37f, 0.33f), new Color(0.36f, 0.28f, 0.25f), new Color(0.13f, 0.13f, 0.19f) };
    static readonly float[] Outdoor = { 1f, 0.72f, 0.16f };

    void Awake() { Instance = this; }

    void Start()
    {
        tintBase = new Color[outdoorTinted.Length];
        for (int i = 0; i < outdoorTinted.Length; i++) tintBase[i] = outdoorTinted[i].material.color;
        if (sunDisc) sunDiscDay = sunDisc.transform.localPosition;
        rain.Stop();
        ambience.clip = ProceduralAudio.Birds();
        ambience.Play();
        rainSound.clip = ProceduralAudio.Rain();
        thunderSound.clip = ProceduralAudio.Thunder();
        Apply(true);
    }

    public void SetTime(TimeOfDay t)
    {
        Current = t;
        var clip = t == TimeOfDay.Night ? ProceduralAudio.Crickets() : ProceduralAudio.Birds();
        if (ambience.clip != clip) { ambience.clip = clip; ambience.Play(); }
    }

    public TimeOfDay NextTime()
    {
        SetTime((TimeOfDay)(((int)Current + 1) % 3));
        return Current;
    }

    public void SetRain(bool on)
    {
        Raining = on;
        if (on) { rain.Play(); if (!rainSound.isPlaying) rainSound.Play(); nextThunder = Time.time + Random.Range(6f, 14f); }
        else rain.Stop();
    }

    public void ToggleRain() => SetRain(!Raining);

    void Update() => Apply(false);

    void Apply(bool instant)
    {
        float k = instant ? 1f : Mathf.Clamp01(Time.deltaTime * 0.6f);
        dayT = Mathf.Lerp(dayT, (int)Current, k);
        rainT = Mathf.MoveTowards(rainT, Raining ? 1f : 0f, instant ? 1f : Time.deltaTime * 0.4f);

        Color skyC = Color.Lerp(Pick(SkyCols, dayT), Pick(RainSky, dayT), rainT * 0.85f);
        if (Raining && Time.time > nextThunder)
        {
            nextThunder = Time.time + Random.Range(15f, 35f);
            flash = 1f;
            thunderAt = Time.time + Random.Range(0.4f, 1.8f);
        }
        if (thunderAt > 0f && Time.time >= thunderAt) { thunderSound.Play(); thunderAt = -1f; }
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 4f);
        float flick = flash > 0f ? flash * (0.6f + 0.4f * Mathf.Sin(Time.time * 60f)) : 0f;

        sky.material.color = Color.Lerp(skyC, Color.white, flick * 0.8f);
        float outdoor = PickF(Outdoor, dayT) * (1f - 0.35f * rainT) + flick * 0.6f;
        for (int i = 0; i < outdoorTinted.Length; i++)
        {
            Color b = tintBase[i];
            outdoorTinted[i].material.color = new Color(b.r * outdoor, b.g * outdoor, b.b * Mathf.Lerp(outdoor, 1f, dayT > 1.5f ? 0.15f : 0f), b.a);
        }

        sun.color = Pick(SunCols, dayT);
        sun.intensity = PickF(SunPower, dayT) * (1f - 0.6f * rainT) + flick * 1.5f;
        sun.transform.localEulerAngles = new Vector3(PickF(SunPitch, dayT), 200f + dayT * 10f, 0f);
        RenderSettings.ambientLight = Pick(Ambient, dayT) * (1f - 0.18f * rainT) + Color.white * flick * 0.25f;

        if (sunDisc)
        {
            // The sun sinks towards the horizon in the evening and is gone at night.
            float sunset = Mathf.Clamp01(dayT);
            sunDisc.transform.localPosition = sunDiscDay + Vector3.down * sunset * 2.6f;
            sunDisc.material.color = Color.Lerp(RoomMaterials.Hex("#fff3c4"), RoomMaterials.Hex("#ff8a4a"), sunset);
            sunDisc.enabled = dayT < 1.6f && rainT < 0.7f;
        }
        bool night = dayT > 1.5f;
        if (moon) moon.SetActive(night && rainT < 0.7f);
        if (stars) stars.SetActive(night && rainT < 0.4f);

        float open = window ? window.Openness : 0f;
        ambience.volume = (Raining ? 0.15f : 0.35f) * (0.25f + 0.75f * open);
        rainSound.volume = rainT * (0.35f + 0.65f * open);
        if (rainT <= 0f && rainSound.isPlaying) rainSound.Stop();
        thunderSound.volume = 0.5f + 0.5f * open;
    }

    static Color Pick(Color[] c, float t)
    {
        int i = Mathf.Clamp(Mathf.FloorToInt(t), 0, c.Length - 2);
        return Color.Lerp(c[i], c[i + 1], t - i);
    }

    static float PickF(float[] c, float t)
    {
        int i = Mathf.Clamp(Mathf.FloorToInt(t), 0, c.Length - 2);
        return Mathf.Lerp(c[i], c[i + 1], t - i);
    }

    /// <summary>Makes the falling rain outside the window.</summary>
    public static ParticleSystem MakeRain(Transform parent, Vector3 pos)
    {
        var go = new GameObject("Rain");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.startLifetime = 1.1f;
        main.startSpeed = 0f;
        main.startSize = 0.015f;
        main.maxParticles = 3000;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.playOnAwake = false;
        var em = ps.emission;
        em.rateOverTime = 1800f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(16f, 0.1f, 9f);
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-0.6f, -0.4f);
        vel.y = new ParticleSystem.MinMaxCurve(-10f, -8f);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = 0.035f;
        r.lengthScale = 1f;
        r.sharedMaterial = RoomMaterials.Transparent(new Color(0.8f, 0.88f, 1f, 0.35f));
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return ps;
    }
}

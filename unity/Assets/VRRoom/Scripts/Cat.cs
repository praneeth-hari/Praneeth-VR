using UnityEngine;

/// <summary>
/// An orange tabby cat, built from simple shapes. She wanders around the room, sits and looks at you,
/// comes over to say hello, jumps onto the sofa to nap, swishes her tail to the radio,
/// and purrs when you stroke her with your real hand (or meows when you look at her and tap).
/// </summary>
public class Cat : MonoBehaviour, IPettable, IGazeTarget
{
    public Transform player;          // the head camera
    public Vector3 sofaSeat = new Vector3(0.85f, 0.53f, 0.5f);
    public Vector3 sofaFront = new Vector3(0.2f, 0f, 0.5f);

    enum State { Sit, Walk, Sleep, Jump, Petted }
    State state = State.Sit;
    float stateUntil;
    Vector3 target;
    bool onSofa, goingToSofa, goingToPlayer;
    Vector3 jumpFrom, jumpTo;
    float jumpT;
    float walkPhase, petLevel, lastPet = -10f, lastMeow = -10f, blinkAt;

    Transform body, head, headPivot;
    Transform[] legs = new Transform[4];
    Transform[] tail = new Transform[8];
    Transform[] eyes = new Transform[2];
    AudioSource purr, voice;

    // Places the cat can't walk through: centre x, centre z, half-width x, half-depth z.
    static readonly Vector4[] Blocks =
    {
        new Vector4(0.9f, 0.5f, 0.5f, 1.25f),   // sofa
        new Vector4(-3.6f, 0.5f, 0.45f, 1.05f), // fireplace
        new Vector4(3.7f, -1.2f, 0.3f, 0.85f),  // bookshelf
        new Vector4(2.7f, -2.4f, 0.55f, 0.55f), // armchair
        new Vector4(2.6f, 3.4f, 0.35f, 0.35f),  // big plant
        new Vector4(-2.5f, 3.5f, 0.3f, 0.3f),   // tall plant
        new Vector4(1.1f, 2.1f, 0.25f, 0.25f),  // lamp
        new Vector4(0.9f, -1.0f, 0.3f, 0.3f),   // side table
    };

    void Start()
    {
        Build();
        purr = ProceduralAudio.Source(gameObject, true, 0f, true);
        purr.clip = ProceduralAudio.Purr();
        purr.minDistance = 0.3f;
        purr.maxDistance = 3f;
        purr.Play();
        voice = ProceduralAudio.Source(gameObject, true, 0.8f, false);
        voice.maxDistance = 9f;
        stateUntil = Time.time + 3f;
        blinkAt = Time.time + 2f;
    }

    // ---------- model ----------
    static Material Mat(string hex, float smooth = 0.15f) => RoomMaterials.Lit(RoomMaterials.Hex(hex), smooth);

    Transform Part(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default)
    {
        var go = GameObject.CreatePrimitive(t);
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = euler;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = m;
        return go.transform;
    }

    void Build()
    {
        var fur = Mat("#d9822b");
        var dark = Mat("#a85a1a");
        var cream = Mat("#f3dcb8");
        var pink = Mat("#e79aa0", 0.4f);
        var eyeM = RoomMaterials.Emissive(RoomMaterials.Hex("#9ccf3a"), RoomMaterials.Hex("#2a3a08"));
        var black = Mat("#111111", 0.8f);

        body = new GameObject("Body").transform;
        body.SetParent(transform, false);
        Part(PrimitiveType.Sphere, body, new Vector3(0f, 0.2f, 0f), new Vector3(0.2f, 0.17f, 0.36f), fur);
        Part(PrimitiveType.Sphere, body, new Vector3(0f, 0.22f, 0.12f), new Vector3(0.17f, 0.17f, 0.2f), fur);
        Part(PrimitiveType.Sphere, body, new Vector3(0f, 0.165f, 0.03f), new Vector3(0.15f, 0.1f, 0.27f), cream);
        foreach (float z in new[] { -0.11f, -0.04f, 0.03f })
            Part(PrimitiveType.Sphere, body, new Vector3(0f, 0.205f, z), new Vector3(0.203f, 0.172f, 0.035f), dark);

        headPivot = new GameObject("Neck").transform;
        headPivot.SetParent(body, false);
        headPivot.localPosition = new Vector3(0f, 0.29f, 0.19f);
        head = new GameObject("Head").transform;
        head.SetParent(headPivot, false);
        Part(PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.15f, 0.13f, 0.14f), fur);
        Part(PrimitiveType.Sphere, head, new Vector3(0f, 0.045f, -0.01f), new Vector3(0.12f, 0.03f, 0.1f), dark);
        Part(PrimitiveType.Sphere, head, new Vector3(0f, -0.028f, 0.055f), new Vector3(0.085f, 0.055f, 0.06f), cream);
        Part(PrimitiveType.Sphere, head, new Vector3(0f, -0.006f, 0.087f), new Vector3(0.022f, 0.015f, 0.012f), pink);
        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? -1f : 1f;
            eyes[i] = Part(PrimitiveType.Sphere, head, new Vector3(s * 0.034f, 0.013f, 0.058f), new Vector3(0.032f, 0.032f, 0.02f), eyeM);
            Part(PrimitiveType.Sphere, eyes[i], new Vector3(0f, 0f, 0.45f), new Vector3(0.35f, 0.85f, 0.3f), black);
            var ear = Part(PrimitiveType.Cube, head, new Vector3(s * 0.045f, 0.062f, -0.005f), new Vector3(0.045f, 0.045f, 0.018f), fur, new Vector3(0f, 0f, 45f + s * 12f));
            Part(PrimitiveType.Cube, ear, new Vector3(0f, 0f, 0.3f), new Vector3(0.6f, 0.6f, 0.5f), pink);
            for (int w = 0; w < 2; w++) // whiskers
                Part(PrimitiveType.Cube, head, new Vector3(s * 0.06f, -0.03f + w * 0.01f, 0.06f), new Vector3(0.07f, 0.0015f, 0.0015f), Mat("#f6f1e6"), new Vector3(0f, s * -15f, s * (w == 0 ? 8f : -6f)));
        }

        Vector3[] hips = { new Vector3(-0.055f, 0.17f, 0.13f), new Vector3(0.055f, 0.17f, 0.13f), new Vector3(-0.06f, 0.17f, -0.12f), new Vector3(0.06f, 0.17f, -0.12f) };
        for (int i = 0; i < 4; i++)
        {
            legs[i] = new GameObject("Leg " + i).transform;
            legs[i].SetParent(body, false);
            legs[i].localPosition = hips[i];
            Part(PrimitiveType.Capsule, legs[i], new Vector3(0f, -0.08f, 0f), new Vector3(0.045f, 0.09f, 0.045f), fur);
            Part(PrimitiveType.Sphere, legs[i], new Vector3(0f, -0.16f, 0.01f), new Vector3(0.05f, 0.03f, 0.06f), cream);
        }

        for (int i = 0; i < tail.Length; i++)
        {
            float r = Mathf.Lerp(0.045f, 0.03f, i / (float)tail.Length);
            tail[i] = Part(PrimitiveType.Sphere, transform, Vector3.zero, Vector3.one * r, i % 3 == 1 ? dark : fur);
        }

        var col = gameObject.AddComponent<CapsuleCollider>();
        col.isTrigger = true;
        col.direction = 2;
        col.center = new Vector3(0f, 0.22f, 0.04f);
        col.radius = 0.13f;
        col.height = 0.6f;
        foreach (var r in GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
    }

    // ---------- behaviour ----------
    void Update()
    {
        float now = Time.time;
        Vector3 playerFeet = player ? new Vector3(player.position.x, 0f, player.position.z) : Vector3.zero;
        float playerDist = Vector3.Distance(Flat(transform.position), playerFeet);
        bool playerSitting = PlaySpace.Instance && PlaySpace.Instance.IsSitting;

        if (state == State.Petted && now - lastPet > 1.5f) SetState(State.Sit, Random.Range(2f, 5f));

        switch (state)
        {
            case State.Sit:
            case State.Sleep:
                if (now > stateUntil) Decide(playerDist, playerSitting, playerFeet);
                break;
            case State.Walk:
                Walk();
                break;
            case State.Jump:
                Jump();
                break;
        }

        petLevel = Mathf.MoveTowards(petLevel, state == State.Petted ? 1f : 0f, Time.deltaTime * (state == State.Petted ? 1.5f : 0.4f));
        purr.volume = petLevel * 0.9f + (state == State.Sleep ? 0.12f : 0f);
        Animate(now, playerDist);
    }

    void Decide(float playerDist, bool playerSitting, Vector3 playerFeet)
    {
        float r = Random.value;
        if (onSofa)
        {
            if (r < 0.6f && !(playerSitting && playerDist < 1.4f)) { StartJump(sofaFront + new Vector3(0f, 0f, Random.Range(-0.6f, 0.6f)), false); return; }
            SetState(State.Sleep, Random.Range(12f, 30f));
            return;
        }
        if (playerSitting && playerDist < 2.2f && r < 0.5f)
        {
            // You sit down: she comes to nap next to you on the sofa.
            goingToSofa = true;
            WalkTo(sofaFront + new Vector3(0f, 0f, Random.Range(-0.4f, 0.4f)));
            return;
        }
        if (r < 0.25f && playerDist < 4f && playerDist > 0.8f)
        {
            goingToPlayer = true;
            Vector3 toCat = (Flat(transform.position) - playerFeet).normalized;
            WalkTo(playerFeet + toCat * 0.55f);
            return;
        }
        if (r < 0.4f) { goingToSofa = true; WalkTo(sofaFront + new Vector3(0f, 0f, Random.Range(-0.6f, 0.6f))); return; }
        if (r < 0.85f)
        {
            for (int i = 0; i < 12; i++)
            {
                var p = new Vector3(Random.Range(-3.2f, 3.2f), 0f, Random.Range(-3.4f, 3.4f));
                if (!Blocked(p) && PathClear(Flat(transform.position), p)) { WalkTo(p); return; }
            }
        }
        SetState(Random.value < 0.3f ? State.Sleep : State.Sit, Random.Range(4f, 10f));
    }

    void SetState(State s, float seconds)
    {
        state = s;
        stateUntil = Time.time + seconds;
    }

    void WalkTo(Vector3 p)
    {
        target = new Vector3(p.x, 0f, p.z);
        if (!PathClear(Flat(transform.position), target)) { goingToSofa = goingToPlayer = false; SetState(State.Sit, 2f); return; }
        state = State.Walk;
    }

    void Walk()
    {
        Vector3 pos = Flat(transform.position);
        Vector3 to = target - pos;
        float d = to.magnitude;
        if (d < 0.06f)
        {
            if (goingToSofa) { goingToSofa = false; StartJump(new Vector3(sofaSeat.x, sofaSeat.y, Mathf.Clamp(transform.position.z, sofaSeat.z - 0.7f, sofaSeat.z + 0.7f)), true); return; }
            if (goingToPlayer) { goingToPlayer = false; Meow(); }
            SetState(State.Sit, Random.Range(4f, 9f));
            return;
        }
        Quaternion look = Quaternion.LookRotation(to.normalized);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, look, 240f * Time.deltaTime);
        float speed = 0.45f * Mathf.Clamp01(1.2f - Quaternion.Angle(transform.rotation, look) / 90f);
        transform.position += transform.forward * speed * Time.deltaTime;
        walkPhase += speed * Time.deltaTime * 14f;
    }

    void StartJump(Vector3 to, bool up)
    {
        jumpFrom = transform.position;
        jumpTo = to;
        jumpT = 0f;
        onSofa = up;
        Vector3 dir = Flat(to) - Flat(jumpFrom);
        if (dir.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(dir.normalized);
        state = State.Jump;
    }

    void Jump()
    {
        jumpT += Time.deltaTime / 0.55f;
        float t = Mathf.Clamp01(jumpT);
        Vector3 p = Vector3.Lerp(jumpFrom, jumpTo, t);
        p.y += Mathf.Sin(t * Mathf.PI) * 0.35f;
        transform.position = p;
        if (t >= 1f)
        {
            if (onSofa)
            {
                transform.rotation = Quaternion.Euler(0f, Random.value < 0.5f ? 0f : 180f, 0f); // lie along the sofa
                SetState(State.Sleep, Random.Range(15f, 35f));
            }
            else SetState(State.Sit, Random.Range(3f, 6f));
        }
    }

    void Animate(float now, float playerDist)
    {
        bool walking = state == State.Walk;
        bool sleeping = state == State.Sleep;
        bool sitting = state == State.Sit || state == State.Petted;

        // Legs swing in diagonal pairs while walking.
        for (int i = 0; i < 4; i++)
        {
            float phase = walkPhase + (i == 0 || i == 3 ? 0f : Mathf.PI);
            float swing = walking ? Mathf.Sin(phase) * 28f : 0f;
            float fold = sleeping ? 80f : (sitting && i >= 2 ? 55f : 0f);
            legs[i].localEulerAngles = new Vector3(swing - fold * (i >= 2 ? 1f : 0.2f), 0f, 0f);
        }
        float bob = walking ? Mathf.Abs(Mathf.Sin(walkPhase)) * 0.008f : 0f;
        float lower = sleeping ? -0.1f : (sitting ? -0.02f : 0f);
        float tilt = sitting && !sleeping ? -14f : 0f;   // sitting: back end down, front up
        body.localPosition = new Vector3(0f, lower + bob + Mathf.Sin(now * 2f) * 0.002f, 0f);
        body.localEulerAngles = new Vector3(tilt, 0f, sleeping ? 8f : 0f);

        // Head looks at you when you're near; down and tucked in when asleep.
        Quaternion want = Quaternion.identity;
        if (sleeping) want = Quaternion.Euler(25f, -30f, 10f);
        else if (player && playerDist < 3f)
        {
            Vector3 local = headPivot.parent.InverseTransformPoint(player.position) - headPivot.localPosition;
            var l = Quaternion.LookRotation(local.normalized);
            Vector3 e = l.eulerAngles;
            float yaw = Mathf.Clamp(Mathf.DeltaAngle(0f, e.y), -70f, 70f), pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, e.x), -45f, 20f);
            want = Quaternion.Euler(pitch, yaw, state == State.Petted ? 12f : 0f);
        }
        headPivot.localRotation = Quaternion.Slerp(headPivot.localRotation, want, Time.deltaTime * 4f);

        // Blinking, sleepy eyes when stroked, closed when asleep.
        if (now > blinkAt) blinkAt = now + Random.Range(2f, 6f);
        bool blink = blinkAt - now < 0.12f;
        float open = sleeping || blink ? 0.1f : (state == State.Petted ? 0.35f : 1f);
        foreach (var e in eyes) e.localScale = new Vector3(0.032f, Mathf.Lerp(e.localScale.y, 0.032f * open, Time.deltaTime * 15f), 0.02f);

        // Tail: a curve that swishes; faster to the music, upright when happy.
        float musical = Radio.Instance ? Radio.Instance.Level : 0f;
        float swishSpeed = sleeping ? 0.6f : 1.6f + musical * 3.5f;
        float up = state == State.Petted ? 1f : (walking ? 0.7f : 0.25f);
        if (sleeping) up = -0.4f;
        Vector3 basePos = body.TransformPoint(new Vector3(0f, 0.24f, -0.17f));
        Vector3 back = -transform.forward, upV = Vector3.up, side = transform.right;
        Vector3 p = basePos;
        for (int i = 0; i < tail.Length; i++)
        {
            float u = (i + 1) / (float)tail.Length;
            float sw = Mathf.Sin(now * swishSpeed - u * 2.2f) * 0.06f * u * (sleeping ? 0.3f : 1f);
            Vector3 dir = (back * (1f - up * u) + upV * (up * u * 1.6f + (sleeping ? -0.3f : 0.1f)) + side * sw * 8f).normalized;
            p += dir * 0.033f;
            if (sleeping) p.y = Mathf.Max(p.y, transform.position.y + 0.03f);
            tail[i].position = p;
        }
    }

    public void OnPet(Vector3 handPos, float speed)
    {
        lastPet = Time.time;
        if (state == State.Walk || state == State.Jump) return;
        if (state != State.Petted) SetState(State.Petted, 999f);
        if (speed > 0.15f) petLevel = Mathf.Min(1f, petLevel + Time.deltaTime * 2f);
    }

    void Meow()
    {
        if (Time.time - lastMeow < 2f) return;
        lastMeow = Time.time;
        voice.pitch = Random.Range(0.9f, 1.15f);
        voice.PlayOneShot(ProceduralAudio.Meow(Random.Range(0, 3)));
    }

    public void OnGazeEnter() { }
    public void OnGazeExit() { }
    public void OnGazeClick()
    {
        Meow();
        if (state == State.Sleep) SetState(State.Sit, 4f);
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    static bool Blocked(Vector3 p)
    {
        foreach (var b in Blocks)
            if (Mathf.Abs(p.x - b.x) < b.z + 0.15f && Mathf.Abs(p.z - b.y) < b.w + 0.15f) return true;
        return Mathf.Abs(p.x) > 3.7f || Mathf.Abs(p.z) > 3.7f;
    }

    static bool PathClear(Vector3 a, Vector3 b)
    {
        for (int i = 1; i <= 10; i++) if (Blocked(Vector3.Lerp(a, b, i / 10f))) return false;
        return true;
    }
}

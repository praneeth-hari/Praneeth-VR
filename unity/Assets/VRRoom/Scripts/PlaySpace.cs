using UnityEngine;

/// <summary>
/// Your real space inside the virtual room (on the player rig).
///  • Real walking: the 2 × 2 m area where you stand maps onto the room, at your real floor height.
///  • Safety grid: blue walls fade in when you get near the edge of your real free space.
///  • Camera view: if you step outside it (or turn it on in the menu) you see your real room through the camera.
///  • Teleport: jump to the glowing floor circles; your real free space moves with you.
///  • Real sitting: sit on a real chair, choose "Sit on sofa", and the virtual sofa lines up under you.
/// </summary>
public class PlaySpace : MonoBehaviour
{
    public static PlaySpace Instance { get; private set; }

    public Transform head;
    public bool arMode;
    public float size = 2f;
    public Vector3 startPosition = new Vector3(0f, 0f, -2.5f);
    public float startYaw = 0f;
    public float standingEyeHeight = 1.6f;

    public bool Started { get; private set; }
    public bool BoundaryAlways { get; set; }
    public bool CameraViewOn { get; set; }
    /// <summary>Head height above the real floor.</summary>
    public float HeadHeight => head ? head.position.y : standingEyeHeight;
    public bool IsSitting => HeadHeight < 1.2f;

    Vector3 center;     // centre of the free space, rig-local
    float centerYaw;
    float floorLocal = float.NaN;
    float guessFloorLocal;
    float trackingSince = -1f;

    Transform boundary;
    Material[] wallMats;
    Material floorMat;
    Transform camView;
    Material camViewMat;
    Material fadeMat;
    Renderer fadeRend;
    float fade, fadeTarget;
    System.Action pendingMove;
    TextMesh message;
    float messageUntil;

    void Awake() { Instance = this; }

    void Start()
    {
        BuildBoundary();
        BuildHeadUI();
        if (!arMode)
        {
            // Without ARCore: no walking, the head sits at standing height.
            transform.position = new Vector3(transform.position.x, standingEyeHeight, transform.position.z);
            center = Vector3.zero;
            Started = true;
            AlignHead(startPosition, startYaw);
        }
    }

    void Update()
    {
        if (arMode) UpdateAr();
        UpdateBoundary();
        UpdateFade();
        if (message && Time.time > messageUntil && Started) message.text = "";
    }

    void UpdateAr()
    {
        var ar = ArSystem.Instance;
        bool tracking = ar && ar.Tracking;
        var th = TrackedHead.Instance;

        if (!Started)
        {
            if (th && th.GyroOnly && ar && ar.Status.StartsWith("This phone"))
            {
                // ARCore isn't available: behave like the old app (turning only).
                arMode = false;
                transform.position = new Vector3(transform.position.x, standingEyeHeight, transform.position.z);
                Started = true;
                AlignHead(startPosition, startYaw);
                Say("This phone can't track walking. Look at the circles to move.", 5f);
                return;
            }
            if (tracking && trackingSince < 0f) trackingSince = Time.time;
            if (!tracking) trackingSince = -1f;
            Say("Stand in the middle of your free space (2 × 2 m)\n" + (ar ? ar.Status : "Starting…"), 1f);
            if (trackingSince > 0f && Time.time - trackingSince > 1.5f) Begin();
            return;
        }

        // Floor height: from the real floor once ARCore has seen it, otherwise from a standing guess.
        if (ar && ar.FloorY.HasValue) floorLocal = ar.FloorY.Value;
        float targetY = -(float.IsNaN(floorLocal) ? guessFloorLocal : floorLocal);
        var p = transform.position;
        if (Mathf.Abs(p.y - targetY) > 0.005f)
            transform.position = new Vector3(p.x, Mathf.MoveTowards(p.y, targetY, Time.deltaTime * 0.5f), p.z);

        if (!tracking) Say("Tracking lost – look around slowly\n" + (ar ? ar.Status : ""), 0.5f);
    }

    void Begin()
    {
        Started = true;
        Vector3 hl = transform.InverseTransformPoint(head.position);
        guessFloorLocal = hl.y - standingEyeHeight;
        transform.position = new Vector3(transform.position.x, -guessFloorLocal, transform.position.z);
        Recenter();
        AlignHead(startPosition, startYaw);
        Say("Ready! Walk around. Look at your left palm for the menu.", 4f);
    }

    /// <summary>"I'm standing in the middle of my free space now" – moves the safety grid to you.</summary>
    public void Recenter()
    {
        Vector3 hl = transform.InverseTransformPoint(head.position);
        center = new Vector3(hl.x, 0f, hl.z);
        Vector3 f = transform.InverseTransformDirection(head.forward);
        centerYaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
        Say("Safety grid centred on you", 2f);
    }

    /// <summary>Moves the room so your head ends up above a point, facing a direction.</summary>
    public void AlignHead(Vector3 worldPoint, float worldYaw)
    {
        Vector3 hl = transform.InverseTransformPoint(head.position);
        Vector3 f = transform.InverseTransformDirection(head.forward);
        float headYaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
        var rot = Quaternion.Euler(0f, worldYaw - headYaw, 0f);
        Vector3 pos = worldPoint - rot * new Vector3(hl.x, 0f, hl.z);
        transform.SetPositionAndRotation(new Vector3(pos.x, transform.position.y, pos.z), rot);
    }

    /// <summary>Jump to a floor spot, keeping the way you face.</summary>
    public void TeleportTo(Vector3 floorPoint)
    {
        FadeThen(() =>
        {
            float yaw = head.eulerAngles.y;
            AlignHead(new Vector3(floorPoint.x, 0f, floorPoint.z), yaw);
        });
        ProceduralAudio.PlayAt(ProceduralAudio.Whoosh(), head.position, 0.6f);
    }

    /// <summary>Sit on a real chair first: this lines the virtual seat up under you.</summary>
    public void SitOn(Transform seat)
    {
        if (!seat) return;
        FadeThen(() => AlignHead(seat.position, seat.eulerAngles.y));
        Say(IsSitting ? "You're on the sofa" : "Sit down on a real chair first, then choose this again", 3f);
    }

    public void Say(string text, float seconds)
    {
        if (!message) return;
        message.text = text;
        messageUntil = Time.time + seconds;
    }

    // ---------- fading (teleports are quick fades, which is comfortable in VR) ----------
    void FadeThen(System.Action move)
    {
        pendingMove = move;
        fadeTarget = 1f;
    }

    void UpdateFade()
    {
        fade = Mathf.MoveTowards(fade, fadeTarget, Time.deltaTime / 0.15f);
        if (fade >= 1f && pendingMove != null)
        {
            pendingMove();
            pendingMove = null;
            fadeTarget = 0f;
        }
        if (fadeMat) fadeMat.color = new Color(0f, 0f, 0f, fade);
        if (fadeRend) fadeRend.enabled = fade > 0.001f; // never leave a black sheet in front of the eyes
    }

    // ---------- safety grid and camera view ----------
    void BuildBoundary()
    {
        boundary = new GameObject("Safety grid").transform;
        boundary.SetParent(transform, false);
        var grid = GridTexture();
        wallMats = new Material[4];
        float h = size * 0.5f;
        Vector3[] pos = { new Vector3(0, 1.1f, h), new Vector3(0, 1.1f, -h), new Vector3(h, 1.1f, 0), new Vector3(-h, 1.1f, 0) };
        float[] yaw = { 0f, 180f, 90f, -90f };
        for (int i = 0; i < 4; i++)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "Grid wall " + i;
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(boundary, false);
            q.transform.localPosition = pos[i];
            q.transform.localEulerAngles = new Vector3(0f, yaw[i], 0f);
            q.transform.localScale = new Vector3(size, 2.2f, 1f);
            wallMats[i] = RoomMaterials.Transparent(new Color(0.3f, 0.75f, 1f, 0f));
            wallMats[i].mainTexture = grid;
            wallMats[i].mainTextureScale = new Vector2(size * 4f, 2.2f * 4f);
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = wallMats[i];
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        var floor = GameObject.CreatePrimitive(PrimitiveType.Quad);
        floor.name = "Grid floor outline";
        Destroy(floor.GetComponent<Collider>());
        floor.transform.SetParent(boundary, false);
        floor.transform.localPosition = new Vector3(0f, 0.012f, 0f);
        floor.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
        floor.transform.localScale = new Vector3(size, size, 1f);
        floorMat = RoomMaterials.Transparent(new Color(0.3f, 0.75f, 1f, 0f));
        floorMat.mainTexture = OutlineTexture();
        floor.GetComponent<Renderer>().sharedMaterial = floorMat;
    }

    void BuildHeadUI()
    {
        // Camera view: a window onto the real room, placed exactly where the camera sees.
        var cv = GameObject.CreatePrimitive(PrimitiveType.Quad);
        cv.name = "Camera view";
        Destroy(cv.GetComponent<Collider>());
        camView = cv.transform;
        camView.SetParent(head, false);
        camViewMat = RoomMaterials.Transparent(new Color(1f, 1f, 1f, 0.92f), true);
        camViewMat.renderQueue = 4050;
        camViewMat.mainTextureScale = new Vector2(1f, -1f); // camera rows come top-first
        camViewMat.mainTextureOffset = new Vector2(0f, 1f);
        cv.GetComponent<Renderer>().sharedMaterial = camViewMat;
        cv.SetActive(false);

        var fq = GameObject.CreatePrimitive(PrimitiveType.Quad);
        fq.name = "Fade";
        Destroy(fq.GetComponent<Collider>());
        fq.transform.SetParent(head, false);
        fq.transform.localPosition = new Vector3(0f, 0f, 0.07f);
        fq.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
        fadeMat = RoomMaterials.Transparent(new Color(0f, 0f, 0f, 0f), true);
        fadeMat.renderQueue = 4200;
        fadeRend = fq.GetComponent<Renderer>();
        fadeRend.sharedMaterial = fadeMat;
        fadeRend.enabled = false;

        message = RoomMaterials.Text(head, "", new Vector3(0f, -0.12f, 1.1f), 0.045f, new Color(1f, 0.95f, 0.85f), true);
    }

    void UpdateBoundary()
    {
        if (!boundary) return;
        float floorY = float.IsNaN(floorLocal) ? guessFloorLocal : floorLocal;
        boundary.localPosition = new Vector3(center.x, arMode ? floorY : -transform.position.y, center.z);
        boundary.localRotation = Quaternion.Euler(0f, centerYaw, 0f);

        Vector3 hp = boundary.InverseTransformPoint(head.position);
        float h = size * 0.5f;
        float[] dist = { h - hp.z, h + hp.z, h - hp.x, h + hp.x };
        bool outside = false;
        for (int i = 0; i < 4; i++)
        {
            if (dist[i] < 0f) outside = true;
            float a = (arMode && Started) ? Mathf.Clamp01(1f - dist[i] / 0.5f) * 0.85f : 0f;
            if (BoundaryAlways && arMode) a = Mathf.Max(a, 0.25f);
            wallMats[i].color = new Color(0.3f, 0.75f, 1f, a);
        }
        floorMat.color = new Color(0.3f, 0.75f, 1f, arMode && Started ? (BoundaryAlways ? 0.6f : 0.22f) : 0f);

        // Camera view when outside the free space, or when switched on.
        var ar = ArSystem.Instance;
        bool wantView = arMode && Started && (outside || CameraViewOn);
        Texture2D tex = ar ? ar.CameraTexture(wantView) : null;
        bool show = wantView && tex;
        if (camView.gameObject.activeSelf != show) camView.gameObject.SetActive(show);
        if (show)
        {
            var f = ar.Latest;
            const float d = 1.0f;
            camViewMat.mainTexture = tex;
            camView.localScale = new Vector3(d * f.width / f.focal.x, d * f.height / f.focal.y, 1f);
            camView.localPosition = new Vector3(d * (f.width * 0.5f - f.principal.x) / f.focal.x, -d * (f.height * 0.5f - f.principal.y) / f.focal.y, d);
            if (outside) Say("You're outside your free space – step back in", 0.3f);
        }
    }

    static Texture2D GridTexture()
    {
        const int s = 64;
        var t = new Texture2D(s, s, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
        var px = new Color32[s * s];
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                bool line = x < 2 || y < 2;
                px[y * s + x] = line ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 40);
            }
        t.SetPixels32(px);
        t.Apply(true);
        return t;
    }

    static Texture2D OutlineTexture()
    {
        const int s = 128;
        var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[s * s];
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                int e = Mathf.Min(Mathf.Min(x, s - 1 - x), Mathf.Min(y, s - 1 - y));
                bool cross = (Mathf.Abs(x - s / 2) < 1 && Mathf.Abs(y - s / 2) < 6) || (Mathf.Abs(y - s / 2) < 1 && Mathf.Abs(x - s / 2) < 6);
                px[y * s + x] = e < 2 || cross ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
            }
        t.SetPixels32(px);
        t.Apply(false);
        return t;
    }
}

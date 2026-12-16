using UnityEngine;

/// <summary>
/// Side-by-side VR picture for a phone headset: one camera per eye, and each eye's picture is bent
/// (barrel distortion) so it looks straight through the headset's lenses.
/// Used when ARCore does the tracking (the Cardboard plugin can't be used at the same time).
/// </summary>
public class StereoRenderer : MonoBehaviour
{
    public struct Lens
    {
        public string name;
        public float k1, k2;
        public Lens(string n, float a, float b) { name = n; k1 = a; k2 = b; }
    }

    /// <summary>Lens shapes you can switch between in the hand menu (most phone headsets look right on "Normal").</summary>
    public static readonly Lens[] Presets =
    {
        new Lens("Normal lens", 0.34f, 0.55f),
        new Lens("Strong lens", 0.44f, 0.75f),
        new Lens("Weak lens", 0.2f, 0.25f),
        new Lens("No lens fix", 0f, 0f),
    };

    public float ipd = 0.064f;            // distance between your eyes
    public float lensSeparation = 0.064f; // distance between the headset's lenses
    public float screenToLens = 0.042f;   // distance from the screen to the lenses
    public float renderScale = 0.9f;
    public Color background = new Color(0.1f, 0.08f, 0.06f);

    const int Layer = 31;
    Camera headCam, finalCam;
    readonly Camera[] eyes = new Camera[2];
    readonly RenderTexture[] targets = new RenderTexture[2];
    readonly MeshFilter[] meshes = new MeshFilter[2];
    int preset;
    int builtW, builtH;
    Material lensMat;

    public int Preset => preset;

    void Start()
    {
        headCam = GetComponent<Camera>();
        try { Setup(); }
        catch (System.Exception e)
        {
            // Couldn't make the two-eye view: fall back to a normal single view so the screen isn't blank.
            Debug.LogError($"[VRRoom] Stereo view failed: {e.GetType().Name}: {e.Message}");
            DebugOverlay.Step("Stereo view FAILED - showing single view");
            foreach (var c in eyes) if (c) Destroy(c.gameObject);
            if (finalCam) Destroy(finalCam.gameObject);
            finalCam = null;
            headCam.cullingMask = ~0;
            headCam.clearFlags = CameraClearFlags.SolidColor;
            headCam.depth = 0;
            enabled = false;
        }
    }

    void Setup()
    {
        preset = PlayerPrefs.GetInt("vrroom.lens", 0) % Presets.Length;

        for (int i = 0; i < 2; i++)
        {
            var go = new GameObject(i == 0 ? "Left eye" : "Right eye");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3((i == 0 ? -0.5f : 0.5f) * ipd, 0f, 0f);
            var c = go.AddComponent<Camera>();
            c.CopyFrom(headCam);
            c.cullingMask = headCam.cullingMask & ~(1 << Layer);
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = background;
            c.depth = -5 + i;
            eyes[i] = c;
        }

        // The final camera only sees the two lens meshes and draws them on the screen.
        var fg = new GameObject("Lens view");
        fg.transform.SetParent(transform.root, false);
        fg.transform.position = new Vector3(0f, -500f, 0f);
        finalCam = fg.AddComponent<Camera>();
        finalCam.orthographic = true;
        finalCam.clearFlags = CameraClearFlags.SolidColor;
        finalCam.backgroundColor = Color.black;
        finalCam.cullingMask = 1 << Layer;
        finalCam.depth = 10;
        finalCam.nearClipPlane = 0.1f;
        finalCam.farClipPlane = 5f;
        finalCam.allowMSAA = false;

        var tmpl = Resources.Load<Material>("Lens");
        if (tmpl) lensMat = tmpl;
        else
        {
            var sh = Shader.Find("VRRoom/Lens");
            if (!sh) sh = Shader.Find("UI/Default");
            if (!sh) sh = Shader.Find("Sprites/Default");
            lensMat = new Material(sh);
        }
        for (int i = 0; i < 2; i++)
        {
            var m = new GameObject(i == 0 ? "Left lens" : "Right lens");
            m.layer = Layer;
            m.transform.SetParent(fg.transform, false);
            m.transform.localPosition = new Vector3(0f, 0f, 1f);
            meshes[i] = m.AddComponent<MeshFilter>();
            var mr = m.AddComponent<MeshRenderer>();
            mr.sharedMaterial = new Material(lensMat);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        Rebuild();
        // The head camera itself draws nothing any more.
        headCam.cullingMask = 0;
        headCam.clearFlags = CameraClearFlags.Nothing;
        headCam.depth = -10;
        DebugOverlay.Step($"Stereo view ready ({Screen.width}x{Screen.height}, dpi {Screen.dpi:0})");
    }

    /// <summary>Switch to the next lens shape (saved for next time).</summary>
    public string NextPreset()
    {
        preset = (preset + 1) % Presets.Length;
        PlayerPrefs.SetInt("vrroom.lens", preset);
        Rebuild();
        return Presets[preset].name;
    }

    void Update()
    {
        if (!finalCam) return;
        if (Screen.width != builtW || Screen.height != builtH) Rebuild();
    }

    void OnDestroy()
    {
        foreach (var t in targets) if (t) t.Release();
    }

    Vector2 Distort(Vector2 t)
    {
        var l = Presets[preset];
        float r2 = t.sqrMagnitude;
        return t * (1f + l.k1 * r2 + l.k2 * r2 * r2);
    }

    void Rebuild()
    {
        builtW = Screen.width;
        builtH = Screen.height;
        float dpi = Screen.dpi > 50f ? Screen.dpi : 420f;
        float wM = builtW / dpi * 0.0254f, hM = builtH / dpi * 0.0254f;   // screen size in metres
        float lensSep = Mathf.Min(lensSeparation, wM * 0.5f);
        finalCam.orthographicSize = hM * 0.5f;

        for (int i = 0; i < 2; i++)
        {
            float sign = i == 0 ? -1f : 1f;
            float lensX = sign * lensSep * 0.5f;                       // lens centre, relative to screen centre
            float x0 = i == 0 ? -wM * 0.5f : 0f, x1 = i == 0 ? 0f : wM * 0.5f;
            float y0 = -hM * 0.5f, y1 = hM * 0.5f;

            // How far you can see through the lens in each direction (as tangents of the angle).
            float left = Mathf.Min(Mathf.Abs(Distort(new Vector2((x0 - lensX) / screenToLens, 0f)).x), 1.7f);
            float right = Mathf.Min(Mathf.Abs(Distort(new Vector2((x1 - lensX) / screenToLens, 0f)).x), 1.7f);
            float down = Mathf.Min(Mathf.Abs(Distort(new Vector2(0f, y0 / screenToLens)).y), 1.7f);
            float up = Mathf.Min(Mathf.Abs(Distort(new Vector2(0f, y1 / screenToLens)).y), 1.7f);

            var cam = eyes[i];
            float n = cam.nearClipPlane, f = cam.farClipPlane;
            cam.projectionMatrix = Matrix4x4.Frustum(-left * n, right * n, -down * n, up * n, n, f);
            cam.transform.localPosition = new Vector3(sign * ipd * 0.5f, 0f, 0f);

            int rw = Mathf.Max(64, Mathf.RoundToInt(builtW * 0.5f * renderScale));
            int rh = Mathf.Max(64, Mathf.RoundToInt(builtH * renderScale));
            if (targets[i]) { cam.targetTexture = null; targets[i].Release(); }
            targets[i] = new RenderTexture(rw, rh, 24) { antiAliasing = 2, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = cam.name };
            cam.targetTexture = targets[i];
            meshes[i].GetComponent<MeshRenderer>().sharedMaterial.mainTexture = targets[i];
            meshes[i].sharedMesh = BuildMesh(x0, x1, y0, y1, lensX, left, right, down, up);
        }
    }

    Mesh BuildMesh(float x0, float x1, float y0, float y1, float lensX, float left, float right, float down, float up)
    {
        const int N = 32;
        var v = new Vector3[(N + 1) * (N + 1)];
        var uv = new Vector2[v.Length];
        var col = new Color[v.Length];
        var tri = new int[N * N * 6];
        for (int y = 0; y <= N; y++)
            for (int x = 0; x <= N; x++)
            {
                float sx = Mathf.Lerp(x0, x1, x / (float)N), sy = Mathf.Lerp(y0, y1, y / (float)N);
                int k = y * (N + 1) + x;
                v[k] = new Vector3(sx, sy, 0f);
                Vector2 t = Distort(new Vector2((sx - lensX) / screenToLens, sy / screenToLens));
                float u = (t.x + left) / (left + right), w = (t.y + down) / (down + up);
                uv[k] = new Vector2(u, w);
                // Fade to black at the edges of each eye's picture.
                float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(w, 1f - w));
                float fade = Mathf.Clamp01(edge / 0.03f);
                col[k] = new Color(fade, fade, fade, 1f);
            }
        int ti = 0;
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                int a = y * (N + 1) + x, b = a + 1, c = a + N + 1, d = c + 1;
                tri[ti++] = a; tri[ti++] = c; tri[ti++] = b;
                tri[ti++] = b; tri[ti++] = c; tri[ti++] = d;
            }
        var mesh = new Mesh { name = "Lens mesh" };
        mesh.vertices = v;
        mesh.uv = uv;
        mesh.colors = col;
        mesh.triangles = tri;
        mesh.RecalculateBounds();
        return mesh;
    }
}

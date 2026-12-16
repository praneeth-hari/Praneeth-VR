using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_6000_0_OR_NEWER
using PhysicsMat = UnityEngine.PhysicsMaterial;
using PhysicsMatCombine = UnityEngine.PhysicsMaterialCombine;
#else
using PhysicsMat = UnityEngine.PhysicMaterial;
using PhysicsMatCombine = UnityEngine.PhysicMaterialCombine;
#endif

/// <summary>
/// Builds the whole cozy room when the app starts: walls, a window that opens onto a view with weather and
/// day/night, a door to a hallway, a light switch, fireplace with flickering light and crackling 3D sound,
/// sofa, table, lamp, radio, bookshelf, plants, things to throw, a cat, teleport pads and the player.
/// Put this on one empty GameObject in an empty scene (the setup menu does that for you).
///
/// The player comes in two kinds:
///  • with ARCore installed (menu "VR Room > 4."): real walking, 3D hands, hand menu, own stereo lenses;
///  • without it: the first version (Google Cardboard, turning only).
/// In the Unity Editor you get the new player without the phone parts (mouse to look, W A S D to walk, M for the menu).
/// </summary>
public class VRRoomBuilder : MonoBehaviour
{
    Transform root;
    Light sunLight, ceilingLight;
    Renderer ceilingLamp, skyRend, sunDiscRend;
    readonly System.Collections.Generic.List<Renderer> outdoor = new System.Collections.Generic.List<Renderer>();
    GameObject stars, moon;
    WindowOpener window;
    Transform sofaSeat;
    Transform head;

    void Awake()
    {
        root = new GameObject("Room").transform;
        root.SetParent(transform, false);
        QualitySettings.antiAliasing = 4;
        QualitySettings.shadowDistance = 12f;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Run("Lighting", BuildLighting);
        Run("Walls", BuildShell);
        Run("Hallway", BuildHallway);
        Run("Window view", BuildWindowView);
        Run("Window", BuildWindow);
        Run("Fireplace", BuildFireplace);
        Run("Furniture", BuildFurniture);
        Run("Radio", BuildRadio);
        Run("Realistic furniture", MakeRealistic);
        Run("Throwables", BuildThrowables);

#if UNITY_EDITOR
        bool newPlayer = true, ar = false, phone = false;
#elif VRROOM_ARFOUNDATION
        bool newPlayer = true, ar = true, phone = true;
#else
        bool newPlayer = false, ar = false, phone = true;
#endif
        if (newPlayer)
        {
            Run("Player", () => BuildNewPlayer(ar, phone));
            Run("Pads", () => BuildPads(null));
        }
        else
        {
            CameraRig rig = null;
            Run("Player", () => rig = BuildPlayer());
            Run("Pads", () => BuildPads(rig));
            VRInput.CardboardActive = true;
            gameObject.AddComponent<CardboardSession>();
        }
        Run("Weather", BuildWeather);
        Run("Cat", BuildCat);
        DebugOverlay.Step("Room ready");
    }

    /// <summary>Build one part of the room; if it fails, report it on screen and carry on with the rest.</summary>
    static void Run(string name, System.Action build)
    {
        try { build(); }
        catch (System.Exception e)
        {
            Debug.LogError($"[VRRoom] {name} failed: {e.GetType().Name}: {e.Message}");
            DebugOverlay.Step($"{name} FAILED");
        }
    }

    // ---------- helpers ----------
    static Color C(string hex) => RoomMaterials.Hex(hex);

    GameObject Prim(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default, bool collider = true)
    {
        var go = GameObject.CreatePrimitive(t);
        go.name = name;
        go.transform.SetParent(parent ? parent : root, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = euler;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) Destroy(go.GetComponent<Collider>());
        return go;
    }

    GameObject Box(string name, Transform p, Vector3 pos, Vector3 size, string hex, Vector3 euler = default, bool collider = true)
        => Prim(PrimitiveType.Cube, name, p, pos, size, RoomMaterials.Lit(C(hex)), euler, collider);

    // Unity's cylinder is 2 m tall and 1 m wide, so convert radius/height into scale.
    GameObject Cyl(string name, Transform p, Vector3 pos, float r, float h, string hex, Vector3 euler = default, bool collider = false)
        => Prim(PrimitiveType.Cylinder, name, p, pos, new Vector3(r * 2f, h / 2f, r * 2f), RoomMaterials.Lit(C(hex)), euler, collider);

    GameObject Ball(string name, Transform p, Vector3 pos, float r, string hex, bool collider = false)
        => Prim(PrimitiveType.Sphere, name, p, pos, Vector3.one * r * 2f, RoomMaterials.Lit(C(hex)), default, collider);

    Transform Group(string name, Vector3 pos, float yaw = 0f)
    {
        var t = new GameObject(name).transform;
        t.SetParent(root, false);
        t.localPosition = pos;
        t.localEulerAngles = new Vector3(0f, yaw, 0f);
        return t;
    }

    Light PointLight(string name, Transform p, Vector3 pos, string hex, float intensity, float range)
    {
        var go = new GameObject(name);
        go.transform.SetParent(p ? p : root, false);
        go.transform.localPosition = pos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = C(hex);
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
        l.renderMode = LightRenderMode.ForcePixel;
        return l;
    }

    // ---------- room ----------
    void BuildLighting()
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.42f, 0.37f, 0.33f);
        RenderSettings.fog = false;

        var sun = new GameObject("Sunlight through window").AddComponent<Light>();
        sunLight = sun;
        sun.transform.SetParent(root, false);
        sun.type = LightType.Directional;
        sun.color = C("#fff1d6");
        sun.intensity = 1.1f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.6f;
        sun.transform.localEulerAngles = new Vector3(38f, 200f, 0f);

        ceilingLight = PointLight("Ceiling light", null, new Vector3(0f, 2.7f, 0f), "#ffe2b8", 0.7f, 9f);
    }

    void BuildShell()
    {
        // Floor with a wood-plank texture drawn in code.
        var floor = Prim(PrimitiveType.Cube, "Floor", root, new Vector3(0f, -0.05f, 0f), new Vector3(8f, 0.1f, 8f), RoomMaterials.Lit(Color.white, 0.35f));
        var fm = floor.GetComponent<Renderer>().sharedMaterial;
        fm.mainTexture = PlankTexture();
        fm.mainTextureScale = new Vector2(2.5f, 2.5f);

        Box("Ceiling", root, new Vector3(0f, 3.05f, 0f), new Vector3(8f, 0.1f, 8f), "#f4ece0");
        // Back wall, built around the door opening (x -2.7..-1.7, up to 2.1 m).
        Box("Back wall L", root, new Vector3(-3.35f, 1.5f, -4.05f), new Vector3(1.3f, 3f, 0.1f), "#d9c6ae");
        Box("Back wall R", root, new Vector3(1.15f, 1.5f, -4.05f), new Vector3(5.7f, 3f, 0.1f), "#d9c6ae");
        Box("Back wall top", root, new Vector3(-2.2f, 2.55f, -4.05f), new Vector3(1f, 0.9f, 0.1f), "#d9c6ae");
        Box("Left wall", root, new Vector3(-4.05f, 1.5f, 0f), new Vector3(0.1f, 3f, 8f), "#c98f6b");
        Box("Right wall", root, new Vector3(4.05f, 1.5f, 0f), new Vector3(0.1f, 3f, 8f), "#d9c6ae");
        // Window wall, built around an opening (x -1.7..1.7, y 0.8..2.5).
        Box("Window wall L", root, new Vector3(-2.85f, 1.5f, 4.05f), new Vector3(2.3f, 3f, 0.1f), "#d9c6ae");
        Box("Window wall R", root, new Vector3(2.85f, 1.5f, 4.05f), new Vector3(2.3f, 3f, 0.1f), "#d9c6ae");
        Box("Window wall bottom", root, new Vector3(0f, 0.4f, 4.05f), new Vector3(3.4f, 0.8f, 0.1f), "#d9c6ae");
        Box("Window wall top", root, new Vector3(0f, 2.75f, 4.05f), new Vector3(3.4f, 0.5f, 0.1f), "#d9c6ae");
        const string frame = "#f8f3ea";
        Box("Frame top", root, new Vector3(0f, 2.5f, 4f), new Vector3(3.5f, 0.08f, 0.12f), frame);
        Box("Sill", root, new Vector3(0f, 0.8f, 3.9f), new Vector3(3.7f, 0.08f, 0.3f), frame);
        Box("Frame L", root, new Vector3(-1.71f, 1.65f, 4f), new Vector3(0.08f, 1.75f, 0.12f), frame);
        Box("Frame R", root, new Vector3(1.71f, 1.65f, 4f), new Vector3(0.08f, 1.75f, 0.12f), frame);
        Box("Mullion", root, new Vector3(0f, 1.65f, 4f), new Vector3(0.05f, 1.75f, 0.08f), frame);
        Box("Transom", root, new Vector3(0f, 1.9f, 4f), new Vector3(3.4f, 0.05f, 0.08f), frame);
        // Skirting boards.
        Box("Skirting back L", root, new Vector3(-3.35f, 0.06f, -3.98f), new Vector3(1.3f, 0.12f, 0.03f), "#f4ece0");
        Box("Skirting back R", root, new Vector3(1.15f, 0.06f, -3.98f), new Vector3(5.7f, 0.12f, 0.03f), "#f4ece0");
        Box("Skirting left", root, new Vector3(-3.98f, 0.06f, 0f), new Vector3(0.03f, 0.12f, 8f), "#f4ece0");
        Box("Skirting right", root, new Vector3(3.98f, 0.06f, 0f), new Vector3(0.03f, 0.12f, 8f), "#f4ece0");
        // Rug.
        Cyl("Rug outer", root, new Vector3(-1f, 0.005f, 0.4f), 1.9f, 0.01f, "#8e3b46").transform.localScale = new Vector3(3.8f, 0.005f, 3.04f);
        Cyl("Rug band", root, new Vector3(-1f, 0.008f, 0.4f), 1.6f, 0.01f, "#e0a43a").transform.localScale = new Vector3(3.2f, 0.005f, 2.56f);
        Cyl("Rug inner", root, new Vector3(-1f, 0.011f, 0.4f), 1.45f, 0.01f, "#8e3b46").transform.localScale = new Vector3(2.9f, 0.005f, 2.32f);
        // Door behind the start position: push it open with your hand. It swings on its left hinge.
        var door = Group("Door", new Vector3(-2.2f, 0f, -3.98f));
        Box("Door trim", door, new Vector3(0f, 2.13f, 0f), new Vector3(1.12f, 0.08f, 0.08f), "#f4ece0");
        Box("Door trim L", door, new Vector3(-0.53f, 1.05f, 0f), new Vector3(0.06f, 2.1f, 0.08f), "#f4ece0");
        Box("Door trim R", door, new Vector3(0.53f, 1.05f, 0f), new Vector3(0.06f, 2.1f, 0.08f), "#f4ece0");
        var hinge = new GameObject("Door hinge").transform;
        hinge.SetParent(door, false);
        hinge.localPosition = new Vector3(-0.49f, 0f, 0f);
        Box("Door", hinge, new Vector3(0.49f, 1.05f, 0f), new Vector3(0.97f, 2.08f, 0.05f), "#6a432f");
        Box("Door panel 1", hinge, new Vector3(0.49f, 1.5f, 0.028f), new Vector3(0.7f, 0.7f, 0.01f), "#5b3a29", default, false);
        Box("Door panel 2", hinge, new Vector3(0.49f, 0.55f, 0.028f), new Vector3(0.7f, 0.7f, 0.01f), "#5b3a29", default, false);
        Ball("Door knob", hinge, new Vector3(0.87f, 1f, 0.05f), 0.04f, "#e0a43a", true);
        var swing = hinge.gameObject.AddComponent<DoorSwing>();
        swing.hinge = hinge;

        // Light switch next to the door.
        var sw = Group("Light switch", new Vector3(-1.45f, 1.25f, -3.985f));
        var plate = Box("Switch plate", sw, Vector3.zero, new Vector3(0.09f, 0.13f, 0.012f), "#f8f5ef");
        var rocker = Box("Switch rocker", sw, new Vector3(0f, 0f, 0.01f), new Vector3(0.035f, 0.06f, 0.014f), "#e6e0d6", default, false);
        var ls = plate.AddComponent<LightSwitch>();
        ls.rocker = rocker.transform;
        var pics = Group("Pictures", new Vector3(1f, 1.7f, -3.97f));
        Box("Frame 1", pics, Vector3.zero, new Vector3(0.62f, 0.82f, 0.03f), "#2a2420");
        Box("Canvas 1", pics, new Vector3(0f, 0f, 0.02f), new Vector3(0.52f, 0.72f, 0.01f), "#e0a43a");
        Prim(PrimitiveType.Sphere, "Sun dot", pics, new Vector3(0f, 0.05f, 0.025f), new Vector3(0.32f, 0.32f, 0.01f), RoomMaterials.Lit(C("#c8553d")), default, false);
        Box("Frame 2", pics, new Vector3(0.9f, 0.1f, 0f), new Vector3(0.62f, 0.48f, 0.03f), "#2a2420");
        Box("Canvas 2", pics, new Vector3(0.9f, 0.1f, 0.02f), new Vector3(0.52f, 0.38f, 0.01f), "#3f7d4f");
        // Ceiling lamp disc.
        var lampDisc = Prim(PrimitiveType.Cylinder, "Ceiling lamp", root, new Vector3(0f, 2.98f, 0f), new Vector3(0.6f, 0.02f, 0.6f),
            RoomMaterials.Emissive(C("#ffffff"), C("#fff2d6")), default, false);
        ceilingLamp = lampDisc.GetComponent<Renderer>();
        ls.lights = new[] { ceilingLight };
        ls.lampShade = ceilingLamp;
        ls.lampEmission = C("#fff2d6");
    }

    void BuildWindowView()
    {
        var v = Group("View outside", new Vector3(0f, 0f, 9f));
        skyRend = Prim(PrimitiveType.Cube, "Sky", v, new Vector3(0f, 4f, 3f), new Vector3(30f, 14f, 0.1f), RoomMaterials.Glow(C("#7cc4f0")), default, false).GetComponent<Renderer>();
        Outdoor(Prim(PrimitiveType.Cube, "Grass", v, new Vector3(0f, -0.3f, -2f), new Vector3(30f, 0.1f, 16f), RoomMaterials.Glow(C("#6fae5a")), default, true));
        sunDiscRend = Prim(PrimitiveType.Sphere, "Sun", v, new Vector3(3f, 3.6f, 2.8f), Vector3.one * 1.8f, RoomMaterials.Glow(C("#fff3c4")), default, false).GetComponent<Renderer>();
        Outdoor(Prim(PrimitiveType.Sphere, "Tree 1", v, new Vector3(2f, 0.9f, 1f), Vector3.one * 2.4f, RoomMaterials.Glow(C("#4f8f48")), default, false));
        Outdoor(Prim(PrimitiveType.Sphere, "Tree 2", v, new Vector3(4.5f, 0.6f, 0.5f), Vector3.one * 1.8f, RoomMaterials.Glow(C("#5d9e52")), default, false));
        Outdoor(Prim(PrimitiveType.Sphere, "Tree 3", v, new Vector3(-4f, 1.4f, 1.5f), new Vector3(2f, 3.2f, 2f), RoomMaterials.Glow(C("#3d7a45")), default, false));
        Outdoor(Prim(PrimitiveType.Sphere, "Tree 4", v, new Vector3(-2.4f, 0.9f, 0.5f), new Vector3(1.5f, 2.4f, 1.5f), RoomMaterials.Glow(C("#2f6a3a")), default, false));
        Outdoor(Prim(PrimitiveType.Sphere, "Cloud 1", v, new Vector3(-6f, 3.8f, 2.5f), new Vector3(2.4f, 0.9f, 1f), RoomMaterials.Glow(Color.white), default, false));
        Outdoor(Prim(PrimitiveType.Sphere, "Cloud 2", v, new Vector3(0.6f, 4.6f, 2.5f), new Vector3(2.6f, 0.8f, 1f), RoomMaterials.Glow(Color.white), default, false));
        // Night sky: the moon and stars (shown by the weather).
        moon = Prim(PrimitiveType.Sphere, "Moon", v, new Vector3(-2.5f, 4.3f, 2.8f), Vector3.one * 1.1f, RoomMaterials.Glow(C("#eef1f8")), default, false);
        moon.SetActive(false);
        stars = new GameObject("Stars");
        stars.transform.SetParent(v, false);
        var starMat = RoomMaterials.Glow(C("#fffbe8"));
        var sr = new System.Random(8);
        for (int i = 0; i < 70; i++)
        {
            var st = Prim(PrimitiveType.Quad, "Star", stars.transform, new Vector3((float)sr.NextDouble() * 22f - 11f, 2.2f + (float)sr.NextDouble() * 7f, 2.9f),
                Vector3.one * (0.04f + (float)sr.NextDouble() * 0.06f), starMat, new Vector3(0f, 180f, 45f), false);
            st.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
        stars.SetActive(false);
    }

    void BuildFireplace()
    {
        var f = Group("Fireplace", new Vector3(-3.75f, 0f, 0.5f));
        Box("Chimney breast", f, new Vector3(0f, 0.6f, 0f), new Vector3(0.5f, 1.2f, 1.9f), "#8c8279");
        Box("Mantel", f, new Vector3(0.06f, 1.24f, 0f), new Vector3(0.62f, 0.08f, 2.1f), "#5b3a29");
        Box("Firebox", f, new Vector3(0.26f, 0.45f, 0f), new Vector3(0.02f, 0.75f, 1.05f), "#1a1210", default, false);
        Box("Hearth", f, new Vector3(0.3f, 0.06f, 0f), new Vector3(0.4f, 0.12f, 1.3f), "#6f665e");
        Cyl("Log 1", f, new Vector3(0.25f, 0.13f, -0.1f), 0.05f, 0.55f, "#4a2f1f", new Vector3(90f, 30f, 0f));
        Cyl("Log 2", f, new Vector3(0.25f, 0.13f, 0.12f), 0.05f, 0.55f, "#3e2618", new Vector3(90f, -25f, 0f));

        var flames = new GameObject("Flames").transform;
        flames.SetParent(f, false);
        flames.localPosition = new Vector3(0.28f, 0.16f, 0f);
        var f1 = Prim(PrimitiveType.Sphere, "Flame 1", flames, new Vector3(0f, 0.17f, 0f), new Vector3(0.2f, 0.36f, 0.2f), RoomMaterials.Glow(C("#ff7a1a")), default, false);
        var f2 = Prim(PrimitiveType.Sphere, "Flame 2", flames, new Vector3(0f, 0.13f, -0.17f), new Vector3(0.15f, 0.26f, 0.15f), RoomMaterials.Glow(C("#ffb01f")), default, false);
        var f3 = Prim(PrimitiveType.Sphere, "Flame 3", flames, new Vector3(0f, 0.12f, 0.16f), new Vector3(0.15f, 0.24f, 0.15f), RoomMaterials.Glow(C("#ffcf3f")), default, false);

        var fireLight = PointLight("Fire light", f, new Vector3(0.9f, 0.6f, 0f), "#ff9a4a", 2.2f, 7f);
        fireLight.gameObject.AddComponent<Flicker>().flames = new[] { f1.transform, f2.transform, f3.transform };

        var sound = new GameObject("Fire sound");
        sound.transform.SetParent(f, false);
        sound.transform.localPosition = new Vector3(0.3f, 0.4f, 0f);
        sound.AddComponent<AudioSource>();
        var fs = sound.AddComponent<FireSound>();

        // Invisible box over the fire opening that you look at to switch the fire.
        var hit = Prim(PrimitiveType.Cube, "Fire switch", f, new Vector3(0.32f, 0.45f, 0f), new Vector3(0.14f, 0.75f, 1.05f), RoomMaterials.Lit(Color.black));
        hit.GetComponent<Renderer>().enabled = false;
        var sw = hit.AddComponent<Switchable>();
        sw.targetLight = fireLight;
        sw.glowObjects = new[] { flames.gameObject };
        sw.sound = fs.GetComponent<AudioSource>();

        // Mantel decorations and a painting.
        Cyl("Vase", f, new Vector3(0.05f, 1.38f, -0.7f), 0.06f, 0.2f, "#e8ddc9");
        Cyl("Jar", f, new Vector3(0.05f, 1.36f, -0.5f), 0.05f, 0.16f, "#2d6a8e");
        Box("Photo frame", f, new Vector3(0.05f, 1.42f, 0.6f), new Vector3(0.05f, 0.28f, 0.22f), "#3a2a20", default, false);
        Box("Photo", f, new Vector3(0.08f, 1.42f, 0.6f), new Vector3(0.01f, 0.22f, 0.16f), "#e0a43a", default, false);
        Box("Painting frame", f, new Vector3(0f, 2.15f, 0f), new Vector3(0.04f, 0.8f, 1.2f), "#3a2a20");
        Box("Painting", f, new Vector3(0.03f, 2.15f, 0f), new Vector3(0.01f, 0.68f, 1.08f), "#2d6a8e", default, false);
        Prim(PrimitiveType.Sphere, "Painted sun", f, new Vector3(0.04f, 2.27f, 0.25f), new Vector3(0.01f, 0.26f, 0.26f), RoomMaterials.Lit(C("#ffcf3f")), default, false);
        Box("Painted mountain", f, new Vector3(0.04f, 2.02f, -0.1f), new Vector3(0.01f, 0.3f, 0.3f), "#e8ddc9", new Vector3(45f, 0f, 0f), false);
    }

    void BuildFurniture()
    {
        // Sofa facing the fire (its front is local -z, turned to face -x).
        var sofa = Group("Sofa", new Vector3(0.9f, 0f, 0.5f), 90f);
        Box("Base", sofa, new Vector3(0f, 0.22f, 0f), new Vector3(2.2f, 0.3f, 0.9f), "#2f5d73");
        Box("Cushion L", sofa, new Vector3(-0.53f, 0.45f, -0.03f), new Vector3(1.03f, 0.16f, 0.8f), "#3b7390");
        Box("Cushion R", sofa, new Vector3(0.53f, 0.45f, -0.03f), new Vector3(1.03f, 0.16f, 0.8f), "#3b7390");
        Box("Back", sofa, new Vector3(0f, 0.72f, 0.38f), new Vector3(2.2f, 0.7f, 0.2f), "#2f5d73");
        Box("Arm L", sofa, new Vector3(-1.15f, 0.45f, 0f), new Vector3(0.2f, 0.6f, 0.9f), "#2f5d73");
        Box("Arm R", sofa, new Vector3(1.15f, 0.45f, 0f), new Vector3(0.2f, 0.6f, 0.9f), "#2f5d73");
        // Where your head goes when you "Sit on sofa" (on the left cushion, facing the fire).
        sofaSeat = new GameObject("Sofa seat (head)").transform;
        sofaSeat.SetParent(sofa, false);
        sofaSeat.localPosition = new Vector3(-0.53f, 1.15f, 0.08f);
        sofaSeat.localEulerAngles = new Vector3(0f, 180f, 0f);

        var table = Group("Coffee table", new Vector3(-1.1f, 0f, 0.5f));
        Box("Top", table, new Vector3(0f, 0.42f, 0f), new Vector3(0.7f, 0.05f, 1.2f), "#7a4a2c");
        Box("Shelf", table, new Vector3(0f, 0.2f, 0f), new Vector3(0.6f, 0.03f, 1.1f), "#6a3f25");
        foreach (var p in new[] { new Vector2(-0.28f, -0.53f), new Vector2(0.28f, -0.53f), new Vector2(-0.28f, 0.53f), new Vector2(0.28f, 0.53f) })
            Cyl("Leg", table, new Vector3(p.x, 0.2f, p.y), 0.025f, 0.4f, "#3a2a20");
        Box("Book 2", table, new Vector3(0.2f, 0.22f, 0.2f), new Vector3(0.22f, 0.04f, 0.3f), "#2d6a8e", default, false);

        // Floor lamp you can switch on and off by looking at the shade.
        var lamp = Group("Floor lamp", new Vector3(1.1f, 0f, 2.1f));
        Cyl("Base", lamp, new Vector3(0f, 0.02f, 0f), 0.18f, 0.04f, "#2a2420");
        Cyl("Pole", lamp, new Vector3(0f, 0.8f, 0f), 0.018f, 1.6f, "#2a2420");
        var shade = Prim(PrimitiveType.Cylinder, "Shade", lamp, new Vector3(0f, 1.65f, 0f), new Vector3(0.5f, 0.15f, 0.5f),
            RoomMaterials.Emissive(C("#f7d79a"), C("#c9902f")));
        var bulb = Prim(PrimitiveType.Sphere, "Bulb", lamp, new Vector3(0f, 1.47f, 0f), Vector3.one * 0.1f, RoomMaterials.Glow(C("#fff6d8")), default, false);
        var lampLight = PointLight("Lamp light", lamp, new Vector3(0f, 1.4f, 0f), "#ffd08a", 1.6f, 5f);
        var lampSwitch = shade.AddComponent<Switchable>();
        lampSwitch.targetLight = lampLight;
        lampSwitch.glowObjects = new[] { bulb };
        lampSwitch.emissiveRenderer = shade.GetComponent<Renderer>();
        lampSwitch.emissionOn = C("#c9902f");

        // Bookshelf on the right wall, facing into the room.
        var shelf = Group("Bookshelf", new Vector3(3.8f, 0f, -1.2f), 90f);
        Box("Side L", shelf, new Vector3(-0.75f, 1.05f, 0f), new Vector3(0.04f, 2.1f, 0.34f), "#5b3a29");
        Box("Side R", shelf, new Vector3(0.75f, 1.05f, 0f), new Vector3(0.04f, 2.1f, 0.34f), "#5b3a29");
        Box("Back panel", shelf, new Vector3(0f, 1.05f, 0.16f), new Vector3(1.5f, 2.1f, 0.02f), "#3a2a20");
        foreach (float y in new[] { 0.3f, 0.9f, 1.5f, 2.1f })
            Box("Shelf board", shelf, new Vector3(0f, y, 0f), new Vector3(1.5f, 0.04f, 0.34f), "#6a432f");
        string[] bookCols = { "#b23a48", "#2d6a8e", "#e0a43a", "#3f7d4f", "#6b4c9a", "#e8ddc9", "#1f3b4d", "#c8553d" };
        var rnd = new System.Random(3);
        foreach (float s in new[] { 0.32f, 0.92f, 1.52f })
        {
            float x = -0.7f;
            while (x < 0.62f)
            {
                if (rnd.NextDouble() < 0.12) { x += 0.12f; continue; }
                float w = 0.035f + (float)rnd.NextDouble() * 0.05f, h = 0.26f + (float)rnd.NextDouble() * 0.16f;
                Box("Book", shelf, new Vector3(x + w / 2f, s + h / 2f, 0f), new Vector3(w, h, 0.2f), bookCols[rnd.Next(bookCols.Length)], default, false);
                x += w + 0.004f;
            }
        }
        Cyl("Shelf pot", shelf, new Vector3(-0.4f, 2.21f, 0f), 0.08f, 0.18f, "#c8553d");
        Ball("Shelf plant", shelf, new Vector3(-0.4f, 2.35f, 0f), 0.13f, "#3f7d4f");

        // Armchair turned towards the middle of the room.
        var chair = Group("Armchair", new Vector3(2.7f, 0f, -2.4f), 130f);
        Box("Seat", chair, new Vector3(0f, 0.25f, 0f), new Vector3(0.85f, 0.34f, 0.8f), "#c8553d");
        Box("Back", chair, new Vector3(0f, 0.7f, 0.33f), new Vector3(0.85f, 0.7f, 0.16f), "#c8553d");
        Box("Arm L", chair, new Vector3(-0.45f, 0.45f, 0f), new Vector3(0.14f, 0.5f, 0.8f), "#a9432f");
        Box("Arm R", chair, new Vector3(0.45f, 0.45f, 0f), new Vector3(0.14f, 0.5f, 0.8f), "#a9432f");

        // Plants by the window.
        var p1 = Group("Big plant", new Vector3(2.6f, 0f, 3.4f));
        Cyl("Pot", p1, new Vector3(0f, 0.22f, 0f), 0.24f, 0.44f, "#e8ddc9", default, true);
        Ball("Leaves 1", p1, new Vector3(0f, 0.85f, 0f), 0.38f, "#3f7d4f");
        Ball("Leaves 2", p1, new Vector3(0.2f, 1.15f, 0.1f), 0.26f, "#4f9a5c");
        Ball("Leaves 3", p1, new Vector3(-0.18f, 1.05f, -0.05f), 0.24f, "#356c43");
        var p2 = Group("Tall plant", new Vector3(-2.5f, 0f, 3.5f));
        Cyl("Pot", p2, new Vector3(0f, 0.15f, 0f), 0.15f, 0.3f, "#c8553d", default, true);
        Prim(PrimitiveType.Sphere, "Leaves", p2, new Vector3(0f, 0.8f, 0f), new Vector3(0.45f, 1f, 0.45f), RoomMaterials.Lit(C("#2f6a3a")), default, false);
        Prim(PrimitiveType.Sphere, "Leaves 2", p2, new Vector3(0.12f, 0.6f, 0.05f), new Vector3(0.25f, 0.5f, 0.25f), RoomMaterials.Lit(C("#3f7d4f")), default, false);
    }

    CameraRig BuildPlayer()
    {
        var rigGo = new GameObject("Player");
        rigGo.transform.position = new Vector3(0f, 0f, -2.5f);
        var rig = rigGo.AddComponent<CameraRig>();

        // Eye height. On the phone the tracking only turns the head, so we add a standing height.
        var offset = new GameObject("Eye height").transform;
        offset.SetParent(rigGo.transform, false);
        offset.localPosition = new Vector3(0f, 1.6f, 0f);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(offset, false);
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = C("#1b1410");
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 60f;
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<HeadTracker>();
        camGo.AddComponent<GazePointer>();
        head = camGo.transform;
        return rig;
    }

    void BuildPads(CameraRig rig)
    {
        var pads = Group("Teleport pads", Vector3.zero);
        Vector3[] spots =
        {
            new Vector3(0f, 0.015f, -2.5f),   // start
            new Vector3(-1.9f, 0.015f, -1.3f),
            new Vector3(0.6f, 0.015f, 2.9f),
            new Vector3(2.6f, 0.015f, -0.9f),
            new Vector3(-2.4f, 0.015f, 2.8f),
            new Vector3(-1.75f, 0.015f, -3.1f),  // by the door and the light switch
            new Vector3(0.05f, 0.015f, -0.75f),  // by the radio and the sofa
        };
        for (int i = 0; i < spots.Length; i++)
        {
            var pad = Prim(PrimitiveType.Cylinder, "Pad " + i, pads, spots[i], new Vector3(0.64f, 0.01f, 0.64f), RoomMaterials.Glow(C("#ff8a3d")));
            var tp = pad.AddComponent<TeleportPad>();
            tp.rig = rig;
            pad.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            pad.GetComponent<Collider>().isTrigger = true; // thrown things roll over it
            if (i == 0) tp.SetAvailable(false);
        }
    }

    void Outdoor(GameObject go) => outdoor.Add(go.GetComponent<Renderer>());

    // ---------- hallway behind the door ----------
    void BuildHallway()
    {
        var h = Group("Hallway", new Vector3(-2.2f, 0f, -5.1f));
        var floor = Prim(PrimitiveType.Cube, "Hall floor", h, new Vector3(0f, -0.05f, 0f), new Vector3(1.8f, 0.1f, 2.1f), RoomMaterials.Lit(Color.white, 0.35f));
        var fm = floor.GetComponent<Renderer>().sharedMaterial;
        fm.mainTexture = PlankTexture();
        fm.mainTextureScale = new Vector2(0.6f, 0.6f);
        Box("Hall ceiling", h, new Vector3(0f, 2.65f, 0f), new Vector3(1.8f, 0.1f, 2.1f), "#f4ece0");
        Box("Hall wall L", h, new Vector3(-0.95f, 1.3f, 0f), new Vector3(0.1f, 2.7f, 2.1f), "#e3d2bd");
        Box("Hall wall R", h, new Vector3(0.95f, 1.3f, 0f), new Vector3(0.1f, 2.7f, 2.1f), "#e3d2bd");
        Box("Hall end", h, new Vector3(0f, 1.3f, -1.1f), new Vector3(1.9f, 2.7f, 0.1f), "#c98f6b");
        Box("Hall frame", h, new Vector3(0f, 1.5f, -1.04f), new Vector3(0.5f, 0.65f, 0.03f), "#2a2420");
        Box("Hall picture", h, new Vector3(0f, 1.5f, -1.02f), new Vector3(0.42f, 0.57f, 0.01f), "#3f7d4f", default, false);
        Box("Shoe rack", h, new Vector3(0.65f, 0.2f, -0.4f), new Vector3(0.3f, 0.4f, 0.8f), "#6a432f");
        Box("Shoes", h, new Vector3(0.65f, 0.45f, -0.55f), new Vector3(0.12f, 0.08f, 0.26f), "#c8553d", default, false);
        var rack = Group("Coat stand", new Vector3(-2.8f, 0f, -5.8f));
        Cyl("Stand", rack, new Vector3(0f, 0.9f, 0f), 0.025f, 1.8f, "#3a2a20");
        Cyl("Stand foot", rack, new Vector3(0f, 0.02f, 0f), 0.2f, 0.04f, "#3a2a20");
        Prim(PrimitiveType.Capsule, "Coat", rack, new Vector3(0.12f, 1.25f, 0f), new Vector3(0.32f, 0.45f, 0.22f), RoomMaterials.Lit(C("#2d6a8e")), default, false);
        PointLight("Hall light", h, new Vector3(0f, 2.4f, 0f), "#ffd9a0", 0.6f, 4f);
    }

    // ---------- window that opens, with curtains ----------
    void BuildWindow()
    {
        const string frame = "#f8f3ea";
        var glass = RoomMaterials.Transparent(new Color(0.8f, 0.92f, 1f, 0.12f));
        // Fixed upper panes.
        Prim(PrimitiveType.Cube, "Upper glass", root, new Vector3(0f, 2.2f, 4.02f), new Vector3(3.4f, 0.6f, 0.01f), glass, default, true);

        // The lower panes slide up as one sash.
        var sash = Group("Window sash", new Vector3(0f, 0f, 3.95f));
        Box("Sash bottom", sash, new Vector3(0f, 0.87f, 0f), new Vector3(3.4f, 0.06f, 0.05f), frame);
        Box("Sash top", sash, new Vector3(0f, 1.86f, 0f), new Vector3(3.4f, 0.05f, 0.05f), frame);
        Box("Sash middle", sash, new Vector3(0f, 1.36f, 0f), new Vector3(0.04f, 1f, 0.05f), frame);
        Prim(PrimitiveType.Cube, "Lower glass", sash, new Vector3(0f, 1.36f, 0f), new Vector3(3.36f, 0.96f, 0.01f), glass, default, true);
        var handle = Box("Window handle", sash, new Vector3(0.45f, 0.93f, -0.05f), new Vector3(0.16f, 0.03f, 0.05f), "#c9a55a");
        handle.GetComponent<Renderer>().sharedMaterial.SetFloat("_Glossiness", 0.8f);
        // A bigger, invisible grab area around the handle, so it's easy to pinch.
        var grab = Prim(PrimitiveType.Cube, "Handle grab area", sash, new Vector3(0.45f, 0.93f, -0.07f), new Vector3(0.3f, 0.14f, 0.14f), RoomMaterials.Lit(Color.black));
        grab.GetComponent<Renderer>().enabled = false;
        grab.GetComponent<Collider>().isTrigger = true;
        window = sash.gameObject.AddComponent<WindowOpener>();
        window.sash = sash;

        // Curtain rod and two curtains that move in the breeze when the window is open.
        Cyl("Curtain rod", root, new Vector3(0f, 2.68f, 3.86f), 0.02f, 4.4f, "#3a2a20", new Vector3(0f, 0f, 90f));
        var curtains = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? -1.95f : 1.95f;
            var pivot = Group("Curtain " + (i + 1), new Vector3(x, 2.66f, 3.84f));
            for (int f = 0; f < 4; f++) // folds
                Box("Fold", pivot, new Vector3(-0.21f + f * 0.14f, -1.25f, (f % 2) * 0.03f), new Vector3(0.15f, 2.5f, 0.03f), f % 2 == 0 ? "#8e3b46" : "#7d3340", default, false);
            curtains[i] = pivot;
        }
        window.curtains = curtains;
    }

    // ---------- radio on a side table next to the sofa ----------
    void BuildRadio()
    {
        var t = Group("Side table", new Vector3(0.9f, 0f, -1.0f));
        Box("Table top", t, new Vector3(0f, 0.53f, 0f), new Vector3(0.46f, 0.04f, 0.46f), "#7a4a2c");
        foreach (var p in new[] { new Vector2(-0.19f, -0.19f), new Vector2(0.19f, -0.19f), new Vector2(-0.19f, 0.19f), new Vector2(0.19f, 0.19f) })
            Cyl("Leg", t, new Vector3(p.x, 0.26f, p.y), 0.02f, 0.52f, "#3a2a20");

        var r = Group("Radio", new Vector3(0.9f, 0.55f, -1.0f), -42f);
        var body = Box("Radio body", r, new Vector3(0f, 0.09f, 0f), new Vector3(0.32f, 0.18f, 0.12f), "#6b3f2a");
        body.GetComponent<Renderer>().sharedMaterial.SetFloat("_Glossiness", 0.55f);
        Box("Speaker grille", r, new Vector3(-0.07f, 0.09f, 0.061f), new Vector3(0.14f, 0.13f, 0.005f), "#cdb894", default, false);
        for (int i = 0; i < 5; i++)
            Box("Grille line", r, new Vector3(-0.07f, 0.04f + i * 0.025f, 0.0645f), new Vector3(0.13f, 0.004f, 0.002f), "#8c7a5c", default, false);
        var dial = Prim(PrimitiveType.Cube, "Dial light", r, new Vector3(0.08f, 0.125f, 0.0615f), new Vector3(0.12f, 0.04f, 0.004f),
            RoomMaterials.Emissive(C("#3a2a1a"), Color.black), default, false);
        Cyl("Knob", r, new Vector3(0.08f, 0.055f, 0.065f), 0.018f, 0.02f, "#2a2420", new Vector3(90f, 0f, 0f));
        Cyl("Antenna", r, new Vector3(0.12f, 0.3f, -0.03f), 0.004f, 0.3f, "#c0c0c0", new Vector3(0f, 0f, -20f));
        var radio = body.AddComponent<Radio>();
        radio.dialLight = dial.GetComponent<Renderer>();
        radio.display = RoomMaterials.Text(r, "OFF", new Vector3(0.08f, 0.125f, 0.065f), 0.016f, C("#ffcf8a"));
        radio.display.transform.localEulerAngles = new Vector3(0f, 180f, 0f);
        string[] cols = { "#c8553d", "#e8ddc9", "#e8ddc9", "#e8ddc9" };
        var kinds = new[] { RadioButton.Kind.Power, RadioButton.Kind.Next, RadioButton.Kind.VolumeDown, RadioButton.Kind.VolumeUp };
        for (int i = 0; i < 4; i++)
        {
            var b = Prim(PrimitiveType.Cylinder, "Radio button", r, new Vector3(0.02f + i * 0.04f, 0.186f, 0.01f), new Vector3(0.026f, 0.006f, 0.026f), RoomMaterials.Lit(C(cols[i])), default, true);
            var rb = b.AddComponent<RadioButton>();
            rb.kind = kinds[i];
            rb.radio = radio;
        }
        var labels = RoomMaterials.Text(r, "ON  NEXT  -  +", new Vector3(0.08f, 0.19f, 0.045f), 0.008f, C("#2a2420"));
        labels.transform.localEulerAngles = new Vector3(90f, 180f, 0f);
    }

    // ---------- realistic furniture and surfaces (menu "VR Room > 5.") ----------
    bool realSofa;

    /// <summary>Removes a group's simple shapes, except the children named in keep.</summary>
    static void Clear(Transform group, params string[] keep)
    {
        for (int i = group.childCount - 1; i >= 0; i--)
        {
            var c = group.GetChild(i);
            if (System.Array.IndexOf(keep, c.name) >= 0) continue;
            c.gameObject.SetActive(false);
            Destroy(c.gameObject);
        }
    }

    static void Remove(Transform group, params string[] names)
    {
        foreach (var n in names)
        {
            var c = group.Find(n);
            if (c) { c.gameObject.SetActive(false); Destroy(c.gameObject); }
        }
    }

    /// <summary>Highest point of a placed model, in its parent's space (for putting things on top).</summary>
    static float Top(GameObject g)
    {
        float top = float.MinValue;
        foreach (var r in g.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, r.bounds.max.y);
        return g.transform.parent ? g.transform.parent.InverseTransformPoint(new Vector3(0f, top, 0f)).y : top;
    }

    void Retexture(Transform t, string tex, float brighten, float texSize, float smooth)
    {
        var r = t.GetComponent<Renderer>();
        if (!r) return;
        var sc = t.lossyScale;
        float w = Mathf.Max(sc.x, sc.z);
        var m = RealisticRoom.Surface(tex, r.sharedMaterial.color * brighten, new Vector2(w / texSize, sc.y / texSize), smooth);
        if (m) r.sharedMaterial = m;
    }

    void MakeRealistic()
    {
        int done = 0;

        // Floor, walls, ceiling, chimney and rug.
        var floor = root.Find("Floor");
        var parquet = RealisticRoom.Surface("herringbone_parquet", Color.white, new Vector2(8f / 3.4f, 8f / 3.4f), 0.4f);
        if (floor && parquet) { floor.GetComponent<Renderer>().sharedMaterial = parquet; done++; }
        foreach (var t in root.GetComponentsInChildren<Transform>())
        {
            string n = t.name;
            if (n.StartsWith("Back wall") || n.StartsWith("Left wall") || n.StartsWith("Right wall") || n.StartsWith("Window wall") || n.StartsWith("Hall wall") || n == "Hall end")
                Retexture(t, "plastered_wall", 1.3f, 2f, 0.1f);
            else if (n == "Ceiling" || n == "Hall ceiling")
            {
                var r = t.GetComponent<Renderer>();
                var m = RealisticRoom.Surface("plastered_wall", r.sharedMaterial.color * 1.15f, new Vector2(3f, 3f), 0.05f, 0.5f);
                if (m) r.sharedMaterial = m;
            }
        }
        var fire = root.Find("Fireplace");
        if (fire)
        {
            var breast = fire.Find("Chimney breast");
            var brick = RealisticRoom.Surface("factory_brick", new Color(1.1f, 1.05f, 1f), new Vector2(1.9f / 1.5f, 1.2f / 1.5f), 0.1f);
            if (breast && brick) breast.GetComponent<Renderer>().sharedMaterial = brick;
        }
        var rug = root.Find("Rug outer");
        var teddy = RealisticRoom.Surface("curly_teddy_checkered", Color.white, new Vector2(6f, 6f), 0.05f, 1.5f);
        if (rug && teddy)
        {
            rug.GetComponent<Renderer>().sharedMaterial = teddy;
            Remove(root, "Rug band", "Rug inner");
        }

        // Sofa (front is local -z): a leather chesterfield.
        var sofa = root.Find("Sofa");
        if (sofa && RealisticRoom.Place("sofa_02", sofa, new Vector3(0f, 0f, 0.02f), 0f, new Vector3(2.1f, 0f, 0.95f), shine: 0.4f))
        {
            Clear(sofa, "Sofa seat (head)", "sofa_02");
            realSofa = true;
            done++;
        }

        var table = root.Find("Coffee table");
        if (table && RealisticRoom.Place("modern_coffee_table_01", table, Vector3.zero, 0f, new Vector3(0.7f, 0f, 1.2f), RealisticRoom.Collide.Mesh, false, 0f, 0.2f))
        { Clear(table, "modern_coffee_table_01"); done++; }

        var side = root.Find("Side table");
        if (side && RealisticRoom.Place("side_table_01", side, Vector3.zero, 0f, new Vector3(0f, 0.55f, 0f)))
        { Clear(side, "side_table_01"); done++; }

        var chair = root.Find("Armchair");
        if (chair && RealisticRoom.Place("modern_arm_chair_01", chair, Vector3.zero, 0f, new Vector3(0.9f, 0f, 0.95f), shine: 0.35f))
        { Clear(chair, "modern_arm_chair_01"); done++; }

        // Bookshelf: a wooden cube shelf (its front is the model's side, hence the turn), books and a little plant on top.
        var shelf = root.Find("Bookshelf");
        GameObject cubes = shelf ? RealisticRoom.Place("wooden_display_shelves_01", shelf, Vector3.zero, 0f, new Vector3(1.5f, 2.1f, 0.4f), RealisticRoom.Collide.Mesh, false, -90f) : null;
        if (cubes)
        {
            Clear(shelf, "wooden_display_shelves_01");
            float top = Top(cubes);
            RealisticRoom.Place("book_encyclopedia_set_01", shelf, new Vector3(-0.22f, top, 0f), 0f, new Vector3(0.6f, 0f, 0f), RealisticRoom.Collide.Box);
            RealisticRoom.Place("potted_plant_04", shelf, new Vector3(0.38f, top, 0f), 0f, new Vector3(0f, 0.3f, 0f), RealisticRoom.Collide.Box);
            done++;
        }

        var big = root.Find("Big plant");
        if (big && RealisticRoom.Place("potted_plant_02", big, Vector3.zero, 30f, new Vector3(0f, 1f, 0f), RealisticRoom.Collide.Box)) { Clear(big, "potted_plant_02"); done++; }
        var tall = root.Find("Tall plant");
        if (tall && RealisticRoom.Place("potted_plant_01", tall, Vector3.zero, 0f, new Vector3(0f, 1.5f, 0f), RealisticRoom.Collide.Box)) { Clear(tall, "potted_plant_01"); done++; }

        // Fireplace: an oil painting above, a mantel clock and a vase on the mantel (the fireplace faces +x).
        if (fire)
        {
            if (RealisticRoom.Place("fancy_picture_frame_01", fire, new Vector3(-0.22f, 2.15f, 0f), 0f, new Vector3(0f, 0.8f, 1.2f), RealisticRoom.Collide.None, true, 90f))
                Remove(fire, "Painting frame", "Painting", "Painted sun", "Painted mountain");
            if (RealisticRoom.Place("mantel_clock_01", fire, new Vector3(0.05f, 1.28f, 0f), 0f, new Vector3(0f, 0f, 0.38f), RealisticRoom.Collide.Box, false, 90f))
                done++;
            if (RealisticRoom.Place("ceramic_vase_01", fire, new Vector3(0.05f, 1.28f, -0.7f), 0f, new Vector3(0f, 0.3f, 0f), RealisticRoom.Collide.Box, shine: 0.6f))
                Remove(fire, "Vase", "Jar");
        }

        // A clock on the right wall, facing into the room.
        RealisticRoom.Place("wall_clock", root, new Vector3(3.97f, 2.05f, 1.3f), 0f, new Vector3(0f, 0.36f, 0.36f), RealisticRoom.Collide.None, true, -90f);

        if (done > 0)
        {
            // Shiny things (leather, glass, varnish) reflect the room.
            var probe = new GameObject("Room reflections").AddComponent<ReflectionProbe>();
            probe.transform.SetParent(root, false);
            probe.transform.localPosition = new Vector3(0f, 1.4f, 0f);
            probe.size = new Vector3(8f, 3f, 8f);
            probe.boxProjection = true;
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.resolution = 128;
            DebugOverlay.Step($"Realistic room: {done} parts");
        }
        else DebugOverlay.Step("Simple room (run 'VR Room > 5.' for the realistic one)");
    }

    /// <summary>Lays a cushion on the real sofa's seat (found by looking straight down onto it), resting until touched.</summary>
    static void SitOnSeat(Transform cushion, Transform sofa)
    {
        Physics.SyncTransforms();
        var lp = cushion.localPosition;
        Vector3 from = sofa.TransformPoint(new Vector3(lp.x, 2f, -0.08f));
        var col = cushion.GetComponent<Collider>();
        if (col) col.enabled = false;
        foreach (var hit in Physics.RaycastAll(from, Vector3.down, 2.5f))
        {
            if (!hit.collider.transform.IsChildOf(sofa)) continue;
            // Leaning back a little against the backrest.
            cushion.position = hit.point + Vector3.up * 0.2f + sofa.TransformDirection(Vector3.forward) * 0.12f;
            cushion.rotation = sofa.rotation * Quaternion.Euler(18f, lp.x < 0f ? -8f : 8f, 0f);
            break;
        }
        if (col) col.enabled = true;
        var rb = cushion.GetComponent<Rigidbody>();
        if (rb) rb.Sleep();
        var g = cushion.GetComponent<Grabbable>();
        if (g) g.SetHome();
    }

    // ---------- things you can pick up and throw ----------
    GameObject Throwable(GameObject go, float mass, PhysicsMat bounce = null)
    {
        go.transform.SetParent(root, true);
        var rb = go.AddComponent<Rigidbody>();
        rb.mass = mass;
        if (bounce != null) go.GetComponent<Collider>().sharedMaterial = bounce;
        go.AddComponent<Grabbable>();
        return go;
    }

    void BuildThrowables()
    {
        var sofa = root.Find("Sofa");
        var table = root.Find("Coffee table");
        // On the realistic sofa the cushions start a little further forward, so they settle on the seat.
        float pz = realSofa ? 0.1f : 0.22f, py = realSofa ? 0.78f : 0.72f;
        var p1 = Throwable(Box("Pillow 1", sofa, new Vector3(-0.7f, py, pz), new Vector3(0.4f, 0.4f, 0.12f), "#e0a43a", new Vector3(15f, -10f, 0f)), 0.4f);
        var p2 = Throwable(Box("Pillow 2", sofa, new Vector3(0.75f, py, pz), new Vector3(0.4f, 0.4f, 0.12f), "#e8ddc9", new Vector3(15f, 10f, 0f)), 0.4f);
        var fabric = RealisticRoom.Surface("curly_teddy_checkered", Color.white, Vector2.one, 0.05f, 1.5f);
        if (fabric) { p1.GetComponent<Renderer>().sharedMaterial = fabric; p2.GetComponent<Renderer>().sharedMaterial = fabric; }
        if (realSofa) { SitOnSeat(p1.transform, sofa); SitOnSeat(p2.transform, sofa); }
        Throwable(Cyl("Mug", table, new Vector3(0.1f, 0.505f, -0.25f), 0.045f, 0.1f, "#f4ece0", default, true), 0.3f);
        Throwable(Box("Book", table, new Vector3(-0.05f, 0.465f, 0.2f), new Vector3(0.26f, 0.04f, 0.36f), "#c8553d", new Vector3(0f, 20f, 0f)), 0.5f);

        var bouncy = new PhysicsMat { bounciness = 0.75f, dynamicFriction = 0.4f, staticFriction = 0.4f, bounceCombine = PhysicsMatCombine.Maximum };
        var ball = Throwable(Ball("Ball", root, new Vector3(-0.3f, 0.11f, -0.9f), 0.11f, "#d94a3a", true), 0.25f, bouncy);
        Prim(PrimitiveType.Sphere, "Ball stripe", ball.transform, Vector3.zero, new Vector3(1.01f, 0.25f, 1.01f), RoomMaterials.Lit(C("#f8f3ea")), default, false);
        string[] blockCols = { "#2d6a8e", "#e0a43a", "#3f7d4f", "#c8553d" };
        Vector3[] blockPos = { new Vector3(-0.75f, 0.04f, -0.95f), new Vector3(-0.66f, 0.04f, -0.95f), new Vector3(-0.705f, 0.12f, -0.95f), new Vector3(-0.85f, 0.04f, -0.75f) };
        for (int i = 0; i < 4; i++)
            Throwable(Box("Toy block", root, blockPos[i], Vector3.one * 0.08f, blockCols[i]), 0.15f);
    }

    // ---------- the new player: real walking, hands, menu ----------
    void BuildNewPlayer(bool ar, bool phone)
    {
        var rigGo = new GameObject("Player");
        rigGo.SetActive(false);
        rigGo.transform.position = new Vector3(0f, 0f, -2.5f);
        var offset = new GameObject("Camera Offset");
        offset.transform.SetParent(rigGo.transform, false);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(offset.transform, false);
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = C("#1b1410");
        cam.nearClipPlane = 0.03f;
        cam.farClipPlane = 60f;
        cam.fieldOfView = 70f;
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<TrackedHead>();
        var gaze = camGo.AddComponent<GazePointer>();
        gaze.fuseOnlyPadsAndMenu = ar;
        camGo.AddComponent<Footsteps>().rig = rigGo.transform;
        head = camGo.transform;

        DebugOverlay.Step("Camera made");
        if (ar)
        {
            ArSystem.Create(rigGo, offset, cam);
            DebugOverlay.Step("ARCore parts added");
        }
        var space = rigGo.AddComponent<PlaySpace>();
        space.head = camGo.transform;
        space.arMode = ar;
        space.startPosition = new Vector3(0f, 0f, -2.5f);
        space.startYaw = 0f;
        rigGo.SetActive(true);

        StereoRenderer stereo = null;
        if (phone)
        {
            stereo = camGo.AddComponent<StereoRenderer>();
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
        }

        DebugOverlay.Step("Player ready");
        var handsGo = new GameObject("Hands");
        var tracking = handsGo.AddComponent<HandTracking>();
        tracking.Init(rigGo.transform);
        foreach (var hand in tracking.Both)
        {
            var hg = new GameObject(hand.isRight ? "Right hand" : "Left hand");
            hg.transform.SetParent(handsGo.transform, false);
            hg.AddComponent<HandVisual>().hand = hand;
            hg.AddComponent<HandInteractor>().hand = hand;
        }

        var menu = new GameObject("Menu").AddComponent<HandMenu>();
        menu.head = camGo.transform;
        menu.sofaSeat = sofaSeat;
        menu.stereo = stereo;
    }

    // ---------- weather, day and night ----------
    void BuildWeather()
    {
        var go = new GameObject("Weather");
        go.transform.SetParent(root, false);
        var w = go.AddComponent<Weather>();
        w.sun = sunLight;
        w.sky = skyRend;
        w.sunDisc = sunDiscRend;
        w.moon = moon;
        w.stars = stars;
        w.outdoorTinted = outdoor.ToArray();
        w.window = window;
        w.rain = Weather.MakeRain(go.transform, new Vector3(0f, 7f, 8.7f));

        w.rainSound = Snd(go.transform, "Rain sound", new Vector3(0f, 1.6f, 4.3f), 0.7f);
        w.ambience = Snd(go.transform, "Outside sound", new Vector3(0f, 1.8f, 4.4f), 0.8f);
        w.thunderSound = Snd(go.transform, "Thunder", new Vector3(0f, 5f, 12f), 0.3f);
        w.thunderSound.loop = false;
    }

    static AudioSource Snd(Transform parent, string name, Vector3 pos, float blend)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        var a = ProceduralAudio.Source(g, true, 0.5f, true);
        a.spatialBlend = blend;
        a.maxDistance = 14f;
        a.minDistance = 1.5f;
        return a;
    }

    void BuildCat()
    {
        var go = new GameObject("Cat");
        go.transform.SetParent(root, false);
        go.transform.position = new Vector3(-1.9f, 0f, -0.9f);
        go.transform.rotation = Quaternion.Euler(0f, 60f, 0f);
        var cat = go.AddComponent<Cat>();
        cat.player = head ? head : Camera.main ? Camera.main.transform : null;
        cat.sofaSeat = new Vector3(0.85f, 0.53f, 0.5f);
        cat.sofaFront = new Vector3(0.2f, 0f, 0.5f);
    }

    static Texture2D PlankTexture()
    {
        const int size = 512, rows = 8, rowH = size / rows;
        var tex = new Texture2D(size, size, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
        var px = new Color32[size * size];
        var rnd = new System.Random(11);
        for (int r = 0; r < rows; r++)
        {
            int x = -(r % 3) * 90;
            while (x < size)
            {
                int w = 170 + rnd.Next(130);
                float hue = (26f + (float)rnd.NextDouble() * 6f) / 360f, light = 0.36f + (float)rnd.NextDouble() * 0.09f;
                Color baseC = Color.HSVToRGB(hue, 0.62f, light * 1.55f);
                float seed = (float)rnd.NextDouble() * 100f;
                for (int yy = 0; yy < rowH; yy++)
                    for (int xx = Mathf.Max(0, x); xx < Mathf.Min(size, x + w); xx++)
                    {
                        float grain = Mathf.PerlinNoise(xx * 0.02f + seed, (r * rowH + yy) * 0.35f) * 0.22f - 0.11f;
                        bool edge = yy == 0 || yy == rowH - 1 || xx == x || xx == x + w - 1;
                        Color c = edge ? baseC * 0.55f : baseC * (1f + grain);
                        px[(r * rowH + yy) * size + xx] = c;
                    }
                x += w;
            }
        }
        tex.SetPixels32(px);
        tex.Apply(true);
        return tex;
    }
}

using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Builds the whole cozy room when the app starts: walls, window with a view, fireplace with
/// flickering light and crackling 3D sound, sofa, table, lamp, bookshelf, plants, teleport pads,
/// the player's camera with head tracking and the gaze pointer.
/// Put this on one empty GameObject in an empty scene (the setup menu does that for you).
/// </summary>
public class VRRoomBuilder : MonoBehaviour
{
    Transform root;

    void Awake()
    {
        root = new GameObject("Room").transform;
        root.SetParent(transform, false);
        QualitySettings.antiAliasing = 4;
        QualitySettings.shadowDistance = 12f;
        BuildLighting();
        BuildShell();
        BuildWindowView();
        BuildFireplace();
        BuildFurniture();
        var rig = BuildPlayer();
        BuildPads(rig);
        gameObject.AddComponent<CardboardSession>();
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
        sun.transform.SetParent(root, false);
        sun.type = LightType.Directional;
        sun.color = C("#fff1d6");
        sun.intensity = 1.1f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.6f;
        sun.transform.localEulerAngles = new Vector3(38f, 200f, 0f);

        PointLight("Ceiling light", null, new Vector3(0f, 2.7f, 0f), "#ffe2b8", 0.7f, 9f);
    }

    void BuildShell()
    {
        // Floor with a wood-plank texture drawn in code.
        var floor = Prim(PrimitiveType.Cube, "Floor", root, new Vector3(0f, -0.05f, 0f), new Vector3(8f, 0.1f, 8f), RoomMaterials.Lit(Color.white, 0.35f));
        var fm = floor.GetComponent<Renderer>().sharedMaterial;
        fm.mainTexture = PlankTexture();
        fm.mainTextureScale = new Vector2(2.5f, 2.5f);

        Box("Ceiling", root, new Vector3(0f, 3.05f, 0f), new Vector3(8f, 0.1f, 8f), "#f4ece0");
        Box("Back wall", root, new Vector3(0f, 1.5f, -4.05f), new Vector3(8f, 3f, 0.1f), "#d9c6ae");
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
        Box("Skirting back", root, new Vector3(0f, 0.06f, -3.98f), new Vector3(8f, 0.12f, 0.03f), "#f4ece0");
        Box("Skirting left", root, new Vector3(-3.98f, 0.06f, 0f), new Vector3(0.03f, 0.12f, 8f), "#f4ece0");
        Box("Skirting right", root, new Vector3(3.98f, 0.06f, 0f), new Vector3(0.03f, 0.12f, 8f), "#f4ece0");
        // Rug.
        Cyl("Rug outer", root, new Vector3(-1f, 0.005f, 0.4f), 1.9f, 0.01f, "#8e3b46").transform.localScale = new Vector3(3.8f, 0.005f, 3.04f);
        Cyl("Rug band", root, new Vector3(-1f, 0.008f, 0.4f), 1.6f, 0.01f, "#e0a43a").transform.localScale = new Vector3(3.2f, 0.005f, 2.56f);
        Cyl("Rug inner", root, new Vector3(-1f, 0.011f, 0.4f), 1.45f, 0.01f, "#8e3b46").transform.localScale = new Vector3(2.9f, 0.005f, 2.32f);
        // Door behind the start position, and pictures.
        var door = Group("Door", new Vector3(-2.2f, 0f, -3.98f));
        Box("Door", door, new Vector3(0f, 1.05f, 0f), new Vector3(1f, 2.1f, 0.05f), "#6a432f");
        Box("Door trim", door, new Vector3(0f, 2.13f, 0f), new Vector3(1.12f, 0.08f, 0.08f), "#f4ece0");
        Ball("Door knob", door, new Vector3(0.38f, 1f, 0.05f), 0.04f, "#e0a43a");
        var pics = Group("Pictures", new Vector3(1f, 1.7f, -3.97f));
        Box("Frame 1", pics, Vector3.zero, new Vector3(0.62f, 0.82f, 0.03f), "#2a2420");
        Box("Canvas 1", pics, new Vector3(0f, 0f, 0.02f), new Vector3(0.52f, 0.72f, 0.01f), "#e0a43a");
        Prim(PrimitiveType.Sphere, "Sun dot", pics, new Vector3(0f, 0.05f, 0.025f), new Vector3(0.32f, 0.32f, 0.01f), RoomMaterials.Lit(C("#c8553d")), default, false);
        Box("Frame 2", pics, new Vector3(0.9f, 0.1f, 0f), new Vector3(0.62f, 0.48f, 0.03f), "#2a2420");
        Box("Canvas 2", pics, new Vector3(0.9f, 0.1f, 0.02f), new Vector3(0.52f, 0.38f, 0.01f), "#3f7d4f");
        // Ceiling lamp disc.
        Prim(PrimitiveType.Cylinder, "Ceiling lamp", root, new Vector3(0f, 2.98f, 0f), new Vector3(0.6f, 0.02f, 0.6f),
            RoomMaterials.Emissive(C("#ffffff"), C("#fff2d6")), default, false);
    }

    void BuildWindowView()
    {
        var v = Group("View outside", new Vector3(0f, 0f, 9f));
        Prim(PrimitiveType.Cube, "Sky", v, new Vector3(0f, 4f, 3f), new Vector3(30f, 14f, 0.1f), RoomMaterials.Glow(C("#7cc4f0")), default, false);
        Prim(PrimitiveType.Cube, "Grass", v, new Vector3(0f, -0.3f, 0f), new Vector3(30f, 0.1f, 12f), RoomMaterials.Glow(C("#6fae5a")), default, false);
        Prim(PrimitiveType.Sphere, "Sun", v, new Vector3(3f, 3.6f, 2.8f), Vector3.one * 1.8f, RoomMaterials.Glow(C("#fff3c4")), default, false);
        Prim(PrimitiveType.Sphere, "Tree 1", v, new Vector3(2f, 0.9f, 1f), Vector3.one * 2.4f, RoomMaterials.Glow(C("#4f8f48")), default, false);
        Prim(PrimitiveType.Sphere, "Tree 2", v, new Vector3(4.5f, 0.6f, 0.5f), Vector3.one * 1.8f, RoomMaterials.Glow(C("#5d9e52")), default, false);
        Prim(PrimitiveType.Sphere, "Tree 3", v, new Vector3(-4f, 1.4f, 1.5f), new Vector3(2f, 3.2f, 2f), RoomMaterials.Glow(C("#3d7a45")), default, false);
        Prim(PrimitiveType.Sphere, "Tree 4", v, new Vector3(-2.4f, 0.9f, 0.5f), new Vector3(1.5f, 2.4f, 1.5f), RoomMaterials.Glow(C("#2f6a3a")), default, false);
        Prim(PrimitiveType.Sphere, "Cloud 1", v, new Vector3(-6f, 3.8f, 2.5f), new Vector3(2.4f, 0.9f, 1f), RoomMaterials.Glow(Color.white), default, false);
        Prim(PrimitiveType.Sphere, "Cloud 2", v, new Vector3(0.6f, 4.6f, 2.5f), new Vector3(2.6f, 0.8f, 1f), RoomMaterials.Glow(Color.white), default, false);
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
        Box("Pillow 1", sofa, new Vector3(-0.7f, 0.72f, 0.22f), new Vector3(0.4f, 0.4f, 0.12f), "#e0a43a", new Vector3(15f, -10f, 0f));
        Box("Pillow 2", sofa, new Vector3(0.75f, 0.72f, 0.22f), new Vector3(0.4f, 0.4f, 0.12f), "#e8ddc9", new Vector3(15f, 10f, 0f));

        var table = Group("Coffee table", new Vector3(-1.1f, 0f, 0.5f));
        Box("Top", table, new Vector3(0f, 0.42f, 0f), new Vector3(0.7f, 0.05f, 1.2f), "#7a4a2c");
        Box("Shelf", table, new Vector3(0f, 0.2f, 0f), new Vector3(0.6f, 0.03f, 1.1f), "#6a3f25");
        foreach (var p in new[] { new Vector2(-0.28f, -0.53f), new Vector2(0.28f, -0.53f), new Vector2(-0.28f, 0.53f), new Vector2(0.28f, 0.53f) })
            Cyl("Leg", table, new Vector3(p.x, 0.2f, p.y), 0.025f, 0.4f, "#3a2a20");
        Cyl("Mug", table, new Vector3(0.1f, 0.5f, -0.25f), 0.045f, 0.1f, "#f4ece0");
        Box("Book", table, new Vector3(-0.05f, 0.46f, 0.2f), new Vector3(0.26f, 0.04f, 0.36f), "#c8553d", new Vector3(0f, 20f, 0f), false);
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
        };
        for (int i = 0; i < spots.Length; i++)
        {
            var pad = Prim(PrimitiveType.Cylinder, "Pad " + i, pads, spots[i], new Vector3(0.64f, 0.01f, 0.64f), RoomMaterials.Glow(C("#ff8a3d")));
            var tp = pad.AddComponent<TeleportPad>();
            tp.rig = rig;
            pad.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            if (i == 0) tp.SetAvailable(false);
        }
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

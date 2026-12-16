using UnityEngine;

/// <summary>
/// Makes coloured materials from three templates in Assets/VRRoom/Resources (created by the
/// "VR Room > Set up project" menu): Lit (normal lighting), Emissive (glows and is lit) and Glow (flat, unlit).
/// Using saved templates makes sure their shaders end up in the Android build.
/// </summary>
public static class RoomMaterials
{
    static Material lit, emissive, glow, transparent, litTextured;

    static Material Template(ref Material cache, string name, string fallbackShader)
    {
        if (cache) return cache;
        cache = Resources.Load<Material>(name);
        if (!cache)
        {
            var sh = Shader.Find(fallbackShader);
            if (!sh)
            {
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cache = new Material(tmp.GetComponent<Renderer>().sharedMaterial);
                Object.Destroy(tmp);
            }
            else cache = new Material(sh);
            Debug.LogWarning($"VR Room: material template '{name}' not found. Run the menu 'VR Room > 1. Set up project for Android VR'.");
        }
        return cache;
    }

    public static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color c);
        return c;
    }

    public static Material Lit(Color c, float smoothness = 0.25f)
    {
        var m = new Material(Template(ref lit, "Lit", "Standard")) { color = c };
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
        return m;
    }

    /// <summary>A lit material with a picture and a bump (normal) map, e.g. a wood floor. Uses the "LitTextured" template.</summary>
    public static Material Textured(Texture2D albedo, Texture2D normal, Color tint, Vector2 tiling, float smoothness = 0.2f, float bump = 1f)
    {
        var m = new Material(Template(ref litTextured, "LitTextured", "Standard")) { color = tint, mainTexture = albedo };
        m.mainTextureScale = tiling;
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
        if (normal && m.HasProperty("_BumpMap"))
        {
            m.SetTexture("_BumpMap", normal);
            m.SetFloat("_BumpScale", bump);
            m.EnableKeyword("_NORMALMAP");
        }
        else m.DisableKeyword("_NORMALMAP");
        return m;
    }

    public static Material Emissive(Color c, Color emission)
    {
        var m = new Material(Template(ref emissive, "Emissive", "Standard")) { color = c };
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", emission);
        return m;
    }

    public static Material Glow(Color c)
    {
        return new Material(Template(ref glow, "Glow", "Unlit/Color")) { color = c };
    }

    /// <summary>See-through colour. With onTop it draws over everything (messages, fades, the camera view).</summary>
    public static Material Transparent(Color c, bool onTop = false)
    {
        if (!transparent)
        {
            transparent = Resources.Load<Material>("Transparent");
            if (!transparent)
            {
                // Template missing: use a see-through shader that every build includes, never an opaque one.
                var sh = Shader.Find("VRRoom/Transparent");
                if (!sh) sh = Shader.Find("Sprites/Default");
                if (!sh) sh = Shader.Find("UI/Default");
                transparent = new Material(sh);
                Debug.LogWarning("VR Room: material template 'Transparent' not found. Run the menu 'VR Room > 4.' again.");
            }
        }
        var m = new Material(transparent) { color = c };
        if (m.HasProperty("_ZTest")) m.SetFloat("_ZTest", onTop ? (float)UnityEngine.Rendering.CompareFunction.Always : (float)UnityEngine.Rendering.CompareFunction.LessEqual);
        m.renderQueue = onTop ? 4000 : 3000;
        return m;
    }

    static Font font;
    /// <summary>A 3D text label (Unity's built-in font).</summary>
    public static TextMesh Text(Transform parent, string text, Vector3 localPos, float height, Color color, bool onTop = false)
    {
        if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var go = new GameObject("Text");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var t = go.AddComponent<TextMesh>();
        t.font = font;
        t.text = text;
        t.fontSize = 64;
        t.characterSize = height * 10f / 64f;
        t.anchor = TextAnchor.MiddleCenter;
        t.alignment = TextAlignment.Center;
        t.color = color;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = font.material;
        if (onTop)
        {
            var m = new Material(font.material);
            m.renderQueue = 4100;
            m.SetFloat("unity_GUIZTestMode", (float)UnityEngine.Rendering.CompareFunction.Always);
            r.sharedMaterial = m;
        }
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return t;
    }
}

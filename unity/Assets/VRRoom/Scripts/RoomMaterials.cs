using UnityEngine;

/// <summary>
/// Makes coloured materials from three templates in Assets/VRRoom/Resources (created by the
/// "VR Room > Set up project" menu): Lit (normal lighting), Emissive (glows and is lit) and Glow (flat, unlit).
/// Using saved templates makes sure their shaders end up in the Android build.
/// </summary>
public static class RoomMaterials
{
    static Material lit, emissive, glow;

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
}

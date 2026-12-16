using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Realistic furniture and surfaces (free CC0 models and textures from polyhaven.com).
/// They are downloaded into Assets/VRRoom/Resources/Realistic by the menu "VR Room > 5. Make the room realistic".
/// Everything here returns null when a file is missing, so the room falls back to its simple shapes.
/// </summary>
public static class RealisticRoom
{
    public const string Folder = "Realistic";
    public enum Collide { None, Mesh, Box }

    static readonly Dictionary<string, GameObject> models = new Dictionary<string, GameObject>();
    static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();

    static GameObject Prefab(string id)
    {
        if (!models.TryGetValue(id, out var p))
        {
            p = Resources.Load<GameObject>($"{Folder}/{id}/{id}_1k");
            models[id] = p;
        }
        return p;
    }

    static Texture2D Tex(string id, string map)
    {
        string key = id + "/" + map;
        if (!textures.TryGetValue(key, out var t))
        {
            t = Resources.Load<Texture2D>($"{Folder}/Surfaces/{id}/{id}_{map}_1k");
            textures[key] = t;
        }
        return t;
    }

    public static bool Has(string id) => Prefab(id) != null;

    /// <summary>
    /// Puts a model in the room. It is scaled evenly so it fits inside <paramref name="size"/> (metres; 0 = any),
    /// stands on its local floor (or is centred when <paramref name="hang"/> is set, for things on walls),
    /// and is turned by <paramref name="turn"/> so its front faces local -z, the way this room's furniture faces.
    /// </summary>
    public static GameObject Place(string id, Transform parent, Vector3 localPos, float localYaw, Vector3 size,
        Collide collide = Collide.Mesh, bool hang = false, float turn = 180f, float shine = 0.25f)
    {
        var prefab = Prefab(id);
        if (!prefab) return null;

        var holder = new GameObject(id).transform; // measured at the world origin, then moved into place
        var model = Object.Instantiate(prefab, holder, false);
        model.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
        var rends = model.GetComponentsInChildren<Renderer>();
        if (rends.Length == 0) { Object.Destroy(holder.gameObject); return null; }
        foreach (var r in rends)
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = Convert(mats[i], shine);
            r.sharedMaterials = mats;
        }
        Bounds b = rends[0].bounds;
        foreach (var r in rends) b.Encapsulate(r.bounds);

        float s = float.MaxValue;
        for (int i = 0; i < 3; i++)
            if (size[i] > 0f && b.size[i] > 1e-4f) s = Mathf.Min(s, size[i] / b.size[i]);
        if (s == float.MaxValue) s = 1f;
        Vector3 anchor = hang ? b.center : new Vector3(b.center.x, b.min.y, b.center.z);
        model.transform.localScale = Vector3.one * s;
        model.transform.localPosition = -anchor * s;

        if (collide == Collide.Mesh)
        {
            // Exact shape (so cushions and the mug rest on the real surfaces); a box if the mesh can't be read on this device.
            bool allReadable = true;
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>())
                if (mf.sharedMesh && !mf.sharedMesh.isReadable) allReadable = false;
            if (allReadable)
            {
                foreach (var mf in model.GetComponentsInChildren<MeshFilter>())
                    if (mf.sharedMesh) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            }
            else collide = Collide.Box;
        }
        if (collide == Collide.Box)
        {
            var bc = holder.gameObject.AddComponent<BoxCollider>();
            bc.center = (b.center - anchor) * s;
            bc.size = b.size * s;
        }

        holder.SetParent(parent, false);
        holder.localPosition = localPos;
        holder.localRotation = Quaternion.Euler(0f, localYaw, 0f);
        return holder.gameObject;
    }

    static readonly Dictionary<Material, Material> converted = new Dictionary<Material, Material>();

    /// <summary>
    /// Swaps a model's own material for the room's Standard material (same picture and bumps, a fixed shine).
    /// It lights and reflects like the rest of the room and works the same on the phone. See-through and
    /// cut-out materials (leaves, clock glass) keep their own material.
    /// </summary>
    static Material Convert(Material src, float shine)
    {
        if (!src || src.renderQueue >= 2450 || src.IsKeywordEnabled("_ALPHATEST_ON") || src.IsKeywordEnabled("_ALPHABLEND_ON")) return src;
        if (converted.TryGetValue(src, out var done)) return done;
        var albedo = (src.HasProperty("baseColorTexture") ? src.GetTexture("baseColorTexture") : src.mainTexture) as Texture2D;
        var normal = (src.HasProperty("normalTexture") ? src.GetTexture("normalTexture") : null) as Texture2D;
        var tint = src.HasProperty("baseColorFactor") ? src.GetColor("baseColorFactor") : Color.white;
        var m = RoomMaterials.Textured(albedo, normal, tint, Vector2.one, shine, 1f);
        m.name = src.name;
        converted[src] = m;
        return m;
    }

    /// <summary>
    /// A textured surface (wood floor, plaster, brick, fabric) with bumps. <paramref name="tiling"/> is how many
    /// times the picture repeats. The tint multiplies the colour, so walls keep their room colours. Null if missing.
    /// </summary>
    public static Material Surface(string id, Color tint, Vector2 tiling, float smoothness = 0.2f, float bump = 1f)
    {
        var diff = Tex(id, "diff");
        if (!diff) return null;
        return RoomMaterials.Textured(diff, Tex(id, "nor_gl"), tint, tiling, smoothness, bump);
    }
}

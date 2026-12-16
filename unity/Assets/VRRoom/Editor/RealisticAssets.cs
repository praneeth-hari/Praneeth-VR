using System.IO;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;

/// <summary>
/// Menu "VR Room > 5. Make the room realistic": downloads free CC0 furniture and surface textures from
/// polyhaven.com (about 30 MB) into Assets/VRRoom/Resources/Realistic. The room uses them automatically;
/// without them it keeps its simple shapes. Unity reads the furniture files (glTF) with Unity's glTFast package.
/// </summary>
public static class RealisticAssets
{
    const string Dir = "Assets/VRRoom/Resources/Realistic";
    const string Base = "https://dl.polyhaven.org/file/ph-assets/";
    const string GltfPackage = "com.unity.cloud.gltfast";

    // "where it goes | where it comes from" (relative to Dir and Base).
    static readonly string[] Files =
    {
        "sofa_02/sofa_02_1k.gltf|Models/gltf/1k/sofa_02/sofa_02_1k.gltf",
        "sofa_02/textures/sofa_02_diff_1k.jpg|Models/jpg/1k/sofa_02/sofa_02_diff_1k.jpg",
        "sofa_02/textures/sofa_02_arm_1k.jpg|Models/jpg/1k/sofa_02/sofa_02_arm_1k.jpg",
        "sofa_02/textures/sofa_02_nor_gl_1k.jpg|Models/jpg/1k/sofa_02/sofa_02_nor_gl_1k.jpg",
        "sofa_02/sofa_02.bin|Models/gltf/4k/sofa_02/sofa_02.bin",
        "modern_arm_chair_01/modern_arm_chair_01_1k.gltf|Models/gltf/1k/modern_arm_chair_01/modern_arm_chair_01_1k.gltf",
        "modern_arm_chair_01/textures/modern_arm_chair_01_pillow_nor_gl_1k.jpg|Models/jpg/1k/modern_arm_chair_01/modern_arm_chair_01_pillow_nor_gl_1k.jpg",
        "modern_arm_chair_01/textures/modern_arm_chair_01_legs_nor_gl_1k.jpg|Models/jpg/1k/modern_arm_chair_01/modern_arm_chair_01_legs_nor_gl_1k.jpg",
        "modern_arm_chair_01/textures/modern_arm_chair_01_pillow_arm_1k.jpg|Models/jpg/1k/modern_arm_chair_01/modern_arm_chair_01_pillow_arm_1k.jpg",
        "modern_arm_chair_01/textures/modern_arm_chair_01_legs_diff_1k.jpg|Models/jpg/1k/modern_arm_chair_01/modern_arm_chair_01_legs_diff_1k.jpg",
        "modern_arm_chair_01/textures/modern_arm_chair_01_legs_arm_1k.jpg|Models/jpg/1k/modern_arm_chair_01/modern_arm_chair_01_legs_arm_1k.jpg",
        "modern_arm_chair_01/modern_arm_chair_01.bin|Models/gltf/8k/modern_arm_chair_01/modern_arm_chair_01.bin",
        "modern_arm_chair_01/textures/modern_arm_chair_01_pillow_diff_1k.jpg|Models/jpg/1k/modern_arm_chair_01/modern_arm_chair_01_pillow_diff_1k.jpg",
        "modern_coffee_table_01/modern_coffee_table_01_1k.gltf|Models/gltf/1k/modern_coffee_table_01/modern_coffee_table_01_1k.gltf",
        "modern_coffee_table_01/modern_coffee_table_01.bin|Models/gltf/8k/modern_coffee_table_01/modern_coffee_table_01.bin",
        "modern_coffee_table_01/textures/modern_coffee_table_01_rough_1k.jpg|Models/jpg/1k/modern_coffee_table_01/modern_coffee_table_01_rough_1k.jpg",
        "modern_coffee_table_01/textures/modern_coffee_table_01_diff_1k.jpg|Models/jpg/1k/modern_coffee_table_01/modern_coffee_table_01_diff_1k.jpg",
        "modern_coffee_table_01/textures/modern_coffee_table_01_nor_gl_1k.jpg|Models/jpg/1k/modern_coffee_table_01/modern_coffee_table_01_nor_gl_1k.jpg",
        "side_table_01/side_table_01_1k.gltf|Models/gltf/1k/side_table_01/side_table_01_1k.gltf",
        "side_table_01/side_table_01.bin|Models/gltf/8k/side_table_01/side_table_01.bin",
        "side_table_01/textures/side_table_01_diff_1k.jpg|Models/jpg/1k/side_table_01/side_table_01_diff_1k.jpg",
        "side_table_01/textures/side_table_01_nor_gl_1k.jpg|Models/jpg/1k/side_table_01/side_table_01_nor_gl_1k.jpg",
        "side_table_01/textures/side_table_01_arm_1k.jpg|Models/jpg/1k/side_table_01/side_table_01_arm_1k.jpg",
        "wooden_display_shelves_01/wooden_display_shelves_01_1k.gltf|Models/gltf/1k/wooden_display_shelves_01/wooden_display_shelves_01_1k.gltf",
        "wooden_display_shelves_01/textures/wooden_display_shelves_01_arm_1k.jpg|Models/jpg/1k/wooden_display_shelves_01/wooden_display_shelves_01_arm_1k.jpg",
        "wooden_display_shelves_01/textures/wooden_display_shelves_01_nor_gl_1k.jpg|Models/jpg/1k/wooden_display_shelves_01/wooden_display_shelves_01_nor_gl_1k.jpg",
        "wooden_display_shelves_01/wooden_display_shelves_01.bin|Models/gltf/8k/wooden_display_shelves_01/wooden_display_shelves_01.bin",
        "wooden_display_shelves_01/textures/wooden_display_shelves_01_diff_1k.jpg|Models/jpg/1k/wooden_display_shelves_01/wooden_display_shelves_01_diff_1k.jpg",
        "book_encyclopedia_set_01/book_encyclopedia_set_01_1k.gltf|Models/gltf/1k/book_encyclopedia_set_01/book_encyclopedia_set_01_1k.gltf",
        "book_encyclopedia_set_01/textures/book_encyclopedia_set_01_cover_diff_1k.jpg|Models/jpg/1k/book_encyclopedia_set_01/book_encyclopedia_set_01_cover_diff_1k.jpg",
        "book_encyclopedia_set_01/book_encyclopedia_set_01.bin|Models/gltf/8k/book_encyclopedia_set_01/book_encyclopedia_set_01.bin",
        "book_encyclopedia_set_01/textures/book_encyclopedia_set_01_paper_nor_gl_1k.jpg|Models/jpg/1k/book_encyclopedia_set_01/book_encyclopedia_set_01_paper_nor_gl_1k.jpg",
        "book_encyclopedia_set_01/textures/book_encyclopedia_set_01_cover_arm_1k.jpg|Models/jpg/1k/book_encyclopedia_set_01/book_encyclopedia_set_01_cover_arm_1k.jpg",
        "book_encyclopedia_set_01/textures/book_encyclopedia_set_01_cover_nor_gl_1k.jpg|Models/jpg/1k/book_encyclopedia_set_01/book_encyclopedia_set_01_cover_nor_gl_1k.jpg",
        "book_encyclopedia_set_01/textures/book_encyclopedia_set_01_paper_diff_1k.jpg|Models/jpg/1k/book_encyclopedia_set_01/book_encyclopedia_set_01_paper_diff_1k.jpg",
        "book_encyclopedia_set_01/textures/book_encyclopedia_set_01_paper_roughness_1k.jpg|Models/jpg/1k/book_encyclopedia_set_01/book_encyclopedia_set_01_paper_roughness_1k.jpg",
        "potted_plant_01/potted_plant_01_1k.gltf|Models/gltf/1k/potted_plant_01/potted_plant_01_1k.gltf",
        "potted_plant_01/textures/potted_plant_01_pot_rough_1k.jpg|Models/jpg/1k/potted_plant_01/potted_plant_01_pot_rough_1k.jpg",
        "potted_plant_01/textures/potted_plant_01_leaves_nor_gl_1k.jpg|Models/jpg/1k/potted_plant_01/potted_plant_01_leaves_nor_gl_1k.jpg",
        "potted_plant_01/textures/potted_plant_01_pot_diff_1k.jpg|Models/jpg/1k/potted_plant_01/potted_plant_01_pot_diff_1k.jpg",
        "potted_plant_01/potted_plant_01.bin|Models/gltf/8k/potted_plant_01/potted_plant_01.bin",
        "potted_plant_01/textures/potted_plant_01_leaves_rough_1k.jpg|Models/jpg/1k/potted_plant_01/potted_plant_01_leaves_rough_1k.jpg",
        "potted_plant_01/textures/potted_plant_01_pot_nor_gl_1k.jpg|Models/jpg/1k/potted_plant_01/potted_plant_01_pot_nor_gl_1k.jpg",
        "potted_plant_01/textures/potted_plant_01_leaves_diff_1k.jpg|Models/jpg/1k/potted_plant_01/potted_plant_01_leaves_diff_1k.jpg",
        "potted_plant_02/potted_plant_02_1k.gltf|Models/gltf/1k/potted_plant_02/potted_plant_02_1k.gltf",
        "potted_plant_02/textures/potted_plant_02_leaves_diff_1k.jpg|Models/jpg/1k/potted_plant_02/potted_plant_02_leaves_diff_1k.jpg",
        "potted_plant_02/potted_plant_02.bin|Models/gltf/8k/potted_plant_02/potted_plant_02.bin",
        "potted_plant_02/textures/potted_plant_02_pot_rough_1k.jpg|Models/jpg/1k/potted_plant_02/potted_plant_02_pot_rough_1k.jpg",
        "potted_plant_02/textures/potted_plant_02_leaves_rough_1k.jpg|Models/jpg/1k/potted_plant_02/potted_plant_02_leaves_rough_1k.jpg",
        "potted_plant_02/textures/potted_plant_02_pot_diff_1k.jpg|Models/jpg/1k/potted_plant_02/potted_plant_02_pot_diff_1k.jpg",
        "potted_plant_02/textures/potted_plant_02_leaves_nor_gl_1k.jpg|Models/jpg/1k/potted_plant_02/potted_plant_02_leaves_nor_gl_1k.jpg",
        "potted_plant_02/textures/potted_plant_02_pot_nor_gl_1k.jpg|Models/jpg/1k/potted_plant_02/potted_plant_02_pot_nor_gl_1k.jpg",
        "potted_plant_04/potted_plant_04_1k.gltf|Models/gltf/1k/potted_plant_04/potted_plant_04_1k.gltf",
        "potted_plant_04/potted_plant_04.bin|Models/gltf/8k/potted_plant_04/potted_plant_04.bin",
        "potted_plant_04/textures/potted_plant_04_nor_gl_1k.jpg|Models/jpg/1k/potted_plant_04/potted_plant_04_nor_gl_1k.jpg",
        "potted_plant_04/textures/potted_plant_04_arm_1k.jpg|Models/jpg/1k/potted_plant_04/potted_plant_04_arm_1k.jpg",
        "potted_plant_04/textures/potted_plant_04_diff_1k.jpg|Models/jpg/1k/potted_plant_04/potted_plant_04_diff_1k.jpg",
        "fancy_picture_frame_01/fancy_picture_frame_01_1k.gltf|Models/gltf/1k/fancy_picture_frame_01/fancy_picture_frame_01_1k.gltf",
        "fancy_picture_frame_01/textures/fancy_picture_frame_01_nor_gl_1k.jpg|Models/jpg/1k/fancy_picture_frame_01/fancy_picture_frame_01_nor_gl_1k.jpg",
        "fancy_picture_frame_01/textures/fancy_picture_frame_01_canvas_diff_1k.jpg|Models/jpg/1k/fancy_picture_frame_01/fancy_picture_frame_01_canvas_diff_1k.jpg",
        "fancy_picture_frame_01/fancy_picture_frame_01.bin|Models/gltf/8k/fancy_picture_frame_01/fancy_picture_frame_01.bin",
        "fancy_picture_frame_01/textures/fancy_picture_frame_01_canvas_rough_1k.jpg|Models/jpg/1k/fancy_picture_frame_01/fancy_picture_frame_01_canvas_rough_1k.jpg",
        "fancy_picture_frame_01/textures/fancy_picture_frame_01_canvas_nor_gl_1k.jpg|Models/jpg/1k/fancy_picture_frame_01/fancy_picture_frame_01_canvas_nor_gl_1k.jpg",
        "fancy_picture_frame_01/textures/fancy_picture_frame_01_rough_1k.jpg|Models/jpg/1k/fancy_picture_frame_01/fancy_picture_frame_01_rough_1k.jpg",
        "fancy_picture_frame_01/textures/fancy_picture_frame_01_diff_1k.jpg|Models/jpg/1k/fancy_picture_frame_01/fancy_picture_frame_01_diff_1k.jpg",
        "mantel_clock_01/mantel_clock_01_1k.gltf|Models/gltf/1k/mantel_clock_01/mantel_clock_01_1k.gltf",
        "mantel_clock_01/textures/mantel_clock_01_diff_1k.jpg|Models/jpg/1k/mantel_clock_01/mantel_clock_01_diff_1k.jpg",
        "mantel_clock_01/textures/mantel_clock_01_arm_1k.jpg|Models/jpg/1k/mantel_clock_01/mantel_clock_01_arm_1k.jpg",
        "mantel_clock_01/textures/mantel_clock_01_nor_gl_1k.jpg|Models/jpg/1k/mantel_clock_01/mantel_clock_01_nor_gl_1k.jpg",
        "mantel_clock_01/mantel_clock_01.bin|Models/gltf/8k/mantel_clock_01/mantel_clock_01.bin",
        "ceramic_vase_01/ceramic_vase_01_1k.gltf|Models/gltf/1k/ceramic_vase_01/ceramic_vase_01_1k.gltf",
        "ceramic_vase_01/textures/ceramic_vase_01_nor_gl_1k.jpg|Models/jpg/1k/ceramic_vase_01/ceramic_vase_01_nor_gl_1k.jpg",
        "ceramic_vase_01/textures/ceramic_vase_01_diff_1k.jpg|Models/jpg/1k/ceramic_vase_01/ceramic_vase_01_diff_1k.jpg",
        "ceramic_vase_01/textures/ceramic_vase_01_arm_1k.jpg|Models/jpg/1k/ceramic_vase_01/ceramic_vase_01_arm_1k.jpg",
        "ceramic_vase_01/ceramic_vase_01.bin|Models/gltf/8k/ceramic_vase_01/ceramic_vase_01.bin",
        "wall_clock/wall_clock_1k.gltf|Models/gltf/1k/wall_clock/wall_clock_1k.gltf",
        "wall_clock/textures/wall_clock_nor_gl_1k.jpg|Models/jpg/1k/wall_clock/wall_clock_nor_gl_1k.jpg",
        "wall_clock/textures/wall_clock_diff_1k.jpg|Models/jpg/1k/wall_clock/wall_clock_diff_1k.jpg",
        "wall_clock/textures/wall_clock_arm_1k.jpg|Models/jpg/1k/wall_clock/wall_clock_arm_1k.jpg",
        "wall_clock/textures/wall_clock_glass_arm_1k.jpg|Models/jpg/1k/wall_clock/wall_clock_glass_arm_1k.jpg",
        "wall_clock/wall_clock.bin|Models/gltf/4k/wall_clock/wall_clock.bin",
        "Surfaces/herringbone_parquet/herringbone_parquet_diff_1k.jpg|Textures/jpg/1k/herringbone_parquet/herringbone_parquet_diff_1k.jpg",
        "Surfaces/herringbone_parquet/herringbone_parquet_nor_gl_1k.jpg|Textures/jpg/1k/herringbone_parquet/herringbone_parquet_nor_gl_1k.jpg",
        "Surfaces/plastered_wall/plastered_wall_diff_1k.jpg|Textures/jpg/1k/plastered_wall/plastered_wall_diff_1k.jpg",
        "Surfaces/plastered_wall/plastered_wall_nor_gl_1k.jpg|Textures/jpg/1k/plastered_wall/plastered_wall_nor_gl_1k.jpg",
        "Surfaces/factory_brick/factory_brick_diff_1k.jpg|Textures/jpg/1k/factory_brick/factory_brick_diff_1k.jpg",
        "Surfaces/factory_brick/factory_brick_nor_gl_1k.jpg|Textures/jpg/1k/factory_brick/factory_brick_nor_gl_1k.jpg",
        "Surfaces/curly_teddy_checkered/curly_teddy_checkered_diff_1k.jpg|Textures/jpg/1k/curly_teddy_checkered/curly_teddy_checkered_diff_1k.jpg",
        "Surfaces/curly_teddy_checkered/curly_teddy_checkered_nor_gl_1k.jpg|Textures/jpg/1k/curly_teddy_checkered/curly_teddy_checkered_nor_gl_1k.jpg",
    };

    static UnityEditor.PackageManager.Requests.AddRequest addRequest;

    [MenuItem("VR Room/5. Make the room realistic", priority = 21)]
    public static void MakeRealistic()
    {
        if (UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/" + GltfPackage + "/package.json") == null)
        {
            if (!EditorUtility.DisplayDialog("VR Room – realistic room",
                "First this installs Unity's glTFast package, which lets Unity open the furniture files.\n\n" +
                "When it finishes, Unity reloads. Then run 'VR Room > 5. Make the room realistic' once more.", "Install", "Cancel")) return;
            addRequest = Client.Add(GltfPackage);
            EditorApplication.update += WaitForInstall;
            return;
        }

        int got = 0, had = 0;
        string failed = null;
        try
        {
            for (int i = 0; i < Files.Length; i++)
            {
                var parts = Files[i].Split('|');
                string path = Dir + "/" + parts[0];
                if (File.Exists(path) && new FileInfo(path).Length > 0) { had++; continue; }
                if (EditorUtility.DisplayCancelableProgressBar("VR Room – realistic room", "Downloading " + Path.GetFileName(path) + " …", (float)i / Files.Length))
                { failed = "cancelled"; break; }
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using (var req = UnityEngine.Networking.UnityWebRequest.Get(Base + parts[1]))
                {
                    req.SetRequestHeader("User-Agent", "VRRoom-Unity-Builder");
                    var op = req.SendWebRequest();
                    while (!op.isDone) System.Threading.Thread.Sleep(20);
                    if (req.result != UnityEngine.Networking.UnityWebRequest.Result.Success) { failed = Path.GetFileName(path) + ": " + req.error; break; }
                    File.WriteAllBytes(path, req.downloadHandler.data);
                    got++;
                }
            }
        }
        finally { EditorUtility.ClearProgressBar(); }

        AssetDatabase.Refresh();
        MakeTexturedTemplate();
        AssetDatabase.SaveAssets();

        int models = 0, total = 0;
        foreach (var f in Files)
        {
            string rel = f.Split('|')[0];
            if (!rel.EndsWith(".gltf")) continue;
            total++;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "/" + rel)) models++;
        }

        string msg = failed != null
            ? "Download stopped (" + failed + ").\nCheck your internet connection and run 'VR Room > 5.' again – it carries on where it stopped.\n\n"
            : "";
        msg += $"✓ Files: {got} downloaded, {had} already there\n";
        msg += models == total ? $"✓ All {total} furniture models ready\n" :
            $"✗ {models} of {total} furniture models ready. If some are missing: right-click the folder Assets/VRRoom/Resources/Realistic > Reimport, then run this again.\n";
        msg += "\nPress Play to look around, then use 'VR Room > 2. Build APK'.\nModels and textures: polyhaven.com (CC0, free to use).";
        Debug.Log("VR Room – realistic room:\n" + msg);
        EditorUtility.DisplayDialog("VR Room – realistic room", msg, "OK");
    }

    static void WaitForInstall()
    {
        if (addRequest == null || !addRequest.IsCompleted) return;
        EditorApplication.update -= WaitForInstall;
        if (addRequest.Status == StatusCode.Success)
            EditorUtility.DisplayDialog("VR Room", "glTFast installed.\n\nNow run 'VR Room > 5. Make the room realistic' again.", "OK");
        else
            EditorUtility.DisplayDialog("VR Room", "Could not install glTFast:\n\n" + (addRequest.Error != null ? addRequest.Error.message : "unknown error") +
                "\n\nCheck your internet connection and try again.", "OK");
        addRequest = null;
    }

    /// <summary>
    /// The template for textured surfaces: the Standard shader with a bump map, saved as an asset so the
    /// bump-map version of the shader is included in the Android build.
    /// </summary>
    static void MakeTexturedTemplate()
    {
        const string path = "Assets/VRRoom/Resources/LitTextured.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool fresh = m == null;
        if (fresh)
        {
            var sh = Shader.Find("Standard");
            if (!sh) { Debug.LogError("VR Room: the Standard shader is missing (use a Built-in Render Pipeline project)."); return; }
            m = new Material(sh);
        }
        var nor = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "/Surfaces/herringbone_parquet/herringbone_parquet_nor_gl_1k.jpg");
        var diff = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "/Surfaces/herringbone_parquet/herringbone_parquet_diff_1k.jpg");
        if (diff) m.mainTexture = diff;
        if (nor) m.SetTexture("_BumpMap", nor);
        m.EnableKeyword("_NORMALMAP");
        if (fresh) AssetDatabase.CreateAsset(m, path);
        else EditorUtility.SetDirty(m);
    }
}

/// <summary>Imports the downloaded pictures the right way: bump maps as normal maps, at most 1024 pixels for the phone.</summary>
public class RealisticTextureImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/Resources/Realistic/")) return;
        var ti = (TextureImporter)assetImporter;
        ti.maxTextureSize = 1024;
        if (assetPath.Contains("_nor_gl")) ti.textureType = TextureImporterType.NormalMap;
        else if (assetPath.Contains("_arm") || assetPath.Contains("_rough")) ti.sRGBTexture = false;
    }
}

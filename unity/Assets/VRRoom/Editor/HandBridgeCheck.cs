using System.IO;
using UnityEditor;

/// <summary>
/// Before each build: makes sure the hand-tracking bridge (HandBridge.java) goes into the APK.
/// It must be a .java file that Unity builds for Android, and the "minify" step must not remove it
/// (it is only called from C#, so minify thinks nobody uses it).
/// </summary>
public static class HandBridgeCheck
{
    /// <summary>Returns null when everything is fine, otherwise a message for the person building.</summary>
    public static string Prepare()
    {
        // Minify (R8) would strip the bridge and parts of MediaPipe that are only reached through JNI.
        PlayerSettings.Android.minifyRelease = false;
        PlayerSettings.Android.minifyDebug = false;

        string found = null;
        foreach (var guid in AssetDatabase.FindAssets("HandBridge"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.EndsWith(".java")) { found = path; break; }
        }
        if (found == null)
        {
            foreach (var guid in AssetDatabase.FindAssets("HandBridge"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.EndsWith(".txt"))
                    return "The hand bridge was saved as '" + Path.GetFileName(path) + "'.\nRename it to exactly 'HandBridge.java' (in Assets/Plugins/Android), " +
                           "otherwise your hands can't be tracked.";
            }
            return "HandBridge.java is missing, so your hands can't be tracked.\nSave it into Assets/Plugins/Android (link in the chat with Claude).";
        }

        var importer = AssetImporter.GetAtPath(found) as PluginImporter;
        if (importer != null && !importer.GetCompatibleWithPlatform(BuildTarget.Android))
        {
            importer.SetCompatibleWithAnyPlatform(false);
            importer.SetCompatibleWithPlatform(BuildTarget.Android, true);
            importer.SaveAndReimport();
        }
        UnityEngine.Debug.Log("VR Room: hand bridge OK (" + found + "), minify off");
        return null;
    }
}

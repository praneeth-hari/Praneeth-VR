using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.PackageManager;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Menu "VR Room" in the Unity menu bar:
///   1. Set up project for Android VR  – installs the Cardboard plugin, sets Android settings, makes the scene.
///   2. Build APK                      – builds Builds/CozyVRRoom.apk.
///   3. Build and run on phone (USB)   – builds and installs on a phone plugged in with USB debugging.
/// </summary>
public static class VRRoomSetup
{
    const string CardboardUrl = "https://github.com/googlevr/cardboard-xr-plugin.git#v1.36.0";
    const string ScenePath = "Assets/Scenes/CozyRoom.unity";
    const string ApkPath = "Builds/CozyVRRoom.apk";

    [MenuItem("VR Room/1. Set up project for Android VR", priority = 1)]
    public static void Setup()
    {
        if (!IsCardboardInstalled())
        {
            if (!EditorUtility.DisplayDialog("VR Room",
                "The Google Cardboard plugin will be downloaded from GitHub now. This needs Git installed on your PC (git-scm.com).\n\n" +
                "When it finishes, Unity reloads. Then run 'VR Room > 1. Set up project for Android VR' once more.",
                "Install", "Cancel")) return;
            addRequest = Client.Add(CardboardUrl);
            EditorApplication.update += WaitForInstall;
            return;
        }

        var log = new System.Text.StringBuilder();

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
            {
                EditorUtility.DisplayDialog("VR Room", "Could not switch to Android. In Unity Hub, add the module 'Android Build Support' (with OpenJDK and Android SDK & NDK Tools) to this Unity version, then try again.", "OK");
                return;
            }
            log.AppendLine("✓ Switched platform to Android");
        }

        var android = NamedBuildTarget.Android;
        PlayerSettings.companyName = "Praneeth";
        PlayerSettings.productName = "Cozy VR Room";
        PlayerSettings.SetApplicationIdentifier(android, "com.praneeth.cozyvrroom");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        SetEnum(typeof(PlayerSettings.Android), "applicationEntry", "Activity"); // Cardboard needs the classic Activity entry point.
        log.AppendLine("✓ Android settings: landscape, IL2CPP, ARM64, Android 8.0+, OpenGL ES 3");

        log.AppendLine(WriteGradleTemplates());
        CreateMaterialTemplates();
        log.AppendLine("✓ Material templates in Assets/VRRoom/Resources");
        CreateScene();
        log.AppendLine("✓ Scene " + ScenePath + " added to the build");

        AssetDatabase.SaveAssets();
        Debug.Log("VR Room setup:\n" + log);
        EditorUtility.DisplayDialog("VR Room – almost done", log +
            "\nOne step left (Unity doesn't let scripts do it safely):\n\n" +
            "Edit > Project Settings > XR Plug-in Management > Android tab (robot icon) > tick 'Cardboard XR Plugin'.\n\n" +
            "Then press Play to look around in the Editor (hold right mouse button), or use 'VR Room > 2. Build APK'.", "OK");
    }

    static UnityEditor.PackageManager.Requests.AddRequest addRequest;

    static void WaitForInstall()
    {
        if (addRequest == null || !addRequest.IsCompleted) return;
        EditorApplication.update -= WaitForInstall;
        if (addRequest.Status == StatusCode.Success)
            EditorUtility.DisplayDialog("VR Room", "Cardboard plugin installed.\n\nNow run 'VR Room > 1. Set up project for Android VR' again.", "OK");
        else
            EditorUtility.DisplayDialog("VR Room", "Could not install the Cardboard plugin:\n\n" + (addRequest.Error != null ? addRequest.Error.message : "unknown error") +
                "\n\nInstall Git from git-scm.com, restart Unity Hub and Unity, then try again.", "OK");
        addRequest = null;
    }

    [MenuItem("VR Room/2. Build APK", priority = 2)]
    public static void BuildApk() => Build(false);

    [MenuItem("VR Room/3. Build and run on phone (USB)", priority = 3)]
    public static void BuildAndRun() => Build(true);

    static void Build(bool run)
    {
        if (!File.Exists(ScenePath)) { EditorUtility.DisplayDialog("VR Room", "Run 'VR Room > 1. Set up project for Android VR' first.", "OK"); return; }
        Directory.CreateDirectory("Builds");
        var opts = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = ApkPath,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = run ? BuildOptions.AutoRunPlayer : BuildOptions.None,
        };
        EditorUserBuildSettings.buildAppBundle = false;
        var report = BuildPipeline.BuildPlayer(opts);
        if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            EditorUtility.DisplayDialog("VR Room", "APK built:\n" + Path.GetFullPath(ApkPath) +
                (run ? "\n\nIt is being installed on your phone." : "\n\nCopy it to your phone and open it to install."), "OK");
            if (!run) EditorUtility.RevealInFinder(ApkPath);
        }
        else
            EditorUtility.DisplayDialog("VR Room", "The build failed. Open Window > General > Console, copy the first red error and send it to Claude.", "OK");
    }

    static bool IsCardboardInstalled() =>
        UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.google.xr.cardboard/package.json") != null;

    static void SetEnum(Type owner, string prop, string value)
    {
        var p = owner.GetProperty(prop, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
        if (p == null || !p.CanWrite) return;
        try { p.SetValue(null, Enum.Parse(p.PropertyType, value)); } catch (Exception) { }
    }

    // Cardboard's Android library needs these extra libraries and AndroidX switched on.
    static string WriteGradleTemplates()
    {
        string src = Path.Combine(BuildPipeline.GetPlaybackEngineDirectory(BuildTarget.Android, BuildOptions.None), "Tools", "GradleTemplates");
        string dst = "Assets/Plugins/Android";
        Directory.CreateDirectory(dst);
        string main = Path.Combine(dst, "mainTemplate.gradle"), props = Path.Combine(dst, "gradleTemplate.properties");
        string srcMain = Path.Combine(src, "mainTemplate.gradle"), srcProps = Path.Combine(src, "gradleTemplate.properties");
        if (!File.Exists(main) && File.Exists(srcMain)) File.Copy(srcMain, main);
        if (!File.Exists(props) && File.Exists(srcProps)) File.Copy(srcProps, props);
        if (!File.Exists(main) || !File.Exists(props))
            return "✗ Could not find Unity's Gradle templates. Tick 'Custom Main Gradle Template' and 'Custom Gradle Properties Template' in Player Settings > Publishing Settings, then run setup again.";

        string m = File.ReadAllText(main);
        if (!m.Contains("protobuf-javalite"))
        {
            const string deps =
                "    implementation 'androidx.appcompat:appcompat:1.6.1'\n" +
                "    implementation 'com.google.android.gms:play-services-vision:20.1.3'\n" +
                "    implementation 'com.google.android.material:material:1.12.0'\n" +
                "    implementation 'com.google.protobuf:protobuf-javalite:3.22.3'\n";
            int i = m.IndexOf("**DEPS**", StringComparison.Ordinal);
            if (i < 0) return "✗ mainTemplate.gradle has no **DEPS** line. Add the four Cardboard dependencies by hand (see README).";
            m = m.Insert(i, deps);
            File.WriteAllText(main, m);
        }
        string pr = File.ReadAllText(props);
        if (!pr.Contains("android.useAndroidX")) pr += "\nandroid.useAndroidX=true";
        if (!pr.Contains("android.enableJetifier")) pr += "\nandroid.enableJetifier=true";
        File.WriteAllText(props, pr.TrimEnd() + "\n");
        AssetDatabase.Refresh();
        return "✓ Gradle templates with the Cardboard libraries";
    }

    static void CreateMaterialTemplates()
    {
        const string dir = "Assets/VRRoom/Resources";
        Directory.CreateDirectory(dir);
        AssetDatabase.Refresh();
        MakeMaterial(dir + "/Lit.mat", "Standard", null);
        MakeMaterial(dir + "/Emissive.mat", "Standard", m => { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.white); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; });
        MakeMaterial(dir + "/Glow.mat", "Unlit/Color", null);
    }

    static void MakeMaterial(string path, string shader, Action<Material> tweak)
    {
            if (AssetDatabase.LoadAssetAtPath<Material>(path)) return;
            var sh = Shader.Find(shader);
            if (!sh) { Debug.LogError("VR Room: shader not found: " + shader + ". Use a '3D (Built-In Render Pipeline)' project."); return; }
            var m = new Material(sh);
            if (tweak != null) tweak(m);
            AssetDatabase.CreateAsset(m, path);
    }

    static void CreateScene()
    {
        Directory.CreateDirectory("Assets/Scenes");
        if (!File.Exists(ScenePath))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("VR Room").AddComponent<VRRoomBuilder>();
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        else EditorSceneManager.OpenScene(ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    }
}

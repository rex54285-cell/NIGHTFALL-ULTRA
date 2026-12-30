using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class BuildScript
{
    public const string ProductName = "Nightfall Ultra";
    public const string PackageId = "com.nightfallstudio.nightfallultra";
    public const string BundleVersion = "0.3.0";
    public const int AndroidVersionCode = 3;

    [MenuItem("Nightfall/1. Setup Project")]
    public static void Setup()
    {
        Directory.CreateDirectory("Assets/Resources/Settings");
        Directory.CreateDirectory("Assets/Resources/Materials");
        AssetDatabase.Refresh();

        LookBuilder.BuildAll(out UniversalRenderPipelineAsset highUrp, out _);

        GraphicsSettings.defaultRenderPipeline = highUrp;
        QualitySettings.renderPipeline = highUrp;

        const string scenePath = "Assets/Main.unity";
        if (!File.Exists(scenePath))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, scenePath);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };

        PlayerSettings.companyName = "Nightfall Studio";
        PlayerSettings.productName = ProductName;
        PlayerSettings.bundleVersion = BundleVersion;
        PlayerSettings.Android.bundleVersionCode = AndroidVersionCode;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageId);
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.Android.blitType = AndroidBlitType.Auto;

        AssetDatabase.SaveAssets();
        Debug.Log("[Nightfall BuildScript] Project setup complete (v0.3.0, Android ARM64, URP 17).");
    }

    [MenuItem("Nightfall/2. Build Android APK")]
    public static void Android()
    {
        Setup();
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.development = false;
        EditorUserBuildSettings.allowDebugging = false;
        EditorUserBuildSettings.androidBuildType = AndroidBuildType.Release;
        PlayerSettings.Android.useCustomKeystore = false;
        string path = ResolveBuildPath("build/Android/NightfallUltra_v0.3.0.apk");
        RunBuild(path);
    }

    [MenuItem("Nightfall/3. Build Android AAB")]
    public static void AndroidAAB()
    {
        Setup();
        EditorUserBuildSettings.buildAppBundle = true;
        EditorUserBuildSettings.development = false;
        EditorUserBuildSettings.allowDebugging = false;
        EditorUserBuildSettings.androidBuildType = AndroidBuildType.Release;
        string path = ResolveBuildPath("build/Android/NightfallUltra_v0.3.0.aab");
        RunBuild(path);
    }

    [MenuItem("Nightfall/4. Run Project Self-Check")]
    public static void SelfCheck()
    {
        string[] requiredPaths =
        {
            "Assets/Icon.png",
            "Assets/Resources/UI/SplashScreen.png",
            "Assets/Resources/UI/TitleBackdrop.png",
            "Assets/Resources/Textures/Concrete_albedo.png",
            "Assets/Resources/Textures/Cobblestone_albedo.png",
            "Assets/Resources/Textures/Brick_albedo.png",
            "Assets/Resources/Audio/ambience_rain.wav",
            "Assets/Resources/Audio/sfx_pistol.wav",
            "Assets/Resources/Models/VillageHouse.obj",
            "Assets/Resources/Models/Characters/EnemyBruteBoss.obj",
            "Assets/Shaders/WetPuddle.shader",
            "Assets/Shaders/VolumetricCone.shader",
            "Assets/Shaders/HorrorFogCard.shader"
        };

        int missing = 0;
        foreach (var p in requiredPaths)
        {
            if (!File.Exists(p))
            {
                Debug.LogWarning($"[Nightfall SelfCheck] Missing: {p}");
                missing++;
            }
        }
        Debug.Log(missing == 0
            ? "[Nightfall SelfCheck] PASS — all required core assets found."
            : $"[Nightfall SelfCheck] WARN — {missing} asset(s) missing.");
    }

    static string ResolveBuildPath(string fallback)
    {
        var args = Environment.GetCommandLineArgs();
        int idx = Array.IndexOf(args, "-customBuildPath");
        string outPath = (idx >= 0 && idx + 1 < args.Length) ? args[idx + 1] : fallback;
        string dir = Path.GetDirectoryName(outPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        return outPath;
    }

    static void RunBuild(string outputPath)
    {
        var report = BuildPipeline.BuildPlayer(
            EditorBuildSettings.scenes, outputPath, BuildTarget.Android, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception($"Android build failed: {report.summary.result} (errors: {report.summary.totalErrors})");
        if (!File.Exists(outputPath) || new FileInfo(outputPath).Length == 0)
            throw new Exception($"Android build reported Succeeded, but output file is missing or empty: {outputPath}");
        long bytes = new FileInfo(outputPath).Length;
        Debug.Log($"[Nightfall BuildScript] Release build succeeded: {outputPath} ({bytes / (1024f * 1024f):F2} MB, {bytes} bytes)");
    }
}

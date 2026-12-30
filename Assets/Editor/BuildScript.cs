using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class BuildScript {
    [MenuItem("Nightfall/1. Setup Project")]
    public static void Setup() {
        Directory.CreateDirectory("Assets/Resources"); Directory.CreateDirectory("Assets/Settings"); AssetDatabase.Refresh();
        var data = ScriptableObject.CreateInstance<UniversalRendererData>();
        AssetDatabase.CreateAsset(data, "Assets/Settings/Renderer.asset");
        var urp = UniversalRenderPipelineAsset.Create(data);
        urp.supportsHDR = true;
        AssetDatabase.CreateAsset(urp, "Assets/Settings/URP.asset");
        GraphicsSettings.defaultRenderPipeline = urp; QualitySettings.renderPipeline = urp;
        AssetDatabase.CreateAsset(new Material(Shader.Find("Universal Render Pipeline/Lit")), "Assets/Resources/Base.mat");
        LookBuilder.Build(urp, data);
        PlayerSettings.bundleVersion = "0.2.0"; PlayerSettings.Android.bundleVersionCode = 2;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        EditorSceneManager.SaveScene(scene, "Assets/Main.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Main.unity", true) };
        PlayerSettings.productName = "Nightfall Ultra";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.example.nightfallultra");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        AssetDatabase.SaveAssets();
    }
    [MenuItem("Nightfall/2. Build APK")]
    public static void Android() {
        Setup();
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-customBuildPath");
        var path = i >= 0 ? args[i + 1] : "build/Android/NightfallUltra.apk";
        var report = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, path, BuildTarget.Android, BuildOptions.None);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new System.Exception("Build failed");
    }
}

using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class LookBuilder {
    const int N = 1024;
    public static void Build(UniversalRenderPipelineAsset urp, UniversalRendererData data) {
        Mat("Concrete", new Color(.4f, .39f, .37f), 0, .2f);
        Mat("Brick", new Color(.36f, .17f, .12f), 1, .12f);
        Mat("Wood", new Color(.27f, .17f, .09f), 2, .25f);
        Mat("Wet", new Color(.12f, .12f, .13f), 0, .85f);
        var rain = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        rain.SetColor("_BaseColor", new Color(.3f, .36f, .45f));
        AssetDatabase.CreateAsset(rain, "Assets/Resources/Rain.mat");

        var p = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(p, "Assets/Resources/Look.asset");
        p.Add<Tonemapping>(true).mode.value = TonemappingMode.ACES;
        var c = p.Add<ColorAdjustments>(true); c.postExposure.value = .3f; c.contrast.value = 15; c.saturation.value = -18;
        var b = p.Add<Bloom>(true); b.intensity.value = .6f; b.threshold.value = 1;
        p.Add<Vignette>(true).intensity.value = .32f;
        foreach (var comp in p.components) AssetDatabase.AddObjectToAsset(comp, p);

        data.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
        var type = typeof(UniversalRendererData).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
        var ssao = (ScriptableRendererFeature)ScriptableObject.CreateInstance(type);
        ssao.name = "SSAO"; AssetDatabase.AddObjectToAsset(ssao, data); data.rendererFeatures.Add(ssao);

        var so = new SerializedObject(urp);
        so.FindProperty("m_AdditionalLightShadowsSupported").boolValue = true;
        so.FindProperty("m_SoftShadowsSupported").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(urp); EditorUtility.SetDirty(data); EditorUtility.SetDirty(p);

        var icon = new Texture2D(512, 512);
        for (int x = 0; x < 512; x++) for (int y = 0; y < 512; y++) {
            float d = Vector2.Distance(new Vector2(x, y), new Vector2(256, 256));
            float moon = Vector2.Distance(new Vector2(x, y), new Vector2(330, 310));
            icon.SetPixel(x, y, d < 170 && moon > 140 ? new Color(.75f, .06f, .04f) : new Color(.03f, .04f, .07f));
        }
        var tex = Save(icon, "Assets/Icon.png", false);
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { tex }, IconKind.Any);
    }

    static float Hash(int x, int y) => Mathf.Repeat(Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5f, 1);
    static float Noise(float x, float y, int period, int periodY) {   // tileable value noise
        int i = (int)x, j = (int)y; float fx = x - i, fy = y - j;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        int i1 = (i + 1) % period, j1 = (j + 1) % periodY; i %= period; j %= periodY;
        return Mathf.Lerp(Mathf.Lerp(Hash(i, j), Hash(i1, j), fx), Mathf.Lerp(Hash(i, j1), Hash(i1, j1), fx), fy);
    }
    static void Mat(string name, Color col, int kind, float smooth) {
        var h = new float[N, N];
        for (int x = 0; x < N; x++) for (int y = 0; y < N; y++) {
            float u = (float)x / N, v = (float)y / N, n = 0, a = .5f;
            for (int f = 8; f <= 128; f *= 2, a *= .5f) n += a * Noise(u * f, v * (kind == 2 ? 4 : f), f, kind == 2 ? 4 : f);
            if (kind == 1 && (Mathf.Repeat(v * 8, 1) < .1f || Mathf.Repeat(u * 4 + (int)(v * 8) % 2 * .5f, 1) < .05f)) n = n * .3f + 1f;
            if (kind == 2 && Mathf.Repeat(u * 6, 1) < .03f) n = 0;
            h[x, y] = n;
        }
        var albedo = new Texture2D(N, N); var normal = new Texture2D(N, N);
        for (int x = 0; x < N; x++) for (int y = 0; y < N; y++) {
            var c = col * (.45f + h[x, y]); c.a = 1; albedo.SetPixel(x, y, c);
            var d = new Vector3((h[(x + N - 1) % N, y] - h[(x + 1) % N, y]) * 3, (h[x, (y + N - 1) % N] - h[x, (y + 1) % N]) * 3, 1).normalized;
            normal.SetPixel(x, y, new Color(d.x * .5f + .5f, d.y * .5f + .5f, d.z * .5f + .5f));
        }
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetTexture("_BaseMap", Save(albedo, $"Assets/Textures/{name}_albedo.png", false));
        m.SetTexture("_BumpMap", Save(normal, $"Assets/Textures/{name}_normal.png", true));
        m.EnableKeyword("_NORMALMAP"); m.SetFloat("_Smoothness", smooth);
        AssetDatabase.CreateAsset(m, $"Assets/Resources/{name}.mat");
    }
    static Texture2D Save(Texture2D t, string path, bool isNormal) {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllBytes(path, t.EncodeToPNG()); AssetDatabase.ImportAsset(path);
        var im = (TextureImporter)AssetImporter.GetAtPath(path);
        im.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        im.maxTextureSize = 1024; im.anisoLevel = 4; im.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}

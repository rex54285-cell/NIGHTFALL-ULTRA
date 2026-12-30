using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Configures URP 17.0.3 quality tier assets (Low/Medium/High/Ultra), PBR materials
/// backed by the real procedural textures in Assets/Resources/Textures/, Android ASTC
/// texture compression, audio import presets, post-processing VolumeProfile, icon, and splash.
/// </summary>
public static class LookBuilder
{
    static readonly string[] MaterialNames =
    {
        "Concrete", "Cobblestone", "Brick", "Wood", "Plaster",
        "RoofSlate", "MudGround", "RustedMetal", "MossStone",
        "WetPuddle", "SkinInfected", "FabricCoat"
    };

    public static void BuildAll(out UniversalRenderPipelineAsset highAsset, out UniversalRendererData rendererData)
    {
        Directory.CreateDirectory("Assets/Resources/Materials");
        Directory.CreateDirectory("Assets/Resources/Settings");
        AssetDatabase.Refresh();

        ConfigureTextureImporters();
        ConfigureAudioImporters();
        BuildPbrMaterials();
        BuildRainMaterial();

        rendererData = CreateRendererWithSSAO("Assets/Resources/Settings/Renderer.asset");
        CreateTierAsset("URP_Low", rendererData, scale: 0.65f, shadowDist: 0f, shadowRes: 512, msaa: 1, maxLights: 1, softShadows: false, hdr: false);
        CreateTierAsset("URP_Medium", rendererData, scale: 0.80f, shadowDist: 22f, shadowRes: 1024, msaa: 2, maxLights: 2, softShadows: true, hdr: true);
        highAsset = CreateTierAsset("URP_High", rendererData, scale: 0.90f, shadowDist: 38f, shadowRes: 2048, msaa: 2, maxLights: 4, softShadows: true, hdr: true);
        CreateTierAsset("URP_Ultra", rendererData, scale: 1.00f, shadowDist: 65f, shadowRes: 4096, msaa: 4, maxLights: 8, softShadows: true, hdr: true);

        BuildPostProcessingProfile("Assets/Resources/Look.asset");
        ApplyIconAndSplash();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    static UniversalRendererData CreateRendererWithSSAO(string path)
    {
        var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(data, path);
        }

        data.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
            "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");

        bool hasSsao = data.rendererFeatures.Exists(f => f != null && f.name == "SSAO");
        if (!hasSsao)
        {
            var ssaoType = typeof(UniversalRendererData).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
            if (ssaoType != null)
            {
                var ssao = (ScriptableRendererFeature)ScriptableObject.CreateInstance(ssaoType);
                ssao.name = "SSAO";
                AssetDatabase.AddObjectToAsset(ssao, data);
                data.rendererFeatures.Add(ssao);
            }
        }
        EditorUtility.SetDirty(data);
        return data;
    }

    static UniversalRenderPipelineAsset CreateTierAsset(
        string name, UniversalRendererData data, float scale, float shadowDist,
        int shadowRes, int msaa, int maxLights, bool softShadows, bool hdr)
    {
        string path = $"Assets/Resources/Settings/{name}.asset";
        var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
        if (urp == null)
        {
            urp = UniversalRenderPipelineAsset.Create(data);
            AssetDatabase.CreateAsset(urp, path);
        }

        urp.supportsHDR = hdr;
        urp.renderScale = scale;
        urp.shadowDistance = shadowDist;
        urp.msaaSampleCount = msaa;
        urp.maxAdditionalLightsCount = maxLights;

        var so = new SerializedObject(urp);
        SetInt(so, "m_MainLightShadowmapResolution", shadowRes);
        SetInt(so, "m_AdditionalLightsShadowmapResolution", shadowRes);
        SetBool(so, "m_SoftShadowsSupported", softShadows);
        SetBool(so, "m_AdditionalLightShadowsSupported", shadowDist > 0f);
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(urp);
        return urp;
    }

    static void SetInt(SerializedObject so, string prop, int val)
    {
        var p = so.FindProperty(prop);
        if (p != null) p.intValue = val;
    }

    static void SetBool(SerializedObject so, string prop, bool val)
    {
        var p = so.FindProperty(prop);
        if (p != null) p.boolValue = val;
    }

    static void ConfigureTextureImporters()
    {
        string[] folders = { "Assets/Resources/Textures", "Assets/Resources/Sprites", "Assets/Resources/UI" };
        foreach (var folder in folders)
        {
            if (!Directory.Exists(folder)) continue;
            foreach (var file in Directory.GetFiles(folder, "*.png"))
            {
                string path = file.Replace("\\", "/");
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;

                bool isNormal = path.EndsWith("_normal.png");
                bool isMask = path.EndsWith("_mask.png");
                bool isUi = folder.EndsWith("/UI");
                bool isSprite = folder.EndsWith("/Sprites");

                imp.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                imp.sRGBTexture = !(isNormal || isMask);
                imp.maxTextureSize = isUi ? 1280 : 1024;
                imp.anisoLevel = (isUi || isSprite) ? 1 : 4;
                imp.mipmapEnabled = !(isUi || isSprite);
                imp.alphaIsTransparency = isSprite;
                imp.wrapMode = isUi ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;

                var android = imp.GetPlatformTextureSettings("Android");
                android.overridden = true;
                android.maxTextureSize = imp.maxTextureSize;
                android.format = isNormal ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_6x6;
                imp.SetPlatformTextureSettings(android);

                imp.SaveAndReimport();
            }
        }
    }

    static void ConfigureAudioImporters()
    {
        string folder = "Assets/Resources/Audio";
        if (!Directory.Exists(folder)) return;
        foreach (var file in Directory.GetFiles(folder, "*.wav"))
        {
            string path = file.Replace("\\", "/");
            var imp = AssetImporter.GetAtPath(path) as AudioImporter;
            if (imp == null) continue;
            bool isAmbience = path.Contains("ambience_");
            var settings = imp.defaultSampleSettings;
            settings.loadType = isAmbience ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = isAmbience ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            settings.quality = 0.7f;
            imp.defaultSampleSettings = settings;
            imp.forceToMono = true;
            imp.SaveAndReimport();
        }
    }

    static void BuildPbrMaterials()
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) return;

        foreach (var name in MaterialNames)
        {
            string matPath = $"Assets/Resources/Materials/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, matPath);
            }

            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Resources/Textures/{name}_albedo.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Resources/Textures/{name}_normal.png");
            var mask = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Resources/Textures/{name}_mask.png");

            if (albedo != null) mat.SetTexture("_BaseMap", albedo);
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (mask != null)
            {
                mat.SetTexture("_MetallicGlossMap", mask);
                mat.SetTexture("_OcclusionMap", mask);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }

            float smooth = name switch
            {
                "WetPuddle" => 0.94f,
                "RustedMetal" => 0.56f,
                "RoofSlate" => 0.48f,
                "Cobblestone" => 0.42f,
                "MudGround" => 0.36f,
                "Concrete" => 0.28f,
                "Wood" => 0.24f,
                _ => 0.20f
            };
            mat.SetFloat("_Smoothness", smooth);
            if (name == "RustedMetal") mat.SetFloat("_Metallic", 0.62f);
            EditorUtility.SetDirty(mat);
        }

        // Default base material
        const string basePath = "Assets/Resources/Base.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(basePath) == null)
            AssetDatabase.CreateAsset(new Material(lit), basePath);
    }

    static void BuildRainMaterial()
    {
        const string path = "Assets/Resources/Rain.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) return;
        var rain = new Material(shader);
        var drop = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Sprites/RainDrop.png");
        if (drop != null) rain.SetTexture("_BaseMap", drop);
        rain.SetColor("_BaseColor", new Color(0.55f, 0.65f, 0.80f, 0.65f));
        AssetDatabase.CreateAsset(rain, path);
    }

    static void BuildPostProcessingProfile(string path)
    {
        var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (p == null)
        {
            p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, path);
        }
        p.components.Clear();

        var tm = p.Add<Tonemapping>(true); tm.mode.value = TonemappingMode.ACES;
        var ca = p.Add<ColorAdjustments>(true); ca.postExposure.value = 0.25f; ca.contrast.value = 18f; ca.saturation.value = -16f;
        var bloom = p.Add<Bloom>(true); bloom.intensity.value = 0.55f; bloom.threshold.value = 1.05f;
        var vig = p.Add<Vignette>(true); vig.intensity.value = 0.36f; vig.smoothness.value = 0.45f;
        var fg = p.Add<FilmGrain>(true); fg.type.value = FilmGrainLookup.Thin1; fg.intensity.value = 0.16f;

        foreach (var comp in p.components) AssetDatabase.AddObjectToAsset(comp, p);
        EditorUtility.SetDirty(p);
    }

    static void ApplyIconAndSplash()
    {
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon.png");
        if (icon != null)
        {
            var imp = AssetImporter.GetAtPath("Assets/Icon.png") as TextureImporter;
            if (imp != null) { imp.maxTextureSize = 1024; imp.SaveAndReimport(); }
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        }

        const string splashPath = "Assets/Resources/UI/SplashScreen.png";
        if (File.Exists(splashPath))
        {
            var spImp = AssetImporter.GetAtPath(splashPath) as TextureImporter;
            if (spImp != null && spImp.textureType != TextureImporterType.Sprite)
            {
                spImp.textureType = TextureImporterType.Sprite;
                spImp.spriteImportMode = SpriteImportMode.Single;
                spImp.SaveAndReimport();
            }
            var splashSprite = AssetDatabase.LoadAssetAtPath<Sprite>(splashPath);
            if (splashSprite != null)
            {
                PlayerSettings.SplashScreen.show = true;
                PlayerSettings.SplashScreen.showUnityLogo = false;
                PlayerSettings.SplashScreen.backgroundColor = new Color(0.02f, 0.03f, 0.05f);
                PlayerSettings.SplashScreen.background = splashSprite;
            }
        }
    }
}

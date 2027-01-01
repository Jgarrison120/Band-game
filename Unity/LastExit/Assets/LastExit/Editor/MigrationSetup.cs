using System;
using System.IO;
using LastExit;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public static class MigrationSetup
{
    public const string ScenePath = "Assets/Scenes/LastExit.unity";

    [MenuItem("Tools/Last Exit/Open Main Scene")]
    public static void OpenMainScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!File.Exists(ScenePath)) Prepare();
        EditorSceneManager.OpenScene(ScenePath);
    }

    public static void Prepare()
    {
        const string panelPath = "Assets/Resources/LastExit/UI/RuntimePanel.asset";
        var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(panelPath);
        if (panel == null)
        {
            panel = ScriptableObject.CreateInstance<PanelSettings>();
            AssetDatabase.CreateAsset(panel, panelPath);
        }
        panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        panel.referenceResolution = new Vector2Int(1280, 720);
        panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
        panel.match = .5f;
        panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/Resources/LastExit/UI/Theme.tss");
        EditorUtility.SetDirty(panel);
        if (!File.Exists(ScenePath))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.07f, .08f, .09f);
            new GameObject("Last Exit", typeof(LastExitGame));
            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        PlayerSettings.companyName = "Last Exit";
        PlayerSettings.productName = "Last Exit";
        PlayerSettings.defaultScreenWidth = 1366;
        PlayerSettings.defaultScreenHeight = 768;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.runInBackground = false;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("LAST EXIT: Native main scene and Windows build settings are ready.");
    }

    [MenuItem("Tools/Last Exit/Build Windows Player")]
    public static void BuildWindows()
    {
        Prepare();
        string destination = Path.GetFullPath("Builds/Windows/LastExit.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(destination));
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath }, locationPathName = destination,
            target = BuildTarget.StandaloneWindows64, options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("Last Exit Windows build failed: " + report.summary.result);
        Debug.Log("LAST EXIT: Windows player built at " + destination);
    }
}

public sealed class LastExitAssetImporter : AssetPostprocessor
{
    private void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith("Assets/Resources/LastExit/Audio/", StringComparison.Ordinal)) return;
        var importer = (AudioImporter)assetImporter;
        var settings = importer.defaultSampleSettings;
        settings.loadType = AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = .85f;
        settings.preloadAudioData = true;
        importer.defaultSampleSettings = settings;
    }
    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/LastExit/Art/", StringComparison.Ordinal)) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default;
        importer.alphaIsTransparency = true;
        // These large sheets also appear in tiny lane portraits and placemat buttons.
        bool fanSheet = assetPath.Contains("/fans-");
        bool placemat = assetPath.Contains("/placemat-");
        importer.mipmapEnabled = fanSheet || placemat || assetPath.Contains("/portraits/crew-") ||
            assetPath.EndsWith("/tour-parts.png") || assetPath.EndsWith("/tour-racks.png") ||
            assetPath.EndsWith("/merch-displays.png") || assetPath.EndsWith("/map-pins.png") || assetPath.EndsWith("/map-legends.png");
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = importer.mipmapEnabled ? FilterMode.Trilinear : FilterMode.Bilinear;
        importer.maxTextureSize = 2048;
        if (fanSheet || placemat || assetPath.EndsWith("/tour-racks.png") || assetPath.EndsWith("/tour-parts.png") ||
            assetPath.EndsWith("/merch-displays.png") || assetPath.EndsWith("/merch-checkout.png") ||
            assetPath.Contains("road-stories-") || assetPath.EndsWith("/fleet.png"))
        {
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
        }
    }
}

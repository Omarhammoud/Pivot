using System.IO;
using Pivot.Game;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Pivot.EditorTools
{
    /// <summary>Creates project settings, config assets and the scene from code, so they can be rebuilt at any time.</summary>
    public static class ProjectBuilder
    {
        const string Settings = "Assets/Pivot/Settings", ScenePath = "Assets/Pivot/Pivot.unity";

        [MenuItem("Pivot/Rebuild Project")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(Settings);
            ConfigurePlayer();
            ConfigureRendering();
            BuildScene();
            AssetDatabase.SaveAssets();
        }

        /// <summary>Opens the scene with a phone-shaped Game view and presses Play.</summary>
        [MenuItem("Pivot/Play")]
        public static void Play()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.delayCall += () =>
            {
                PlayModeWindow.SetViewType(PlayModeWindow.PlayModeViewTypes.GameView);
                PlayModeWindow.SetCustomRenderingResolution(1080, 2160, "Phone");
                EditorApplication.EnterPlaymode();
            };
        }

        [MenuItem("Pivot/Build Windows Preview")]
        public static void BuildWindows() => Build("Builds/Windows/PIVOT.exe", BuildTarget.StandaloneWindows64);

        [MenuItem("Pivot/Build Android")]
        public static void BuildAndroid() => Build("Builds/PIVOT.apk", BuildTarget.Android);

        [MenuItem("Pivot/Export iPhone Project (finish in Xcode)")]
        public static void BuildPhone() => Build("Builds/iOS", BuildTarget.iOS);

        /// <summary>A build for phone browsers on the home network. Serve it with Tools/serve-web.js.</summary>
        [MenuItem("Pivot/Build Web")]
        public static void BuildWeb()
        {
            PlayerSettings.WebGL.template = "PROJECT:Pivot";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = false; // Tools/serve-web.js sends the right headers
            PlayerSettings.WebGL.dataCaching = false;           // always the newest build while testing
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            Build("Builds/Web", BuildTarget.WebGL);
        }

        static void Build(string path, BuildTarget target)
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = path, target = target });
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new System.Exception("Build failed: " + report.summary.result);
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.productName = "PIVOT";
            PlayerSettings.companyName = "Pivot";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = false;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.muteOtherAudioSources = false; // players may keep their own music on
            // On a computer it opens as a phone-shaped window.
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 450;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
            foreach (NamedBuildTarget phone in new[] { NamedBuildTarget.Android, NamedBuildTarget.iOS })
            {
                PlayerSettings.SetApplicationIdentifier(phone, "com.pivot.game"); // choose your own before publishing
                PlayerSettings.SetScriptingBackend(phone, ScriptingImplementation.IL2CPP);
            }
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            SerializedProperty input = settings.FindProperty("activeInputHandler");
            if (input != null) input.intValue = 1; // Input System package
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        static void ConfigureRendering()
        {
            var renderer = Asset(Settings + "/Renderer.asset", () => ScriptableObject.CreateInstance<UniversalRendererData>());
            var pipeline = Asset(Settings + "/Pipeline.asset", () => UniversalRenderPipelineAsset.Create(renderer));
            pipeline.supportsHDR = false; pipeline.msaaSampleCount = 1; pipeline.shadowDistance = 0f;
            pipeline.supportsCameraDepthTexture = pipeline.supportsCameraOpaqueTexture = false;
            EditorUtility.SetDirty(pipeline);
            GraphicsSettings.defaultRenderPipeline = pipeline;
            int level = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
                QualitySettings.vSyncCount = 1;
            }
            QualitySettings.SetQualityLevel(level, false);
        }

        static void BuildScene()
        {
            // First: opening a scene unloads assets nothing references yet.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var config = Asset(Settings + "/Game.asset", () => ScriptableObject.CreateInstance<GameConfig>());
            config.Rules = Asset(Settings + "/Rules.asset", () => ScriptableObject.CreateInstance<PuzzleRuleConfig>());
            config.Difficulties = Asset(Settings + "/Difficulties.asset", () => ScriptableObject.CreateInstance<DifficultyConfig>());
            config.LightTheme = Asset(Settings + "/Light.asset", () => ScriptableObject.CreateInstance<ThemeConfig>());
            config.DarkTheme = Asset(Settings + "/Dark.asset", () => { var t = ScriptableObject.CreateInstance<ThemeConfig>(); t.Colors = ThemeConfig.Dark(); return t; });
            config.Regular = AssetDatabase.LoadAssetAtPath<Font>("Assets/Pivot/Fonts/Outfit-Regular.ttf");
            config.SemiBold = AssetDatabase.LoadAssetAtPath<Font>("Assets/Pivot/Fonts/Outfit-SemiBold.ttf");
            if (config.Regular == null || config.SemiBold == null) throw new System.Exception("The fonts are missing.");
            EditorUtility.SetDirty(config);
            RenderSettings.skybox = null;

            var game = new GameObject("Game Manager").AddComponent<GameManager>();
            Link(game, "_config", config);

            var cameraObject = new GameObject("Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = config.LightTheme.Colors.Background;
            camera.orthographic = true; camera.cullingMask = 1 << 5; // interface only

            var audio = new GameObject("Audio Manager").AddComponent<AudioManager>();
            Link(audio, "_game", game);

            var canvasObject = new GameObject("UI Manager", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)) { layer = 5 };
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 5f;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = UIManager.Design;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var ui = canvasObject.AddComponent<UIManager>();
            Link(ui, "_game", game); Link(ui, "_audio", audio);

            var input = new GameObject("Input Manager").AddComponent<InputManager>();
            Link(input, "_game", game); Link(input, "_ui", ui);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        static T Asset<T>(string path, System.Func<T> create) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = create();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static void Link(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null || value == null) throw new System.ArgumentException($"{target.GetType().Name}.{field} could not be linked");
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

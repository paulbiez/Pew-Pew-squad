// One-shot project setup and command-line builds (same approach as Breakitthru).
//
// From the Unity menu: Pew Pew Squad > Setup Project / Build > ...
// From the command line (see unity/README.md, or unity/build.ps1):
//   Unity -batchmode -quit -projectPath unity -buildTarget Android -executeMethod PewPewSquad.EditorTools.ProjectSetup.BuildAndroid
using System.IO;
using PewPewSquad.Game;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PewPewSquad.EditorTools
{
    public static class ProjectSetup
    {
        public const string ScenePath = "Assets/PewPewSquad/Scenes/Main.unity";
        private const string BuildsFolder = "Builds";

        [MenuItem("Pew Pew Squad/Setup Project")]
        public static void Setup()
        {
            CreateMainScene();
            ConfigurePlayer();
            AssetDatabase.SaveAssets();
            Debug.Log("[PewPewSquad] Project set up");
        }

        // The scene is just a camera with GameView: everything else is created in code
        private static void CreateMainScene()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraGo.AddComponent<Camera>();
            cameraGo.AddComponent<AudioListener>();
            cameraGo.AddComponent<GameView>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static void ConfigurePlayer()
        {
            // Name, store id, version and icons: see Release.cs
            Release.Apply();

            // Portrait 9:16
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            // Desktop window for quick tests on the PC
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 960;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
        }

        [MenuItem("Pew Pew Squad/Build/Windows")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Windows/PewPewSquad.exe");

        [MenuItem("Pew Pew Squad/Build/Android APK")]
        public static void BuildAndroid() => Build(BuildTarget.Android, "Android/PewPewSquad.apk");

        private static void Build(BuildTarget target, string output)
        {
            // Always rebuild the scene and settings: the scene isn't committed
            Setup();

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = Path.Combine(BuildsFolder, output),
                target = target,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[PewPewSquad] Build {target}: {report.summary.result}, {report.summary.totalSize / (1024 * 1024)} MB -> {options.locationPathName}");

            if (report.summary.result != BuildResult.Succeeded && Application.isBatchMode)
                EditorApplication.Exit(1);
        }
    }
}

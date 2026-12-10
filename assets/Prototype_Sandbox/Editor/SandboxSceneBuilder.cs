using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NIC2.Prototype.Editor
{
    public static class SandboxSceneBuilder
    {
        private const string SceneFolder = "Assets/Prototype_Sandbox/Scenes";
        private const string ScenePath = "Assets/Prototype_Sandbox/Scenes/NIC2_Sandbox.unity";
        private const string AmbushScenePath = "Assets/Prototype_Sandbox/Scenes/NIC2_AmbushSandbox.unity";
        private const string BuildOutputPath = "build/pc/NIC2_Sandbox.exe";

        [MenuItem("NIC-2/Prototype/Create & Open Sandbox Scene")]
        public static void CreateAndOpenMenu()
        {
            CreateSandboxScene();
        }

        public static string CreateSandboxScene()
        {
            if (!Directory.Exists(SceneFolder))
            {
                Directory.CreateDirectory(SceneFolder);
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject bootstrap = new GameObject("SandboxBootstrap");
            bootstrap.AddComponent<SandboxController>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            Debug.Log("[NIC-2 Sandbox] Scene created at " + ScenePath);
            return ScenePath;
        }

        [MenuItem("NIC-2/Prototype/Create & Open Ambush Sandbox")]
        public static void CreateAndOpenAmbushSandboxMenu()
        {
            CreateAmbushSandboxScene();
        }

        public static string CreateAmbushSandboxScene()
        {
            if (!Directory.Exists(SceneFolder)) Directory.CreateDirectory(SceneFolder);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject bootstrap = new GameObject("AmbushSandboxBootstrap");
            SandboxController controller = bootstrap.AddComponent<SandboxController>();
            controller.AmbushSandboxMode = true;
            EditorSceneManager.SaveScene(scene, AmbushScenePath);
            AssetDatabase.Refresh();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true),
                new EditorBuildSettingsScene(AmbushScenePath, true)
            };
            Debug.Log("[NIC-2 Sandbox] Ambush scene created at " + AmbushScenePath);
            return AmbushScenePath;
        }

        public static void BuildWindowsSandbox()
        {
            string scenePath = CreateSandboxScene();
            string fullBuildDir = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "build/pc"));
            if (!Directory.Exists(fullBuildDir))
            {
                Directory.CreateDirectory(fullBuildDir);
            }

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { scenePath },
                locationPathName = BuildOutputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log(string.Format("[NIC-2 Sandbox] Windows build succeeded: {0} ({1} bytes)", BuildOutputPath, summary.totalSize));
            }
            else
            {
                Debug.LogError("[NIC-2 Sandbox] Windows build failed: " + summary.result);
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
            }
        }
    }
}

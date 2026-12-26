using System.IO;
using UnityEditor;
using UnityEngine;

namespace NIC2.Prototype.Editor
{
    public static class NIC2ReleaseBuilder
    {
        [MenuItem("NIC-2/Build Windows Release (0.0.81)")]
        public static void BuildWindows0081()
        {
            string buildDir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "build/pc");
            if (!Directory.Exists(buildDir)) Directory.CreateDirectory(buildDir);
            string exePath = Path.Combine(buildDir, "NIC-2_v0.0.81.exe");
            string[] scenes = { "Assets/Prototype_Sandbox/Scenes/NIC2_Sandbox.unity" };

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.Log("[NIC-2] Windows build succeeded: " + exePath);
                EditorUtility.RevealInFinder(exePath);
            }
            else
            {
                Debug.LogError("[NIC-2] Windows build failed: " + report.summary.result);
            }
        }
    }
}

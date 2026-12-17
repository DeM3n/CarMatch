using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CarMatch.Editor
{
    public static class WebGLBuildConfigurator
    {
        private const string MainScenePath = "Assets/_Project/Scenes/Main.unity";
        private const string DefaultOutputPath = "Builds/WebGL";

        [MenuItem("Tools/Car Match/Configure WebGL Settings")]
        public static void ConfigureWebGLSettings()
        {
            PlayerSettings.productName = "Car Match";
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultWebScreenWidth = 540;
            PlayerSettings.defaultWebScreenHeight = 960;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.template = "PROJECT:CarMatch";
            AssetDatabase.SaveAssets();

            Debug.Log("[CarMatch] Configured WebGL PlayerSettings (540x960, Disabled compression, PROJECT:CarMatch template).");
        }

        [MenuItem("Tools/Car Match/Build WebGL (Builds/WebGL)")]
        public static void BuildWebGLInteractive()
        {
            RunWebGLBuild(exitOnFinish: false);
        }

        public static void BuildWebGLBatch()
        {
            RunWebGLBuild(exitOnFinish: true);
        }

        private static void RunWebGLBuild(bool exitOnFinish)
        {
            try
            {
                ConfigureWebGLSettings();

                if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
                {
                    Debug.Log("[CarMatch] Switching active build target to WebGL...");
                    EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
                }

                var options = new BuildPlayerOptions
                {
                    scenes = new[] { MainScenePath },
                    locationPathName = DefaultOutputPath,
                    target = BuildTarget.WebGL,
                    options = BuildOptions.None
                };

                Debug.Log($"[CarMatch] Starting WebGL Release build -> {DefaultOutputPath}");
                BuildReport report = BuildPipeline.BuildPlayer(options);
                BuildSummary summary = report.summary;

                if (summary.result == BuildResult.Succeeded)
                {
                    Debug.Log(
                        $"[CarMatch] WebGL build SUCCEEDED in {summary.totalTime.TotalSeconds:F1}s "
                        + $"({summary.totalSize / (1024f * 1024f):F2} MB) -> {summary.outputPath}");
                    if (exitOnFinish)
                    {
                        EditorApplication.Exit(0);
                    }
                }
                else
                {
                    Debug.LogError($"[CarMatch] WebGL build FAILED: {summary.result} ({summary.totalErrors} error(s)).");
                    if (exitOnFinish)
                    {
                        EditorApplication.Exit(1);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CarMatch] WebGL build threw exception: {ex}");
                if (exitOnFinish)
                {
                    EditorApplication.Exit(1);
                }
            }
        }
    }
}

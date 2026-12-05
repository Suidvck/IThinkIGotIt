using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ITGI.Editor
{
    /// <summary>
    /// Standalone Windows 64-bit build automation for Milestone 3 and Complete Phase 1 MVP releases.
    /// </summary>
    public static class BuildScript
    {
        private const string DefaultM3OutputPath = "Builds/M3/IThinkIGotIt.exe";
        private const string DefaultMvpOutputPath = "Builds/MVP/IThinkIGotIt.exe";
        private const string DefaultVehicleSandboxOutputPath = "Builds/VehicleSandbox/IThinkIGotIt.exe";

        [MenuItem("ITGI/Build Windows 64-bit (Vehicle Sandbox -> Builds/VehicleSandbox/IThinkIGotIt.exe)")]
        public static void BuildWindows64VehicleSandbox()
        {
            string[] scenes =
            {
                "Assets/_Project/Scenes/MainMenu.unity",
                "Assets/_Project/Scenes/Vehicle_Sandbox.unity",
                "Assets/_Project/Scenes/Town_Greybox_MVP.unity",
                "Assets/_Project/Scenes/Workshop_Test.unity"
            };
            BuildStandalone(DefaultVehicleSandboxOutputPath, scenes);
        }

        [MenuItem("ITGI/Build Windows 64-bit (Vehicle Sandbox + Sync MVP Build)")]
        public static void BuildWindows64VehicleSandboxAndSyncMvp()
        {
            string[] scenes =
            {
                "Assets/_Project/Scenes/MainMenu.unity",
                "Assets/_Project/Scenes/Vehicle_Sandbox.unity",
                "Assets/_Project/Scenes/Town_Greybox_MVP.unity",
                "Assets/_Project/Scenes/Workshop_Test.unity"
            };
            BuildStandalone(DefaultVehicleSandboxOutputPath, scenes);
            BuildStandalone(DefaultMvpOutputPath, scenes);
        }

        [MenuItem("ITGI/Build Windows 64-bit (Phase 1 MVP -> Builds/MVP/IThinkIGotIt.exe)")]
        public static void BuildWindows64MVP()
        {
            string[] scenes =
            {
                "Assets/_Project/Scenes/MainMenu.unity",
                "Assets/_Project/Scenes/Vehicle_Sandbox.unity",
                "Assets/_Project/Scenes/Town_Greybox_MVP.unity",
                "Assets/_Project/Scenes/Workshop_Test.unity"
            };
            BuildStandalone(DefaultMvpOutputPath, scenes);
        }

        [MenuItem("ITGI/Build Windows 64-bit (Milestone 3 -> Builds/M3/IThinkIGotIt.exe)")]
        public static void BuildWindows64M3()
        {
            string[] scenes = { "Assets/_Project/Scenes/Workshop_Test.unity" };
            BuildStandalone(DefaultM3OutputPath, scenes);
        }

        private static void BuildStandalone(string relativeOutputPath, string[] scenes)
        {
            string projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? Directory.GetCurrentDirectory();
            string outputPath = Path.Combine(projectRoot, relativeOutputPath);
            string outputDir = Path.GetDirectoryName(outputPath);

            if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
            {
                Directory.CreateDirectory(outputDir);
            }

            PlayerSettings.companyName = "ITGI Studio";
            PlayerSettings.productName = "I THINK I GOT IT.";
            PlayerSettings.defaultIsNativeResolution = false;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            Debug.Log($"[ITGI Build] Starting Windows 64-bit Standalone build -> {outputPath}");
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            Debug.Log(
                $"[ITGI Build] Result={summary.result} | Errors={summary.totalErrors} | Warnings={summary.totalWarnings} | " +
                $"Size={summary.totalSize / (1024f * 1024f):F2} MB | Time={summary.totalTime.TotalSeconds:F1}s | Output={summary.outputPath}");

            if (summary.result != BuildResult.Succeeded || summary.totalErrors > 0)
            {
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
                throw new Exception($"[ITGI Build] Build failed: {summary.result} ({summary.totalErrors} errors)");
            }
        }
    }
}

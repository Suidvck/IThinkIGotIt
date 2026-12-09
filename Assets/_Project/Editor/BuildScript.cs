using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ITGI.Editor
{
    /// <summary>
    /// Standalone Windows 64-bit and Android APK build automation.
    /// </summary>
    public static class BuildScript
    {
        private const string DefaultM3OutputPath = "Builds/M3/IThinkIGotIt.exe";
        private const string DefaultMvpOutputPath = "Builds/MVP/IThinkIGotIt.exe";
        private const string DefaultVehicleSandboxOutputPath = "Builds/VehicleSandbox/IThinkIGotIt.exe";
        private const string DefaultAndroidApkOutputPath = "Builds/Android/IThinkIGotIt.apk";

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

        [MenuItem("ITGI/Build Android APK (Builds/Android/IThinkIGotIt.apk)")]
        public static void BuildAndroidApk()
        {
            string[] scenes =
            {
                "Assets/_Project/Scenes/MainMenu.unity",
                "Assets/_Project/Scenes/Vehicle_Sandbox.unity",
                "Assets/_Project/Scenes/Town_Greybox_MVP.unity",
                "Assets/_Project/Scenes/Workshop_Test.unity"
            };

            MobileControlsSetup.ConfigureMobileProjectSettings();

            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                string msg = "[ITGI Build] Android Build Support module is not installed in this Unity Editor. " +
                             "Install Android Build Support via Unity Hub to build Builds/Android/IThinkIGotIt.apk.";
                Debug.LogError(msg);
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(2);
                }
                throw new InvalidOperationException(msg);
            }

            string projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? Directory.GetCurrentDirectory();
            string outputPath = Path.Combine(projectRoot, DefaultAndroidApkOutputPath);
            string outputDir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
            {
                Directory.CreateDirectory(outputDir);
            }

            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            PlayerSettings.bundleVersion = "0.2.3";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, MobileControlsSetup.AndroidPackageId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.Android.bundleVersionCode = 5;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            Debug.Log($"[ITGI Build] Starting Android APK build (IL2CPP, {PlayerSettings.Android.targetArchitectures}, v{PlayerSettings.bundleVersion} code {PlayerSettings.Android.bundleVersionCode}) -> {outputPath}");
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            Debug.Log(
                $"[ITGI Build] Android Result={summary.result} | Errors={summary.totalErrors} | Warnings={summary.totalWarnings} | " +
                $"Size={summary.totalSize / (1024f * 1024f):F2} MB | Time={summary.totalTime.TotalSeconds:F1}s | Output={summary.outputPath}");

            if (summary.result != BuildResult.Succeeded || summary.totalErrors > 0)
            {
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
                throw new Exception($"[ITGI Build] Android APK build failed: {summary.result} ({summary.totalErrors} errors)");
            }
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

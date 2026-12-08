using UnityEngine;
using UnityEngine.SceneManagement;

namespace ITGI.Core
{
    /// <summary>
    /// Automatically applies mobile-only runtime performance optimizations (60 FPS cap unlock,
    /// 40Hz physics, reduced solver iterations, camera far-clip / HDR / MSAA limits, and
    /// screen sleep prevention) on Android/iOS without affecting Desktop/PC behavior.
    /// </summary>
    public static class MobilePerformanceOptimizer
    {
        public const int MobileTargetFrameRate = 60;
        public const float MobileFixedDeltaTime = 0.025f;
        public const int MobileSolverIterations = 5;
        public const float MobileMaxFarClipPlane = 260f;

        private static bool initialized;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InitializeOnMobile()
        {
            if (!Application.isMobilePlatform)
            {
                return;
            }

            ApplyMobileRuntimeSettings();
            ApplyToActiveCameras();

            if (!initialized)
            {
                initialized = true;
                SceneManager.sceneLoaded += OnSceneLoaded;
            }
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!Application.isMobilePlatform)
            {
                return;
            }

            ApplyMobileRuntimeSettings();
            ApplyToActiveCameras();
        }

        public static void ApplyMobileRuntimeSettings()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = MobileTargetFrameRate;
            Time.fixedDeltaTime = MobileFixedDeltaTime;
            Physics.defaultSolverIterations = MobileSolverIterations;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        public static void ApplyToActiveCameras()
        {
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                ApplyToCamera(mainCam);
            }

            Camera[] allCameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < allCameras.Length; i++)
            {
                ApplyToCamera(allCameras[i]);
            }
        }

        public static void ApplyToCamera(Camera cam)
        {
            if (cam == null)
            {
                return;
            }

            if (cam.farClipPlane > MobileMaxFarClipPlane)
            {
                cam.farClipPlane = MobileMaxFarClipPlane;
            }

            cam.allowHDR = false;
            cam.allowMSAA = false;
        }
    }
}

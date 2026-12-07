using UnityEngine;

namespace ITGI.Core
{
    public enum MobileControlsDisplayMode
    {
        Auto = 0,
        ForceOn = 1,
        ForceOff = 2
    }

    /// <summary>
    /// Assembly-neutral bridge in ITGI.Core linking Mobile Touch UI controls (ITGI.UI)
    /// to gameplay, build, camera, and simulation controllers without circular asmdef references.
    /// </summary>
    public static class MobileInputBridge
    {
        public const string DisplayModePrefKey = "ITGI_MobileControlsMode";

        private static bool displayModeLoaded;
        private static MobileControlsDisplayMode cachedDisplayMode = MobileControlsDisplayMode.Auto;
        private static bool? activeOverride;
        private static bool? autoDetectOverrideForTests;

        private static Vector2 moveAxis;
        private static Vector2 pendingLookDelta;
        private static bool jumpPressed;
        private static float throttleAxis;
        private static float steerAxis;
        private static bool brakePressed;
        private static bool hornPressed;
        private static bool lightsPressed;
        private static float action1Axis;
        private static float action2Axis;
        private static float winchAxis;
        private static bool rotateYawHeld;
        private static bool rotatePitchHeld;
        private static bool freeRotateHeld;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSubsystemRegistration()
        {
            displayModeLoaded = false;
            cachedDisplayMode = MobileControlsDisplayMode.Auto;
            activeOverride = null;
            autoDetectOverrideForTests = null;
            ResetAllInputs();
        }

        public static MobileControlsDisplayMode DisplayMode
        {
            get
            {
                EnsureDisplayModeLoaded();
                return cachedDisplayMode;
            }
            set
            {
                SetDisplayMode(value, persist: true);
            }
        }

        public static bool IsMobileControlsActive
        {
            get
            {
                if (activeOverride.HasValue)
                {
                    return activeOverride.Value;
                }

                return EvaluateShouldShowControls();
            }
            set
            {
                bool previous = IsMobileControlsActive;
                activeOverride = value;
                if (!value)
                {
                    ResetAllInputs();
                }

                if (previous != value)
                {
                    EventBus.Publish(new MobileControlsModeChangedEvent(DisplayMode, value));
                }
            }
        }

        public static Vector2 MoveAxis
        {
            get => moveAxis;
            set => moveAxis = Vector2.ClampMagnitude(value, 1f);
        }

        public static Vector2 PeekLookDelta => pendingLookDelta;

        public static bool JumpPressed
        {
            get => jumpPressed;
            set => jumpPressed = value;
        }

        public static float ThrottleAxis
        {
            get => throttleAxis;
            set => throttleAxis = Mathf.Clamp(value, -1f, 1f);
        }

        public static float SteerAxis
        {
            get => steerAxis;
            set => steerAxis = Mathf.Clamp(value, -1f, 1f);
        }

        public static bool BrakePressed
        {
            get => brakePressed;
            set => brakePressed = value;
        }

        public static bool HornPressed
        {
            get => hornPressed;
            set => hornPressed = value;
        }

        public static bool LightsPressed
        {
            get => lightsPressed;
            set => lightsPressed = value;
        }

        public static float Action1Axis
        {
            get => action1Axis;
            set => action1Axis = Mathf.Clamp(value, -1f, 1f);
        }

        public static float Action2Axis
        {
            get => action2Axis;
            set => action2Axis = Mathf.Clamp(value, -1f, 1f);
        }

        public static float WinchAxis
        {
            get => winchAxis;
            set => winchAxis = Mathf.Clamp(value, -1f, 1f);
        }

        public static bool RotateYawHeld
        {
            get => rotateYawHeld;
            set => rotateYawHeld = value;
        }

        public static bool RotatePitchHeld
        {
            get => rotatePitchHeld;
            set => rotatePitchHeld = value;
        }

        public static bool FreeRotateHeld
        {
            get => freeRotateHeld;
            set => freeRotateHeld = value;
        }

        public static bool EvaluateShouldShowControls()
        {
            switch (DisplayMode)
            {
                case MobileControlsDisplayMode.ForceOn:
                    return true;
                case MobileControlsDisplayMode.ForceOff:
                    return false;
                case MobileControlsDisplayMode.Auto:
                default:
                    return DetectAutoMobilePlatform();
            }
        }

        public static bool DetectAutoMobilePlatform()
        {
            if (autoDetectOverrideForTests.HasValue)
            {
                return autoDetectOverrideForTests.Value;
            }

            return Application.isMobilePlatform || SystemInfo.deviceType == DeviceType.Handheld;
        }

        public static void SetDisplayMode(MobileControlsDisplayMode mode, bool persist = true)
        {
            EnsureDisplayModeLoaded();
            int clamped = Mathf.Clamp((int)mode, 0, 2);
            MobileControlsDisplayMode normalized = (MobileControlsDisplayMode)clamped;

            cachedDisplayMode = normalized;
            activeOverride = null;

            if (persist)
            {
                PlayerPrefs.SetInt(DisplayModePrefKey, clamped);
                PlayerPrefs.Save();
            }

            bool active = EvaluateShouldShowControls();
            if (!active)
            {
                ResetAllInputs();
            }

            EventBus.Publish(new MobileControlsModeChangedEvent(normalized, active));
        }

        public static MobileControlsDisplayMode CycleDisplayMode()
        {
            MobileControlsDisplayMode next;
            switch (DisplayMode)
            {
                case MobileControlsDisplayMode.Auto:
                    next = MobileControlsDisplayMode.ForceOn;
                    break;
                case MobileControlsDisplayMode.ForceOn:
                    next = MobileControlsDisplayMode.ForceOff;
                    break;
                default:
                    next = MobileControlsDisplayMode.Auto;
                    break;
            }

            SetDisplayMode(next, persist: true);
            return next;
        }

        public static string GetDisplayModeLabelThai(MobileControlsDisplayMode mode)
        {
            switch (mode)
            {
                case MobileControlsDisplayMode.ForceOn:
                    return "เปิด";
                case MobileControlsDisplayMode.ForceOff:
                    return "ปิด";
                case MobileControlsDisplayMode.Auto:
                default:
                    return "อัตโนมัติ";
            }
        }

        public static void ReloadDisplayModeFromPrefs()
        {
            displayModeLoaded = false;
            activeOverride = null;
            EnsureDisplayModeLoaded();
        }

        public static void ClearActiveOverride()
        {
            activeOverride = null;
        }

        public static void SetAutoDetectOverrideForTests(bool? simulatedTouchDevice)
        {
            autoDetectOverrideForTests = simulatedTouchDevice;
        }

        public static void AddLookDelta(Vector2 delta)
        {
            if (delta.sqrMagnitude > 0f)
            {
                pendingLookDelta += delta;
            }
        }

        public static Vector2 ConsumeLookDelta()
        {
            Vector2 result = pendingLookDelta;
            pendingLookDelta = Vector2.zero;
            return result;
        }

        public static void TriggerJump()
        {
            jumpPressed = true;
        }

        public static bool ConsumeJumpPressed()
        {
            if (!jumpPressed)
            {
                return false;
            }

            jumpPressed = false;
            return true;
        }

        public static void ResetAllInputs()
        {
            moveAxis = Vector2.zero;
            pendingLookDelta = Vector2.zero;
            jumpPressed = false;
            throttleAxis = 0f;
            steerAxis = 0f;
            brakePressed = false;
            hornPressed = false;
            lightsPressed = false;
            action1Axis = 0f;
            action2Axis = 0f;
            winchAxis = 0f;
            rotateYawHeld = false;
            rotatePitchHeld = false;
            freeRotateHeld = false;
        }

        private static void EnsureDisplayModeLoaded()
        {
            if (displayModeLoaded)
            {
                return;
            }

            int saved = PlayerPrefs.GetInt(DisplayModePrefKey, (int)MobileControlsDisplayMode.Auto);
            if (saved < 0 || saved > 2)
            {
                saved = (int)MobileControlsDisplayMode.Auto;
            }

            cachedDisplayMode = (MobileControlsDisplayMode)saved;
            displayModeLoaded = true;
        }
    }
}

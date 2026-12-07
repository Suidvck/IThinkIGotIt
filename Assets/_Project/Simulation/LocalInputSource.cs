using System.Collections.Generic;
using ITGI.Core;
using ITGI.Core.Interfaces;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ITGI.Simulation
{
    /// <summary>
    /// Local player implementation of IInputSource backed by the New Input System.
    /// Decoupled from SeatController so Phase 2 Co-op can plug in networked input sources seamlessly.
    /// Also supports programmatic override values for deterministic automated tests.
    /// </summary>
    public class LocalInputSource : MonoBehaviour, IInputSource
    {
        [SerializeField] private bool inputEnabled = true;

        private readonly Dictionary<string, float> simulatedAxes = new Dictionary<string, float>();
        private readonly Dictionary<string, bool> simulatedButtons = new Dictionary<string, bool>();

        public bool InputEnabled
        {
            get => inputEnabled;
            set => inputEnabled = value;
        }

        public void SetSimulatedAxis(string bindingName, float value)
        {
            if (!string.IsNullOrWhiteSpace(bindingName))
            {
                simulatedAxes[bindingName] = Mathf.Clamp(value, -1f, 1f);
            }
        }

        public void SetSimulatedButton(string bindingName, bool pressed)
        {
            if (!string.IsNullOrWhiteSpace(bindingName))
            {
                simulatedButtons[bindingName] = pressed;
            }
        }

        public void ClearSimulatedInputs()
        {
            simulatedAxes.Clear();
            simulatedButtons.Clear();
        }

        public float GetAxis(string bindingName)
        {
            if (string.IsNullOrWhiteSpace(bindingName))
            {
                return 0f;
            }

            if (simulatedAxes.TryGetValue(bindingName, out float simVal))
            {
                return simVal;
            }

            if (simulatedButtons.TryGetValue(bindingName, out bool simBtn))
            {
                return simBtn ? 1f : 0f;
            }

            if (!inputEnabled)
            {
                return 0f;
            }

            float kbVal = ReadKeyboardAxis(bindingName);
            float mobileVal = MobileInputBridge.IsMobileControlsActive ? ReadMobileAxis(bindingName) : 0f;
            return Mathf.Clamp(kbVal + mobileVal, -1f, 1f);
        }

        private static float ReadKeyboardAxis(string bindingName)
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return 0f;
            }

            switch (bindingName)
            {
                case InputBindings.Throttle:
                    return (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);

                case InputBindings.Steer:
                    return (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);

                case InputBindings.Brake:
                    return kb.spaceKey.isPressed ? 1f : 0f;

                case InputBindings.Action1:
                    return (kb.eKey.isPressed ? 1f : 0f) - (kb.qKey.isPressed ? 1f : 0f);

                case InputBindings.Action2:
                    return (kb.rKey.isPressed ? 1f : 0f) - (kb.tKey.isPressed ? 1f : 0f);

                case InputBindings.Winch:
                    return ((kb.zKey.isPressed || kb.upArrowKey.isPressed) ? 1f : 0f)
                         - ((kb.xKey.isPressed || kb.downArrowKey.isPressed) ? 1f : 0f);

                case InputBindings.Horn:
                    return kb.hKey.isPressed ? 1f : 0f;

                case InputBindings.Lights:
                    return kb.lKey.isPressed ? 1f : 0f;

                case InputBindings.Toggle:
                    return kb.gKey.isPressed ? 1f : 0f;

                default:
                    return 0f;
            }
        }

        private static float ReadMobileAxis(string bindingName)
        {
            switch (bindingName)
            {
                case InputBindings.Throttle:
                    return MobileInputBridge.ThrottleAxis;

                case InputBindings.Steer:
                    return MobileInputBridge.SteerAxis;

                case InputBindings.Brake:
                    return MobileInputBridge.BrakePressed ? 1f : 0f;

                case InputBindings.Action1:
                    return MobileInputBridge.Action1Axis;

                case InputBindings.Action2:
                    return MobileInputBridge.Action2Axis;

                case InputBindings.Winch:
                    return MobileInputBridge.WinchAxis;

                case InputBindings.Horn:
                    return MobileInputBridge.HornPressed ? 1f : 0f;

                case InputBindings.Lights:
                    return MobileInputBridge.LightsPressed ? 1f : 0f;

                default:
                    return 0f;
            }
        }

        public bool GetButton(string bindingName)
        {
            if (string.IsNullOrWhiteSpace(bindingName))
            {
                return false;
            }

            if (simulatedButtons.TryGetValue(bindingName, out bool simBtn))
            {
                return simBtn;
            }

            return Mathf.Abs(GetAxis(bindingName)) > 0.5f;
        }
    }
}

using ITGI.Core;
using UnityEngine;

namespace ITGI.Simulation.Actuators
{
    /// <summary>
    /// Workshop lamp: toggles a warm Point Light on/off every time the wired control switch is pressed.
    /// </summary>
    public class LampActuator : ActuatorBase
    {
        [Header("Lamp Light")]
        [SerializeField] private Light lampLight;
        [SerializeField] private Renderer bulbRenderer;
        [SerializeField] private Color bulbOnColor = new Color(1f, 0.94f, 0.72f, 1f);
        [SerializeField] private Color bulbOffColor = new Color(0.42f, 0.42f, 0.40f, 1f);

        private bool isLightOn;
        private bool wasPressed;
        private int toggleCount;

        public bool IsLightOn => isLightOn;
        public int ToggleCount => toggleCount;
        public Light LampLight => lampLight;

        public void Configure(Light lightRef, Renderer bulbRef)
        {
            lampLight = lightRef;
            bulbRenderer = bulbRef;
            ApplyState();
        }

        public override void OnSimulationStart(float totalContraptionMass)
        {
            base.OnSimulationStart(totalContraptionMass);
            wasPressed = false;
        }

        public override void OnSimulationStop()
        {
            base.OnSimulationStop();
            SetLight(false);
        }

        public override void Activate(float value)
        {
            base.Activate(value);
            HandlePress(Mathf.Abs(value) > 0.5f);
        }

        public override void ActivateChannel(string bindingName, float value)
        {
            LastCommandValue = value;
            HandlePress(Mathf.Abs(value) > 0.5f);
        }

        public override void ResetActuator()
        {
            base.ResetActuator();
            wasPressed = false;
        }

        public void SetLight(bool on)
        {
            if (isLightOn != on)
            {
                toggleCount++;
            }

            isLightOn = on;
            ApplyState();
        }

        private void HandlePress(bool pressed)
        {
            if (pressed && !wasPressed)
            {
                SetLight(!isLightOn);
            }

            wasPressed = pressed;
        }

        private void ApplyState()
        {
            if (lampLight != null)
            {
                lampLight.enabled = isLightOn;
                lampLight.intensity = isLightOn ? 2.6f : 0f;
            }

            if (bulbRenderer != null && Application.isPlaying)
            {
                Material mat = bulbRenderer.material;
                if (mat != null && mat.HasProperty("_BaseColor"))
                {
                    mat.SetColor("_BaseColor", isLightOn ? bulbOnColor : bulbOffColor);
                }
                else if (mat != null && mat.HasProperty("_Color"))
                {
                    mat.SetColor("_Color", isLightOn ? bulbOnColor : bulbOffColor);
                }
            }
        }
    }
}

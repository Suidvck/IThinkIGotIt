using ITGI.Core;
using UnityEngine;

namespace ITGI.Simulation.Actuators
{
    /// <summary>
    /// Utility actuator controlling a functional vehicle headlight beam and air-horn SFX.
    /// </summary>
    public class HornLightActuator : ActuatorBase
    {
        [Header("Headlight & Horn")]
        [SerializeField] private Light headlight;
        [SerializeField] private AudioSource hornAudio;
        [SerializeField] private AudioClip hornClip;

        private bool isHeadlightOn;
        private bool wasHornPressed;
        private bool wasLightPressed;
        private int hornTriggerCount;

        public bool IsHeadlightOn => isHeadlightOn;
        public int HornTriggerCount => hornTriggerCount;

        private void Awake()
        {
            if (headlight == null)
            {
                headlight = GetComponentInChildren<Light>(true);
            }

            ApplyLightState();
        }

        public void Configure(Light spotLight, AudioSource audioSource, AudioClip clip)
        {
            headlight = spotLight;
            hornAudio = audioSource;
            hornClip = clip;
            isHeadlightOn = false;
            ApplyLightState();
        }

        public override void OnSimulationStart(float totalContraptionMass)
        {
            base.OnSimulationStart(totalContraptionMass);
            wasHornPressed = false;
            wasLightPressed = false;
        }

        public override void OnSimulationStop()
        {
            base.OnSimulationStop();
            isHeadlightOn = false;
            ApplyLightState();
        }

        public override void Activate(float value)
        {
            base.Activate(value);
            bool pressed = Mathf.Abs(value) > 0.5f;
            if (pressed && !wasHornPressed)
            {
                TriggerHorn();
                SetHeadlight(!isHeadlightOn);
            }
            wasHornPressed = pressed;
        }

        public override void ActivateChannel(string bindingName, float value)
        {
            LastCommandValue = value;
            bool pressed = Mathf.Abs(value) > 0.5f;

            if (bindingName == InputBindings.Lights || bindingName == InputBindings.Toggle)
            {
                if (pressed && !wasLightPressed)
                {
                    SetHeadlight(!isHeadlightOn);
                }
                wasLightPressed = pressed;
                return;
            }

            if (bindingName == InputBindings.Horn)
            {
                if (pressed && !wasHornPressed)
                {
                    TriggerHorn();
                }
                wasHornPressed = pressed;
                return;
            }

            Activate(value);
        }

        public void TriggerHorn()
        {
            hornTriggerCount++;
            if (hornAudio != null && hornClip != null)
            {
                hornAudio.PlayOneShot(hornClip, 0.85f);
            }
        }

        public void SetHeadlight(bool on)
        {
            isHeadlightOn = on;
            ApplyLightState();
        }

        public override void ResetActuator()
        {
            base.ResetActuator();
            wasHornPressed = false;
            wasLightPressed = false;
            isHeadlightOn = false;
            ApplyLightState();
        }

        private void ApplyLightState()
        {
            if (headlight != null)
            {
                headlight.enabled = isHeadlightOn;
            }
        }
    }
}

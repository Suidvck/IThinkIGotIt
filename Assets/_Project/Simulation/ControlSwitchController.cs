using System.Collections.Generic;
using ITGI.Core;
using ITGI.Core.Interfaces;
using ITGI.Simulation.Actuators;
using UnityEngine;

namespace ITGI.Simulation
{
    /// <summary>
    /// Toggleable Control Switch part. Can be toggled directly by player interaction (F) or driven
    /// via a wire from a Driver Seat, broadcasting 1.0 (ON) or 0.0 (OFF) to all downstream actuators.
    /// </summary>
    public class ControlSwitchController : ActuatorBase, IControlSource
    {
        private readonly struct WireEntry
        {
            public readonly IActuator Target;
            public readonly string BindingName;

            public WireEntry(IActuator target, string bindingName)
            {
                Target = target;
                BindingName = bindingName;
            }
        }

        [Header("Visual & Audio")]
        [SerializeField] private Transform leverPivot;
        [SerializeField] private AudioSource switchAudio;
        [SerializeField] private AudioClip switchClickClip;

        private readonly List<WireEntry> wiredActuators = new List<WireEntry>();
        private bool isSwitchedOn;
        private bool wasTriggeredByInput;

        public string ControlSourceId => ActuatorId;
        public int WireCount => wiredActuators.Count;
        public bool IsSwitchedOn => isSwitchedOn;

        public void Configure(Transform lever, AudioSource source, AudioClip clickClip)
        {
            leverPivot = lever;
            switchAudio = source;
            switchClickClip = clickClip;
            ApplyLeverVisual();
        }

        public void ClearWires()
        {
            wiredActuators.Clear();
        }

        public void AddWire(IActuator target, string bindingName)
        {
            if (target == null || ReferenceEquals(target, this))
            {
                return;
            }

            string normalized = string.IsNullOrWhiteSpace(bindingName) ? InputBindings.Toggle : bindingName;
            for (int i = 0; i < wiredActuators.Count; i++)
            {
                if (ReferenceEquals(wiredActuators[i].Target, target) && wiredActuators[i].BindingName == normalized)
                {
                    return;
                }
            }

            wiredActuators.Add(new WireEntry(target, normalized));
        }

        public void ToggleSwitch()
        {
            SetSwitchState(!isSwitchedOn);
        }

        public void SetSwitchState(bool on)
        {
            isSwitchedOn = on;
            ApplyLeverVisual();
            if (switchAudio != null && switchClickClip != null)
            {
                switchAudio.PlayOneShot(switchClickClip, 0.7f);
            }

            BroadcastSwitchState();
        }

        public override void OnSimulationStart(float totalContraptionMass)
        {
            base.OnSimulationStart(totalContraptionMass);
            isSwitchedOn = false;
            wasTriggeredByInput = false;
            ApplyLeverVisual();
        }

        public override void OnSimulationStop()
        {
            base.OnSimulationStop();
            isSwitchedOn = false;
            wasTriggeredByInput = false;
            ApplyLeverVisual();
        }

        public override void Activate(float value)
        {
            base.Activate(value);
            bool pressed = Mathf.Abs(value) > 0.5f;
            if (pressed && !wasTriggeredByInput)
            {
                ToggleSwitch();
            }
            wasTriggeredByInput = pressed;
        }

        private void FixedUpdate()
        {
            if (IsSimulating && isSwitchedOn)
            {
                BroadcastSwitchState();
            }
        }

        private void BroadcastSwitchState()
        {
            float output = isSwitchedOn ? 1f : 0f;
            for (int i = 0; i < wiredActuators.Count; i++)
            {
                WireEntry entry = wiredActuators[i];
                if (entry.Target == null)
                {
                    continue;
                }

                if (entry.Target is IChannelActuator channelActuator)
                {
                    channelActuator.ActivateChannel(entry.BindingName, output);
                }
                else
                {
                    entry.Target.Activate(output);
                }
            }
        }

        private void ApplyLeverVisual()
        {
            if (leverPivot != null)
            {
                leverPivot.localRotation = Quaternion.Euler(isSwitchedOn ? 35f : -35f, 0f, 0f);
            }
        }
    }
}

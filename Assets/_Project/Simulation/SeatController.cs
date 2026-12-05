using System.Collections.Generic;
using ITGI.Core;
using ITGI.Core.Interfaces;
using UnityEngine;

namespace ITGI.Simulation
{
    /// <summary>
    /// Driver Seat controller. Receives control values through any IInputSource (local or networked)
    /// and dispatches them to wired IActuator components during Simulate Mode.
    /// </summary>
    public class SeatController : MonoBehaviour, IControlSource
    {
        public readonly struct WireEntry
        {
            public readonly IActuator Target;
            public readonly string BindingName;

            public WireEntry(IActuator target, string bindingName)
            {
                Target = target;
                BindingName = bindingName;
            }
        }

        [SerializeField] private Transform driverEyeAnchor;

        private ContraptionPart cachedPart;
        private readonly List<WireEntry> wiredActuators = new List<WireEntry>();
        private IInputSource activeInputSource;

        public ContraptionPart OwnerPart => cachedPart != null ? cachedPart : (cachedPart = GetComponent<ContraptionPart>());
        public string ControlSourceId => OwnerPart != null && !string.IsNullOrEmpty(OwnerPart.InstanceId) ? OwnerPart.InstanceId : gameObject.name;
        public int WireCount => wiredActuators.Count;
        public IReadOnlyList<WireEntry> WiredActuators => wiredActuators;
        public bool IsOccupied { get; private set; }
        public IInputSource ActiveInputSource => activeInputSource;
        public Transform DriverEyeAnchor => driverEyeAnchor != null ? driverEyeAnchor : transform;

        public void ConfigureEyeAnchor(Transform anchor)
        {
            driverEyeAnchor = anchor;
        }

        public void ClearWires()
        {
            wiredActuators.Clear();
        }

        public void AddWire(IActuator target, string bindingName)
        {
            if (target == null)
            {
                return;
            }

            string normalized = string.IsNullOrWhiteSpace(bindingName) ? InputBindings.Throttle : bindingName;
            for (int i = 0; i < wiredActuators.Count; i++)
            {
                if (ReferenceEquals(wiredActuators[i].Target, target) && wiredActuators[i].BindingName == normalized)
                {
                    return;
                }
            }

            wiredActuators.Add(new WireEntry(target, normalized));
        }

        public bool EnterSeat(IInputSource inputSource)
        {
            if (inputSource == null)
            {
                return false;
            }

            activeInputSource = inputSource;
            IsOccupied = true;
            EventBus.Publish(new SeatOccupancyChangedEvent(true, ControlSourceId, transform));
            return true;
        }

        public void ExitSeat()
        {
            if (!IsOccupied && activeInputSource == null)
            {
                return;
            }

            ZeroAllActuators();
            IsOccupied = false;
            activeInputSource = null;
            EventBus.Publish(new SeatOccupancyChangedEvent(false, ControlSourceId, transform));
        }

        /// <summary>
        /// Reads active IInputSource bindings and pushes control signals to all wired actuators.
        /// Called automatically in FixedUpdate while occupied, and callable directly from unit tests.
        /// </summary>
        public void TickControl()
        {
            if (!IsOccupied || activeInputSource == null)
            {
                return;
            }

            for (int i = 0; i < wiredActuators.Count; i++)
            {
                WireEntry entry = wiredActuators[i];
                if (entry.Target == null)
                {
                    continue;
                }

                float value = activeInputSource.GetAxis(entry.BindingName);
                if (entry.Target is IChannelActuator channelActuator)
                {
                    channelActuator.ActivateChannel(entry.BindingName, value);
                }
                else
                {
                    entry.Target.Activate(value);
                }
            }
        }

        private void FixedUpdate()
        {
            TickControl();
        }

        private void ZeroAllActuators()
        {
            for (int i = 0; i < wiredActuators.Count; i++)
            {
                WireEntry entry = wiredActuators[i];
                if (entry.Target == null)
                {
                    continue;
                }

                if (entry.Target is IChannelActuator channelActuator)
                {
                    channelActuator.ActivateChannel(entry.BindingName, 0f);
                }
                else
                {
                    entry.Target.Activate(0f);
                }
            }
        }
    }
}

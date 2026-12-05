using ITGI.Core.Interfaces;
using UnityEngine;

namespace ITGI.Simulation.Actuators
{
    /// <summary>
    /// Shared lifecycle base for Milestone 2 contraption actuators implementing IActuator and IChannelActuator.
    /// </summary>
    public abstract class ActuatorBase : MonoBehaviour, IChannelActuator
    {
        private ContraptionPart cachedPart;

        public ContraptionPart OwnerPart => cachedPart != null ? cachedPart : (cachedPart = GetComponent<ContraptionPart>());
        public string ActuatorId => OwnerPart != null && !string.IsNullOrEmpty(OwnerPart.InstanceId) ? OwnerPart.InstanceId : gameObject.name;
        public bool IsSimulating { get; protected set; }
        public float LastCommandValue { get; protected set; }
        public float PerformanceMultiplier { get; set; } = 1f;
        public bool IsThermallyStalled { get; set; }
        public virtual float CurrentLoadFactor => Mathf.Clamp01(Mathf.Abs(LastCommandValue));
        protected float EffectiveOutputScale => IsThermallyStalled ? 0.15f : Mathf.Max(0.05f, PerformanceMultiplier);

        public virtual void OnSimulationStart(float totalContraptionMass)
        {
            IsSimulating = true;
            LastCommandValue = 0f;
            PerformanceMultiplier = 1f;
            IsThermallyStalled = false;
        }

        public virtual void OnSimulationStop()
        {
            IsSimulating = false;
            PerformanceMultiplier = 1f;
            IsThermallyStalled = false;
            ResetActuator();
        }

        public virtual void Activate(float value)
        {
            LastCommandValue = value;
        }

        public virtual void ActivateChannel(string bindingName, float value)
        {
            Activate(value);
        }

        public virtual void ResetActuator()
        {
            LastCommandValue = 0f;
        }
    }
}

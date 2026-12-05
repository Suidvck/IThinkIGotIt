using UnityEngine;

namespace ITGI.Simulation.Actuators
{
    /// <summary>
    /// Circular saw blade: spins the blade up to a high RPM when the control switch is engaged.
    /// </summary>
    public class SawActuator : ActuatorBase
    {
        [Header("Blade")]
        [SerializeField] private Transform blade;
        [SerializeField] private float maxRpm = 3200f;
        [SerializeField] private Vector3 spinAxis = Vector3.forward;
        [SerializeField] private float spinUpSpeed = 7f;

        private float currentThrottle;
        private float spinAngle;
        private float angleDegrees;

        public Transform Blade => blade;
        public float CurrentRpm => Mathf.Abs(currentThrottle) * maxRpm * EffectiveOutputScale;
        public bool IsSpinning => IsSimulating && CurrentRpm > 20f;
        public float BladeAngleDegrees => angleDegrees;

        public void Configure(Transform bladeRef, float rpm, Vector3? axis = null)
        {
            blade = bladeRef;
            maxRpm = Mathf.Max(100f, rpm);
            if (axis.HasValue) spinAxis = axis.Value;
        }

        public override void OnSimulationStart(float totalContraptionMass)
        {
            base.OnSimulationStart(totalContraptionMass);
            currentThrottle = 0f;
        }

        public override void OnSimulationStop()
        {
            base.OnSimulationStop();
            currentThrottle = 0f;
        }

        public override void Activate(float value)
        {
            base.Activate(value);
            currentThrottle = Mathf.Clamp01(value);
        }

        public override void ActivateChannel(string bindingName, float value)
        {
            base.ActivateChannel(bindingName, value);
            currentThrottle = Mathf.Clamp01(Mathf.Abs(value));
        }

        public override void ResetActuator()
        {
            base.ResetActuator();
            currentThrottle = 0f;
        }

        private void FixedUpdate()
        {
            if (!IsSimulating)
            {
                return;
            }

            currentThrottle = Mathf.MoveTowards(currentThrottle, Mathf.Clamp01(LastCommandValue), spinUpSpeed * Time.fixedDeltaTime);
            float delta = CurrentRpm * 6f * Time.fixedDeltaTime;
            spinAngle += delta;
            angleDegrees = Mathf.Repeat(spinAngle, 360f);

            if (blade != null)
            {
                blade.Rotate(spinAxis.normalized, delta, Space.Self);
            }
        }
    }
}

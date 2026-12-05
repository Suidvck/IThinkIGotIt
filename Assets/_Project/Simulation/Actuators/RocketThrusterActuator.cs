using UnityEngine;

namespace ITGI.Simulation.Actuators
{
    /// <summary>
    /// DIY rocket thruster: fires a hard thrust along the thruster's own +Y axis with a flame/spark
    /// VFX while the control switch is engaged.
    /// </summary>
    public class RocketThrusterActuator : ActuatorBase
    {
        [Header("Thrust")]
        [SerializeField] private float maxThrust = 2600f;
        [SerializeField] private Vector3 thrustAxis = Vector3.up;
        [SerializeField] private float rampSpeed = 5f;

        [Header("Flame VFX")]
        [SerializeField] private ParticleSystem flameVfx;
        [SerializeField] private Light thrustLight;

        private float currentThrottle;
        private float lastThrustMagnitude;
        private int fireCount;

        public float CurrentThrust => currentThrottle * maxThrust * EffectiveOutputScale;
        public float LastThrustMagnitude => lastThrustMagnitude;
        public bool IsFiring => IsSimulating && currentThrottle > 0.05f;
        public int FireCount => fireCount;
        public ParticleSystem FlameVfx => flameVfx;
        public Light ThrustLight => thrustLight;

        public void Configure(float thrust, ParticleSystem flame, Light glowLight, Vector3? axis = null)
        {
            if (axis.HasValue) thrustAxis = axis.Value;
            maxThrust = Mathf.Max(50f, thrust);
            flameVfx = flame;
            thrustLight = glowLight;
            ApplyVfxState(false);
        }

        public override void OnSimulationStart(float totalContraptionMass)
        {
            base.OnSimulationStart(totalContraptionMass);
            currentThrottle = 0f;
            lastThrustMagnitude = 0f;
            ApplyVfxState(false);
        }

        public override void OnSimulationStop()
        {
            base.OnSimulationStop();
            currentThrottle = 0f;
            ApplyVfxState(false);
        }

        public override void Activate(float value)
        {
            base.Activate(value);
            float target = Mathf.Clamp01(value);
            if (target > 0.05f && currentThrottle <= 0.05f)
            {
                fireCount++;
            }
            currentThrottle = target;
        }

        public override void ActivateChannel(string bindingName, float value)
        {
            base.ActivateChannel(bindingName, value);
            Activate(Mathf.Abs(value));
        }

        public override void ResetActuator()
        {
            base.ResetActuator();
            currentThrottle = 0f;
            lastThrustMagnitude = 0f;
            ApplyVfxState(false);
        }

        private void FixedUpdate()
        {
            if (!IsSimulating)
            {
                return;
            }

            currentThrottle = Mathf.MoveTowards(currentThrottle, Mathf.Clamp01(LastCommandValue), rampSpeed * Time.fixedDeltaTime);

            Rigidbody rb = OwnerPart != null ? OwnerPart.Rigidbody : null;
            if (rb != null && !rb.isKinematic && currentThrottle > 0.01f)
            {
                Vector3 dir = transform.TransformDirection(thrustAxis.normalized);
                lastThrustMagnitude = maxThrust * currentThrottle * EffectiveOutputScale;
                rb.AddForce(dir * lastThrustMagnitude, ForceMode.Force);
            }
            else
            {
                lastThrustMagnitude = 0f;
            }

            ApplyVfxState(currentThrottle > 0.05f);
        }

        private void ApplyVfxState(bool firing)
        {
            if (flameVfx != null)
            {
                if (firing && !flameVfx.isPlaying) flameVfx.Play(true);
                else if (!firing && flameVfx.isPlaying) flameVfx.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            if (thrustLight != null)
            {
                thrustLight.enabled = firing;
                thrustLight.intensity = firing ? 3.2f : 0f;
            }
        }
    }
}

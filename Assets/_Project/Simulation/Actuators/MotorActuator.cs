using UnityEngine;

namespace ITGI.Simulation.Actuators
{
    public enum MotorKind
    {
        Electric = 0,
        Gas = 1
    }

    /// <summary>
    /// Power actuator supporting Electric Motor (instant response) and Gas Engine (higher torque, RPM ramp).
    /// Applies drive thrust/torque during Simulate Mode and modulates engine audio pitch.
    /// </summary>
    public class MotorActuator : ActuatorBase
    {
        [Header("Motor Profile")]
        [SerializeField] private MotorKind motorKind = MotorKind.Electric;
        [SerializeField] private float maxTorque = 360f;
        [SerializeField] private float maxDriveForce = 420f;
        [SerializeField] private float maxRpm = 1400f;
        [SerializeField] private float rampSpeed = 6f;
        [SerializeField] private Vector3 localDriveAxis = Vector3.forward;

        [Header("Audio")]
        [SerializeField] private AudioSource motorAudioSource;
        [SerializeField] private AudioClip motorClip;

        private float targetThrottle;
        private float currentThrottle;

        public MotorKind Kind => motorKind;
        public float CurrentThrottle => currentThrottle;
        public float CurrentRpm => Mathf.Abs(currentThrottle) * maxRpm * EffectiveOutputScale;
        public float CurrentTorqueOutput => currentThrottle * maxTorque * EffectiveOutputScale;
        public override float CurrentLoadFactor => Mathf.Clamp01(Mathf.Max(Mathf.Abs(currentThrottle), Mathf.Abs(targetThrottle)));

        public void Configure(
            MotorKind kind,
            float torque,
            float driveForce,
            float rpm,
            float ramp,
            AudioSource source,
            AudioClip clip)
        {
            motorKind = kind;
            maxTorque = Mathf.Max(10f, torque);
            maxDriveForce = Mathf.Max(0f, driveForce);
            maxRpm = Mathf.Max(100f, rpm);
            rampSpeed = Mathf.Max(0.5f, ramp);
            motorAudioSource = source;
            motorClip = clip;

            if (motorAudioSource != null)
            {
                motorAudioSource.clip = motorClip;
                motorAudioSource.loop = true;
                motorAudioSource.playOnAwake = false;
            }
        }

        public override void OnSimulationStart(float totalContraptionMass)
        {
            base.OnSimulationStart(totalContraptionMass);
            targetThrottle = 0f;
            currentThrottle = 0f;
        }

        public override void OnSimulationStop()
        {
            base.OnSimulationStop();
            StopAudio();
        }

        public override void Activate(float value)
        {
            base.Activate(value);
            targetThrottle = Mathf.Clamp(value, -1f, 1f);
        }

        public override void ResetActuator()
        {
            base.ResetActuator();
            targetThrottle = 0f;
            currentThrottle = 0f;
            StopAudio();
        }

        private void FixedUpdate()
        {
            if (!IsSimulating)
            {
                return;
            }

            currentThrottle = Mathf.MoveTowards(currentThrottle, targetThrottle, rampSpeed * Time.fixedDeltaTime);
            Rigidbody rb = OwnerPart != null ? OwnerPart.Rigidbody : null;
            if (rb != null && !rb.isKinematic && Mathf.Abs(currentThrottle) > 0.01f)
            {
                Vector3 worldDir = transform.TransformDirection(localDriveAxis.normalized);
                rb.AddForce(worldDir * (currentThrottle * maxDriveForce * EffectiveOutputScale), ForceMode.Force);
            }

            UpdateAudio();
        }

        private void UpdateAudio()
        {
            if (motorAudioSource == null || motorClip == null)
            {
                return;
            }

            float absThrottle = Mathf.Abs(currentThrottle);
            if (absThrottle > 0.05f)
            {
                if (!motorAudioSource.isPlaying)
                {
                    motorAudioSource.clip = motorClip;
                    motorAudioSource.Play();
                }

                motorAudioSource.pitch = Mathf.Lerp(0.8f, motorKind == MotorKind.Gas ? 1.85f : 1.55f, absThrottle);
                motorAudioSource.volume = Mathf.Lerp(0.18f, 0.55f, absThrottle);
            }
            else if (motorAudioSource.isPlaying)
            {
                motorAudioSource.Stop();
            }
        }

        private void StopAudio()
        {
            if (motorAudioSource != null && motorAudioSource.isPlaying)
            {
                motorAudioSource.Stop();
            }
        }
    }
}

using UnityEngine;

namespace ITGI.Simulation.Actuators
{
    /// <summary>
    /// Linear hydraulic/pneumatic piston actuator driven via ConfigurableJoint yDrive and targetPosition.
    /// </summary>
    public class PistonActuator : ActuatorBase
    {
        [Header("Piston Settings")]
        [SerializeField] private float maxExtension = 1.2f;
        [SerializeField] private float extendSpeed = 1.8f;
        [SerializeField] private float driveSpring = 4000f;
        [SerializeField] private float driveDamper = 250f;
        [SerializeField] private float driveMaxForce = 8000f;

        [Header("Visual & Audio")]
        [SerializeField] private Transform pistonRodVisual;
        [SerializeField] private AudioSource pistonAudio;
        [SerializeField] private AudioClip pistonClip;

        private ConfigurableJoint boundJoint;
        private Vector3 rodRestLocalPos;
        private bool hasSavedRestPos;
        private float commandInput;
        private float currentExtension;
        private float sfxCooldown;

        public float MaxExtension => maxExtension;
        public float CurrentExtension => currentExtension;
        public ConfigurableJoint BoundJoint => boundJoint;
        public override float CurrentLoadFactor => Mathf.Clamp01(Mathf.Abs(commandInput));

        private void Awake()
        {
            CacheRestPosition();
        }

        public void Configure(
            Transform rodVisual,
            float extension,
            float speed,
            AudioSource source,
            AudioClip clip)
        {
            pistonRodVisual = rodVisual;
            maxExtension = Mathf.Max(0.1f, extension);
            extendSpeed = Mathf.Max(0.1f, speed);
            pistonAudio = source;
            pistonClip = clip;
            hasSavedRestPos = false;
            CacheRestPosition();
        }

        public void BindJoint(ConfigurableJoint joint)
        {
            boundJoint = joint;
            if (boundJoint == null)
            {
                return;
            }

            boundJoint.xMotion = ConfigurableJointMotion.Locked;
            boundJoint.yMotion = ConfigurableJointMotion.Limited;
            boundJoint.zMotion = ConfigurableJointMotion.Locked;
            boundJoint.angularXMotion = ConfigurableJointMotion.Locked;
            boundJoint.angularYMotion = ConfigurableJointMotion.Locked;
            boundJoint.angularZMotion = ConfigurableJointMotion.Locked;

            SoftJointLimit limit = boundJoint.linearLimit;
            limit.limit = maxExtension;
            boundJoint.linearLimit = limit;

            JointDrive yDrive = new JointDrive
            {
                positionSpring = driveSpring,
                positionDamper = driveDamper,
                maximumForce = driveMaxForce
            };
            boundJoint.yDrive = yDrive;
            boundJoint.targetPosition = Vector3.zero;
        }

        public override void OnSimulationStart(float totalContraptionMass)
        {
            base.OnSimulationStart(totalContraptionMass);
            CacheRestPosition();
            currentExtension = 0f;
            commandInput = 0f;
            sfxCooldown = 0f;
        }

        public override void OnSimulationStop()
        {
            base.OnSimulationStop();
            boundJoint = null;
            currentExtension = 0f;
            ApplyVisualOffset();
        }

        public override void Activate(float value)
        {
            base.Activate(value);
            commandInput = Mathf.Clamp(value, -1f, 1f);
        }

        public void StepPiston(float deltaTime)
        {
            if (Mathf.Abs(commandInput) <= 0.01f)
            {
                return;
            }

            float prev = currentExtension;
            currentExtension = Mathf.Clamp(currentExtension + commandInput * extendSpeed * EffectiveOutputScale * deltaTime, 0f, maxExtension);

            if (boundJoint != null)
            {
                boundJoint.targetPosition = new Vector3(0f, -currentExtension, 0f);
                OwnerPart?.Rigidbody?.WakeUp();
                boundJoint.connectedBody?.WakeUp();
            }

            ApplyVisualOffset();

            if (Mathf.Abs(currentExtension - prev) > 0.0005f && sfxCooldown <= 0f)
            {
                if (pistonAudio != null && pistonClip != null)
                {
                    pistonAudio.PlayOneShot(pistonClip, 0.5f);
                }
                sfxCooldown = 0.25f;
            }
        }

        public override void ResetActuator()
        {
            base.ResetActuator();
            commandInput = 0f;
            currentExtension = 0f;
            if (boundJoint != null)
            {
                boundJoint.targetPosition = Vector3.zero;
            }
            ApplyVisualOffset();
        }

        private void FixedUpdate()
        {
            if (!IsSimulating)
            {
                return;
            }

            if (sfxCooldown > 0f)
            {
                sfxCooldown -= Time.fixedDeltaTime;
            }

            StepPiston(Time.fixedDeltaTime);
        }

        private void CacheRestPosition()
        {
            if (!hasSavedRestPos && pistonRodVisual != null)
            {
                rodRestLocalPos = pistonRodVisual.localPosition;
                hasSavedRestPos = true;
            }
        }

        private void ApplyVisualOffset()
        {
            if (pistonRodVisual != null && hasSavedRestPos)
            {
                pistonRodVisual.localPosition = rodRestLocalPos + Vector3.up * currentExtension;
            }
        }
    }
}

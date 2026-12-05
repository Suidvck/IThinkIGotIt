using UnityEngine;

namespace ITGI.Simulation.Actuators
{
    /// <summary>
    /// Powered HingeJoint actuator (and optional free-spinning Bearing mode).
    /// </summary>
    public class HingeActuator : ActuatorBase
    {
        [Header("Hinge Settings")]
        [SerializeField] private bool isFreeBearing = false;
        [SerializeField] private float maxMotorVelocity = 180f;
        [SerializeField] private float motorForce = 1200f;
        [SerializeField] private bool useLimits = false;
        [SerializeField] private float minAngleLimit = -90f;
        [SerializeField] private float maxAngleLimit = 90f;

        private HingeJoint boundJoint;
        private float currentInput;

        public bool IsFreeBearing => isFreeBearing;
        public HingeJoint BoundJoint => boundJoint;
        public float CurrentTargetVelocity => currentInput * maxMotorVelocity * EffectiveOutputScale;
        public override float CurrentLoadFactor => Mathf.Clamp01(Mathf.Abs(currentInput));

        public void Configure(
            bool freeBearing,
            float motorVelocity = 180f,
            float force = 1200f,
            bool enableLimits = false,
            float minLimit = -90f,
            float maxLimit = 90f)
        {
            isFreeBearing = freeBearing;
            maxMotorVelocity = Mathf.Max(10f, motorVelocity);
            motorForce = Mathf.Max(10f, force);
            useLimits = !freeBearing && enableLimits;
            minAngleLimit = minLimit;
            maxAngleLimit = maxLimit;
        }

        public void BindJoint(HingeJoint joint)
        {
            boundJoint = joint;
            if (boundJoint == null)
            {
                return;
            }

            boundJoint.useLimits = useLimits;
            if (useLimits)
            {
                JointLimits limits = boundJoint.limits;
                limits.min = minAngleLimit;
                limits.max = maxAngleLimit;
                boundJoint.limits = limits;
            }

            boundJoint.useMotor = false;
        }

        public override void OnSimulationStart(float totalContraptionMass)
        {
            base.OnSimulationStart(totalContraptionMass);
            currentInput = 0f;
        }

        public override void OnSimulationStop()
        {
            base.OnSimulationStop();
            boundJoint = null;
        }

        public override void Activate(float value)
        {
            base.Activate(value);
            currentInput = Mathf.Clamp(value, -1f, 1f);
            ApplyMotor();
        }

        public override void ResetActuator()
        {
            base.ResetActuator();
            currentInput = 0f;
            if (boundJoint != null)
            {
                boundJoint.useMotor = false;
            }
        }

        private void ApplyMotor()
        {
            if (boundJoint == null)
            {
                return;
            }

            bool active = Mathf.Abs(currentInput) > 0.01f;
            if (isFreeBearing && !active)
            {
                boundJoint.useMotor = false;
                return;
            }

            boundJoint.useMotor = active;
            if (active)
            {
                JointMotor motor = new JointMotor
                {
                    targetVelocity = CurrentTargetVelocity,
                    force = motorForce * EffectiveOutputScale,
                    freeSpin = isFreeBearing
                };
                boundJoint.motor = motor;
                OwnerPart?.Rigidbody?.WakeUp();
                boundJoint.connectedBody?.WakeUp();
            }
        }
    }
}

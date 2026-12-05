using ITGI.Core;
using UnityEngine;

namespace ITGI.Simulation.Actuators
{
    /// <summary>
    /// WheelCollider-driven wheel actuator with synced visual mesh and mass-adaptive suspension tuning.
    /// Supports Throttle, Steer, and Brake bindings via IChannelActuator.
    /// </summary>
    public class WheelActuator : ActuatorBase
    {
        [Header("References")]
        [SerializeField] private WheelCollider wheelCollider;
        [SerializeField] private Transform visualWheelMesh;
        [SerializeField] private Collider buildProxyCollider;

        [Header("Drive Parameters")]
        [SerializeField] private float maxMotorTorque = 550f;
        [SerializeField] private float maxBrakeTorque = 900f;
        [SerializeField] private float maxSteerAngle = 32f;
        [SerializeField] private bool canSteer = true;
        [SerializeField] private float wheelRadius = 0.35f;
        [SerializeField] private float suspensionDistance = 0.22f;

        private float currentThrottle;
        private float currentSteer;
        private float currentBrake;
        private bool hasMisalignment;
        private float misalignmentSteerBias;
        private float misalignmentWobbleAmp;
        private float misalignmentDragTorque;
        private float misalignmentPhase;

        public WheelCollider WheelCollider => wheelCollider;
        public Transform VisualWheelMesh => visualWheelMesh;
        public float CurrentMotorTorque => currentThrottle * maxMotorTorque * EffectiveOutputScale;
        public float CurrentSteerAngle => (canSteer ? currentSteer * maxSteerAngle : 0f) + (hasMisalignment ? misalignmentSteerBias : 0f);
        public float CurrentBrakeTorque => currentBrake * maxBrakeTorque + (hasMisalignment ? misalignmentDragTorque : 0f);
        public float CurrentRpm => wheelCollider != null ? wheelCollider.rpm : 0f;
        public bool HasMisalignment => hasMisalignment;
        public float MisalignmentSteerBias => misalignmentSteerBias;
        public override float CurrentLoadFactor => Mathf.Clamp01(Mathf.Abs(currentThrottle));

        private void Awake()
        {
            if (wheelCollider == null)
            {
                wheelCollider = GetComponentInChildren<WheelCollider>(true);
            }

            ApplyBuildModeColliderState();
        }

        public void Configure(
            WheelCollider colliderRef,
            Transform visualMeshRef,
            Collider buildProxyRef,
            float motorTorque,
            float brakeTorque,
            float steerAngle,
            float radius,
            float suspension,
            bool allowSteer = true)
        {
            wheelCollider = colliderRef;
            visualWheelMesh = visualMeshRef;
            buildProxyCollider = buildProxyRef;
            maxMotorTorque = Mathf.Max(10f, motorTorque);
            maxBrakeTorque = Mathf.Max(10f, brakeTorque);
            maxSteerAngle = Mathf.Clamp(steerAngle, 0f, 60f);
            wheelRadius = Mathf.Max(0.1f, radius);
            suspensionDistance = Mathf.Max(0.05f, suspension);
            canSteer = allowSteer;

            if (wheelCollider != null)
            {
                wheelCollider.radius = wheelRadius;
                wheelCollider.suspensionDistance = suspensionDistance;
                wheelCollider.forceAppPointDistance = 0.05f;
                ApplyDefaultFriction();
            }

            ApplyBuildModeColliderState();
        }

        public void SetMisalignment(float steerBiasDeg, float wobbleAmplitudeDeg, float dragTorque, float phaseOffset = 0f)
        {
            hasMisalignment = true;
            misalignmentSteerBias = steerBiasDeg;
            misalignmentWobbleAmp = Mathf.Max(0f, wobbleAmplitudeDeg);
            misalignmentDragTorque = Mathf.Max(0f, dragTorque);
            misalignmentPhase = phaseOffset;
        }

        public void ClearMisalignment()
        {
            hasMisalignment = false;
            misalignmentSteerBias = 0f;
            misalignmentWobbleAmp = 0f;
            misalignmentDragTorque = 0f;
        }

        public override void OnSimulationStart(float totalContraptionMass)
        {
            base.OnSimulationStart(totalContraptionMass);
            currentThrottle = 0f;
            currentSteer = 0f;
            currentBrake = 0f;
            ClearMisalignment();

            if (buildProxyCollider != null)
            {
                buildProxyCollider.enabled = false;
            }

            if (wheelCollider != null)
            {
                wheelCollider.enabled = true;
                wheelCollider.radius = wheelRadius;
                wheelCollider.suspensionDistance = suspensionDistance;
                TuneSuspensionForMass(totalContraptionMass);
                ApplyStableSuspension(totalContraptionMass);
                ApplyDefaultFriction();
                wheelCollider.motorTorque = 0f;
                wheelCollider.steerAngle = 0f;
                wheelCollider.brakeTorque = 0f;
            }
        }

        public override void OnSimulationStop()
        {
            ClearMisalignment();
            base.OnSimulationStop();
            ApplyBuildModeColliderState();
            if (visualWheelMesh != null)
            {
                visualWheelMesh.localPosition = Vector3.zero;
                visualWheelMesh.localRotation = Quaternion.identity;
            }
        }

        public override void Activate(float value)
        {
            base.Activate(value);
            currentThrottle = Mathf.Clamp(value, -1f, 1f);
        }

        public override void ActivateChannel(string bindingName, float value)
        {
            LastCommandValue = value;
            switch (bindingName)
            {
                case InputBindings.Steer:
                    currentSteer = Mathf.Clamp(value, -1f, 1f);
                    break;
                case InputBindings.Brake:
                    currentBrake = Mathf.Clamp01(Mathf.Abs(value));
                    break;
                case InputBindings.Throttle:
                default:
                    currentThrottle = Mathf.Clamp(value, -1f, 1f);
                    break;
            }
        }

        public override void ResetActuator()
        {
            base.ResetActuator();
            currentThrottle = 0f;
            currentSteer = 0f;
            currentBrake = 0f;
            if (wheelCollider != null && wheelCollider.enabled)
            {
                wheelCollider.motorTorque = 0f;
                wheelCollider.steerAngle = 0f;
                wheelCollider.brakeTorque = 0f;
            }
        }

        private void FixedUpdate()
        {
            if (!IsSimulating || wheelCollider == null || !wheelCollider.enabled)
            {
                return;
            }

            wheelCollider.motorTorque = CurrentMotorTorque;
            float wobble = hasMisalignment
                ? Mathf.Sin(Time.time * 9f + misalignmentPhase) * misalignmentWobbleAmp
                : 0f;
            wheelCollider.steerAngle = CurrentSteerAngle + wobble;
            wheelCollider.brakeTorque = CurrentBrakeTorque;

            if (visualWheelMesh != null)
            {
                wheelCollider.GetWorldPose(out Vector3 worldPos, out Quaternion worldRot);
                visualWheelMesh.SetPositionAndRotation(worldPos, worldRot);
            }
        }

        private void ApplyBuildModeColliderState()
        {
            if (wheelCollider != null)
            {
                wheelCollider.enabled = false;
            }

            if (buildProxyCollider != null)
            {
                buildProxyCollider.enabled = true;
            }
        }

        private void TuneSuspensionForMass(float totalContraptionMass)
        {
            ApplyStableSuspension(totalContraptionMass);
        }

        /// <summary>
        /// Critically-damped-ish suspension setup: spring scales with contraption mass, damper is kept
        /// at ~0.32 x spring so the buggy settles instead of bouncing like a rubber ball, with the
        /// contact force applied just above the wheel centre (forceAppPointDistance) for a planted feel.
        /// </summary>
        private void ApplyStableSuspension(float totalContraptionMass)
        {
            if (wheelCollider == null)
            {
                return;
            }

            suspensionDistance = Mathf.Clamp(suspensionDistance, 0.25f, 0.32f);
            wheelCollider.suspensionDistance = suspensionDistance;
            wheelCollider.forceAppPointDistance = 0.05f;
            wheelCollider.wheelDampingRate = 0.35f;

            // Wheel parts are individual Rigidbodies, so the WheelCollider spring must stay in its
            // STABLE half: Unity computes force = spring * (targetPosition - compression), so with
            // targetPosition = 0.5 any weight-driven sag past the midpoint turns the spring into a
            // downward pull, the wheel gets dragged through the floor and the welded joints explode
            // (the car "bounces" itself into the air). Keeping the target high (0.85) plus mass-soft
            // springs + ~0.32 spring damper makes the buggy settle instead of hopping.
            float referenceMass = Mathf.Max(40f, totalContraptionMass);
            JointSpring spring = wheelCollider.suspensionSpring;
            spring.spring = Mathf.Clamp(referenceMass * 14f, 1200f, 6000f);
            spring.damper = spring.spring * 0.32f;
            spring.targetPosition = 0.85f;
            wheelCollider.suspensionSpring = spring;
        }

        private void ApplyDefaultFriction()
        {
            if (wheelCollider == null)
            {
                return;
            }

            WheelFrictionCurve fwd = wheelCollider.forwardFriction;
            fwd.stiffness = 1.4f;
            wheelCollider.forwardFriction = fwd;

            WheelFrictionCurve side = wheelCollider.sidewaysFriction;
            side.stiffness = 1.5f;
            wheelCollider.sidewaysFriction = side;
        }
    }
}

using UnityEngine;

namespace ITGI.Simulation.Actuators
{
    /// <summary>
    /// Giant workshop fan: spins the blade rotor and blows a cone of wind that physically pushes
    /// nearby rigidbodies (and the contraption it is welded to reacts with the same force).
    /// </summary>
    public class FanActuator : ActuatorBase
    {
        [Header("Rotor")]
        [SerializeField] private Transform rotor;
        [SerializeField] private float maxRpm = 900f;
        [SerializeField] private Vector3 rotorSpinAxis = Vector3.forward;
        [SerializeField] private Vector3 windAxis = Vector3.forward;

        [Header("Wind Push")]
        [SerializeField] private float windForce = 900f;
        [SerializeField] private float windRange = 6.0f;
        [SerializeField] private float windRadius = 2.2f;
        [SerializeField] private float windAngleCos = 0.55f;
        [SerializeField] private LayerMask windMask = ~0;

        private readonly Collider[] windBuffer = new Collider[24];
        private float currentThrottle;
        private float rotorAngle;
        private int windPushCount;
        private float lastWindForceMagnitude;

        public Transform Rotor => rotor;
        public float CurrentRpm => Mathf.Abs(currentThrottle) * maxRpm * EffectiveOutputScale;
        public bool IsBlowing => IsSimulating && currentThrottle > 0.05f;
        public int WindPushCount => windPushCount;
        public float LastWindForceMagnitude => lastWindForceMagnitude;

        public void Configure(Transform rotorRef, float rpm, float force, float range, float radius, Vector3? spinAxis = null, Vector3? blowAxis = null)
        {
            if (spinAxis.HasValue) rotorSpinAxis = spinAxis.Value;
            if (blowAxis.HasValue) windAxis = blowAxis.Value;
            rotor = rotorRef;
            maxRpm = Mathf.Max(60f, rpm);
            windForce = Mathf.Max(0f, force);
            windRange = Mathf.Max(0.5f, range);
            windRadius = Mathf.Max(0.2f, radius);
        }

        public override void OnSimulationStart(float totalContraptionMass)
        {
            base.OnSimulationStart(totalContraptionMass);
            currentThrottle = 0f;
            windPushCount = 0;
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

            float dt = Time.fixedDeltaTime;
            if (rotor != null)
            {
                rotorAngle += CurrentRpm * 6f * dt;
                rotor.Rotate(rotorSpinAxis.normalized, CurrentRpm * 6f * dt, Space.Self);
            }

            windPushCount = 0;
            lastWindForceMagnitude = 0f;
            if (currentThrottle <= 0.05f)
            {
                return;
            }

            Vector3 origin = transform.position;
            Vector3 forward = transform.TransformDirection(windAxis.normalized);

            int hits = Physics.OverlapSphereNonAlloc(
                origin + forward * (windRange * 0.45f),
                Mathf.Max(windRadius, windRange * 0.5f),
                windBuffer,
                windMask,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hits; i++)
            {
                Collider col = windBuffer[i];
                if (col == null || col is WheelCollider) continue;

                Rigidbody body = col.attachedRigidbody;
                if (body == null || body.isKinematic) continue;
                if (OwnerPart != null && body == OwnerPart.Rigidbody) continue;

                Vector3 toBody = body.worldCenterOfMass - origin;
                float distance = toBody.magnitude;
                if (distance > windRange || distance < 0.0001f) continue;
                if (Vector3.Dot(toBody / distance, forward) < windAngleCos) continue;

                float falloff = 1f - (distance / windRange);
                float magnitude = windForce * currentThrottle * falloff * EffectiveOutputScale;
                body.AddForce(forward * magnitude, ForceMode.Force);
                windPushCount++;
                lastWindForceMagnitude = Mathf.Max(lastWindForceMagnitude, magnitude);
            }
        }
    }
}

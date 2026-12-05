using UnityEngine;

namespace ITGI.Simulation.Actuators
{
    /// <summary>
    /// Rope/Cable tether and motorized Winch/Hook actuator backed by ConfigurableJoint linearLimit
    /// and a live LineRenderer cable visual.
    /// </summary>
    public class WinchActuator : ActuatorBase
    {
        [Header("Winch / Rope Settings")]
        [SerializeField] private bool isPassiveRope = false;
        [SerializeField] private float minCableLength = 0.4f;
        [SerializeField] private float maxCableLength = 10f;
        [SerializeField] private float defaultCableLength = 3.5f;
        [SerializeField] private float reelSpeed = 2.5f;

        [Header("Visual & Audio")]
        [SerializeField] private LineRenderer cableRenderer;
        [SerializeField] private AudioSource winchAudio;
        [SerializeField] private AudioClip winchClip;

        private ConfigurableJoint boundJoint;
        private Transform connectedAnchorTarget;
        private float currentCableLength;
        private float reelInput;
        private float sfxCooldown;

        public bool IsPassiveRope => isPassiveRope;
        public float CurrentCableLength => currentCableLength;
        public ConfigurableJoint BoundJoint => boundJoint;
        public override float CurrentLoadFactor => isPassiveRope ? 0f : Mathf.Clamp01(Mathf.Abs(reelInput));

        public void Configure(
            bool passiveRope,
            float minLen,
            float maxLen,
            float startLen,
            float speed,
            LineRenderer lineRenderer,
            AudioSource source,
            AudioClip clip)
        {
            isPassiveRope = passiveRope;
            minCableLength = Mathf.Max(0.15f, minLen);
            maxCableLength = Mathf.Max(minCableLength + 0.5f, maxLen);
            defaultCableLength = Mathf.Clamp(startLen, minCableLength, maxCableLength);
            reelSpeed = Mathf.Max(0.1f, speed);
            cableRenderer = lineRenderer;
            winchAudio = source;
            winchClip = clip;
            currentCableLength = defaultCableLength;

            if (cableRenderer != null)
            {
                cableRenderer.enabled = false;
            }
        }

        public void BindJoint(ConfigurableJoint joint, Transform targetTransform)
        {
            boundJoint = joint;
            connectedAnchorTarget = targetTransform;

            float measuredDist = targetTransform != null
                ? Vector3.Distance(transform.position, targetTransform.position)
                : defaultCableLength;

            currentCableLength = Mathf.Clamp(Mathf.Max(measuredDist, defaultCableLength), minCableLength, maxCableLength);

            if (boundJoint != null)
            {
                boundJoint.xMotion = ConfigurableJointMotion.Limited;
                boundJoint.yMotion = ConfigurableJointMotion.Limited;
                boundJoint.zMotion = ConfigurableJointMotion.Limited;
                boundJoint.angularXMotion = ConfigurableJointMotion.Free;
                boundJoint.angularYMotion = ConfigurableJointMotion.Free;
                boundJoint.angularZMotion = ConfigurableJointMotion.Free;

                SoftJointLimit limit = boundJoint.linearLimit;
                limit.limit = currentCableLength;
                boundJoint.linearLimit = limit;
            }

            UpdateCableVisual();
        }

        public override void OnSimulationStart(float totalContraptionMass)
        {
            base.OnSimulationStart(totalContraptionMass);
            reelInput = 0f;
            sfxCooldown = 0f;
            if (currentCableLength <= 0f)
            {
                currentCableLength = defaultCableLength;
            }
            UpdateCableVisual();
        }

        public override void OnSimulationStop()
        {
            base.OnSimulationStop();
            boundJoint = null;
            connectedAnchorTarget = null;
            if (cableRenderer != null)
            {
                cableRenderer.enabled = false;
            }
        }

        public override void Activate(float value)
        {
            base.Activate(value);
            if (isPassiveRope)
            {
                reelInput = 0f;
                return;
            }

            reelInput = Mathf.Clamp(value, -1f, 1f);
        }

        public void StepWinch(float deltaTime)
        {
            if (isPassiveRope || Mathf.Abs(reelInput) <= 0.01f)
            {
                return;
            }

            // Positive value reels cable IN (shortens limit); negative pays cable OUT.
            float prev = currentCableLength;
            currentCableLength = Mathf.Clamp(currentCableLength - reelInput * reelSpeed * EffectiveOutputScale * deltaTime, minCableLength, maxCableLength);

            if (boundJoint != null)
            {
                SoftJointLimit limit = boundJoint.linearLimit;
                limit.limit = currentCableLength;
                boundJoint.linearLimit = limit;
                OwnerPart?.Rigidbody?.WakeUp();
                boundJoint.connectedBody?.WakeUp();
            }

            if (Mathf.Abs(currentCableLength - prev) > 0.0005f && sfxCooldown <= 0f)
            {
                if (winchAudio != null && winchClip != null)
                {
                    winchAudio.PlayOneShot(winchClip, 0.5f);
                }
                sfxCooldown = 0.28f;
            }
        }

        public override void ResetActuator()
        {
            base.ResetActuator();
            reelInput = 0f;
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

            StepWinch(Time.fixedDeltaTime);
            UpdateCableVisual();
        }

        private void UpdateCableVisual()
        {
            if (cableRenderer == null)
            {
                return;
            }

            if (IsSimulating && connectedAnchorTarget != null)
            {
                cableRenderer.enabled = true;
                cableRenderer.positionCount = 2;
                cableRenderer.SetPosition(0, transform.position);
                cableRenderer.SetPosition(1, connectedAnchorTarget.position);
            }
            else
            {
                cableRenderer.enabled = false;
            }
        }
    }
}

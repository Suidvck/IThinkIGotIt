using System.Collections.Generic;
using ITGI.Core;
using ITGI.Data;
using ITGI.Simulation.Actuators;
using UnityEngine;

namespace ITGI.Simulation.Defects
{
    /// <summary>
    /// Runtime simulation monitor for Black Market Hidden Traits (4 Defects + 1 OverSpec).
    /// Drives observable smoke/sparks/audio/wobble cues and physics degradation during Simulate Mode.
    /// </summary>
    public class DefectMonitor : MonoBehaviour
    {
        public sealed class TrackedDefectState
        {
            public ContraptionPart Part;
            public HiddenTraitSO Trait;
            public ActuatorBase Actuator;
            public WheelActuator WheelActuator;
            public DefectCueController CueController;
            public readonly List<Joint> AttachedJoints = new List<Joint>();
            public readonly List<float> BaseBreakForces = new List<float>();

            public float Heat;
            public float Looseness;
            public bool IsOverheatedStall;
            public bool HasPublishedDiscoveryCue;
            public bool BoltsSheared;
            public int ImpactCount;
            public float AppliedPerformanceMultiplier = 1f;
            public float CuePulseTimer;
            public float MisalignmentDirection = 1f;
        }

        [Header("Catalog")]
        [SerializeField] private TraitCatalogSO traitCatalog;

        [Header("VFX Materials")]
        [SerializeField] private Material smokeParticleMaterial;
        [SerializeField] private Material sparkParticleMaterial;

        [Header("Defect Audio Clips")]
        [SerializeField] private AudioClip overheatHissSfx;
        [SerializeField] private AudioClip rattleLooseSfx;
        [SerializeField] private AudioClip sparkSnapSfx;

        [Header("Thresholds")]
        [SerializeField] private float brittleImpactCueThreshold = 4.5f;
        [SerializeField] private float brittleImpactSnapThreshold = 12.0f;

        private readonly Dictionary<string, TrackedDefectState> trackedByPartId = new Dictionary<string, TrackedDefectState>();
        private readonly List<TrackedDefectState> trackedList = new List<TrackedDefectState>();
        private bool isMonitoring;

        public TraitCatalogSO TraitCatalog => traitCatalog;
        public bool IsMonitoring => isMonitoring;
        public int TrackedPartCount => trackedList.Count;
        public IReadOnlyList<TrackedDefectState> TrackedStates => trackedList;

        public void ConfigureReferences(
            TraitCatalogSO catalog,
            Material smokeMat,
            Material sparkMat,
            AudioClip hissClip,
            AudioClip rattleClip,
            AudioClip snapClip)
        {
            traitCatalog = catalog;
            smokeParticleMaterial = smokeMat;
            sparkParticleMaterial = sparkMat;
            overheatHissSfx = hissClip;
            rattleLooseSfx = rattleClip;
            sparkSnapSfx = snapClip;
        }

        public TrackedDefectState GetState(string instanceId)
        {
            if (string.IsNullOrWhiteSpace(instanceId))
            {
                return null;
            }

            return trackedByPartId.TryGetValue(instanceId, out TrackedDefectState state) ? state : null;
        }

        /// <summary>
        /// Resolves HiddenTraitSO onto every ContraptionPart before JointFactory creates joints
        /// so Brittle / OverSpec breakForce multipliers apply immediately.
        /// </summary>
        public void ResolveTraitsForParts(IEnumerable<ContraptionPart> parts)
        {
            if (parts == null)
            {
                return;
            }

            foreach (ContraptionPart part in parts)
            {
                if (part == null)
                {
                    continue;
                }

                HiddenTraitSO resolved = traitCatalog != null && !string.IsNullOrWhiteSpace(part.HiddenTraitId)
                    ? traitCatalog.GetById(part.HiddenTraitId)
                    : null;
                part.SetResolvedTrait(resolved);
            }
        }

        public void BeginMonitoring(IReadOnlyList<ContraptionPart> activeParts, IReadOnlyList<Joint> activeJoints)
        {
            StopMonitoring();

            if (activeParts == null || activeParts.Count == 0)
            {
                isMonitoring = true;
                return;
            }

            for (int i = 0; i < activeParts.Count; i++)
            {
                ContraptionPart part = activeParts[i];
                if (part == null)
                {
                    continue;
                }

                HiddenTraitSO trait = part.ResolvedTrait;
                if (trait == null && traitCatalog != null && !string.IsNullOrWhiteSpace(part.HiddenTraitId))
                {
                    trait = traitCatalog.GetById(part.HiddenTraitId);
                    part.SetResolvedTrait(trait);
                }

                if (trait == null || trait.TraitType == HiddenTraitType.None)
                {
                    continue;
                }

                DefectCueController cue = part.GetComponent<DefectCueController>();
                if (cue == null)
                {
                    cue = part.gameObject.AddComponent<DefectCueController>();
                }
                cue.Initialize(smokeParticleMaterial, sparkParticleMaterial, overheatHissSfx, rattleLooseSfx, sparkSnapSfx);

                TrackedDefectState state = new TrackedDefectState
                {
                    Part = part,
                    Trait = trait,
                    Actuator = part.GetComponent<ActuatorBase>(),
                    WheelActuator = part.GetComponent<WheelActuator>(),
                    CueController = cue,
                    MisalignmentDirection = (Mathf.Abs(part.InstanceId.GetHashCode()) % 2 == 0) ? 1f : -1f
                };

                CollectConnectedJoints(part, activeJoints, state);
                part.ImpactOccurred += HandlePartImpact;

                ApplyInitialTraitEffects(state);

                trackedByPartId[part.InstanceId] = state;
                trackedList.Add(state);
            }

            isMonitoring = true;
        }

        public void StopMonitoring()
        {
            isMonitoring = false;
            for (int i = 0; i < trackedList.Count; i++)
            {
                TrackedDefectState state = trackedList[i];
                if (state.Part != null)
                {
                    state.Part.ImpactOccurred -= HandlePartImpact;
                }

                if (state.CueController != null)
                {
                    state.CueController.StopAndCleanup();
                    DestroyComponentSafe(state.CueController);
                }
            }

            trackedByPartId.Clear();
            trackedList.Clear();
        }

        private void FixedUpdate()
        {
            if (isMonitoring)
            {
                StepMonitoring(Time.fixedDeltaTime);
            }
        }

        public void StepMonitoring(float deltaTime)
        {
            if (!isMonitoring || deltaTime <= 0f)
            {
                return;
            }

            for (int i = 0; i < trackedList.Count; i++)
            {
                TrackedDefectState state = trackedList[i];
                if (state == null || state.Part == null || state.Trait == null)
                {
                    continue;
                }

                if (state.CuePulseTimer > 0f)
                {
                    state.CuePulseTimer -= deltaTime;
                }

                switch (state.Trait.TraitType)
                {
                    case HiddenTraitType.Overheat:
                        StepOverheat(state, deltaTime);
                        break;

                    case HiddenTraitType.LooseBolt:
                        StepLooseBolt(state, deltaTime);
                        break;

                    case HiddenTraitType.WheelMisalignment:
                        StepWheelMisalignment(state, deltaTime);
                        break;

                    case HiddenTraitType.OverSpec:
                        StepOverSpec(state, deltaTime);
                        break;

                    case HiddenTraitType.Brittle:
                        // Brittle triggers on collision impulses via ReportImpact + reduced Joint breakForce.
                        break;
                }
            }
        }

        public void ReportImpact(ContraptionPart part, float impulseMagnitude)
        {
            if (!isMonitoring || part == null)
            {
                return;
            }

            if (!trackedByPartId.TryGetValue(part.InstanceId, out TrackedDefectState state))
            {
                return;
            }

            if (state.Trait.TraitType == HiddenTraitType.Brittle)
            {
                HandleBrittleImpact(state, impulseMagnitude);
            }
            else if (state.Trait.TraitType == HiddenTraitType.LooseBolt && impulseMagnitude >= 3.5f)
            {
                state.Looseness = Mathf.Clamp01(state.Looseness + 0.22f);
                ApplyLooseBoltDegradation(state);
            }
        }

        private void HandlePartImpact(ContraptionPart part, float impulseMagnitude)
        {
            ReportImpact(part, impulseMagnitude);
        }

        private void ApplyInitialTraitEffects(TrackedDefectState state)
        {
            switch (state.Trait.TraitType)
            {
                case HiddenTraitType.OverSpec:
                    state.AppliedPerformanceMultiplier = state.Trait.TorqueMultiplier;
                    if (state.Actuator != null)
                    {
                        state.Actuator.PerformanceMultiplier = state.Trait.TorqueMultiplier;
                    }
                    break;

                case HiddenTraitType.WheelMisalignment:
                    float signedBias = state.Trait.MisalignmentSteerBias * state.MisalignmentDirection;
                    if (state.WheelActuator != null)
                    {
                        state.WheelActuator.SetMisalignment(
                            signedBias,
                            state.Trait.MisalignmentWobbleAmplitude,
                            state.Trait.MisalignmentDragTorque,
                            phaseOffset: Mathf.Abs(state.Part.InstanceId.GetHashCode() % 10));
                    }
                    break;

                case HiddenTraitType.Brittle:
                    // Ensure all attached joints reflect Brittle reduced breakForce even if created without ResolvedTrait.
                    for (int i = 0; i < state.AttachedJoints.Count; i++)
                    {
                        Joint j = state.AttachedJoints[i];
                        if (j != null)
                        {
                            float baseForce = state.Part.PartData != null ? state.Part.PartData.DefaultBreakForce : JointFactory.FallbackBreakForce;
                            float cappedForce = baseForce * state.Trait.BreakForceMultiplier;
                            if (j.breakForce > cappedForce)
                            {
                                j.breakForce = Mathf.Max(50f, cappedForce);
                                j.breakTorque = Mathf.Max(50f, j.breakTorque * state.Trait.BreakTorqueMultiplier);
                            }
                            state.BaseBreakForces[i] = j.breakForce;
                        }
                    }
                    break;
            }
        }

        private void StepOverheat(TrackedDefectState state, float dt)
        {
            float load = GetPartLoadFactor(state);

            if (load > 0.08f)
            {
                state.Heat = Mathf.Clamp01(state.Heat + load * state.Trait.HeatBuildupRate * dt);
            }
            else
            {
                state.Heat = Mathf.Clamp01(state.Heat - state.Trait.HeatCooldownRate * dt);
            }

            if (state.Heat >= state.Trait.CriticalThreshold)
            {
                if (!state.IsOverheatedStall)
                {
                    state.IsOverheatedStall = true;
                    PublishDefectCue(state, 1f, $"{GetPartName(state.Part)} OVERHEATED — torque stalled!");
                }
            }
            else if (state.IsOverheatedStall && state.Heat <= state.Trait.CueThreshold)
            {
                state.IsOverheatedStall = false;
            }

            if (state.Heat >= state.Trait.CueThreshold)
            {
                float heatNorm = Mathf.InverseLerp(state.Trait.CueThreshold, 1f, state.Heat);
                state.CueController?.SetSmokeIntensity(Mathf.Lerp(0.35f, 1f, heatNorm));

                float perfMult = state.IsOverheatedStall
                    ? 0.15f
                    : Mathf.Lerp(1f, 0.45f, heatNorm);

                state.AppliedPerformanceMultiplier = perfMult;
                if (state.Actuator != null)
                {
                    state.Actuator.PerformanceMultiplier = perfMult;
                    state.Actuator.IsThermallyStalled = state.IsOverheatedStall;
                }

                if (!state.HasPublishedDiscoveryCue)
                {
                    PublishDefectCue(state, heatNorm, $"{GetPartName(state.Part)} is smoking (Overheat defect)");
                }
            }
            else
            {
                state.CueController?.SetSmokeIntensity(0f);
                state.AppliedPerformanceMultiplier = 1f;
                if (state.Actuator != null)
                {
                    state.Actuator.PerformanceMultiplier = 1f;
                    state.Actuator.IsThermallyStalled = false;
                }
            }
        }

        private void StepLooseBolt(TrackedDefectState state, float dt)
        {
            if (state.BoltsSheared)
            {
                return;
            }

            float vibration = GetPartVibrationFactor(state);
            if (vibration <= 0.05f)
            {
                return;
            }

            state.Looseness = Mathf.Clamp01(state.Looseness + vibration * state.Trait.LoosenRate * dt);
            ApplyLooseBoltDegradation(state);
        }

        private void ApplyLooseBoltDegradation(TrackedDefectState state)
        {
            if (state.Looseness < state.Trait.CueThreshold)
            {
                return;
            }

            float severity = Mathf.InverseLerp(state.Trait.CueThreshold, 1f, state.Looseness);
            if (state.CuePulseTimer <= 0f)
            {
                state.CueController?.TriggerRattleCue(state.Part.Rigidbody, Mathf.Lerp(0.3f, 1f, severity));
                state.CueController?.EmitSparkBurst(6, playSnapSound: false);
                state.CuePulseTimer = Mathf.Lerp(0.95f, 0.35f, severity);
            }

            if (!state.HasPublishedDiscoveryCue)
            {
                PublishDefectCue(state, severity, $"{GetPartName(state.Part)} rattling (Loose Bolt defect)");
            }

            for (int i = 0; i < state.AttachedJoints.Count; i++)
            {
                Joint j = state.AttachedJoints[i];
                if (j != null)
                {
                    float degraded = Mathf.Max(40f, state.BaseBreakForces[i] * Mathf.Lerp(1f, 0.06f, state.Looseness));
                    j.breakForce = degraded;
                    j.breakTorque = degraded;
                }
            }

            if (state.Looseness >= state.Trait.CriticalThreshold && !state.BoltsSheared)
            {
                state.BoltsSheared = true;
                state.CueController?.EmitSparkBurst(18, playSnapSound: true, new Color(1f, 0.55f, 0.2f, 1f));
                ShearAttachedJoints(state, "Loose bolts sheared off!");
            }
        }

        private void HandleBrittleImpact(TrackedDefectState state, float impulseMagnitude)
        {
            if (impulseMagnitude < brittleImpactCueThreshold)
            {
                return;
            }

            state.ImpactCount++;
            float severity = Mathf.Clamp01(impulseMagnitude / brittleImpactSnapThreshold);
            state.CueController?.EmitSparkBurst(14, playSnapSound: true, new Color(1f, 0.65f, 0.25f, 1f));
            PublishDefectCue(state, severity, $"{GetPartName(state.Part)} cracked on impact (Brittle defect)");

            bool shouldSnapNow = impulseMagnitude >= brittleImpactSnapThreshold;
            for (int i = 0; i < state.AttachedJoints.Count; i++)
            {
                Joint j = state.AttachedJoints[i];
                if (j == null)
                {
                    continue;
                }

                j.breakForce = Mathf.Max(50f, j.breakForce * 0.45f);
                if (shouldSnapNow || j.breakForce <= 800f)
                {
                    DestroyComponentSafe(j);
                    state.AttachedJoints[i] = null;
                    EventBus.Publish(new JointBrokenEvent("brittle_snap", state.Part.InstanceId, string.Empty, impulseMagnitude));
                }
            }
        }

        private void StepWheelMisalignment(TrackedDefectState state, float dt)
        {
            Rigidbody rb = state.Part.Rigidbody;
            float speed = GetSpeed(rb);
            float load = GetPartLoadFactor(state);
            float activity = Mathf.Max(speed, load * 2f);

            if (activity < 0.3f)
            {
                return;
            }

            if (rb != null && !rb.isKinematic)
            {
                float yawPull = state.MisalignmentDirection * Mathf.Clamp(activity, 0.5f, 6f) * rb.mass * 0.45f;
                rb.AddTorque(Vector3.up * yawPull, ForceMode.Force);
            }

            if (state.CuePulseTimer <= 0f)
            {
                state.CueController?.TriggerRattleCue(rb, Mathf.Clamp01(activity * 0.25f));
                state.CuePulseTimer = 1.1f;
            }

            if (!state.HasPublishedDiscoveryCue)
            {
                PublishDefectCue(state, 0.6f, $"{GetPartName(state.Part)} pulling off-center (Wheel Misalignment)");
            }
        }

        private void StepOverSpec(TrackedDefectState state, float dt)
        {
            state.AppliedPerformanceMultiplier = state.Trait.TorqueMultiplier;
            if (state.Actuator != null)
            {
                state.Actuator.PerformanceMultiplier = state.Trait.TorqueMultiplier;
            }

            float load = GetPartLoadFactor(state);
            if (load >= 0.45f && state.CuePulseTimer <= 0f)
            {
                state.CueController?.EmitSparkBurst(8, playSnapSound: false, new Color(1f, 0.88f, 0.3f, 1f));
                state.CuePulseTimer = 1.2f;

                if (!state.HasPublishedDiscoveryCue)
                {
                    PublishDefectCue(state, 0.5f, $"{GetPartName(state.Part)} Over-Spec surge (+{Mathf.RoundToInt((state.Trait.TorqueMultiplier - 1f) * 100f)}% power!)");
                }
            }
        }

        private void ShearAttachedJoints(TrackedDefectState state, string reason)
        {
            for (int i = 0; i < state.AttachedJoints.Count; i++)
            {
                Joint j = state.AttachedJoints[i];
                if (j != null)
                {
                    float lastForce = j.breakForce;
                    DestroyComponentSafe(j);
                    state.AttachedJoints[i] = null;
                    EventBus.Publish(new JointBrokenEvent("loose_bolt_shear", state.Part.InstanceId, string.Empty, lastForce));
                }
            }

            PublishDefectCue(state, 1f, $"{GetPartName(state.Part)}: {reason}");
        }

        private void PublishDefectCue(TrackedDefectState state, float severity, string message)
        {
            state.HasPublishedDiscoveryCue = true;
            EventBus.Publish(new DefectCueTriggeredEvent(
                state.Part.InstanceId,
                GetPartName(state.Part),
                state.Trait.TraitId,
                state.Trait.DisplayName,
                state.Trait.IsPositive,
                Mathf.Clamp01(severity),
                message));
        }

        private static void CollectConnectedJoints(
            ContraptionPart part,
            IReadOnlyList<Joint> allJoints,
            TrackedDefectState state)
        {
            state.AttachedJoints.Clear();
            state.BaseBreakForces.Clear();

            part.GetHostedJoints(state.AttachedJoints);

            if (allJoints != null && part.Rigidbody != null)
            {
                for (int i = 0; i < allJoints.Count; i++)
                {
                    Joint j = allJoints[i];
                    if (j != null &&
                        (j.connectedBody == part.Rigidbody || j.gameObject == part.gameObject) &&
                        !state.AttachedJoints.Contains(j))
                    {
                        state.AttachedJoints.Add(j);
                    }
                }
            }

            for (int i = 0; i < state.AttachedJoints.Count; i++)
            {
                Joint j = state.AttachedJoints[i];
                state.BaseBreakForces.Add(j != null ? j.breakForce : JointFactory.FallbackBreakForce);
            }
        }

        private static float GetPartLoadFactor(TrackedDefectState state)
        {
            if (state.Actuator != null)
            {
                return state.Actuator.CurrentLoadFactor;
            }

            return Mathf.Clamp01(GetSpeed(state.Part.Rigidbody) * 0.25f);
        }

        private static float GetPartVibrationFactor(TrackedDefectState state)
        {
            float load = state.Actuator != null ? state.Actuator.CurrentLoadFactor : 0f;
            Rigidbody rb = state.Part.Rigidbody;
            float linSpeed = GetSpeed(rb);
            float angSpeed = rb != null ? rb.angularVelocity.magnitude : 0f;
            return Mathf.Clamp(linSpeed * 0.5f + angSpeed * 0.35f + load * 1.4f, 0f, 3f);
        }

        private static float GetSpeed(Rigidbody rb)
        {
            if (rb == null)
            {
                return 0f;
            }

#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity.magnitude;
#else
            return rb.velocity.magnitude;
#endif
        }

        private static string GetPartName(ContraptionPart part)
        {
            return part != null && part.PartData != null ? part.PartData.DisplayName : (part != null ? part.InstanceId : "Part");
        }

        private static void DestroyComponentSafe(Component comp)
        {
            if (comp == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(comp);
            }
            else
            {
                DestroyImmediate(comp);
            }
        }
    }
}

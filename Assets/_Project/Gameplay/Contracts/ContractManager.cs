using System.Collections.Generic;
using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay.Economy;
using ITGI.Simulation;
using UnityEngine;

namespace ITGI.Gameplay.Contracts
{
    /// <summary>
    /// Manages active contract acceptance, live Simulate Mode telemetry sampling (speed, G-force,
    /// lift height, stability hold), automatic completion when reaching DeliveryZones, and handoff
    /// to EconomyManager or DisputeManager.
    /// </summary>
    public class ContractManager : MonoBehaviour
    {
        [Header("Catalog & Dependencies")]
        [SerializeField] private ContractCatalogSO contractCatalog;
        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private EconomyManager economyManager;
        [SerializeField] private HeatManager heatManager;
        [SerializeField] private DisputeManager disputeManager;

        [Header("Audio")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip contractAcceptSfx;
        [SerializeField] private AudioClip deliverySuccessSfx;
        [SerializeField] private AudioClip deliveryFailSfx;

        private readonly ContractTelemetry telemetry = new ContractTelemetry();
        private readonly HashSet<string> completedContractIds = new HashSet<string>();

        private ContractSO activeContract;
        private ContractEvaluationResult lastEvaluation;
        private Vector3 prevVelocity;
        private bool hasPrevVelocity;
        private bool evaluatedThisRun;

        public ContractCatalogSO ContractCatalog => contractCatalog;
        public ContractSO ActiveContract => activeContract;
        public ContractTelemetry Telemetry => telemetry;
        public ContractEvaluationResult LastEvaluation => lastEvaluation;
        public int CompletedCount => completedContractIds.Count;
        public bool HasActiveContract => activeContract != null;

        private void Awake()
        {
            if (simulationManager == null) simulationManager = GetComponent<SimulationManager>();
            if (economyManager == null) economyManager = GetComponent<EconomyManager>();
            if (heatManager == null) heatManager = GetComponent<HeatManager>();
            if (disputeManager == null) disputeManager = GetComponent<DisputeManager>();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<ModeChangedEvent>(OnModeChanged);
            EventBus.Subscribe<JointBrokenEvent>(OnJointBroken);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ModeChangedEvent>(OnModeChanged);
            EventBus.Unsubscribe<JointBrokenEvent>(OnJointBroken);
        }

        public void ConfigureReferences(
            ContractCatalogSO catalog,
            SimulationManager sim,
            EconomyManager economy,
            HeatManager heat,
            DisputeManager dispute,
            AudioSource audioSource,
            AudioClip acceptClip,
            AudioClip successClip,
            AudioClip failClip)
        {
            contractCatalog = catalog;
            simulationManager = sim;
            economyManager = economy;
            heatManager = heat;
            disputeManager = dispute;
            sfxSource = audioSource;
            contractAcceptSfx = acceptClip;
            deliverySuccessSfx = successClip;
            deliveryFailSfx = failClip;
        }

        public bool IsContractCompleted(string contractId) => completedContractIds.Contains(contractId);

        public bool AcceptContract(ContractSO contract)
        {
            if (contract == null)
            {
                return false;
            }

            activeContract = contract;
            evaluatedThisRun = false;
            telemetry.Reset();
            hasPrevVelocity = false;

            if (sfxSource != null && contractAcceptSfx != null)
            {
                sfxSource.PlayOneShot(contractAcceptSfx, 0.8f);
            }

            EventBus.Publish(new ContractAcceptedEvent(contract.ContractId, contract.Title, contract.DeliveryZoneId, contract.RewardMoney));
            EventBus.Publish(new WorkshopNotificationEvent($"รับงานแล้ว: {contract.Title} → {contract.DeliveryZoneDisplayName}"));
            return true;
        }

        public void AbandonActiveContract()
        {
            if (activeContract == null)
            {
                return;
            }

            string title = activeContract.Title;
            activeContract = null;
            telemetry.Reset();
            EventBus.Publish(new WorkshopNotificationEvent($"ยกเลิกงาน: {title}", isWarning: true));
        }

        /// <summary>
        /// Called by DeliveryZone each FixedUpdate while the contraption is inside a zone.
        /// Automatically evaluates and completes the contract once stability requirements are met.
        /// </summary>
        public void NotifyContraptionInDeliveryZone(string zoneId, float heightAboveZoneFloor, float deltaTime, bool isStable)
        {
            if (activeContract == null || evaluatedThisRun)
            {
                return;
            }

            telemetry.RecordZonePresence(zoneId, heightAboveZoneFloor, deltaTime, isStable);

            if (zoneId != activeContract.DeliveryZoneId)
            {
                return;
            }

            float requiredHold = GetRequiredHoldSeconds(activeContract);
            if (telemetry.StableHoldSeconds >= requiredHold)
            {
                EvaluateAndFinalizeActiveContract();
            }
        }

        public ContractEvaluationResult EvaluateAndFinalizeActiveContract()
        {
            if (activeContract == null)
            {
                return null;
            }

            RefreshContraptionStaticSpecs();
            ContractEvaluationResult result = ContractEvaluator.Evaluate(activeContract, telemetry);
            lastEvaluation = result;
            evaluatedThisRun = true;

            ContractSO finishedContract = activeContract;
            activeContract = null;

            // Customer final visual spec inspection: fake spec stickers mask black market parts.
            // Uncovered / visibly broken parts are caught, downgrading an otherwise clean pass to Fail.
            SpecCamouflageReport camouflage = CustomerSpecInspection.Evaluate(simulationManager, finishedContract.ContractId);
            result.Camouflage = camouflage;
            if (camouflage.HasAnyRiskPart)
            {
                result.SummaryText = $"{result.SummaryText}\n{camouflage.BuildThaiSummary()}";

                if (camouflage.AnyDetected)
                {
                    result.Outcome = ContractOutcome.Fail;
                    result.CalculatedPayout = 0;
                    result.CalculatedReputationDelta = -6;
                    result.CalculatedFine = finishedContract.FineAmount;
                    heatManager?.AddHeat(Mathf.Min(3, camouflage.DetectedPartCount), "Customer spotted real spec");
                }
                else if (camouflage.PremiumHiddenCount > 0 && heatManager != null && heatManager.CurrentHeat > 0)
                {
                    heatManager.AddHeat(-1, "Premium fake sticker cooled heat");
                }
            }

            if (result.Outcome == ContractOutcome.Pass)
            {
                completedContractIds.Add(finishedContract.ContractId);
                economyManager?.AddMoney(result.CalculatedPayout, playPayoutAudio: true);
                economyManager?.ModifyReputation(result.CalculatedReputationDelta);
                if (heatManager != null && heatManager.CurrentHeat > 0)
                {
                    heatManager.AddHeat(-1, "Clean delivery cooled heat");
                }
                economyManager?.AdvanceDay();

                if (sfxSource != null && deliverySuccessSfx != null)
                {
                    sfxSource.PlayOneShot(deliverySuccessSfx, 0.85f);
                }
            }
            else
            {
                if (sfxSource != null && deliveryFailSfx != null)
                {
                    sfxSource.PlayOneShot(deliveryFailSfx, 0.85f);
                }

                disputeManager?.OpenDispute(finishedContract, result);
            }

            EventBus.Publish(new ContractEvaluatedEvent(
                finishedContract.ContractId,
                finishedContract.Title,
                result.Outcome == ContractOutcome.Pass,
                result.Outcome == ContractOutcome.PartialPass,
                result.CalculatedPayout,
                result.CalculatedReputationDelta,
                result.CalculatedFine,
                result.SummaryText));

            return result;
        }

        public string GetCompactObjectiveLine()
        {
            if (activeContract == null)
            {
                return "ยังไม่ได้รับงาน";
            }

            float requiredHold = GetRequiredHoldSeconds(activeContract);
            if (telemetry.CurrentZoneId == activeContract.DeliveryZoneId && requiredHold > 0.1f)
            {
                return $"ทรงตัวนิ่งที่ {activeContract.DeliveryZoneDisplayName}: {telemetry.StableHoldSeconds:F1}/{requiredHold:F1} วิ  •  รางวัล ฿{activeContract.RewardMoney}";
            }

            return $"เป้าหมาย: {activeContract.DeliveryZoneDisplayName}  •  รางวัล ฿{activeContract.RewardMoney}";
        }

        private void FixedUpdate()
        {
            if (activeContract == null || simulationManager == null || simulationManager.CurrentMode != WorkshopMode.Simulate)
            {
                return;
            }

            SampleKinematics(Time.fixedDeltaTime);
        }

        private void SampleKinematics(float dt)
        {
            IReadOnlyList<ContraptionPart> parts = simulationManager.ActiveParts;
            if (parts == null || parts.Count == 0 || dt <= 0f)
            {
                return;
            }

            Vector3 avgVel = Vector3.zero;
            int validCount = 0;
            for (int i = 0; i < parts.Count; i++)
            {
                Rigidbody rb = parts[i] != null ? parts[i].Rigidbody : null;
                if (rb == null) continue;

#if UNITY_6000_0_OR_NEWER
                avgVel += rb.linearVelocity;
#else
                avgVel += rb.velocity;
#endif
                validCount++;
            }

            if (validCount == 0)
            {
                return;
            }

            avgVel /= validCount;
            float speed = avgVel.magnitude;
            float gForce = 0f;
            if (hasPrevVelocity)
            {
                float accel = (avgVel - prevVelocity).magnitude / dt;
                gForce = accel / 9.81f;
            }

            prevVelocity = avgVel;
            hasPrevVelocity = true;
            telemetry.RecordKinematics(speed, gForce);
        }

        private void RefreshContraptionStaticSpecs()
        {
            if (simulationManager == null)
            {
                return;
            }

            telemetry.PartCountsByCategory.Clear();
            IReadOnlyList<ContraptionPart> parts = simulationManager.ActiveParts;
            if (parts != null)
            {
                for (int i = 0; i < parts.Count; i++)
                {
                    ContraptionPart p = parts[i];
                    if (p != null && p.PartData != null)
                    {
                        PartCategory cat = p.PartData.Category;
                        telemetry.SetPartCount(cat, telemetry.GetPartCount(cat) + 1);
                    }
                }
            }

            if (simulationManager.TotalContraptionMass > 0f)
            {
                telemetry.TotalMass = simulationManager.TotalContraptionMass;
            }
        }

        private static float GetRequiredHoldSeconds(ContractSO contract)
        {
            float maxHold = 0.5f;
            if (contract == null || contract.Conditions == null)
            {
                return maxHold;
            }

            for (int i = 0; i < contract.Conditions.Count; i++)
            {
                if (contract.Conditions[i].Kind == ConditionKind.HoldStabilityDuration)
                {
                    maxHold = Mathf.Max(maxHold, contract.Conditions[i].ThresholdValue);
                }
            }
            return maxHold;
        }

        private void OnModeChanged(ModeChangedEvent evt)
        {
            if (evt.CurrentMode == WorkshopMode.Simulate)
            {
                evaluatedThisRun = false;
                telemetry.Reset();
                hasPrevVelocity = false;
                RefreshContraptionStaticSpecs();
            }
        }

        private void OnJointBroken(JointBrokenEvent evt)
        {
            telemetry.BrokenJointCount++;
        }
    }
}

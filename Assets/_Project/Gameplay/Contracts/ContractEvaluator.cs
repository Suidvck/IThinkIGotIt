using System.Collections.Generic;
using System.Text;
using ITGI.Core.Interfaces;
using ITGI.Data;
using ITGI.Gameplay.Contracts.Checks;
using UnityEngine;

namespace ITGI.Gameplay.Contracts
{
    public enum ContractOutcome
    {
        Fail = 0,
        PartialPass = 1,
        Pass = 2
    }

    public readonly struct ConditionCheckResult
    {
        public readonly string ConditionId;
        public readonly string Summary;
        public readonly bool Passed;
        public readonly bool IsRequired;

        public ConditionCheckResult(string id, string summary, bool passed, bool required)
        {
            ConditionId = id;
            Summary = summary;
            Passed = passed;
            IsRequired = required;
        }
    }

    public sealed class ContractEvaluationResult
    {
        public ContractSO Contract;
        public ContractOutcome Outcome;
        public int PassedCount;
        public int TotalCount;
        public int CalculatedPayout;
        public int CalculatedReputationDelta;
        public int CalculatedFine;
        public readonly List<ConditionCheckResult> Details = new List<ConditionCheckResult>();
        public string SummaryText = string.Empty;
        public SpecCamouflageReport Camouflage;

        public int CamouflageHiddenCount => Camouflage != null ? Camouflage.HiddenPartCount : 0;
        public int CamouflageDetectedCount => Camouflage != null ? Camouflage.DetectedPartCount : 0;
        public int CamouflageRiskCount => Camouflage != null ? Camouflage.RiskPartCount : 0;
    }

    /// <summary>
    /// Modular contract evaluator instantiating IConditionCheck implementations for Goal, Spec,
    /// and Situation checks and computing Pass / PartialPass / Fail payouts and fines.
    /// </summary>
    public static class ContractEvaluator
    {
        public static IConditionCheck CreateCheck(ConditionSpec spec, ContractTelemetry telemetry)
        {
            switch (spec.Kind)
            {
                case ConditionKind.ReachDeliveryZone:
                    return new CargoGoalCheck(spec, telemetry);

                case ConditionKind.MinPartCountByCategory:
                case ConditionKind.MaxTotalMass:
                case ConditionKind.MinTopSpeed:
                    return new SpecCheck(spec, telemetry);

                case ConditionKind.LiftAboveHeight:
                case ConditionKind.MaxPeakGForce:
                case ConditionKind.HoldStabilityDuration:
                    return new StabilityGForceCheck(spec, telemetry);

                default:
                    return new CargoGoalCheck(spec, telemetry);
            }
        }

        public static ContractEvaluationResult Evaluate(ContractSO contract, ContractTelemetry telemetry)
        {
            ContractEvaluationResult result = new ContractEvaluationResult
            {
                Contract = contract
            };

            if (contract == null || contract.Conditions == null || contract.Conditions.Count == 0)
            {
                result.Outcome = ContractOutcome.Fail;
                result.SummaryText = "No contract conditions defined.";
                return result;
            }

            bool goalPassed = true;
            bool allRequiredPassed = true;
            int passedCount = 0;
            StringBuilder sb = new StringBuilder();

            for (int i = 0; i < contract.Conditions.Count; i++)
            {
                ConditionSpec spec = contract.Conditions[i];
                IConditionCheck check = CreateCheck(spec, telemetry);
                bool passed = check.Evaluate(out string summary);

                if (passed)
                {
                    passedCount++;
                }
                else
                {
                    if (spec.IsRequired)
                    {
                        allRequiredPassed = false;
                    }

                    if (spec.Kind == ConditionKind.ReachDeliveryZone)
                    {
                        goalPassed = false;
                    }
                }

                result.Details.Add(new ConditionCheckResult(spec.ConditionId, summary, passed, spec.IsRequired));
                if (i > 0) sb.AppendLine();
                sb.Append(summary);
            }

            result.PassedCount = passedCount;
            result.TotalCount = contract.Conditions.Count;
            result.SummaryText = sb.ToString();

            if (allRequiredPassed && passedCount == result.TotalCount)
            {
                result.Outcome = ContractOutcome.Pass;
                result.CalculatedPayout = contract.RewardMoney;
                result.CalculatedReputationDelta = contract.RewardReputation;
                result.CalculatedFine = 0;
            }
            else if (goalPassed && passedCount * 2 >= result.TotalCount)
            {
                result.Outcome = ContractOutcome.PartialPass;
                result.CalculatedPayout = Mathf.RoundToInt(contract.RewardMoney * 0.5f);
                result.CalculatedReputationDelta = -2;
                result.CalculatedFine = Mathf.RoundToInt(contract.FineAmount * 0.5f);
            }
            else
            {
                result.Outcome = ContractOutcome.Fail;
                result.CalculatedPayout = 0;
                result.CalculatedReputationDelta = -6;
                result.CalculatedFine = contract.FineAmount;
            }

            return result;
        }
    }
}

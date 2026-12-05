using ITGI.Core.Interfaces;
using ITGI.Data;

namespace ITGI.Gameplay.Contracts.Checks
{
    /// <summary>
    /// Evaluates Situation-Based contract checks: lift height above zone, peak G-Force safety cap,
    /// and continuous 3-second stability hold.
    /// </summary>
    public sealed class StabilityGForceCheck : IConditionCheck
    {
        private readonly ConditionSpec spec;
        private readonly ContractTelemetry telemetry;

        public string ConditionId => spec.ConditionId;

        public StabilityGForceCheck(ConditionSpec conditionSpec, ContractTelemetry runTelemetry)
        {
            spec = conditionSpec;
            telemetry = runTelemetry;
        }

        public bool Evaluate(out string summary)
        {
            if (telemetry == null)
            {
                summary = $"FAIL: {spec.Label}";
                return false;
            }

            switch (spec.Kind)
            {
                case ConditionKind.LiftAboveHeight:
                {
                    bool pass = telemetry.PeakLiftHeight >= spec.ThresholdValue;
                    summary = $"{(pass ? "PASS" : "FAIL")}: {spec.Label} ({telemetry.PeakLiftHeight:F1}/{spec.ThresholdValue:F1} m)";
                    return pass;
                }

                case ConditionKind.MaxPeakGForce:
                {
                    bool pass = telemetry.PeakGForce <= spec.ThresholdValue;
                    summary = $"{(pass ? "PASS" : "FAIL")}: {spec.Label} ({telemetry.PeakGForce:F1}G <= {spec.ThresholdValue:F1}G)";
                    return pass;
                }

                case ConditionKind.HoldStabilityDuration:
                {
                    bool pass = telemetry.StableHoldSeconds >= spec.ThresholdValue;
                    summary = $"{(pass ? "PASS" : "FAIL")}: {spec.Label} ({telemetry.StableHoldSeconds:F1}/{spec.ThresholdValue:F1}s)";
                    return pass;
                }

                default:
                    summary = $"PASS: {spec.Label}";
                    return true;
            }
        }
    }
}

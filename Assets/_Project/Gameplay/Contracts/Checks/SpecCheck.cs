using ITGI.Core.Interfaces;
using ITGI.Data;

namespace ITGI.Gameplay.Contracts.Checks
{
    /// <summary>
    /// Evaluates Specification-Based contract requirements (min parts by category, max mass, min top speed).
    /// </summary>
    public sealed class SpecCheck : IConditionCheck
    {
        private readonly ConditionSpec spec;
        private readonly ContractTelemetry telemetry;

        public string ConditionId => spec.ConditionId;

        public SpecCheck(ConditionSpec conditionSpec, ContractTelemetry runTelemetry)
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
                case ConditionKind.MinPartCountByCategory:
                {
                    int actual = telemetry.GetPartCount(spec.TargetCategory);
                    int required = UnityEngine.Mathf.RoundToInt(spec.ThresholdValue);
                    bool pass = actual >= required;
                    summary = $"{(pass ? "PASS" : "FAIL")}: {spec.Label} ({actual}/{required})";
                    return pass;
                }

                case ConditionKind.MaxTotalMass:
                {
                    bool pass = telemetry.TotalMass > 0f && telemetry.TotalMass <= spec.ThresholdValue;
                    summary = $"{(pass ? "PASS" : "FAIL")}: {spec.Label} ({telemetry.TotalMass:F0}/{spec.ThresholdValue:F0} kg)";
                    return pass;
                }

                case ConditionKind.MinTopSpeed:
                {
                    bool pass = telemetry.PeakSpeedMps >= spec.ThresholdValue;
                    summary = $"{(pass ? "PASS" : "FAIL")}: {spec.Label} ({telemetry.PeakSpeedMps:F1}/{spec.ThresholdValue:F1} m/s)";
                    return pass;
                }

                default:
                    summary = $"PASS: {spec.Label}";
                    return true;
            }
        }
    }
}

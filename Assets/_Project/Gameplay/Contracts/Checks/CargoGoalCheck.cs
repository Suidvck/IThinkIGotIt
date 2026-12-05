using ITGI.Core.Interfaces;
using ITGI.Data;

namespace ITGI.Gameplay.Contracts.Checks
{
    /// <summary>
    /// Evaluates Goal-Based delivery arrival into a specified DeliveryZone.
    /// </summary>
    public sealed class CargoGoalCheck : IConditionCheck
    {
        private readonly ConditionSpec spec;
        private readonly ContractTelemetry telemetry;

        public string ConditionId => spec.ConditionId;

        public CargoGoalCheck(ConditionSpec conditionSpec, ContractTelemetry runTelemetry)
        {
            spec = conditionSpec;
            telemetry = runTelemetry;
        }

        public bool Evaluate(out string summary)
        {
            bool reached = telemetry != null && telemetry.ReachedZoneIds.Contains(spec.TargetZoneId);
            summary = reached
                ? $"PASS: {spec.Label}"
                : $"FAIL: {spec.Label} (not reached)";
            return reached;
        }
    }
}

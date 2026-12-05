using System;
using UnityEngine;

namespace ITGI.Data
{
    public enum ConditionKind
    {
        ReachDeliveryZone = 0,
        MinPartCountByCategory = 1,
        MaxTotalMass = 2,
        MinTopSpeed = 3,
        LiftAboveHeight = 4,
        MaxPeakGForce = 5,
        HoldStabilityDuration = 6
    }

    [Serializable]
    public class ConditionSpec
    {
        [SerializeField] private string conditionId = "cond_01";
        [SerializeField] private string label = "Reach Drop-off Zone";
        [SerializeField] private ConditionKind kind = ConditionKind.ReachDeliveryZone;
        [SerializeField] private string targetZoneId = "Zone_DockA";
        [SerializeField] private PartCategory targetCategory = PartCategory.Wheel;
        [SerializeField] private float thresholdValue = 1f;
        [SerializeField] private bool isRequired = true;

        public string ConditionId => conditionId;
        public string Label => string.IsNullOrWhiteSpace(label) ? kind.ToString() : label;
        public ConditionKind Kind => kind;
        public string TargetZoneId => targetZoneId;
        public PartCategory TargetCategory => targetCategory;
        public float ThresholdValue => thresholdValue;
        public bool IsRequired => isRequired;

        public ConditionSpec() { }

        public ConditionSpec(
            string id,
            string displayLabel,
            ConditionKind conditionKind,
            float threshold = 1f,
            string zoneId = "",
            PartCategory category = PartCategory.Wheel,
            bool required = true)
        {
            conditionId = id;
            label = displayLabel;
            kind = conditionKind;
            thresholdValue = threshold;
            targetZoneId = zoneId ?? string.Empty;
            targetCategory = category;
            isRequired = required;
        }
    }
}

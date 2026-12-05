using System;
using UnityEngine;

namespace ITGI.Data
{
    [CreateAssetMenu(fileName = "Trait_", menuName = "ITGI/Data/Hidden Trait", order = 3)]
    public class HiddenTraitSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string traitId = "trait_overheat";
        [SerializeField] private string displayName = "Overheat";
        [SerializeField] private HiddenTraitType traitType = HiddenTraitType.Overheat;
        [SerializeField] private bool isPositive = false;
        [TextArea(2, 4)]
        [SerializeField] private string description = string.Empty;

        [Header("Stat Multipliers")]
        [SerializeField] private float torqueMultiplier = 1f;
        [SerializeField] private float breakForceMultiplier = 1f;
        [SerializeField] private float breakTorqueMultiplier = 1f;

        [Header("Defect Dynamics & Thresholds")]
        [Range(0.05f, 0.95f)]
        [SerializeField] private float cueThreshold = 0.35f;
        [Range(0.2f, 1.0f)]
        [SerializeField] private float criticalThreshold = 0.85f;
        [SerializeField] private float heatBuildupRate = 0.45f;
        [SerializeField] private float heatCooldownRate = 0.22f;
        [SerializeField] private float loosenRate = 0.28f;
        [SerializeField] private float misalignmentSteerBias = 9.5f;
        [SerializeField] private float misalignmentWobbleAmplitude = 4.5f;
        [SerializeField] private float misalignmentDragTorque = 110f;

        [Header("Black Market Roll")]
        [Min(0.01f)]
        [SerializeField] private float selectionWeight = 1f;
        [SerializeField] private PartCategory[] preferredCategories = Array.Empty<PartCategory>();

        public string TraitId => traitId;
        public string DisplayName => string.IsNullOrEmpty(displayName) ? traitId : displayName;
        public HiddenTraitType TraitType => traitType;
        public bool IsPositive => isPositive;
        public string Description => description;

        public float TorqueMultiplier => Mathf.Max(0.05f, torqueMultiplier);
        public float BreakForceMultiplier => Mathf.Max(0.05f, breakForceMultiplier);
        public float BreakTorqueMultiplier => Mathf.Max(0.05f, breakTorqueMultiplier);
        public float CueThreshold => Mathf.Clamp(cueThreshold, 0.05f, 0.95f);
        public float CriticalThreshold => Mathf.Clamp(criticalThreshold, CueThreshold, 1.0f);
        public float HeatBuildupRate => Mathf.Max(0f, heatBuildupRate);
        public float HeatCooldownRate => Mathf.Max(0.01f, heatCooldownRate);
        public float LoosenRate => Mathf.Max(0f, loosenRate);
        public float MisalignmentSteerBias => misalignmentSteerBias;
        public float MisalignmentWobbleAmplitude => Mathf.Max(0f, misalignmentWobbleAmplitude);
        public float MisalignmentDragTorque => Mathf.Max(0f, misalignmentDragTorque);
        public float SelectionWeight => Mathf.Max(0.01f, selectionWeight);
        public PartCategory[] PreferredCategories => preferredCategories;

        public bool IsPreferredForCategory(PartCategory category)
        {
            if (preferredCategories == null || preferredCategories.Length == 0)
            {
                return true;
            }

            for (int i = 0; i < preferredCategories.Length; i++)
            {
                if (preferredCategories[i] == category)
                {
                    return true;
                }
            }

            return false;
        }

        public void ConfigureRuntime(
            string id,
            string label,
            HiddenTraitType type,
            bool positive,
            string desc,
            float torqueMult = 1f,
            float breakForceMult = 1f,
            float breakTorqueMult = 1f,
            float cueThresh = 0.35f,
            float critThresh = 0.85f,
            float heatRate = 0.45f,
            float coolRate = 0.22f,
            float looseRate = 0.28f,
            float steerBias = 9.5f,
            float wobbleAmp = 4.5f,
            float dragTorque = 110f,
            float weight = 1f,
            PartCategory[] categories = null)
        {
            traitId = id;
            displayName = label;
            traitType = type;
            isPositive = positive;
            description = desc ?? string.Empty;
            torqueMultiplier = torqueMult;
            breakForceMultiplier = breakForceMult;
            breakTorqueMultiplier = breakTorqueMult;
            cueThreshold = cueThresh;
            criticalThreshold = critThresh;
            heatBuildupRate = heatRate;
            heatCooldownRate = coolRate;
            loosenRate = looseRate;
            misalignmentSteerBias = steerBias;
            misalignmentWobbleAmplitude = wobbleAmp;
            misalignmentDragTorque = dragTorque;
            selectionWeight = Mathf.Max(0.01f, weight);
            preferredCategories = categories ?? Array.Empty<PartCategory>();
        }
    }
}

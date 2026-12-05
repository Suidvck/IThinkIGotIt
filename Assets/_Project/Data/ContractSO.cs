using System.Collections.Generic;
using UnityEngine;

namespace ITGI.Data
{
    public enum ContractArchetype
    {
        GoalBased = 0,
        SpecificationBased = 1,
        SituationBased = 2
    }

    [CreateAssetMenu(fileName = "Contract_", menuName = "ITGI/Data/Contract", order = 5)]
    public class ContractSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string contractId = "contract_01";
        [SerializeField] private string title = "Main Street Express";
        [SerializeField] private string clientName = "Harbor Logistics";
        [SerializeField] private ContractArchetype archetype = ContractArchetype.GoalBased;
        [TextArea(2, 4)]
        [SerializeField] private string description = string.Empty;

        [Header("Rewards & Penalties")]
        [Min(10)]
        [SerializeField] private int rewardMoney = 180;
        [Min(1)]
        [SerializeField] private int rewardReputation = 8;
        [Min(10)]
        [SerializeField] private int fineAmount = 80;
        [Min(1)]
        [SerializeField] private int deadlineDays = 3;

        [Header("Delivery & Evaluation")]
        [SerializeField] private string deliveryZoneId = "Zone_DockA";
        [SerializeField] private string deliveryZoneDisplayName = "Dock A";
        [SerializeField] private List<ConditionSpec> conditions = new List<ConditionSpec>();

        public string ContractId => contractId;
        public string Title => string.IsNullOrWhiteSpace(title) ? contractId : title;
        public string ClientName => string.IsNullOrWhiteSpace(clientName) ? "Local Client" : clientName;
        public ContractArchetype Archetype => archetype;
        public string Description => description;
        public int RewardMoney => Mathf.Max(10, rewardMoney);
        public int RewardReputation => Mathf.Max(1, rewardReputation);
        public int FineAmount => Mathf.Max(10, fineAmount);
        public int DeadlineDays => Mathf.Max(1, deadlineDays);
        public string DeliveryZoneId => deliveryZoneId;
        public string DeliveryZoneDisplayName => string.IsNullOrWhiteSpace(deliveryZoneDisplayName) ? deliveryZoneId : deliveryZoneDisplayName;
        public IReadOnlyList<ConditionSpec> Conditions => conditions;

        public void ConfigureRuntime(
            string id,
            string contractTitle,
            string client,
            ContractArchetype type,
            string desc,
            int reward,
            int repReward,
            int fine,
            int deadline,
            string zoneId,
            string zoneName,
            IEnumerable<ConditionSpec> conditionSpecs)
        {
            contractId = id;
            title = contractTitle;
            clientName = client;
            archetype = type;
            description = desc ?? string.Empty;
            rewardMoney = Mathf.Max(10, reward);
            rewardReputation = Mathf.Max(1, repReward);
            fineAmount = Mathf.Max(10, fine);
            deadlineDays = Mathf.Max(1, deadline);
            deliveryZoneId = zoneId ?? string.Empty;
            deliveryZoneDisplayName = zoneName ?? string.Empty;
            conditions = conditionSpecs != null ? new List<ConditionSpec>(conditionSpecs) : new List<ConditionSpec>();
        }
    }
}

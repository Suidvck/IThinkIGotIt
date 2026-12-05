using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay.Contracts;
using UnityEngine;

namespace ITGI.Gameplay.Economy
{
    public enum DisputeChoice
    {
        PayFine = 0,
        RefuseAndFlee = 1,
        HireGang = 2
    }

    /// <summary>
    /// Handles failed/partial contract disputes with 3 player choices:
    /// 1) Pay Fine (clean legal exit, Heat +0)
    /// 2) Refuse & Flee ($0 paid, Heat +1, Rep -12)
    /// 3) Hire Gang (pay small fixer cut, force 50% contract payout, Heat +2, Rep -18)
    /// </summary>
    public class DisputeManager : MonoBehaviour
    {
        [SerializeField] private EconomyManager economyManager;
        [SerializeField] private HeatManager heatManager;

        private ContractSO pendingContract;
        private ContractEvaluationResult pendingResult;

        public bool HasPendingDispute => pendingContract != null;
        public ContractSO PendingContract => pendingContract;
        public ContractEvaluationResult PendingResult => pendingResult;
        public int PendingFine => pendingResult != null ? Mathf.Max(10, pendingResult.CalculatedFine) : (pendingContract != null ? pendingContract.FineAmount : 0);
        public int PendingPartialReward => pendingContract != null ? Mathf.RoundToInt(pendingContract.RewardMoney * 0.5f) : 0;
        public int PendingGangCut => Mathf.Max(20, Mathf.RoundToInt(PendingFine * 0.35f));

        private void Awake()
        {
            if (economyManager == null) economyManager = GetComponent<EconomyManager>();
            if (heatManager == null) heatManager = GetComponent<HeatManager>();
        }

        public void ConfigureReferences(EconomyManager economy, HeatManager heat)
        {
            economyManager = economy;
            heatManager = heat;
        }

        public void OpenDispute(ContractSO contract, ContractEvaluationResult evaluation)
        {
            if (contract == null)
            {
                return;
            }

            pendingContract = contract;
            pendingResult = evaluation;

            EventBus.Publish(new DisputeOpenedEvent(
                contract.ContractId,
                contract.Title,
                PendingFine,
                PendingPartialReward,
                PendingGangCut,
                evaluation != null ? evaluation.SummaryText : "Contract requirements were not met."));
        }

        public bool ResolveDispute(DisputeChoice choice)
        {
            if (!HasPendingDispute)
            {
                return false;
            }

            ContractSO contract = pendingContract;
            int fine = PendingFine;
            int partialPay = PendingPartialReward;
            int gangCut = PendingGangCut;

            pendingContract = null;
            pendingResult = null;

            int moneyDelta = 0;
            int heatDelta = 0;
            int repDelta = 0;
            string choiceLabel = choice.ToString();

            switch (choice)
            {
                case DisputeChoice.PayFine:
                    choiceLabel = "Pay Fine";
                    if (economyManager != null)
                    {
                        economyManager.ChargeOrAddDebt(fine, $"Contract Fine ({contract.Title})");
                        economyManager.ModifyReputation(-5);
                    }
                    moneyDelta = -fine;
                    repDelta = -5;
                    heatDelta = 0;
                    break;

                case DisputeChoice.RefuseAndFlee:
                    choiceLabel = "Refuse & Flee";
                    economyManager?.ModifyReputation(-12);
                    heatManager?.AddHeat(1, $"Fled client dispute ({contract.ClientName})");
                    moneyDelta = 0;
                    repDelta = -12;
                    heatDelta = 1;
                    break;

                case DisputeChoice.HireGang:
                    choiceLabel = "Hire Street Gang";
                    int netMoney = partialPay - gangCut;
                    if (economyManager != null)
                    {
                        if (netMoney >= 0)
                        {
                            economyManager.AddMoney(netMoney, playPayoutAudio: true);
                        }
                        else
                        {
                            economyManager.ChargeOrAddDebt(-netMoney, "Gang Fixer Fee");
                        }
                        economyManager.ModifyReputation(-18);
                    }
                    heatManager?.AddHeat(2, $"Intimidated {contract.ClientName}");
                    moneyDelta = netMoney;
                    repDelta = -18;
                    heatDelta = 2;
                    break;
            }

            economyManager?.AdvanceDay();
            EventBus.Publish(new DisputeResolvedEvent(contract.ContractId, choiceLabel, moneyDelta, heatDelta, repDelta));
            return true;
        }
    }
}

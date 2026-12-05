using ITGI.Core;
using UnityEngine;

namespace ITGI.Gameplay.Economy
{
    /// <summary>
    /// Canonical economy manager tracking Cash, Reputation (0..100), Day counter,
    /// Weekly Rent cycle (every 7 days), and accumulated Debt.
    /// </summary>
    public class EconomyManager : MonoBehaviour
    {
        public const int RentCycleDays = 7;

        [Header("Starting Economy")]
        [SerializeField] private int startingMoney = 500;
        [SerializeField] private int startingReputation = 50;
        [SerializeField] private int weeklyRentAmount = 250;

        [Header("Audio")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip cashPayoutSfx;

        private int currentMoney;
        private int currentReputation;
        private int currentDay = 1;
        private int currentDebt;

        public int CurrentMoney => currentMoney;
        public int CurrentReputation => currentReputation;
        public int CurrentDay => currentDay;
        public int WeeklyRentAmount => weeklyRentAmount;
        public int CurrentDebt => currentDebt;
        public int DaysUntilRent => RentCycleDays - ((currentDay - 1) % RentCycleDays);

        private void Awake()
        {
            if (currentMoney == 0 && currentReputation == 0 && currentDay == 1)
            {
                currentMoney = Mathf.Max(0, startingMoney);
                currentReputation = Mathf.Clamp(startingReputation, 0, 100);
            }
        }

        public void Configure(
            int initialMoney,
            int initialReputation,
            int weeklyRent,
            AudioSource audioSource = null,
            AudioClip payoutClip = null)
        {
            startingMoney = Mathf.Max(0, initialMoney);
            startingReputation = Mathf.Clamp(initialReputation, 0, 100);
            weeklyRentAmount = Mathf.Max(0, weeklyRent);
            sfxSource = audioSource;
            cashPayoutSfx = payoutClip;

            currentMoney = startingMoney;
            currentReputation = startingReputation;
            currentDay = 1;
            currentDebt = 0;
            PublishAllState(currentMoney);
        }

        public bool CanAfford(int amount) => amount <= 0 || currentMoney >= amount;

        public bool TrySpend(int amount)
        {
            if (amount <= 0)
            {
                return true;
            }

            if (currentMoney < amount)
            {
                return false;
            }

            int prev = currentMoney;
            currentMoney -= amount;
            PublishAllState(prev);
            return true;
        }

        public void AddMoney(int amount, bool playPayoutAudio = false)
        {
            if (amount == 0)
            {
                return;
            }

            int prev = currentMoney;
            currentMoney = Mathf.Max(0, currentMoney + amount);
            if (amount > 0 && playPayoutAudio && sfxSource != null && cashPayoutSfx != null)
            {
                sfxSource.PlayOneShot(cashPayoutSfx, 0.85f);
            }

            PublishAllState(prev);
        }

        public void SetMoney(int amount)
        {
            int prev = currentMoney;
            currentMoney = Mathf.Max(0, amount);
            PublishAllState(prev);
        }

        /// <summary>
        /// Charges a mandatory fine or rent: deducts available cash and records any shortfall as Debt.
        /// </summary>
        /// <summary>
        /// Starts a brand-new career run: day 1, starting money/reputation, no debt. Used by the
        /// career ending card's [เริ่มรอบใหม่] button (never called from the day tick itself).
        /// </summary>
        public void ResetRun(int startingMoney, int startingReputation, int weeklyRentAmount)
        {
            startingMoney = Mathf.Max(0, startingMoney);
            startingReputation = Mathf.Clamp(startingReputation, 0, 100);
            this.weeklyRentAmount = Mathf.Max(0, weeklyRentAmount);

            currentMoney = startingMoney;
            currentReputation = startingReputation;
            currentDay = 1;
            currentDebt = 0;

            PublishAllState(currentMoney);
        }

        /// <summary>
        /// Raises or lowers the weekly rent (career rent cycle: +7% every rent day).
        /// Kept as a setter so the career system never edits the economy fields directly.
        /// </summary>
        public void SetWeeklyRent(int amount)
        {
            weeklyRentAmount = Mathf.Max(0, amount);
            PublishAllState(currentMoney);
        }

        /// <summary>True when a charge reason looks like a fine / damage payment (career counter).</summary>
        public static bool IsFineReason(string reason)
        {
            if (string.IsNullOrWhiteSpace(reason)) return false;
            string lower = reason.ToLowerInvariant();
            return lower.Contains("fine") || lower.Contains("damage") || reason.Contains("ค่าปรับ") || reason.Contains("ค่าเสียหาย");
        }

        public int ChargeOrAddDebt(int amount, string reason = "Payment")
        {
            if (amount <= 0)
            {
                return 0;
            }

            int prev = currentMoney;
            int paidFromCash = Mathf.Min(currentMoney, amount);
            int shortfall = amount - paidFromCash;
            currentMoney -= paidFromCash;
            currentDebt += shortfall;

            PublishAllState(prev);

            if (shortfall > 0)
            {
                EventBus.Publish(new WorkshopNotificationEvent($"{reason}: Paid ${paidFromCash}, +${shortfall} Debt", isWarning: true));
            }
            else
            {
                EventBus.Publish(new WorkshopNotificationEvent($"{reason}: Paid ${paidFromCash}"));
            }

            if (paidFromCash + shortfall > 0 && IsFineReason(reason))
            {
                EventBus.Publish(new FineChargedEvent(paidFromCash + shortfall, reason));
            }

            return paidFromCash;
        }

        public bool TryPayDebt(int amount)
        {
            if (currentDebt <= 0 || amount <= 0)
            {
                return false;
            }

            int toPay = Mathf.Min(amount, currentDebt);
            if (!TrySpend(toPay))
            {
                return false;
            }

            currentDebt -= toPay;
            PublishAllState(currentMoney);
            return true;
        }

        public void ModifyReputation(int delta)
        {
            if (delta == 0)
            {
                return;
            }

            currentReputation = Mathf.Clamp(currentReputation + delta, 0, 100);
            PublishAllState(currentMoney);
        }

        /// <summary>
        /// Advances one in-game day. Every 7th day bills Weekly Rent (or adds unpaid balance to Debt).
        /// </summary>
        public bool AdvanceDay()
        {
            bool rentBilled = false;
            currentDay++;

            if ((currentDay - 1) % RentCycleDays == 0)
            {
                rentBilled = true;
                ChargeOrAddDebt(weeklyRentAmount, "Weekly Workshop Rent");
            }
            else
            {
                PublishAllState(currentMoney);
            }

            return rentBilled;
        }

        private void PublishAllState(int previousMoney)
        {
            if (previousMoney != currentMoney)
            {
                EventBus.Publish(new MoneyChangedEvent(previousMoney, currentMoney));
            }

            EventBus.Publish(new EconomyStateChangedEvent(
                currentMoney,
                currentReputation,
                currentDay,
                DaysUntilRent,
                weeklyRentAmount,
                currentDebt));
        }
    }
}

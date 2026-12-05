using ITGI.Core;
using UnityEngine;

namespace ITGI.Gameplay.Economy
{
    /// <summary>
    /// Tracks town law-enforcement Heat Level (0..3) caused by unresolved disputes, fleeing fines,
    /// or hiring street gangs. Applies store surcharges and tow penalties at higher Heat.
    /// </summary>
    public class HeatManager : MonoBehaviour
    {
        public const int MaxHeatLevel = 3;
        public const int BailCostPerLevel = 150;

        [Header("Audio")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip heatWarningSfx;

        private int currentHeat;

        public int CurrentHeat => currentHeat;
        public bool IsMaxHeat => currentHeat >= MaxHeatLevel;

        public void Configure(AudioSource audioSource, AudioClip warningClip, int initialHeat = 0)
        {
            sfxSource = audioSource;
            heatWarningSfx = warningClip;
            currentHeat = Mathf.Clamp(initialHeat, 0, MaxHeatLevel);
        }

        public void AddHeat(int delta, string reason = "")
        {
            if (delta == 0)
            {
                return;
            }

            int prev = currentHeat;
            currentHeat = Mathf.Clamp(currentHeat + delta, 0, MaxHeatLevel);

            if (currentHeat > prev && sfxSource != null && heatWarningSfx != null)
            {
                sfxSource.PlayOneShot(heatWarningSfx, 0.85f);
            }

            if (prev != currentHeat)
            {
                EventBus.Publish(new HeatChangedEvent(prev, currentHeat, reason));
                if (currentHeat > prev)
                {
                    EventBus.Publish(new WorkshopNotificationEvent($"HEAT {currentHeat}/{MaxHeatLevel}! {reason}", isWarning: true));
                }
            }
        }

        public void SetHeat(int level, string reason = "")
        {
            int prev = currentHeat;
            currentHeat = Mathf.Clamp(level, 0, MaxHeatLevel);
            if (prev != currentHeat)
            {
                EventBus.Publish(new HeatChangedEvent(prev, currentHeat, reason));
            }
        }

        public float GetHardwarePriceMultiplier()
        {
            switch (currentHeat)
            {
                case 1: return 1.15f;
                case 2: return 1.30f;
                case 3: return 1.50f;
                default: return 1.00f;
            }
        }

        public int GetTowFee(int baseTowFee = 50)
        {
            return currentHeat >= 2 ? baseTowFee * 2 : baseTowFee;
        }

        public bool TryPayBailToReduceHeat(EconomyManager economy)
        {
            if (currentHeat <= 0 || economy == null)
            {
                return false;
            }

            if (!economy.TrySpend(BailCostPerLevel))
            {
                EventBus.Publish(new WorkshopNotificationEvent($"Need ${BailCostPerLevel} to clear 1 Heat", isWarning: true));
                return false;
            }

            AddHeat(-1, "Paid fine / cooled down");
            return true;
        }
    }
}

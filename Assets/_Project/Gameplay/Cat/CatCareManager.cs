using System;
using ITGI.Core;
using ITGI.Gameplay.Contracts;
using ITGI.Gameplay.Economy;
using UnityEngine;

namespace ITGI.Gameplay.Cat
{
    /// <summary>
    /// Owns the workshop stray cat (Cat_Care_Route_Events_And_CoverUp_v1 §A): stats, feeding rules,
    /// the daily routine, delivery pay bonus and the day-30 rank. Persists to cat_state.json.
    /// The cat never dies: at 0 health the vet takes ฿120 and it comes back at 45 health.
    /// </summary>
    public class CatCareManager : MonoBehaviour
    {
        public const string SaveFileName = "cat_state.json";
        public const int StartHealth = 25;
        public const int StartFatness = 32;
        public const int StartMood = 40;
        public const int VetBill = 120;
        public const int VetReturnHealth = 45;
        public const int FatnessGateHealth = 70;
        public const int RankSReward = 500;
        public const int RankAReward = 250;

        [Serializable]
        public class CatSaveData
        {
            public int health = StartHealth;
            public int fatness = StartFatness;
            public int mood = StartMood;
            public bool isSick = true;
            public bool ridesAlong = true;
            public bool rankRewardPaid;
            public string catName = "ส้ม";
            public int fedToday;
            public int playedToday;
            public int lastDay = 1;
        }

        [Header("Wiring")]
        [SerializeField] private EconomyManager economyManager;
        [SerializeField] private HeatManager heatManager;
        [SerializeField] private AudioSource catAudioSource;
        [SerializeField] private AudioClip sickMeowClip;
        [SerializeField] private AudioClip purrClip;
        [SerializeField] private AudioClip happyMeowClip;

        [Header("State")]
        [SerializeField] private string catName = "ส้ม";
        [SerializeField] private int health = StartHealth;
        [SerializeField] private int fatness = StartFatness;
        [SerializeField] private int mood = StartMood;
        [SerializeField] private bool isSick = true;
        [SerializeField] private bool ridesAlong = true;
        [SerializeField] private bool rankRewardPaid;

        private int fedToday;
        private int playedToday;
        private int lastSeenDay = 1;
        private bool saveLoaded;

        public string CatName => catName;
        public int Health => health;
        public int Fatness => fatness;
        public int Mood => mood;
        public bool IsSick => isSick;
        public bool RidesAlong => ridesAlong;
        public int FedToday => fedToday;
        public int PlayedToday => playedToday;

        /// <summary>Y scale the companion applies so a fatter cat is visibly bigger (1.00 .. 1.34).</summary>
        public float VisualScale => Mathf.Clamp(1f + (fatness - StartFatness) * 0.005f, 0.9f, 1.34f);

        /// <summary>Extra pay percentage: fatness 50 -> 0%, 100 -> +10%.</summary>
        public int DeliveryBonusPercent => Mathf.Clamp(Mathf.FloorToInt((fatness - 50) / 5f), 0, 10);

        public string FatnessLabel => CatFoodCatalog.GetFatnessLabel(fatness);

        public string Rank
        {
            get
            {
                if (fatness >= 95 && health >= 80) return "S";
                if (fatness >= 80 && health >= 60) return "A";
                return "B";
            }
        }

        public bool CatSoftensCustomer => fatness >= 70;

        /// <summary>Tests set this so a run never overwrites the player's real cat_state.json.</summary>
        public bool SuppressSaving { get; set; }

        /// <summary>Returns the cat to the "sick stray" start state (§A2). Also used by a fresh run.</summary>
        public void ResetToStartValues()
        {
            health = StartHealth;
            fatness = StartFatness;
            mood = StartMood;
            isSick = true;
            ridesAlong = true;
            rankRewardPaid = false;
            fedToday = 0;
            playedToday = 0;
            Save();
            PublishState();
        }

        public void ConfigureReferences(
            EconomyManager economy,
            HeatManager heat,
            AudioSource audioSource,
            AudioClip sickMeow,
            AudioClip purr,
            AudioClip happyMeow,
            string name = null)
        {
            economyManager = economy;
            heatManager = heat;
            catAudioSource = audioSource;
            sickMeowClip = sickMeow;
            purrClip = purr;
            happyMeowClip = happyMeow;
            if (!string.IsNullOrWhiteSpace(name)) catName = name;
        }

        private void Awake()
        {
            if (economyManager == null) economyManager = FindFirstObjectByType<EconomyManager>();
            if (heatManager == null) heatManager = FindFirstObjectByType<HeatManager>();
            Load();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<EconomyStateChangedEvent>(OnEconomyStateChanged);
            EventBus.Subscribe<ContractEvaluatedEvent>(OnContractEvaluated);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<EconomyStateChangedEvent>(OnEconomyStateChanged);
            EventBus.Unsubscribe<ContractEvaluatedEvent>(OnContractEvaluated);
        }

        private void OnApplicationQuit()
        {
            Save();
        }

        // ------------------------------------------------------------------ buying / actions

        /// <summary>Buys and applies one item. Returns false when unaffordable or the cat refuses to eat.</summary>
        public bool Feed(CatFoodTier tier)
        {
            int price = CatFoodCatalog.GetPrice(tier);
            if (economyManager != null && !economyManager.TrySpend(price))
            {
                PublishNotification($"เงินไม่พอซื้อ{CatFoodCatalog.GetDisplayName(tier)} (฿{price})", isWarning: true);
                return false;
            }

            if (CatFoodCatalog.IsFood(tier) && mood < 20)
            {
                // Grumpy cat refuses: the money is spent but nothing changes (§A3).
                PublishNotification($"{catName} งอนไม่ยอมกิน — ลองเล่นกับแมวหรือปูผ้าห่มก่อน", isWarning: true);
                return false;
            }

            int healthGain = CatFoodCatalog.GetHealth(tier);
            int fatnessGain = CatFoodCatalog.GetFatness(tier);
            int moodGain = CatFoodCatalog.GetMood(tier);

            if (tier == CatFoodTier.Dewormer)
            {
                isSick = false;
                healthGain = CatFoodCatalog.DewormerHealth;
            }

            health = Mathf.Clamp(health + healthGain, 0, 100);
            mood = Mathf.Clamp(mood + moodGain, 0, 100);

            // §A3: fatness only goes up when the cat is actually healthy and worm-free.
            if (fatnessGain > 0)
            {
                if (health >= FatnessGateHealth && !isSick)
                {
                    fatness = Mathf.Clamp(fatness + fatnessGain, 0, 100);
                }
                else
                {
                    PublishNotification($"{catName} ยังไม่แข็งแรงพอจะอ้วนได้ — รักษาสุขภาพให้ถึง {FatnessGateHealth} ก่อน", isWarning: true);
                }
            }

            if (CatFoodCatalog.IsFood(tier))
            {
                fedToday++;
                PlayClip(moodGain > 0 ? happyMeowClip : sickMeowClip);
            }

            if (tier == CatFoodTier.Dewormer)
            {
                PublishNotification($"{catName} กินยาถ่ายพยาธิแล้ว — หายป่วยแล้ว!");
            }

            Save();
            PublishState();
            return true;
        }

        /// <summary>Playing with the cat: mood +18, health +3, fatness -1 (§A5).</summary>
        public void Play()
        {
            mood = Mathf.Clamp(mood + 18, 0, 100);
            health = Mathf.Clamp(health + 3, 0, 100);
            fatness = Mathf.Clamp(fatness - 1, 0, 100);
            playedToday++;

            PlayClip(purrClip);
            PublishNotification($"เล่นกับ{catName}แล้ว — อารมณ์ดีขึ้น แต่เผาผลาญนิดหน่อย");
            Save();
            PublishState();
        }

        public void GiveDewormer()
        {
            Feed(CatFoodTier.Dewormer);
        }

        /// <summary>Route-event hook (cat escapes, scared cat, etc.). Clamped like every other change.</summary>
        public void ApplyStatDelta(int healthDelta, int fatnessDelta, int moodDelta)
        {
            health = Mathf.Clamp(health + healthDelta, 0, 100);
            fatness = Mathf.Clamp(fatness + fatnessDelta, 0, 100);
            mood = Mathf.Clamp(mood + moodDelta, 0, 100);

            if (health < 30)
            {
                isSick = true;
            }
            if (health <= 0)
            {
                SendToVet();
            }

            Save();
            PublishState();
        }

        public void SetRidesAlong(bool value)
        {
            ridesAlong = value;
            Save();
            PublishState();
        }

        /// <summary>Adds the fatness pay bonus to a finished delivery and rolls the riding-cat side effects.</summary>
        public int RegisterDeliveryBonus(int payout)
        {
            if (payout <= 0)
            {
                return 0;
            }

            int percent = DeliveryBonusPercent;
            int bonus = Mathf.FloorToInt(payout * (percent / 100f));
            if (bonus > 0)
            {
                economyManager?.AddMoney(bonus);
            }

            if (ridesAlong)
            {
                // §B4: a successful trip with the cat on board makes it happier and a little fatter.
                fatness = Mathf.Clamp(fatness + 1, 0, 100);
                mood = Mathf.Clamp(mood + 8, 0, 100);
            }

            Save();
            PublishState();

            if (bonus > 0)
            {
                PublishNotification($"ลูกค้าชอบ{catName} — โบนัสค่าจ้าง +{percent}% (฿{bonus})");
            }

            return bonus;
        }

        // ------------------------------------------------------------------ daily routine

        private void OnContractEvaluated(ContractEvaluatedEvent evt)
        {
            if (!evt.Passed)
            {
                return;
            }

            RegisterDeliveryBonus(evt.Payout);
        }

        private void OnEconomyStateChanged(EconomyStateChangedEvent evt)
        {
            if (evt.Day == lastSeenDay)
            {
                return;
            }

            lastSeenDay = evt.Day;
            TickNewDay();
        }

        /// <summary>Runs the §A4 daily routine. Public so tests can drive it without a day tick.</summary>
        public void TickNewDay()
        {
            int healthDelta;
            int fatnessDelta;
            int moodDelta;

            if (fedToday <= 0)
            {
                healthDelta = -8;
                fatnessDelta = -4;
                moodDelta = -15;
            }
            else if (fedToday >= 3 && playedToday <= 0)
            {
                healthDelta = -4;
                fatnessDelta = 2;
                moodDelta = -10;
            }
            else if (playedToday <= 0)
            {
                healthDelta = -1;
                fatnessDelta = 1;
                moodDelta = -6;
            }
            else
            {
                healthDelta = 3;
                fatnessDelta = 2;
                moodDelta = 5;
            }

            // Everyone gets a little grumpier overnight, and a content cat recovers a bit.
            moodDelta -= 8;
            if (mood >= 60)
            {
                healthDelta += 2;
            }

            health = Mathf.Clamp(health + healthDelta, 0, 100);
            mood = Mathf.Clamp(mood + moodDelta, 0, 100);

            if (isSick || health < FatnessGateHealth)
            {
                // A sick/weak cat cannot put weight on.
                fatness = Mathf.Clamp(fatness + Mathf.Min(0, fatnessDelta), 0, 100);
            }
            else
            {
                fatness = Mathf.Clamp(fatness + fatnessDelta, 0, 100);
            }

            if (health < 30)
            {
                isSick = true;
            }

            if (health <= 0)
            {
                SendToVet();
            }

            fedToday = 0;
            playedToday = 0;

            Save();
            PublishState();
        }

        private void SendToVet()
        {
            economyManager?.ChargeOrAddDebt(VetBill, "Vet bill");
            health = VetReturnHealth;
            fatness = Mathf.Clamp(fatness - 10, 0, 100);
            mood = Mathf.Clamp(mood + 20, 0, 100);
            isSick = false;

            PublishNotification($"{catName} ถูกพาส่งสัตวแพทย์ — ค่ารักษา ฿{VetBill}", isWarning: true);
        }

        /// <summary>Day-30 rank payout (S = ฿500, A = ฿250), paid once per run.</summary>
        public int AwardRankBonusIfDue()
        {
            if (rankRewardPaid)
            {
                return 0;
            }

            string rank = Rank;
            int reward = rank == "S" ? RankSReward : (rank == "A" ? RankAReward : 0);
            if (reward <= 0)
            {
                return 0;
            }

            rankRewardPaid = true;
            economyManager?.AddMoney(reward);
            Save();
            PublishState();
            PublishNotification($"อันดับแมว {rank} — โบนัส ฿{reward}");
            return reward;
        }

        // ------------------------------------------------------------------ save/load

        public CatSaveData ToSaveData()
        {
            return new CatSaveData
            {
                health = health,
                fatness = fatness,
                mood = mood,
                isSick = isSick,
                ridesAlong = ridesAlong,
                rankRewardPaid = rankRewardPaid,
                catName = catName,
                fedToday = fedToday,
                playedToday = playedToday,
                lastDay = lastSeenDay
            };
        }

        public void ApplySaveData(CatSaveData data)
        {
            if (data == null) return;
            health = Mathf.Clamp(data.health, 0, 100);
            fatness = Mathf.Clamp(data.fatness, 0, 100);
            mood = Mathf.Clamp(data.mood, 0, 100);
            isSick = data.isSick;
            ridesAlong = data.ridesAlong;
            rankRewardPaid = data.rankRewardPaid;
            if (!string.IsNullOrWhiteSpace(data.catName)) catName = data.catName;
            fedToday = Mathf.Max(0, data.fedToday);
            playedToday = Mathf.Max(0, data.playedToday);
            lastSeenDay = Mathf.Max(1, data.lastDay);
        }

        public void Save()
        {
            if (SuppressSaving)
            {
                return;
            }

            try
            {
                SaveSystem.SaveJson(SaveFileName, ToSaveData());
                saveLoaded = true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ITGI Cat] save failed: {ex.Message}");
            }
        }

        public void Load()
        {
            if (saveLoaded) return;
            saveLoaded = true;

            try
            {
                if (SaveSystem.TryLoadJson<CatSaveData>(SaveFileName, out CatSaveData data) && data != null)
                {
                    ApplySaveData(data);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ITGI Cat] load failed: {ex.Message}");
            }
        }

        // ------------------------------------------------------------------ helpers

        private void PublishState()
        {
            EventBus.Publish(new CatStateChangedEvent(catName, health, fatness, mood, isSick, ridesAlong, Rank));
        }

        private void PublishNotification(string message, bool isWarning = false)
        {
            EventBus.Publish(new CatNotificationEvent(message, isWarning));
            EventBus.Publish(new WorkshopNotificationEvent(message, isWarning));
        }

        private void PlayClip(AudioClip clip)
        {
            if (catAudioSource != null && clip != null)
            {
                catAudioSource.PlayOneShot(clip, 0.7f);
            }
        }
    }
}

using System;
using ITGI.Core;
using ITGI.Gameplay.Cat;
using ITGI.Gameplay.Contracts;
using ITGI.Gameplay.Economy;
using UnityEngine;

namespace ITGI.Gameplay.Progression
{
    /// <summary>
    /// 30-day career run (Career_Progression_And_Ending_v1): the six counters, the day-10/20 big customer,
    /// the day-25 reporter, the +7% rent cycle, the day-30 score/grade and career_progress.json.
    /// Only reads the existing systems (EconomyManager/HeatManager/ContractManager/CatCareManager) and
    /// never calls AdvanceDay itself.
    /// </summary>
    public class CareerProgressManager : MonoBehaviour
    {
        public const string SaveFileName = "career_progress.json";
        public const int StartingMoney = 500;
        public const int StartingReputation = 50;
        public const int StartingRent = 250;

        [Serializable]
        public class SaveData
        {
            public int day = 1;
            public int totalFinesPaid;
            public int liesTold;
            public int liesCaught;
            public int totalContractIncome;
            public int specialOffersDone;
            public bool endingPublished;
            public bool endlessMode;
            public int lastSeenDay = 1;
        }

        [Header("Wiring")]
        [SerializeField] private EconomyManager economyManager;
        [SerializeField] private HeatManager heatManager;
        [SerializeField] private ContractManager contractManager;
        [SerializeField] private CatCareManager catCareManager;

        private int totalFinesPaid;
        private int liesTold;
        private int liesCaught;
        private int totalContractIncome;
        private int specialOffersDone;
        private bool endingPublished;
        private bool endlessMode;
        private int lastSeenDay = 1;
        private bool loaded;

        public bool SuppressSaving { get; set; }
        public bool EndingPublished => endingPublished;
        public bool EndlessMode => endlessMode;
        public int TotalFinesPaid => totalFinesPaid;
        public int LiesTold => liesTold;
        public int LiesCaught => liesCaught;
        public int TotalContractIncome => totalContractIncome;
        public int SpecialOffersDone => specialOffersDone;

        public int Day
        {
            get { return economyManager != null ? economyManager.CurrentDay : lastSeenDay; }
        }

        public CareerSnapshot Snapshot
        {
            get
            {
                return CareerSnapshot.Build(
                    Day,
                    economyManager != null ? economyManager.CurrentMoney : 0,
                    economyManager != null ? economyManager.CurrentReputation : 0,
                    heatManager != null ? heatManager.CurrentHeat : 0,
                    contractManager != null ? contractManager.CompletedCount : 0,
                    totalFinesPaid,
                    totalContractIncome,
                    liesTold,
                    liesCaught,
                    specialOffersDone,
                    catCareManager != null ? catCareManager.Rank : "B");
            }
        }

        public void ConfigureReferences(
            EconomyManager economy,
            HeatManager heat,
            ContractManager contracts,
            CatCareManager cat)
        {
            economyManager = economy;
            heatManager = heat;
            contractManager = contracts;
            catCareManager = cat;
        }

        private void Awake()
        {
            if (economyManager == null) economyManager = FindFirstObjectByType<EconomyManager>();
            if (heatManager == null) heatManager = FindFirstObjectByType<HeatManager>();
            if (contractManager == null) contractManager = FindFirstObjectByType<ContractManager>();
            if (catCareManager == null) catCareManager = FindFirstObjectByType<CatCareManager>();
            Load();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<EconomyStateChangedEvent>(HandleEconomyStateChanged);
            EventBus.Subscribe<ContractEvaluatedEvent>(HandleContractEvaluated);
            EventBus.Subscribe<CallbackCallResolvedEvent>(HandleCallbackResolved);
            EventBus.Subscribe<FineChargedEvent>(HandleFineCharged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<EconomyStateChangedEvent>(HandleEconomyStateChanged);
            EventBus.Unsubscribe<ContractEvaluatedEvent>(HandleContractEvaluated);
            EventBus.Unsubscribe<CallbackCallResolvedEvent>(HandleCallbackResolved);
            EventBus.Unsubscribe<FineChargedEvent>(HandleFineCharged);
        }

        private void OnApplicationQuit()
        {
            Save();
        }

        // ------------------------------------------------------------------ counters

        /// <summary>Public so EditMode tests can drive the counters without relying on lifecycle callbacks.</summary>
        public void HandleFineCharged(FineChargedEvent evt)
        {
            if (evt.Amount <= 0) return;
            totalFinesPaid += evt.Amount;
            Save();
            PublishChanged();
        }

        public void HandleContractEvaluated(ContractEvaluatedEvent evt)
        {
            if (!evt.Passed) return;

            totalContractIncome += evt.Payout;
            if (CareerGradeRules.IsSpecialOfferContract(evt.ContractId))
            {
                specialOffersDone++;
            }

            Save();
            PublishChanged();
        }

        public void HandleCallbackResolved(CallbackCallResolvedEvent evt)
        {
            if (!evt.WasMissed && evt.AnswerIndex >= 0)
            {
                liesTold++;
            }
            if (evt.IsCaught)
            {
                liesCaught++;
            }

            Save();
            PublishChanged();
        }

        // ------------------------------------------------------------------ days

        public void HandleEconomyStateChanged(EconomyStateChangedEvent evt)
        {
            if (evt.Day == lastSeenDay)
            {
                return;
            }

            lastSeenDay = evt.Day;
            HandleNewDay(evt.Day);
        }

        /// <summary>Day hooks. Public so tests can drive a specific day without waiting for rent cycles.</summary>
        public void HandleNewDay(int day)
        {
            if (day == CareerGradeRules.SpecialOfferDay1 || day == CareerGradeRules.SpecialOfferDay2)
            {
                EventBus.Publish(new CareerMilestoneEvent(
                    day,
                    "SpecialOffer",
                    day == CareerGradeRules.SpecialOfferDay1
                        ? "ลูกค้าใหญ่โทรมาจ้างงานพิเศษ! งานระดับนี้จ่าย 1.6 เท่า แต่เงื่อนไขแน่นกว่าเดิม"
                        : "ลูกค้ารายใหญ่อีกเจ้าโทรมา — งานพิเศษจ่าย 1.6 เท่า รับหรือไม่รับก็ได้"));
            }

            if (day == CareerGradeRules.ReporterDay)
            {
                HandleReporterVisit();
            }

            if (day == 7 || day == 14 || day == 21)
            {
                HandleRentCycle();
            }

            if (day >= CareerGradeRules.CareerLengthDays)
            {
                PublishEnding();
            }

            Save();
            PublishChanged();
        }

        private void HandleReporterVisit()
        {
            int heat = heatManager != null ? heatManager.CurrentHeat : 0;
            if (heat >= 2)
            {
                economyManager?.ModifyReputation(-5);
                EventBus.Publish(new CareerMilestoneEvent(
                    CareerGradeRules.ReporterDay,
                    "ReporterBad",
                    "นักข่าวท้องถิ่นถ่ายรูปอู่ — เจอเรื่อง Heat ในพื้นที่ ชื่อเสียง -5"));
            }
            else if (heat == 0)
            {
                economyManager?.ModifyReputation(5);
                EventBus.Publish(new CareerMilestoneEvent(
                    CareerGradeRules.ReporterDay,
                    "ReporterGood",
                    "นักข่าวเขียนข่าวดีให้อู่ — ไม่มีเรื่อง Heat เลย ชื่อเสียง +5"));
            }
            else
            {
                EventBus.Publish(new CareerMilestoneEvent(
                    CareerGradeRules.ReporterDay,
                    "ReporterNeutral",
                    "นักข่าวแวะถ่ายรูปแล้วกลับไป — ไม่มีอะไรน่าตื่นเต้น"));
            }
        }

        private void HandleRentCycle()
        {
            if (economyManager == null) return;

            int rent = economyManager.WeeklyRentAmount;
            int next = Mathf.RoundToInt(rent * (1f + CareerGradeRules.RentIncreasePercent / 100f));
            economyManager.SetWeeklyRent(next);

            EventBus.Publish(new CareerMilestoneEvent(
                Day,
                "RentUp",
                $"ค่าเช่าอู่รอบใหม่ขึ้น {CareerGradeRules.RentIncreasePercent}% — จาก ฿{rent} เป็น ฿{next}"));
        }

        // ------------------------------------------------------------------ ending

        /// <summary>Resolves day 30 into a grade card. Publishes exactly once (saved flag).</summary>
        public void PublishEnding()
        {
            if (endingPublished || endlessMode)
            {
                return;
            }

            endingPublished = true;

            CareerSnapshot snapshot = Snapshot;
            int reward = CareerGradeRules.RewardForGrade(snapshot.Grade);
            if (reward > 0)
            {
                economyManager?.AddMoney(reward);
            }

            Save();

            EventBus.Publish(new CareerEndedEvent(
                snapshot.Day,
                snapshot.Score,
                (int)snapshot.Grade,
                CareerGradeRules.GetGradeLetter(snapshot.Grade),
                reward,
                CareerGradeRules.GetEndingLine(snapshot.Grade)));
        }

        /// <summary>"เล่นต่อไม่มีวันจบ": stops any further ending checks for this save.</summary>
        public void SetEndlessMode(bool value)
        {
            endlessMode = value;
            Save();
        }

        /// <summary>"เริ่มรอบใหม่": counters + day + money + cat back to their starting values.</summary>
        public void ResetForNewRun()
        {
            totalFinesPaid = 0;
            liesTold = 0;
            liesCaught = 0;
            totalContractIncome = 0;
            specialOffersDone = 0;
            endingPublished = false;
            endlessMode = false;
            lastSeenDay = 1;

            economyManager?.ResetRun(StartingMoney, StartingReputation, StartingRent);
            catCareManager?.ResetToStartValues();

            Save();
            PublishChanged();
        }

        // ------------------------------------------------------------------ save/load

        public SaveData ToSaveData()
        {
            return new SaveData
            {
                day = Day,
                totalFinesPaid = totalFinesPaid,
                liesTold = liesTold,
                liesCaught = liesCaught,
                totalContractIncome = totalContractIncome,
                specialOffersDone = specialOffersDone,
                endingPublished = endingPublished,
                endlessMode = endlessMode,
                lastSeenDay = lastSeenDay
            };
        }

        public void ApplySaveData(SaveData data)
        {
            if (data == null) return;
            totalFinesPaid = Mathf.Max(0, data.totalFinesPaid);
            liesTold = Mathf.Max(0, data.liesTold);
            liesCaught = Mathf.Max(0, data.liesCaught);
            totalContractIncome = Mathf.Max(0, data.totalContractIncome);
            specialOffersDone = Mathf.Max(0, data.specialOffersDone);
            endingPublished = data.endingPublished;
            endlessMode = data.endlessMode;
            lastSeenDay = Mathf.Max(1, data.lastSeenDay);
        }

        public void Save()
        {
            if (SuppressSaving) return;

            try
            {
                SaveSystem.SaveJson(SaveFileName, ToSaveData());
                loaded = true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ITGI Career] save failed: {ex.Message}");
            }
        }

        public void Load()
        {
            if (loaded) return;
            loaded = true;

            try
            {
                if (SaveSystem.TryLoadJson<SaveData>(SaveFileName, out SaveData data) && data != null)
                {
                    ApplySaveData(data);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ITGI Career] load failed: {ex.Message}");
            }
        }

        private void PublishChanged()
        {
            EventBus.Publish(new CareerProgressChangedEvent(Day, Snapshot.Score));
        }

        // ------------------------------------------------------------------ ledger goals (§6)

        /// <summary>The six ledger goals: 3/6/9 deliveries, reputation >= 50, heat <= 1, cat fatness >= 80.</summary>
        public (string label, bool done)[] GetLedgerGoals()
        {
            CareerSnapshot snap = Snapshot;
            int fatness = catCareManager != null ? catCareManager.Fatness : 0;

            return new[]
            {
                ("ส่งงานครบ 3 สัญญา", snap.Deliveries >= 3),
                ("ส่งงานครบ 6 สัญญา", snap.Deliveries >= 6),
                ("ส่งงานครบ 9 สัญญา", snap.Deliveries >= 9),
                ("ชื่อเสียง ≥ 50", snap.Reputation >= 50),
                ("Heat ≤ 1", snap.Heat <= 1),
                ("แมวอ้วน ≥ 80", fatness >= 80)
            };
        }
    }
}

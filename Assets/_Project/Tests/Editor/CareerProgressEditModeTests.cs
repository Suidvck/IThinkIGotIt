using System.Collections.Generic;
using System.IO;
using ITGI.Core;
using ITGI.Gameplay.Economy;
using ITGI.Gameplay.Progression;
using NUnit.Framework;
using UnityEngine;

namespace ITGI.Tests.Editor
{
    /// <summary>
    /// Career_Progression_And_Ending_v1 §9 (EditMode): score formula -> S/B/C, fine counter, cat rank bonus,
    /// career_progress.json round-trip and the single day-30 CareerEndedEvent.
    /// </summary>
    public class CareerProgressEditModeTests
    {
        private GameObject host;
        private EconomyManager economy;
        private HeatManager heat;
        private CareerProgressManager career;

        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();

            host = new GameObject("CareerTestHost");
            economy = host.AddComponent<EconomyManager>();
            economy.Configure(initialMoney: 500, initialReputation: 50, weeklyRent: 250);
            heat = host.AddComponent<HeatManager>();
            heat.Configure(null, null, initialHeat: 0);

            career = host.AddComponent<CareerProgressManager>();
            career.SuppressSaving = true;
            career.ConfigureReferences(economy, heat, null, null);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.ClearAll();
            if (host != null) Object.DestroyImmediate(host);
        }

        [Test]
        public void ScoreFormula_ProducesS_B_AndC_ForTheThreeSampleRuns()
        {
            // Strong run: money 9000, rep 80, 9 deliveries, heat 0, fines 0, cat S.
            int strong = CareerGradeRules.ComputeScore(9000, 80, 9, 0, 0, "S");
            // 90 + 160 + 180 - 0 - 0 + 15 = 445
            Assert.AreEqual(445, strong);
            Assert.AreEqual(CareerGrade.S, CareerGradeRules.GradeFromScore(strong));

            // Middling run: money 1500, rep 50, 3 deliveries, heat 1, fines 400, cat B.
            int middling = CareerGradeRules.ComputeScore(1500, 50, 3, 1, 400, "B");
            // 15 + 100 + 60 - 15 - 8 + 0 = 152 -> B
            Assert.AreEqual(152, middling);
            Assert.AreEqual(CareerGrade.B, CareerGradeRules.GradeFromScore(middling));

            // Bad run: money 200, rep 10, 1 delivery, heat 3, fines 900, cat B.
            int bad = CareerGradeRules.ComputeScore(200, 10, 1, 3, 900, "B");
            // 2 + 20 + 20 - 45 - 18 + 0 = -21 -> C
            Assert.AreEqual(-21, bad);
            Assert.AreEqual(CareerGrade.C, CareerGradeRules.GradeFromScore(bad));

            Assert.AreEqual(CareerGrade.A, CareerGradeRules.GradeFromScore(200), "200 sits inside A (170-259).");
            Assert.AreEqual(CareerGrade.B, CareerGradeRules.GradeFromScore(120), "120 sits inside B (90-169).");
        }

        [Test]
        public void TotalFinesPaid_CountsFinesOnly_NotNormalPurchases()
        {
            int fineEvents = 0;
            EventBus.Subscribe<FineChargedEvent>(evt => fineEvents++);

            economy.ChargeOrAddDebt(80, "Customer callback fine");
            economy.ChargeOrAddDebt(60, "Police checkpoint fine");
            economy.ChargeOrAddDebt(35, "Part purchase");

            // Fine reasons raise the event; a normal purchase does not.
            Assert.AreEqual(2, fineEvents, "Only fine/damage charges may raise FineChargedEvent.");
            Assert.IsTrue(EconomyManager.IsFineReason("Customer callback fine"));
            Assert.IsTrue(EconomyManager.IsFineReason("ค่าปรับด่านตรวจ"));
            Assert.IsFalse(EconomyManager.IsFineReason("Part purchase"));

            // Disable the component first so the live event subscription cannot double-count in edit mode.
            career.enabled = false;
            career.HandleFineCharged(new FineChargedEvent(80, "fine"));
            career.HandleFineCharged(new FineChargedEvent(60, "fine"));
            Assert.AreEqual(140, career.TotalFinesPaid);
        }

        [Test]
        public void CatRankBonus_IsS15_A8_B0()
        {
            Assert.AreEqual(15, CareerGradeRules.GetCatBonus("S"));
            Assert.AreEqual(8, CareerGradeRules.GetCatBonus("A"));
            Assert.AreEqual(0, CareerGradeRules.GetCatBonus("B"));
            Assert.AreEqual(0, CareerGradeRules.GetCatBonus((string)null));
            Assert.AreEqual(0, CareerGradeRules.GetCatBonus("อะไรก็ตาม"));

            int baseScore = CareerGradeRules.ComputeScore(1000, 40, 2, 0, 0, "B");
            Assert.AreEqual(baseScore + 15, CareerGradeRules.ComputeScore(1000, 40, 2, 0, 0, "S"));
            Assert.AreEqual(baseScore + 8, CareerGradeRules.ComputeScore(1000, 40, 2, 0, 0, "A"));
        }

        [Test]
        public void CareerProgress_SaveAndLoad_KeepsCounters()
        {
            career.SuppressSaving = false;
            string path = SaveSystem.ResolvePath(CareerProgressManager.SaveFileName);
            if (File.Exists(path)) File.Delete(path);

            career.HandleFineCharged(new FineChargedEvent(120, "fine"));
            career.HandleCallbackResolved(new CallbackCallResolvedEvent(
                "contract_01", 0, 0, 87, true, false, false, 0, 0, 2, "ลูกค้าเชื่อ"));
            career.HandleCallbackResolved(new CallbackCallResolvedEvent(
                "contract_01", 0, 2, 20, false, true, false, -80, 2, -14, "ลูกค้าจับได้"));
            career.HandleContractEvaluated(new ContractEvaluatedEvent(
                "contract_01_dock_run", "t", true, false, 180, 8, 80, "ok"));

            int fines = career.TotalFinesPaid;
            int told = career.LiesTold;
            int caught = career.LiesCaught;
            int income = career.TotalContractIncome;

            CareerProgressManager reloaded = new GameObject("ReloadedCareer").AddComponent<CareerProgressManager>();
            reloaded.SuppressSaving = true;
            reloaded.ConfigureReferences(economy, heat, null, null);
            reloaded.Load();

            Assert.AreEqual(fines, reloaded.TotalFinesPaid);
            Assert.AreEqual(told, reloaded.LiesTold);
            Assert.AreEqual(caught, reloaded.LiesCaught);
            Assert.AreEqual(income, reloaded.TotalContractIncome);

            Object.DestroyImmediate(reloaded.gameObject);
            if (File.Exists(path)) File.Delete(path);
        }

        [Test]
        public void Day30_PublishesCareerEndedEvent_ExactlyOnce()
        {
            List<CareerEndedEvent> endings = new List<CareerEndedEvent>();
            EventBus.Subscribe<CareerEndedEvent>(evt => endings.Add(evt));

            Assert.IsFalse(career.EndingPublished);
            career.HandleNewDay(CareerGradeRules.CareerLengthDays);
            Assert.AreEqual(1, endings.Count, "Day 30 must publish the ending card once.");
            Assert.IsTrue(career.EndingPublished);

            // Re-entering day 30 (or any later day) must not publish again.
            career.HandleNewDay(CareerGradeRules.CareerLengthDays);
            career.HandleNewDay(CareerGradeRules.CareerLengthDays + 1);
            Assert.AreEqual(1, endings.Count, "The ending may only fire once per career run.");

            Assert.IsFalse(endings[0].EndingLine.Contains("แพ้"), "The ending text must never say the player lost.");
            Assert.IsTrue(endings[0].GradeLetter == "S" || endings[0].GradeLetter == "A" ||
                          endings[0].GradeLetter == "B" || endings[0].GradeLetter == "C");
        }

        [Test]
        public void ReporterDay_UsesHeat_ToMoveReputation()
        {
            // Heat 0 -> +5 reputation.
            int before = economy.CurrentReputation;
            career.HandleNewDay(CareerGradeRules.ReporterDay);
            Assert.AreEqual(before + 5, economy.CurrentReputation);

            // Heat 2 -> -5 reputation (the reporter only visits on day 25).
            heat.AddHeat(2, "test");
            int mid = economy.CurrentReputation;
            career.HandleNewDay(CareerGradeRules.ReporterDay);
            Assert.AreEqual(mid - 5, economy.CurrentReputation);
        }

        [Test]
        public void RentCycle_RaisesWeeklyRent_BySevenPercent()
        {
            int before = economy.WeeklyRentAmount;
            career.HandleNewDay(7);
            Assert.AreEqual(Mathf.RoundToInt(before * 1.07f), economy.WeeklyRentAmount);
        }
    }
}

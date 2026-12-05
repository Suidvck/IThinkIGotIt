using System.Collections;
using ITGI.Core;
using ITGI.Gameplay;
using ITGI.Gameplay.Cat;
using ITGI.Gameplay.Economy;
using ITGI.Gameplay.Progression;
using ITGI.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ITGI.Tests.PlayMode
{
    /// <summary>
    /// Career_Progression_And_Ending_v1 §9 (PlayMode): the ledger opens as the 5th computer tab and shows
    /// the manager's numbers, and the ending card opens as a modal whose restart button resets the run.
    /// </summary>
    public class CareerPlayModeTests
    {
        private CareerProgressManager career;
        private WorkshopComputerTerminalUI terminal;
        private CareerLedgerUI ledger;
        private CareerEndingUI ending;
        private EconomyManager economy;
        private HeatManager heat;
        private CatCareManager cat;
        private WorkshopController workshop;

        private IEnumerator LoadScene()
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync("Vehicle_Sandbox", LoadSceneMode.Single);
            Assert.IsNotNull(loadOp);
            while (!loadOp.isDone) yield return null;
            yield return null;

            workshop = Object.FindFirstObjectByType<WorkshopController>();
            career = Object.FindFirstObjectByType<CareerProgressManager>();
            terminal = Object.FindFirstObjectByType<WorkshopComputerTerminalUI>();
            ledger = Object.FindFirstObjectByType<CareerLedgerUI>();
            ending = Object.FindFirstObjectByType<CareerEndingUI>();

            economy = workshop != null ? workshop.Economy : Object.FindFirstObjectByType<EconomyManager>();
            heat = workshop != null ? workshop.Heat : Object.FindFirstObjectByType<HeatManager>();
            cat = Object.FindFirstObjectByType<CatCareManager>();

            Assert.IsNotNull(workshop);
            Assert.IsNotNull(career, "Vehicle_Sandbox must carry the CareerProgressManager.");
            Assert.IsNotNull(terminal, "Vehicle_Sandbox must carry the workshop PC terminal.");
            Assert.IsNotNull(ledger, "Vehicle_Sandbox must carry the career ledger UI.");
            Assert.IsNotNull(ending, "Vehicle_Sandbox must carry the career ending UI.");

            career.SuppressSaving = true;
            yield return null;
        }

        [UnityTest]
        public IEnumerator LedgerTab_OpensAndShowsTheManagersNumbers()
        {
            yield return LoadScene();

            terminal.OpenTerminal("ledger");
            yield return null;

            Assert.AreEqual(WorkshopComputerTerminalUI.TerminalTab.CareerLedger, terminal.ActiveTab,
                "The 5th tab must open the career ledger.");
            Assert.IsTrue(ledger.IsOpen, "The ledger panel must be visible while its tab is active.");

            CareerSnapshot snap = career.Snapshot;
            Assert.AreEqual(snap.Day, career.Day);
            Assert.AreEqual(snap.Score, CareerGradeRules.ComputeScore(
                economy.CurrentMoney, economy.CurrentReputation,
                workshop.Contracts != null ? workshop.Contracts.CompletedCount : 0,
                heat.CurrentHeat, career.TotalFinesPaid,
                cat != null ? cat.Rank : "B"),
                "The ledger score must match the manager's formula.");

            // The ledger is read-only: switching away and back changes nothing.
            terminal.SelectTab(WorkshopComputerTerminalUI.TerminalTab.OrderHardware);
            yield return null;
            Assert.IsFalse(ledger.IsOpen, "Switching tabs must hide the ledger panel.");
        }

        [UnityTest]
        public IEnumerator EndingCard_OpensAsModal_AndRestartResetsTheRun()
        {
            yield return LoadScene();

            // Something to reset: burn some money/reputation and feed the cat.
            economy.ChargeOrAddDebt(200, "test fine");
            heat.AddHeat(2, "test");
            if (cat != null)
            {
                cat.ApplyStatDelta(20, 20, 10);
            }
            yield return null;

            career.PublishEnding();
            yield return null;

            Assert.IsTrue(ending.IsOpen, "Day 30 must show the ending card.");
            Assert.IsTrue(workshop.IsAnyModalOpen, "The ending card must hold the modal state like other screens.");
            Assert.IsTrue(career.EndingPublished);

            // "[เริ่มรอบใหม่]": money/reputation/day back to the starting values and the cat is sick again.
            career.ResetForNewRun();
            yield return null;

            Assert.AreEqual(CareerProgressManager.StartingMoney, economy.CurrentMoney);
            Assert.AreEqual(CareerProgressManager.StartingReputation, economy.CurrentReputation);
            Assert.AreEqual(1, economy.CurrentDay);
            Assert.AreEqual(0, career.TotalFinesPaid);
            Assert.AreEqual(0, career.LiesTold);
            Assert.IsFalse(career.EndingPublished, "A new run may reach day 30 again.");

            if (cat != null)
            {
                Assert.AreEqual(25, cat.Health, "The stray comes back sick at 25 health.");
                Assert.AreEqual(32, cat.Fatness);
                Assert.AreEqual(40, cat.Mood);
                Assert.IsTrue(cat.IsSick);
            }
        }
    }
}

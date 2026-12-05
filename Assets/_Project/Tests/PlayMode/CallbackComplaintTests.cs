using System.Collections;
using ITGI.Core;
using ITGI.Gameplay;
using ITGI.Gameplay.Contracts;
using ITGI.Gameplay.Economy;
using ITGI.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ITGI.Tests.PlayMode
{
    /// <summary>
    /// Post_Delivery_Callback_Lie_v1 §8 — the callback loop in the real scene: a passed delivery queues a
    /// call, the phone UI opens with three lies, a smooth lie keeps the money and gains reputation, an
    /// obvious one gets fined, ignoring the phone costs reputation, and no contract is called twice.
    /// </summary>
    public class CallbackComplaintTests
    {
        private const string SceneName = "Vehicle_Sandbox";

        private CallbackComplaintManager manager;
        private WorkshopController workshop;
        private EconomyManager economy;
        private HeatManager heat;
        private CallbackPhoneUI phoneUi;
        private ContractResultUI resultUi;

        private IEnumerator LoadScene()
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            Assert.IsNotNull(loadOp);
            while (!loadOp.isDone) yield return null;
            yield return null;

            workshop = Object.FindFirstObjectByType<WorkshopController>();
            economy = workshop != null ? workshop.Economy : Object.FindFirstObjectByType<EconomyManager>();
            heat = workshop != null ? workshop.Heat : Object.FindFirstObjectByType<HeatManager>();
            manager = Object.FindFirstObjectByType<CallbackComplaintManager>();
            phoneUi = Object.FindFirstObjectByType<CallbackPhoneUI>();
            resultUi = Object.FindFirstObjectByType<ContractResultUI>();

            Assert.IsNotNull(workshop, "Vehicle_Sandbox must expose the workshop controller.");
            Assert.IsNotNull(economy);
            Assert.IsNotNull(heat);
            Assert.IsNotNull(manager, "The scene must carry CallbackComplaintManager.");
            Assert.IsNotNull(phoneUi, "The scene must carry CallbackPhoneUI.");

            manager.DelaySeconds = 0.2f;
            manager.ForcedRollForTest = null;

            yield return null;
        }

        private static void PublishPassed(string contractId, string title, int fine)
        {
            EventBus.Publish(new ContractEvaluatedEvent(contractId, title, true, false, 180, 8, fine, "ผ่าน"));
        }

        private IEnumerator WaitForCallOpen(float timeoutSeconds = 5f)
        {
            // The player would dismiss the contract-result card; the 20 s delay only starts after that.
            yield return null;
            if (resultUi != null && resultUi.IsOpen)
            {
                resultUi.CloseResult();
            }
            yield return null;

            float waited = 0f;
            while (manager.ActiveCall == null && waited < timeoutSeconds)
            {
                waited += Time.deltaTime;
                yield return null;
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator PassedDelivery_OpensCallbackAfterDelay_WithThreeAnswersAndPhoneUi()
        {
            yield return LoadScene();

            PublishPassed("contract_01_dock_run", "ส่งด่วนท่าเรือ A", 80);
            Assert.AreEqual(1, manager.QueuedCount, "A passed delivery must queue exactly one callback.");

            // The callback must never stack on top of the contract-result card.
            yield return null;
            Assert.IsTrue(resultUi != null && resultUi.IsOpen, "The contract result card opens on a pass.");
            Assert.IsNull(manager.ActiveCall, "No callback may open while the result card is still up.");

            yield return WaitForCallOpen();

            Assert.IsNotNull(manager.ActiveCall, "The callback must open after its delay.");
            Assert.AreEqual(CallbackCallState.Ringing, manager.State);
            Assert.AreEqual("contract_01_dock_run", manager.ActiveCall.ContractId);
            Assert.AreEqual(3, CallbackComplaints.GetAnswers(manager.ActiveCall.Kind).Length, "The call must offer 3 lies.");
            Assert.IsTrue(phoneUi.IsOpen, "The phone UI must be visible while the call is ringing.");
            Assert.IsTrue(workshop.IsAnyModalOpen, "The call card must hold the modal state like the other screens.");

            Assert.IsTrue(manager.AcceptCall());
            Assert.AreEqual(CallbackCallState.Answering, manager.State);
        }

        [UnityTest]
        public IEnumerator SmoothLie_WithLuckyRoll_KeepsMoney_AndAddsTwoReputation()
        {
            yield return LoadScene();

            int moneyBefore = economy.CurrentMoney;
            int repBefore = economy.CurrentReputation;
            int heatBefore = heat.CurrentHeat;

            PublishPassed("contract_01_dock_run", "ส่งด่วนท่าเรือ A", 80);
            yield return WaitForCallOpen();
            Assert.IsNotNull(manager.ActiveCall);

            manager.AcceptCall();
            manager.ForcedRollForTest = 0.99f; // customer believes the lie

            int smoothIndex = CallbackComplaints.GetSmoothestAnswerIndex(manager.ActiveCall.Kind);
            CallbackOutcome outcome = manager.SubmitAnswer(smoothIndex);

            Assert.IsTrue(outcome.Accepted, "A smooth lie with a lucky roll must be believed.");
            Assert.IsFalse(outcome.IsCaught);
            Assert.AreEqual(0, outcome.MoneyDelta);
            Assert.AreEqual(moneyBefore, economy.CurrentMoney, "A believed lie must not cost money.");
            Assert.AreEqual(repBefore + 2, economy.CurrentReputation, "A believed lie gains +2 reputation.");
            Assert.AreEqual(heatBefore, heat.CurrentHeat);
            Assert.AreEqual(CallbackCallState.Resolved, manager.State);
        }

        [UnityTest]
        public IEnumerator ObviousLie_WithForcedCatch_RequiresCoverUp_PayDamagesFinesFullAmount_AndMinus5Reputation()
        {
            yield return LoadScene();

            int moneyBefore = economy.CurrentMoney;
            int repBefore = economy.CurrentReputation;
            int heatBefore = heat.CurrentHeat;

            PublishPassed("contract_02_four_wheeler", "ตรวจสภาพรถ 4 ล้อ", 110);
            yield return WaitForCallOpen();
            Assert.IsNotNull(manager.ActiveCall);

            manager.AcceptCall();
            manager.ForcedRollForTest = 0f; // customer catches the lie

            int worstIndex = CallbackComplaints.GetWorstAnswerIndex(manager.ActiveCall.Kind);
            Assert.Less(CallbackComplaints.GetSmoothness(manager.ActiveCall.Kind, worstIndex), 50);
            CallbackOutcome caught = manager.SubmitAnswer(worstIndex);

            // §C: a caught lie only opens the cover-up card; nothing is applied until the player picks.
            Assert.IsTrue(caught.IsCaught);
            Assert.AreEqual(CallbackCallState.AwaitingCoverUpChoice, manager.State);
            Assert.AreEqual(moneyBefore, economy.CurrentMoney, "No fine before the cover-up choice.");
            Assert.AreEqual(heatBefore, heat.CurrentHeat, "No heat before the cover-up choice.");
            Assert.AreEqual(repBefore, economy.CurrentReputation, "No reputation loss before the cover-up choice.");

            CallbackOutcome outcome = manager.ResolveCoverUp(CallbackCoverUpOption.PayDamages);

            Assert.AreEqual(-110, outcome.MoneyDelta, "Paying damages costs the full contract fine.");
            Assert.AreEqual(moneyBefore - 110, economy.CurrentMoney);
            Assert.AreEqual(heatBefore, heat.CurrentHeat, "Paying damages adds no heat.");
            Assert.AreEqual(repBefore - 5, economy.CurrentReputation, "Paying damages costs 5 reputation.");
            Assert.AreEqual(CallbackCallState.Resolved, manager.State);
        }

        [UnityTest]
        public IEnumerator IgnoringTheRingingPhone_CountsAsMissedCall_AndCostsThreeReputation()
        {
            yield return LoadScene();

            int repBefore = economy.CurrentReputation;
            int moneyBefore = economy.CurrentMoney;
            int heatBefore = heat.CurrentHeat;

            PublishPassed("contract_03_steep_haul", "ขนของขึ้นเนินชัน", 90);
            yield return WaitForCallOpen();
            Assert.IsNotNull(manager.ActiveCall);

            CallbackOutcome outcome = manager.DeclineCall();

            Assert.IsTrue(outcome.WasMissed);
            Assert.AreEqual(repBefore - 3, economy.CurrentReputation, "A missed call costs 3 reputation.");
            Assert.AreEqual(moneyBefore, economy.CurrentMoney, "A missed call costs no money.");
            Assert.AreEqual(heatBefore, heat.CurrentHeat, "A missed call adds no heat.");
            Assert.AreEqual(CallbackCallState.Resolved, manager.State);
        }

        [UnityTest]
        public IEnumerator SameContract_NeverGetsASecondCall()
        {
            yield return LoadScene();

            PublishPassed("contract_01_dock_run", "ส่งด่วนท่าเรือ A", 80);
            yield return WaitForCallOpen();
            Assert.IsNotNull(manager.ActiveCall);

            manager.DeclineCall();
            manager.CloseResolvedCall();
            yield return null;

            // Re-publishing the same finished run must not queue another call.
            PublishPassed("contract_01_dock_run", "ส่งด่วนท่าเรือ A", 80);
            Assert.AreEqual(0, manager.QueuedCount, "The same delivery run must never queue a second callback.");

            for (int i = 0; i < 30; i++) yield return null;
            Assert.IsNull(manager.ActiveCall, "No second call may open for the same contract run.");
            Assert.AreEqual(CallbackCallState.None, manager.State);
        }
    }
}

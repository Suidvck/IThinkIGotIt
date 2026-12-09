using System.Collections;
using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay;
using ITGI.Gameplay.Contracts;
using ITGI.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ITGI.Tests.PlayMode
{
    public class UiScrollAndPhoneCallPlayModeTests
    {
        private static IEnumerator LoadVehicleSandbox()
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync("Vehicle_Sandbox", LoadSceneMode.Single);
            Assert.IsNotNull(loadOp);
            while (!loadOp.isDone)
            {
                yield return null;
            }
            yield return null;
        }

        private static void AssertScrollableAndResetOnReopen(ScrollRect sr, string label)
        {
            Assert.IsNotNull(sr, $"{label} ScrollRect missing.");
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(sr.content);
            LayoutRebuilder.ForceRebuildLayoutImmediate(sr.viewport);

            Assert.IsNotNull(sr.viewport.GetComponent<RectMask2D>(), $"{label} viewport must use RectMask2D.");
            Image vpImg = sr.viewport.GetComponent<Image>();
            Assert.IsNotNull(vpImg);
            Assert.IsTrue(vpImg.raycastTarget);
            Assert.IsFalse(vpImg.canvasRenderer.cullTransparentMesh, $"{label} viewport must disable cullTransparentMesh.");
            Assert.Greater(sr.content.rect.height, sr.viewport.rect.height,
                $"{label} content height ({sr.content.rect.height:F1}) must exceed viewport ({sr.viewport.rect.height:F1}) so it is scrollable.");
            Assert.GreaterOrEqual(sr.verticalNormalizedPosition, 0.99f, $"{label} must reset scroll position to top on open.");
        }

        [UnityTest]
        public IEnumerator ScrollRects_AreScrollable_AndResetToTopOnOpen()
        {
            yield return LoadVehicleSandbox();

            PauseMenuUI pauseMenu = Object.FindFirstObjectByType<PauseMenuUI>();
            WorkshopComputerTerminalUI pc = Object.FindFirstObjectByType<WorkshopComputerTerminalUI>();
            CustomerJobCallManager callMgr = Object.FindFirstObjectByType<CustomerJobCallManager>();
            CustomerJobCallUI callUi = Object.FindFirstObjectByType<CustomerJobCallUI>();

            Assert.IsNotNull(pauseMenu);
            Assert.IsNotNull(pc);
            Assert.IsNotNull(callMgr);
            Assert.IsNotNull(callUi);

            // 1. PauseMenu ScrollView
            pauseMenu.OpenPause();
            yield return null;
            AssertScrollableAndResetOnReopen(pauseMenu.PauseScrollRect, "Pause_ScrollView");
            pauseMenu.PauseScrollRect.verticalNormalizedPosition = 0.2f;
            pauseMenu.ClosePause();
            yield return null;
            pauseMenu.OpenPause();
            yield return null;
            Assert.GreaterOrEqual(pauseMenu.PauseScrollRect.verticalNormalizedPosition, 0.99f, "PauseMenu must reset scroll to top on reopen.");
            pauseMenu.ClosePause();
            yield return null;

            // 2. Workshop Computer ScrollViews (Parts, Stickers, Ledger)
            pc.OpenTerminal("shop");
            yield return null;
            AssertScrollableAndResetOnReopen(pc.PartsScrollRect, "PartsOrderScrollView");
            pc.PartsScrollRect.verticalNormalizedPosition = 0.25f;

            pc.SelectTab(WorkshopComputerTerminalUI.TerminalTab.FakeStickers);
            yield return null;
            AssertScrollableAndResetOnReopen(pc.StickerScrollRect, "StickerScrollView");

            pc.SelectTab(WorkshopComputerTerminalUI.TerminalTab.CareerLedger);
            yield return null;
            AssertScrollableAndResetOnReopen(pc.LedgerScrollRect, "LedgerScrollView");

            pc.SelectTab(WorkshopComputerTerminalUI.TerminalTab.OrderHardware);
            yield return null;
            Assert.GreaterOrEqual(pc.PartsScrollRect.verticalNormalizedPosition, 0.99f, "PartsScrollView must reset scroll to top when switching back.");
            pc.CloseTerminal();
            yield return null;

            // 3. Job Offer Modal ScrollView
            Assert.IsTrue(callMgr.TriggerIncomingCallNow());
            yield return null;
            Assert.IsTrue(callMgr.AnswerRing());
            yield return null;
            Assert.IsTrue(callUi.IsModalOpen);
            AssertScrollableAndResetOnReopen(callUi.OfferScrollRect, "Offer_ScrollView");
            callMgr.DeclineCall();
            yield return null;
        }

        [UnityTest]
        public IEnumerator ComputerTerminal_RedirectsJobsTab_AndAbandonButtonWorks()
        {
            yield return LoadVehicleSandbox();

            WorkshopController workshop = Object.FindFirstObjectByType<WorkshopController>();
            WorkshopComputerTerminalUI pc = Object.FindFirstObjectByType<WorkshopComputerTerminalUI>();
            Assert.IsNotNull(workshop);
            Assert.IsNotNull(pc);

            pc.OpenTerminal("jobs");
            yield return null;
            Assert.AreEqual(WorkshopComputerTerminalUI.TerminalTab.OrderHardware, pc.ActiveTab,
                "OpenTerminal(\"jobs\") must redirect to OrderHardware.");
            Assert.IsFalse(pc.AbandonJobButton.gameObject.activeSelf,
                "PC_AbandonJobBtn must stay hidden when no contract is active.");

            pc.SelectTab(WorkshopComputerTerminalUI.TerminalTab.ClientJobs);
            yield return null;
            Assert.AreEqual(WorkshopComputerTerminalUI.TerminalTab.OrderHardware, pc.ActiveTab,
                "SelectTab(ClientJobs) must redirect to OrderHardware.");

            ContractSO sample = workshop.ContractCatalog.GetAt(0);
            Assert.IsNotNull(sample);
            Assert.IsTrue(workshop.AcceptContract(sample));
            yield return null;
            Assert.IsTrue(pc.AbandonJobButton.gameObject.activeSelf,
                "PC_AbandonJobBtn must become visible when a contract is active.");

            pc.AbandonJobButton.onClick.Invoke();
            yield return null;
            Assert.IsNull(workshop.ActiveContract, "Clicking PC_AbandonJobBtn must abandon the active contract.");
            Assert.IsFalse(pc.AbandonJobButton.gameObject.activeSelf);

            pc.CloseTerminal();
        }

        [UnityTest]
        public IEnumerator CustomerJobCall_FullFlow_NoRepeat_AndNeverCollidesWithCallback()
        {
            yield return LoadVehicleSandbox();

            WorkshopController workshop = Object.FindFirstObjectByType<WorkshopController>();
            CustomerJobCallManager callMgr = Object.FindFirstObjectByType<CustomerJobCallManager>();
            CustomerJobCallUI callUi = Object.FindFirstObjectByType<CustomerJobCallUI>();
            CallbackComplaintManager callbackMgr = Object.FindFirstObjectByType<CallbackComplaintManager>();
            CallbackPhoneUI callbackUi = Object.FindFirstObjectByType<CallbackPhoneUI>();

            Assert.IsNotNull(workshop);
            Assert.IsNotNull(callMgr);
            Assert.IsNotNull(callUi);
            Assert.IsNotNull(callbackMgr);
            Assert.IsNotNull(callbackUi);

            // 1. Trigger incoming call -> RingBanner visible, StatusPill hidden
            Assert.IsTrue(callUi.IsStatusPillVisible, "StatusPill should be visible while waiting for a client call.");
            Assert.IsTrue(callMgr.TriggerIncomingCallNow());
            yield return null;

            Assert.AreEqual(CustomerJobCallState.Ringing, callMgr.State);
            Assert.IsTrue(callUi.IsRingBannerVisible);
            Assert.IsFalse(callUi.IsStatusPillVisible, "StatusPill should hide while RingBanner is active.");
            Assert.IsFalse(workshop.IsAnyModalOpen, "RingBanner must NOT lock player movement with a modal.");

            string firstOfferId = callMgr.CurrentOffer.ContractId;

            // 2. Answer Ring -> OfferModal opens & locks modal state
            Assert.IsTrue(callMgr.AnswerRing());
            yield return null;
            Assert.AreEqual(CustomerJobCallState.Offering, callMgr.State);
            Assert.IsFalse(callUi.IsRingBannerVisible);
            Assert.IsTrue(callUi.IsModalOpen);
            Assert.IsTrue(workshop.IsAnyModalOpen);

            // 3. Decline Offer -> closes modal, releases modal state, increments consecutive declines
            callUi.DeclineJobButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(CustomerJobCallState.Idle, callMgr.State);
            Assert.IsFalse(callUi.IsModalOpen);
            Assert.IsFalse(workshop.IsAnyModalOpen);
            Assert.AreEqual(1, callMgr.ConsecutiveDeclineCount);
            Assert.IsNull(workshop.ActiveContract);

            // 4. Trigger second call -> smart selection must not repeat previous contract
            Assert.IsTrue(callMgr.TriggerIncomingCallNow());
            yield return null;
            string secondOfferId = callMgr.CurrentOffer.ContractId;
            Assert.AreNotEqual(firstOfferId, secondOfferId, "Second call must not repeat the declined contract immediately.");

            Assert.IsTrue(callMgr.AnswerRing());
            yield return null;
            callUi.AcceptJobButton.onClick.Invoke();
            yield return null;

            Assert.AreEqual(CustomerJobCallState.Idle, callMgr.State);
            Assert.IsFalse(callUi.IsModalOpen);
            Assert.IsNotNull(workshop.ActiveContract);
            Assert.AreEqual(secondOfferId, workshop.ActiveContract.ContractId);
            Assert.AreEqual(0, callMgr.ConsecutiveDeclineCount);
            Assert.IsTrue(callUi.IsStatusPillVisible);

            // 5. Clicking StatusPill while contract active opens view-active-job modal
            callUi.StatusPillButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(callUi.IsModalOpen);
            callUi.DeclineJobButton.onClick.Invoke(); // "ปิด" in active job mode
            yield return null;
            Assert.IsFalse(callUi.IsModalOpen);
            Assert.IsNotNull(workshop.ActiveContract, "Closing active job info card must keep active contract.");

            // Abandon contract so we can verify CallbackComplaintManager collision guard
            workshop.AbandonActiveContract();
            yield return null;

            // 6. When CallbackComplaintManager rings/opens, CustomerJobCallManager must cancel ringing & stay blocked
            Assert.IsTrue(callMgr.TriggerIncomingCallNow());
            yield return null;
            Assert.AreEqual(CustomerJobCallState.Ringing, callMgr.State);

            callbackMgr.DelaySeconds = 0.05f;
            Assert.IsTrue(callbackMgr.EnqueueCallback("contract_01_dock_run", "ส่งด่วนท่าเรือ A", "บริษัทขนส่งท่าเรือ", 80, "collision-guard"));
            Assert.IsTrue(callbackMgr.ForceOpenPendingCall());
            yield return null;

            Assert.IsTrue(callbackUi.IsOpen);
            Assert.AreEqual(CustomerJobCallState.Idle, callMgr.State,
                "Opening a post-delivery Callback must cancel any active job ring immediately.");
            Assert.IsFalse(callUi.IsRingBannerVisible);
            Assert.IsFalse(callMgr.TriggerIncomingCallNow(),
                "CustomerJobCallManager must never trigger a job call while CallbackComplaintManager is busy.");
        }
    }
}

using System.Collections.Generic;
using ITGI.Core;
using ITGI.Gameplay;
using ITGI.Gameplay.Contracts;
using ITGI.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ITGI.Tests.Editor
{
    public class UiScrollAndPhoneCallEditModeTests
    {
        [Test]
        public void MainMenu_HasEnlargedButtonsAndPromptFont()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity", OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            RectTransform cardRt = GameObject.Find("MainMenu_Card")?.GetComponent<RectTransform>();
            Assert.IsNotNull(cardRt);
            Assert.AreEqual(760f, cardRt.sizeDelta.x, 1f);
            Assert.AreEqual(740f, cardRt.sizeDelta.y, 1f);

            RectTransform startRt = GameObject.Find("StartGameButton")?.GetComponent<RectTransform>();
            Assert.IsNotNull(startRt);
            Assert.GreaterOrEqual(startRt.sizeDelta.x, 650f);
            Assert.GreaterOrEqual(startRt.sizeDelta.y, 100f);
            Assert.GreaterOrEqual(startRt.GetComponentInChildren<Text>(true).fontSize, 32);

            RectTransform quitRt = GameObject.Find("QuitButton")?.GetComponent<RectTransform>();
            Assert.IsNotNull(quitRt);
            Assert.GreaterOrEqual(quitRt.sizeDelta.x, 650f);
            Assert.GreaterOrEqual(quitRt.sizeDelta.y, 84f);
            Assert.GreaterOrEqual(quitRt.GetComponentInChildren<Text>(true).fontSize, 26);

            RectTransform muteRt = GameObject.Find("MainMenu_MusicMuteBtn")?.GetComponent<RectTransform>();
            Assert.IsNotNull(muteRt);
            Assert.GreaterOrEqual(muteRt.sizeDelta.x, 300f);
            Assert.GreaterOrEqual(muteRt.sizeDelta.y, 80f);
            Assert.GreaterOrEqual(muteRt.GetComponentInChildren<Text>(true).fontSize, 22);

            AssertAllSceneTextsUsePromptFont("MainMenu.unity");
        }

        [Test]
        public void VehicleSandbox_LargeUiScrollRects_PhoneCallJobs_AndV2Preserved()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Vehicle_Sandbox.unity", OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            // 1. Preserve StageV3_CityRoof_2 deletion + v0.2.1 optimization metrics + v2 MobileControls
            Transform[] allTransforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allTransforms.Length; i++)
            {
                Assert.AreNotEqual("StageV3_CityRoof_2", allTransforms[i].name);
            }

            MeshRenderer[] mrs = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int shadowCasters = 0;
            for (int i = 0; i < mrs.Length; i++)
            {
                if (mrs[i].shadowCastingMode != ShadowCastingMode.Off) shadowCasters++;
            }
            Assert.LessOrEqual(shadowCasters, 120, $"Shadow Casters should stay optimized (~87), got {shadowCasters}.");

            MobileControlsUI mobileUi = Object.FindFirstObjectByType<MobileControlsUI>(FindObjectsInactive.Include);
            Assert.IsNotNull(mobileUi);
            Assert.AreEqual(290f, mobileUi.VirtualJoystick.GetComponent<RectTransform>().sizeDelta.x, 0.5f);
            Assert.AreEqual(84f, mobileUi.TopUtilityBar.GetComponent<RectTransform>().sizeDelta.y, 0.5f);
            Assert.AreEqual(196f, mobileUi.BuildPrimaryActionButton.GetComponent<RectTransform>().sizeDelta.x, 0.5f);
            Assert.AreEqual(200f, mobileUi.SteerLeftHold.GetComponent<RectTransform>().sizeDelta.x, 0.5f);
            Assert.AreEqual(184f, mobileUi.GasHold.GetComponent<RectTransform>().sizeDelta.x, 0.5f);

            // 2. PauseMenu enlarged + Pause_ScrollView
            PauseMenuUI pauseMenu = Object.FindFirstObjectByType<PauseMenuUI>(FindObjectsInactive.Include);
            Assert.IsNotNull(pauseMenu);
            RectTransform pauseCard = FindNamedRect("Pause_Card");
            Assert.IsNotNull(pauseCard);
            Assert.AreEqual(820f, pauseCard.sizeDelta.x, 1f);
            Assert.AreEqual(880f, pauseCard.sizeDelta.y, 1f);
            LayoutElement resumeLe = FindNamedObject("Pause_ResumeBtn")?.GetComponent<LayoutElement>();
            Assert.IsNotNull(resumeLe);
            Assert.GreaterOrEqual(resumeLe.minHeight, 90f);
            AssertValidScrollView(pauseMenu.PauseScrollRect, "Pause_ScrollView");

            // 3. Computer Terminal enlarged, 3 tabs only, NO ClientJobs, ScrollRects on all 3 tabs
            WorkshopComputerTerminalUI pc = Object.FindFirstObjectByType<WorkshopComputerTerminalUI>(FindObjectsInactive.Include);
            Assert.IsNotNull(pc);
            Assert.IsNull(FindNamedObject("Tab_ClientJobs"), "Tab_ClientJobs must be removed.");
            Assert.IsNull(FindNamedObject("ClientJobsList"), "ClientJobsList must be removed.");
            Assert.IsNotNull(FindNamedObject("Tab_OrderParts"));
            Assert.IsNotNull(FindNamedObject("Tab_FakeStickers"));
            Assert.IsNotNull(FindNamedObject("Tab_CareerLedger"));
            Assert.IsNotNull(pc.AbandonJobButton);

            RectTransform pcWindow = FindNamedRect("PC_Window");
            Assert.IsNotNull(pcWindow);
            Assert.AreEqual(1740f, pcWindow.sizeDelta.x, 1f);
            Assert.AreEqual(960f, pcWindow.sizeDelta.y, 1f);

            RectTransform orderBtn0 = FindNamedObject("PartOrderRow_0")?.transform.Find("OrderBtn") as RectTransform;
            Assert.IsNotNull(orderBtn0);
            Assert.GreaterOrEqual(orderBtn0.sizeDelta.y, 80f);

            AssertValidScrollView(pc.PartsScrollRect, "PartsOrderScrollView");
            AssertValidScrollView(pc.StickerScrollRect, "StickerScrollView");
            AssertValidScrollView(pc.LedgerScrollRect, "LedgerScrollView");

            // 4. Other enlarged Modals & WiringHUD
            AssertRectSize("Cat_Card", 980f, 860f);
            AssertRectSize("Callback_Card", 1080f, 820f);
            AssertRectSize("Result_Card", 960f, 680f);
            AssertRectSize("Dispute_Card", 1080f, 820f);
            AssertRectSize("CareerEnding_Card", 1120f, 840f);
            AssertRectSize("RouteEventChoiceCard", 940f, 580f);
            AssertRectSize("WiringHUD_Panel", 500f, 620f);

            // 5. CustomerJobCallManager + CustomerJobCallUI + sibling order + non-overlap
            CustomerJobCallManager jobCallMgr = Object.FindFirstObjectByType<CustomerJobCallManager>(FindObjectsInactive.Include);
            Assert.IsNotNull(jobCallMgr);
            Assert.IsNotNull(jobCallMgr.RingClip);
            Assert.IsNotNull(jobCallMgr.HangupClip);

            CustomerJobCallUI jobCallUi = Object.FindFirstObjectByType<CustomerJobCallUI>(FindObjectsInactive.Include);
            Assert.IsNotNull(jobCallUi);
            Assert.IsNotNull(jobCallUi.StatusPillRect);
            Assert.IsNotNull(jobCallUi.RingBannerRect);
            Assert.IsNotNull(jobCallUi.AcceptJobButton);
            Assert.GreaterOrEqual(jobCallUi.AcceptJobButton.GetComponent<RectTransform>().sizeDelta.y, 90f);
            AssertValidScrollView(jobCallUi.OfferScrollRect, "Offer_ScrollView");

            int mobileRootIdx = mobileUi.ControlsRoot.transform.GetSiblingIndex();
            Assert.Greater(jobCallUi.StatusPillRect.GetSiblingIndex(), mobileRootIdx, "StatusPill must stay above MobileControlsRoot.");
            Assert.Greater(jobCallUi.RingBannerRect.GetSiblingIndex(), mobileRootIdx, "RingBanner must stay above MobileControlsRoot.");

            // Check zero rect overlap on 1920x1080 canvas among non-modal HUD elements
            Rect modeRect = GetScreenRect1920x1080(FindNamedRect("ModeStatusBadge"));
            Rect holdRect = GetScreenRect1920x1080(FindNamedRect("HoldingPartBadge"));
            Rect statusPillRect = GetScreenRect1920x1080(jobCallUi.StatusPillRect);
            Rect topBarRect = GetScreenRect1920x1080(mobileUi.TopUtilityBar.GetComponent<RectTransform>());
            Rect ringBannerRect = GetScreenRect1920x1080(jobCallUi.RingBannerRect);

            AssertNoOverlap(modeRect, statusPillRect, "ModeStatusBadge vs StatusPill");
            AssertNoOverlap(modeRect, ringBannerRect, "ModeStatusBadge vs RingBanner");
            AssertNoOverlap(holdRect, ringBannerRect, "HoldingPartBadge vs RingBanner");
            AssertNoOverlap(statusPillRect, ringBannerRect, "StatusPill vs RingBanner");
            AssertNoOverlap(topBarRect, ringBannerRect, "TopUtilityBar vs RingBanner");

            AssertAllSceneTextsUsePromptFont("Vehicle_Sandbox.unity");
        }

        private static void AssertValidScrollView(ScrollRect sr, string label)
        {
            Assert.IsNotNull(sr, $"Missing ScrollRect on {label}.");
            Assert.IsTrue(sr.vertical, $"{label} must scroll vertically.");
            Assert.IsFalse(sr.horizontal, $"{label} must disable horizontal scrolling.");
            Assert.IsNotNull(sr.viewport, $"{label} missing viewport.");
            Assert.IsNotNull(sr.content, $"{label} missing content.");
            Assert.IsNotNull(sr.verticalScrollbar, $"{label} missing vertical scrollbar.");
            Assert.IsNotNull(sr.viewport.GetComponent<RectMask2D>(), $"{label} viewport must use RectMask2D.");

            Image vpImg = sr.viewport.GetComponent<Image>();
            Assert.IsNotNull(vpImg, $"{label} viewport must have an Image for touch drag.");
            Assert.IsTrue(vpImg.raycastTarget, $"{label} viewport Image must have raycastTarget=true.");
            Assert.IsFalse(vpImg.canvasRenderer.cullTransparentMesh, $"{label} viewport Image must set cullTransparentMesh=false.");
        }

        private static void AssertRectSize(string name, float expectedW, float expectedH)
        {
            RectTransform rt = FindNamedRect(name);
            Assert.IsNotNull(rt, $"Missing RectTransform '{name}'.");
            Assert.AreEqual(expectedW, rt.sizeDelta.x, 2f, $"Width mismatch on '{name}'.");
            Assert.AreEqual(expectedH, rt.sizeDelta.y, 2f, $"Height mismatch on '{name}'.");
        }

        private static GameObject FindNamedObject(string name)
        {
            Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].name == name)
                {
                    return all[i].gameObject;
                }
            }
            return null;
        }

        private static RectTransform FindNamedRect(string name)
        {
            GameObject go = FindNamedObject(name);
            return go != null ? go.transform as RectTransform : null;
        }

        private static Rect GetScreenRect1920x1080(RectTransform rt)
        {
            Assert.IsNotNull(rt);
            // Compute world corners relative to root 1920x1080 CanvasScaler (or local canvas coordinates)
            Canvas rootCanvas = rt.GetComponentInParent<Canvas>().rootCanvas;
            RectTransform rootRt = rootCanvas.GetComponent<RectTransform>();
            rootRt.sizeDelta = new Vector2(1920f, 1080f);
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(rootRt);

            Vector3[] corners = new Vector3[4];
            rt.GetLocalCorners(corners);
            Vector3 minLocal = rootRt.InverseTransformPoint(rt.TransformPoint(corners[0]));
            Vector3 maxLocal = rootRt.InverseTransformPoint(rt.TransformPoint(corners[2]));
            return new Rect(minLocal.x, minLocal.y, maxLocal.x - minLocal.x, maxLocal.y - minLocal.y);
        }

        private static void AssertNoOverlap(Rect a, Rect b, string label)
        {
            float overlapX = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            float overlapY = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            Assert.IsFalse(overlapX > 1f && overlapY > 1f,
                $"HUD overlap detected for {label}: A={a}, B={b}, overlap=({overlapX:F1}, {overlapY:F1})");
        }

        private static void AssertAllSceneTextsUsePromptFont(string sceneName)
        {
            Text[] allTexts = Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.Greater(allTexts.Length, 0);
            for (int i = 0; i < allTexts.Length; i++)
            {
                Text t = allTexts[i];
                Assert.IsNotNull(t.font, $"Null font on '{t.name}' in {sceneName}.");
                Assert.IsTrue(t.font.name.StartsWith("Prompt"),
                    $"Text '{t.name}' in {sceneName} uses '{t.font.name}' instead of Prompt.");
            }
        }
    }
}

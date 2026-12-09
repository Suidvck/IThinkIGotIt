using System;
using System.Collections.Generic;
using System.IO;
using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay;
using ITGI.Gameplay.Cat;
using ITGI.Gameplay.Contracts;
using ITGI.Gameplay.Progression;
using ITGI.Gameplay.World;
using ITGI.Simulation;
using ITGI.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ITGI.Editor
{
    /// <summary>
    /// Strictly ADDITIVE v0.2.2 setup (UI_Scroll_And_PhoneCall_Jobs_v1):
    /// Enlarges MainMenu, PauseMenu, Workshop Computer, WiringHUD, and all Modals with Elastic
    /// RectMask2D ScrollRects; removes the static ClientJobs tab from the PC Terminal; installs
    /// CustomerJobCallManager + CustomerJobCallUI (StatusPill, RingBanner, OfferModal); and preserves
    /// StageV3_CityRoof_2 deletion, v0.2.1 scene/material optimizations, and v2 MobileControlsRoot.
    /// </summary>
    public static class UiAndPhoneCallSetup
    {
        private const string MainMenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";
        private const string VehicleSandboxScenePath = "Assets/_Project/Scenes/Vehicle_Sandbox.unity";
        private const string PartCatalogPath = "Assets/_Project/Data/PartCatalog_M1.asset";
        private const string ArtUiPath = "Assets/_Project/Art/UI";
        private const string AudioPath = "Assets/_Project/Audio";

        [MenuItem("ITGI/UI/Apply Large Scrollable UI & Phone-Call Jobs (Additive v0.2.2)")]
        public static void ApplyAllAdditive()
        {
            MobileControlsSetup.ConfigureMobileProjectSettings();
            ApplyToMainMenuScene();
            ApplyToVehicleSandboxScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[ITGI UI v0.2.2] Completed additive Large Scrollable UI & Phone-Call Jobs setup.");
        }

        public static void ApplyToMainMenuScene()
        {
            Scene scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open {MainMenuScenePath}");
            }

            LoadPromptFonts(out Font fontRegular, out _, out Font fontSemiBold, out Font fontBold);

            Canvas canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
            MainMenuUI menuUi = UnityEngine.Object.FindFirstObjectByType<MainMenuUI>(FindObjectsInactive.Include);
            if (canvas == null || menuUi == null)
            {
                throw new InvalidOperationException("MainMenu_Canvas or MainMenuUI not found in MainMenu.unity.");
            }

            // Preserve existing camera pivot reference on MainMenuUI
            SerializedObject soMenu = new SerializedObject(menuUi);
            Transform camPivot = soMenu.FindProperty("dioramaCameraPivot")?.objectReferenceValue as Transform;

            DestroyImmediateIfFound(canvas.transform, "MainMenu_Card");
            DestroyImmediateIfFound(canvas.transform, "MainMenu_MusicMuteBtn");

            // Left-aligned 760x740 frosted card keeping 3D diorama visible on the right
            GameObject menuCard = CreateCleanSurface(
                "MainMenu_Card", canvas.transform, CleanSurfaceKind.GlassPanel,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(80f, -370f), new Vector2(840f, 370f));

            CreateAnchoredText(
                "EyebrowText", menuCard.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -64f), new Vector2(-96f, 36f),
                "อู่ประกอบรถอินดี้", fontSemiBold, 22, TextAnchor.MiddleLeft, CleanUITheme.TextAmber);

            CreateAnchoredText(
                "TitleText", menuCard.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -134f), new Vector2(-96f, 76f),
                "I THINK I GOT IT.", fontBold, 52, TextAnchor.MiddleLeft, CleanUITheme.TextPrimary);

            GameObject accentBar = new GameObject("AccentBar");
            accentBar.transform.SetParent(menuCard.transform, false);
            RectTransform barRt = accentBar.AddComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0f, 1f);
            barRt.anchorMax = new Vector2(0f, 1f);
            barRt.anchoredPosition = new Vector2(90f, -190f);
            barRt.sizeDelta = new Vector2(84f, 5f);
            Image barImg = accentBar.AddComponent<Image>();
            barImg.color = CleanUITheme.AmberPrimary;

            CreateAnchoredText(
                "TaglineText", menuCard.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -242f), new Vector2(-96f, 44f),
                "ประกอบเอง เชื่อมเอง ลุ้นให้วิ่งได้จริง", fontRegular, 26, TextAnchor.MiddleLeft, CleanUITheme.TextSecondary);

            CreateHairlineDivider("Divider", menuCard.transform, new Vector2(48f, -294f), new Vector2(-48f, -292f));

            Button startBtn = CreateCleanButton(
                "StartGameButton", menuCard.transform, CleanSurfaceKind.ButtonPrimary,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 226f), new Vector2(660f, 104f),
                "เริ่มเกม", fontBold, 34, CleanUITheme.TextOnAmber, out _);

            Button quitBtn = CreateCleanButton(
                "QuitButton", menuCard.transform, CleanSurfaceKind.ButtonSecondary,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 98f), new Vector2(660f, 88f),
                "ออกจากเกม", fontSemiBold, 28, CleanUITheme.TextPrimary, out _);

            Button mainMenuMusicBtn = CreateCleanButton(
                "MainMenu_MusicMuteBtn", canvas.transform, CleanSurfaceKind.ButtonSecondary,
                new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-195f, 81f), new Vector2(310f, 82f),
                "ปิดเสียงเพลง", fontSemiBold, 24, CleanUITheme.TextPrimary, out Text mainMenuMusicLbl);

            menuUi.ConfigureReferences(startBtn, quitBtn, "Vehicle_Sandbox", camPivot);
            menuUi.ConfigureMusicToggle(mainMenuMusicBtn, mainMenuMusicLbl);
            EditorUtility.SetDirty(menuUi);

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);
            Debug.Log($"[ITGI UI v0.2.2] Updated MainMenu.unity additively (saved={saved}).");
        }

        public static void ApplyToVehicleSandboxScene()
        {
            Scene scene = EditorSceneManager.OpenScene(VehicleSandboxScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open {VehicleSandboxScenePath}");
            }

            AssertNoCityRoof2InActiveScene();

            LoadPromptFonts(out Font fontRegular, out Font fontMedium, out Font fontSemiBold, out Font fontBold);

            GameObject systemsObj = GameObject.Find("WorkshopSystems");
            Canvas hudCanvas = FindHudCanvas();
            if (systemsObj == null || hudCanvas == null)
            {
                throw new InvalidOperationException("WorkshopSystems or WorkshopHUD_Canvas not found in Vehicle_Sandbox.unity.");
            }

            WorkshopController controller = UnityEngine.Object.FindFirstObjectByType<WorkshopController>(FindObjectsInactive.Include);
            ContractManager contractManager = UnityEngine.Object.FindFirstObjectByType<ContractManager>(FindObjectsInactive.Include);
            CallbackComplaintManager callbackManager = UnityEngine.Object.FindFirstObjectByType<CallbackComplaintManager>(FindObjectsInactive.Include);
            SimulationManager simulation = UnityEngine.Object.FindFirstObjectByType<SimulationManager>(FindObjectsInactive.Include);
            CatCareManager catCare = UnityEngine.Object.FindFirstObjectByType<CatCareManager>(FindObjectsInactive.Include);
            RouteEventDirector routeDirector = UnityEngine.Object.FindFirstObjectByType<RouteEventDirector>(FindObjectsInactive.Include);
            CareerProgressManager career = UnityEngine.Object.FindFirstObjectByType<CareerProgressManager>(FindObjectsInactive.Include);
            StickerPrinter stickerPrinter = UnityEngine.Object.FindFirstObjectByType<StickerPrinter>(FindObjectsInactive.Include);
            PartCatalogSO catalog = AssetDatabase.LoadAssetAtPath<PartCatalogSO>(PartCatalogPath);

            DiegeticWorkshopHUD diegeticHud = FindComponentOnOrInScene<DiegeticWorkshopHUD>(hudCanvas.gameObject);
            WiringHUD wiringHud = FindComponentOnOrInScene<WiringHUD>(hudCanvas.gameObject);
            WorkshopComputerTerminalUI computerTerminal = FindComponentOnOrInScene<WorkshopComputerTerminalUI>(hudCanvas.gameObject);
            PauseMenuUI pauseMenu = FindComponentOnOrInScene<PauseMenuUI>(hudCanvas.gameObject);
            ContractResultUI contractResultUi = FindComponentOnOrInScene<ContractResultUI>(hudCanvas.gameObject);
            DisputeModalUI disputeModalUi = FindComponentOnOrInScene<DisputeModalUI>(hudCanvas.gameObject);
            CallbackPhoneUI callbackPhoneUi = FindComponentOnOrInScene<CallbackPhoneUI>(hudCanvas.gameObject);
            CatPanelUI catPanelUi = FindComponentOnOrInScene<CatPanelUI>(hudCanvas.gameObject);
            RouteEventBannerUI routeBannerUi = FindComponentOnOrInScene<RouteEventBannerUI>(hudCanvas.gameObject);
            CareerLedgerUI careerLedgerUi = FindComponentOnOrInScene<CareerLedgerUI>(hudCanvas.gameObject);
            CareerEndingUI careerEndingUi = FindComponentOnOrInScene<CareerEndingUI>(hudCanvas.gameObject);

            Sprite passSprite = LoadSprite("Icon_ContractPass.png");
            Sprite failSprite = LoadSprite("Icon_ContractFail.png");
            Sprite heatSprite = LoadSprite("Icon_Heat.png");
            Sprite phoneSprite = LoadSprite("Icon_Phone.png");
            Sprite phoneMissedSprite = LoadSprite("Icon_PhoneMissed.png");

            // 1. Install & configure CustomerJobCallManager on WorkshopSystems
            CustomerJobCallManager jobCallManager = GetOrAddComponent<CustomerJobCallManager>(systemsObj);

            Transform audioChild = systemsObj.transform.Find("JobCallPhoneAudio");
            if (audioChild == null)
            {
                GameObject audioObj = new GameObject("JobCallPhoneAudio");
                audioObj.transform.SetParent(systemsObj.transform, false);
                audioChild = audioObj.transform;
            }
            AudioSource jobAudio = GetOrAddComponent<AudioSource>(audioChild.gameObject);
            jobAudio.playOnAwake = false;
            jobAudio.spatialBlend = 0f;
            jobAudio.loop = false;

            jobCallManager.ConfigureReferences(
                controller,
                contractManager,
                callbackManager,
                jobAudio,
                LoadClip("SFX_PhoneRing.wav"),
                LoadClip("SFX_PhoneHangup.wav"));
            EditorUtility.SetDirty(jobCallManager);

            // 2. Enlarge DiegeticWorkshopHUD elements cleanly
            UpdateDiegeticHud(hudCanvas.transform, diegeticHud, fontMedium, fontSemiBold);

            // 3. Rebuild PauseMenu_Modal (820x880 with Pause_ScrollView)
            RebuildPauseMenuModal(hudCanvas.transform, pauseMenu, controller, computerTerminal, fontSemiBold, fontBold);

            // 4. Rebuild WorkshopPC_TerminalModal (1740x960, 3 tabs only, NO ClientJobs, ScrollRects on all 3 tabs)
            RebuildComputerTerminalModal(
                hudCanvas.transform, computerTerminal, controller, catalog,
                fontRegular, fontMedium, fontSemiBold, fontBold,
                career, careerLedgerUi, stickerPrinter);

            // 5. Rebuild other Modals & WiringHUD with Spec v1 sizes + ScrollRects
            RebuildWiringPanel(hudCanvas.transform, wiringHud, controller, fontRegular, fontSemiBold);
            RebuildCatPanelModal(hudCanvas.transform, catPanelUi, catCare, controller, fontRegular, fontSemiBold, fontBold);
            RebuildCallbackPhoneModal(hudCanvas.transform, callbackPhoneUi, callbackManager, controller, fontRegular, fontSemiBold, fontBold, phoneSprite, phoneMissedSprite);
            RebuildContractResultModal(hudCanvas.transform, contractResultUi, controller, fontRegular, fontSemiBold, fontBold, passSprite, failSprite);
            RebuildDisputeModal(hudCanvas.transform, disputeModalUi, controller, fontRegular, fontSemiBold, fontBold, failSprite, heatSprite);
            RebuildRouteEventBanner(hudCanvas.transform, routeBannerUi, routeDirector, fontRegular, fontSemiBold, fontBold);
            RebuildCareerEndingModal(hudCanvas.transform, careerEndingUi, career, controller, fontRegular, fontSemiBold, fontBold);

            // 6. Install & build CustomerJobCallUI (StatusPill, RingBanner, OfferModal) on WorkshopHUD_Canvas
            CustomerJobCallUI jobCallUi = GetOrAddComponent<CustomerJobCallUI>(hudCanvas.gameObject);
            RebuildCustomerJobCallUi(hudCanvas.transform, jobCallUi, jobCallManager, controller, phoneSprite, fontRegular, fontSemiBold, fontBold);

            // Wire PauseMenu Esc modal guards
            if (pauseMenu != null)
            {
                pauseMenu.ConfigureModalGuards(jobCallUi, catPanelUi);
                EditorUtility.SetDirty(pauseMenu);
            }

            // 7. Enforce clean sibling order (preserving MobileControlsRoot untouched below StatusPill/RingBanner/Modals)
            EnforceHudCanvasSiblingOrder(hudCanvas.transform);

            AssertNoCityRoof2InActiveScene();

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);
            Debug.Log($"[ITGI UI v0.2.2] Updated Vehicle_Sandbox.unity additively (saved={saved}, StageV3_CityRoof_2=0).");
        }

        private static void UpdateDiegeticHud(Transform canvasRoot, DiegeticWorkshopHUD hud, Font fontMedium, Font fontSemiBold)
        {
            Transform modeTr = canvasRoot.Find("ModeStatusBadge");
            if (modeTr is RectTransform modeRt)
            {
                modeRt.anchorMin = new Vector2(0f, 1f);
                modeRt.anchorMax = new Vector2(0f, 1f);
                modeRt.offsetMin = new Vector2(24f, -76f);
                modeRt.offsetMax = new Vector2(260f, -20f);
                Transform dotTr = modeTr.Find("ModeStatusDot");
                if (dotTr is RectTransform dotRt)
                {
                    dotRt.offsetMin = new Vector2(18f, -6f);
                    dotRt.offsetMax = new Vector2(30f, 6f);
                }
                Text modeTxt = modeTr.Find("ModeStatusText")?.GetComponent<Text>();
                if (modeTxt != null)
                {
                    modeTxt.font = fontSemiBold;
                    modeTxt.fontSize = 20;
                    modeTxt.rectTransform.offsetMin = new Vector2(40f, 0f);
                    modeTxt.rectTransform.offsetMax = new Vector2(-14f, 0f);
                }
            }

            Transform holdTr = canvasRoot.Find("HoldingPartBadge");
            if (holdTr is RectTransform holdRt)
            {
                holdRt.anchorMin = new Vector2(0f, 1f);
                holdRt.anchorMax = new Vector2(0f, 1f);
                holdRt.offsetMin = new Vector2(272f, -76f);
                holdRt.offsetMax = new Vector2(652f, -20f);
                Text holdTxt = holdTr.Find("HoldingPartText")?.GetComponent<Text>();
                if (holdTxt != null)
                {
                    holdTxt.font = fontMedium;
                    holdTxt.fontSize = 19;
                    holdTxt.rectTransform.offsetMin = new Vector2(20f, 0f);
                    holdTxt.rectTransform.offsetMax = new Vector2(-20f, 0f);
                }
            }

            Transform promptTr = canvasRoot.Find("InteractPromptPill");
            if (promptTr != null)
            {
                HorizontalLayoutGroup hlg = promptTr.GetComponent<HorizontalLayoutGroup>();
                if (hlg != null)
                {
                    hlg.padding = new RectOffset(24, 24, 10, 10);
                }
                Text promptTxt = promptTr.Find("InteractPromptText")?.GetComponent<Text>();
                if (promptTxt != null)
                {
                    promptTxt.font = fontMedium;
                    promptTxt.fontSize = 20;
                    LayoutElement le = promptTxt.GetComponent<LayoutElement>();
                    if (le != null)
                    {
                        le.preferredHeight = 28f;
                    }
                }
            }

            Transform toastTr = canvasRoot.Find("ToastPill");
            if (toastTr is RectTransform toastRt)
            {
                toastRt.anchorMin = new Vector2(0.5f, 1f);
                toastRt.anchorMax = new Vector2(0.5f, 1f);
                toastRt.pivot = new Vector2(0.5f, 0.5f);
                toastRt.offsetMin = new Vector2(-360f, -76f);
                toastRt.offsetMax = new Vector2(360f, -20f);
                Image toastBg = toastTr.GetComponent<Image>();
                if (toastBg != null) toastBg.raycastTarget = false;
                Text toastTxt = toastTr.Find("ToastText")?.GetComponent<Text>();
                if (toastTxt != null)
                {
                    toastTxt.font = fontMedium;
                    toastTxt.fontSize = 20;
                    toastTxt.raycastTarget = false;
                }
            }

            if (hud != null)
            {
                SerializedObject soHud = new SerializedObject(hud);
                SerializedProperty mobileY = soHud.FindProperty("mobileInteractPromptOffsetY");
                if (mobileY != null)
                {
                    mobileY.floatValue = 136f;
                    soHud.ApplyModifiedPropertiesWithoutUndo();
                }
                EditorUtility.SetDirty(hud);
            }
        }

        private static void RebuildPauseMenuModal(
            Transform root,
            PauseMenuUI pauseMenu,
            WorkshopController controller,
            WorkshopComputerTerminalUI computerTerminal,
            Font fontSemiBold,
            Font fontBold)
        {
            DestroyImmediateIfFound(root, "PauseMenu_Modal");

            GameObject modalBackdrop = CreateBackdropDim("PauseMenu_Modal", root);
            GameObject card = CreateCleanSurface(
                "Pause_Card", modalBackdrop.transform, CleanSurfaceKind.GlassPanel,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-410f, -440f), new Vector2(410f, 440f));

            // Fixed Header (96px)
            CreateAnchoredText(
                "PauseTitle", card.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -48f), new Vector2(720f, 56f),
                "หยุดชั่วคราว", fontBold, 36, TextAnchor.MiddleCenter, CleanUITheme.TextPrimary);
            CreateHairlineDivider("PauseDivider", card.transform, new Vector2(32f, -96f), new Vector2(-32f, -94f));

            (ScrollRect pauseScroll, RectTransform content) = CreateStandardScrollView(
                "Pause_ScrollView", card.transform,
                new Vector2(24f, 24f), new Vector2(-24f, -106f),
                useGridLayout: false,
                padding: new RectOffset(12, 12, 12, 20),
                verticalSpacing: 18f);

            Button resumeBtn = CreateScrollButton("Pause_ResumeBtn", content, CleanSurfaceKind.ButtonPrimary, 96f, "เล่นต่อ", fontBold, 30, CleanUITheme.TextOnAmber, out _);
            Button starterBtn = CreateScrollButton("Pause_StarterCarBtn", content, CleanSurfaceKind.ButtonSecondary, 86f, "เสกรถเริ่มต้น", fontSemiBold, 26, CleanUITheme.TextPrimary, out _);
            Button clearBtn = CreateScrollButton("Pause_ClearBtn", content, CleanSurfaceKind.ButtonSecondary, 86f, "ล้างลานประกอบ", fontSemiBold, 26, CleanUITheme.TextPrimary, out _);
            Button mobileToggleBtn = CreateScrollButton("Pause_MobileControlsBtn", content, CleanSurfaceKind.ButtonSecondary, 86f, "ปุ่มมือถือ: อัตโนมัติ", fontSemiBold, 26, CleanUITheme.TextPrimary, out Text mobileToggleLbl);

            // Music Control Card (height 228)
            GameObject musicCard = CreateLayoutCard("Pause_MusicControlCard", content, CleanSurfaceKind.GlassCard, 228f);
            Text volumeLabel = CreateAnchoredText(
                "MusicVolumeLabel", musicCard.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -34f), new Vector2(-48f, 36f),
                "ระดับเสียงเพลง  40%", fontSemiBold, 24, TextAnchor.MiddleLeft, CleanUITheme.TextPrimary);

            Slider volumeSlider = CreateLargeSlider(
                "MusicVolumeSlider", musicCard.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -112f), new Vector2(-24f, -68f),
                MusicManager.DefaultVolume, handleDim: 56f);

            Button musicMuteBtn = CreateCleanButton(
                "Pause_MusicMuteBtn", musicCard.transform, CleanSurfaceKind.ButtonSecondary,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 54f), new Vector2(640f, 78f),
                "ปิดเสียงเพลง", fontSemiBold, 24, CleanUITheme.TextPrimary, out Text musicMuteLbl);

            Button menuBtn = CreateScrollButton("Pause_MainMenuBtn", content, CleanSurfaceKind.ButtonSecondary, 86f, "กลับหน้าหลัก", fontSemiBold, 26, CleanUITheme.TextPrimary, out _);
            Button quitBtn = CreateScrollButton("Pause_QuitBtn", content, CleanSurfaceKind.ButtonDanger, 88f, "ออกจากเกม", fontBold, 28, CleanUITheme.TextPrimary, out _);

            modalBackdrop.SetActive(false);

            if (pauseMenu != null)
            {
                pauseMenu.ConfigureReferences(controller, computerTerminal, modalBackdrop, resumeBtn, starterBtn, clearBtn, menuBtn, quitBtn, "MainMenu");
                pauseMenu.ConfigureMusicControls(volumeSlider, volumeLabel, musicMuteBtn, musicMuteLbl);
                pauseMenu.ConfigureMobileControlsToggle(mobileToggleBtn, mobileToggleLbl);
                pauseMenu.ConfigureScrollView(pauseScroll);
                EditorUtility.SetDirty(pauseMenu);
            }
        }

        private static void RebuildComputerTerminalModal(
            Transform root,
            WorkshopComputerTerminalUI terminalUi,
            WorkshopController controller,
            PartCatalogSO catalog,
            Font fontRegular,
            Font fontMedium,
            Font fontSemiBold,
            Font fontBold,
            CareerProgressManager career,
            CareerLedgerUI ledgerUi,
            StickerPrinter stickerPrinter)
        {
            DestroyImmediateIfFound(root, "WorkshopPC_TerminalModal");

            GameObject modalBackdrop = CreateBackdropDim("WorkshopPC_TerminalModal", root);
            GameObject window = CreateCleanSurface(
                "PC_Window", modalBackdrop.transform, CleanSurfaceKind.GlassPanel,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-870f, -480f), new Vector2(870f, 480f));

            // Header Bar (96px)
            GameObject dotObj = CreateCleanSurface(
                "PC_HeaderDot", window.transform, CleanSurfaceKind.StatusDot,
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(30f, -56f), new Vector2(46f, -40f));
            dotObj.GetComponent<Image>().color = CleanUITheme.AmberPrimary;

            CreateAnchoredText(
                "PC_Title", window.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(276f, -48f), new Vector2(420f, 52f),
                "คอมพิวเตอร์โรงรถ", fontBold, 32, TextAnchor.MiddleLeft, CleanUITheme.TextPrimary);

            GameObject moneyPill = CreateCleanSurface(
                "PC_MoneyPill", window.transform, CleanSurfaceKind.GlassCard,
                new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-824f, -80f), new Vector2(-494f, -16f));
            Text moneyTxt = CreateText("PC_MoneyText", moneyPill.transform, new Vector2(16f, 0f), new Vector2(-16f, 0f), "เงินคงเหลือ ฿500", fontSemiBold, 24, TextAnchor.MiddleCenter, CleanUITheme.TextAmber);

            GameObject repPill = CreateCleanSurface(
                "PC_RepPill", window.transform, CleanSurfaceKind.GlassCard,
                new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-478f, -80f), new Vector2(-248f, -16f));
            Text repTxt = CreateText("PC_RepText", repPill.transform, new Vector2(12f, 0f), new Vector2(-12f, 0f), "ชื่อเสียง 50", fontMedium, 22, TextAnchor.MiddleCenter, CleanUITheme.TextSecondary);

            Button closeBtn = CreateCleanButton(
                "PC_CloseBtn", window.transform, CleanSurfaceKind.ButtonDanger,
                new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-126f, -48f), new Vector2(196f, 68f),
                "ปิด [Esc]", fontBold, 24, CleanUITheme.TextPrimary, out _);

            CreateHairlineDivider("PC_HeaderDivider", window.transform, new Vector2(28f, -96f), new Vector2(-28f, -94f));

            // Main Tabs Row (84px) — ONLY 3 tabs (Tab_ClientJobs removed permanently!)
            GameObject mainTabsRow = new GameObject("PC_MainTabsRow");
            mainTabsRow.transform.SetParent(window.transform, false);
            RectTransform tabsRt = mainTabsRow.AddComponent<RectTransform>();
            tabsRt.anchorMin = new Vector2(0f, 1f);
            tabsRt.anchorMax = new Vector2(1f, 1f);
            tabsRt.offsetMin = new Vector2(28f, -190f);
            tabsRt.offsetMax = new Vector2(-28f, -106f);

            HorizontalLayoutGroup tabsHlg = mainTabsRow.AddComponent<HorizontalLayoutGroup>();
            tabsHlg.spacing = 16f;
            tabsHlg.childAlignment = TextAnchor.MiddleLeft;
            tabsHlg.childControlWidth = false;
            tabsHlg.childControlHeight = false;
            tabsHlg.childForceExpandWidth = false;
            tabsHlg.childForceExpandHeight = false;

            Button orderMainTab = CreateLayoutHorizontalButton("Tab_OrderParts", mainTabsRow.transform, CleanSurfaceKind.ButtonPrimary, new Vector2(340f, 76f), "สั่งซื้ออะไหล่", fontBold, 24, CleanUITheme.TextOnAmber, out Text orderMainLbl);
            Button stickerMainTab = CreateLayoutHorizontalButton("Tab_FakeStickers", mainTabsRow.transform, CleanSurfaceKind.ButtonSecondary, new Vector2(390f, 76f), "ปริ้นสติ๊กเกอร์ปลอม", fontBold, 24, CleanUITheme.TextPrimary, out Text stickerMainLbl);
            Button ledgerMainTab = CreateLayoutHorizontalButton("Tab_CareerLedger", mainTabsRow.transform, CleanSurfaceKind.ButtonSecondary, new Vector2(300f, 76f), "สมุดบัญชีอู่", fontBold, 24, CleanUITheme.TextPrimary, out Text ledgerMainLbl);

            // Active Job Status Bar (64px) + Abandon Job Button (200x56)
            GameObject jobStatusBar = CreateCleanSurface(
                "PC_ActiveJobStatusBar", window.transform, CleanSurfaceKind.GlassCard,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(28f, -262f), new Vector2(-28f, -198f));

            Text activeJobBar = CreateText(
                "PC_ActiveJobBar", jobStatusBar.transform,
                new Vector2(20f, 0f), new Vector2(-232f, 0f),
                "งานปัจจุบัน: ยังไม่มีงาน — รอรับสายลูกค้าที่โทรเข้ามา", fontRegular, 21, TextAnchor.MiddleLeft, CleanUITheme.TextSecondary);

            Button abandonJobBtn = CreateCleanButton(
                "PC_AbandonJobBtn", jobStatusBar.transform, CleanSurfaceKind.ButtonDanger,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-112f, 0f), new Vector2(200f, 56f),
                "ยกเลิกงาน", fontBold, 20, CleanUITheme.TextPrimary, out _);
            abandonJobBtn.gameObject.SetActive(false);

            // Shop Sub-Bar (84px)
            GameObject subBar = new GameObject("ShopSubBar");
            subBar.transform.SetParent(window.transform, false);
            RectTransform sbRt = subBar.AddComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(0f, 1f);
            sbRt.anchorMax = new Vector2(1f, 1f);
            sbRt.offsetMin = new Vector2(28f, -354f);
            sbRt.offsetMax = new Vector2(-28f, -270f);

            Button hwSubBtn = CreateCleanButton(
                "SubTab_Hardware", subBar.transform, CleanSurfaceKind.ButtonPrimary,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(190f, 0f), new Vector2(380f, 72f),
                "ร้านมาตรฐาน (ของแท้)", fontSemiBold, 23, CleanUITheme.TextOnAmber, out Text hwSubLbl);

            Button bmSubBtn = CreateCleanButton(
                "SubTab_BlackMarket", subBar.transform, CleanSurfaceKind.ButtonSecondary,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(586f, 0f), new Vector2(380f, 72f),
                "ตลาดมืด (ลด 40–60%)", fontSemiBold, 23, CleanUITheme.TextPrimary, out Text bmSubLbl);

            Button refreshBtn = CreateCleanButton(
                "Btn_RefreshDeals", subBar.transform, CleanSurfaceKind.ButtonSecondary,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-130f, 0f), new Vector2(260f, 72f),
                "สุ่มสินค้าใหม่", fontSemiBold, 23, CleanUITheme.TextPrimary, out _);
            refreshBtn.gameObject.SetActive(false);

            // === TAB VIEW 1: PARTS ORDER (2-Column ScrollRect Grid) ===
            GameObject partsGrid = new GameObject("PartsOrderGrid");
            partsGrid.transform.SetParent(window.transform, false);
            RectTransform pgRt = partsGrid.AddComponent<RectTransform>();
            pgRt.anchorMin = Vector2.zero;
            pgRt.anchorMax = Vector2.one;
            pgRt.offsetMin = new Vector2(28f, 24f);
            pgRt.offsetMax = new Vector2(-28f, -360f);

            (ScrollRect partsScroll, RectTransform partsContent) = CreateStandardScrollView(
                "PartsOrderScrollView", partsGrid.transform,
                Vector2.zero, Vector2.zero,
                useGridLayout: true,
                gridColumns: 2,
                gridCellSize: new Vector2(800f, 128f),
                gridSpacing: new Vector2(20f, 18f),
                padding: new RectOffset(12, 12, 12, 16));

            List<GameObject> pRows = new List<GameObject>();
            List<Image> pIcons = new List<Image>();
            List<Text> pNames = new List<Text>();
            List<Text> pMetas = new List<Text>();
            List<Button> pBtns = new List<Button>();
            List<Text> pBtnLabels = new List<Text>();

            int totalSlots = Mathf.Max(24, catalog != null ? catalog.Count : 24);
            for (int i = 0; i < totalSlots; i++)
            {
                GameObject card = CreateCleanSurface(
                    $"PartOrderRow_{i}", partsContent, CleanSurfaceKind.GlassCard,
                    new Vector2(0f, 1f), new Vector2(0f, 1f),
                    Vector2.zero, new Vector2(800f, 128f));

                Image icon = CreateIcon("Icon", card.transform, new Vector2(54f, 0f), new Vector2(72f, 72f), null);
                Text nameTxt = CreateText("Name", card.transform, new Vector2(108f, 62f), new Vector2(-264f, -12f), "อะไหล่", fontBold, 25, TextAnchor.MiddleLeft, CleanUITheme.TextPrimary);
                Text metaTxt = CreateText("Meta", card.transform, new Vector2(108f, 12f), new Vector2(-264f, -66f), "บนชั้นวาง: 0 ชิ้น", fontRegular, 20, TextAnchor.MiddleLeft, CleanUITheme.TextSecondary);

                Button orderBtn = CreateCleanButton(
                    "OrderBtn", card.transform, CleanSurfaceKind.ButtonPrimary,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(-132f, 0f), new Vector2(230f, 84f),
                    "สั่งซื้อ", fontBold, 24, CleanUITheme.TextOnAmber, out Text btnLbl);

                pRows.Add(card);
                pIcons.Add(icon);
                pNames.Add(nameTxt);
                pMetas.Add(metaTxt);
                pBtns.Add(orderBtn);
                pBtnLabels.Add(btnLbl);
            }

            // === TAB VIEW 2: FAKE SPEC STICKER PRINTING (Scrollable) ===
            GameObject stickerPanel = new GameObject("FakeStickerPanel");
            stickerPanel.transform.SetParent(window.transform, false);
            RectTransform spRt = stickerPanel.AddComponent<RectTransform>();
            spRt.anchorMin = Vector2.zero;
            spRt.anchorMax = Vector2.one;
            spRt.offsetMin = new Vector2(28f, 24f);
            spRt.offsetMax = new Vector2(-28f, -270f);

            (ScrollRect stickerScroll, RectTransform stickerContent) = CreateStandardScrollView(
                "StickerScrollView", stickerPanel.transform,
                Vector2.zero, Vector2.zero,
                useGridLayout: false,
                padding: new RectOffset(12, 12, 12, 20),
                verticalSpacing: 18f);

            CreateLayoutText(
                "StickerHint", stickerContent,
                "เลือกเกรดสติ๊กเกอร์ → สั่งปริ้น → เดินไปหยิบที่ถาดหน้าเครื่องปริ้น แล้วลากไปกด [Z] หรือปุ่มแปะทับชิ้นส่วนตลาดมืด",
                fontRegular, 22, TextAnchor.MiddleLeft, CleanUITheme.TextSecondary, minHeight: 54f);

            List<GameObject> sRows = new List<GameObject>();
            List<Text> sNames = new List<Text>();
            List<Text> sMetas = new List<Text>();
            List<Button> sBtns = new List<Button>();
            List<Text> sBtnLabels = new List<Text>();

            for (int i = 0; i < 2; i++)
            {
                GameObject card = CreateLayoutCard($"FakeStickerRow_{i}", stickerContent, CleanSurfaceKind.GlassCard, 190f);

                Text sName = CreateText(
                    "StickerName", card.transform,
                    new Vector2(28f, 96f), new Vector2(-344f, -18f),
                    "สติ๊กเกอร์ปลอม", fontBold, 28, TextAnchor.MiddleLeft, CleanUITheme.TextPrimary);

                Text sMeta = CreateText(
                    "StickerMeta", card.transform,
                    new Vector2(28f, 18f), new Vector2(-344f, -92f),
                    "รายละเอียดเกรดสติ๊กเกอร์", fontRegular, 22, TextAnchor.UpperLeft, CleanUITheme.TextSecondary);
                sMeta.horizontalOverflow = HorizontalWrapMode.Wrap;
                sMeta.verticalOverflow = VerticalWrapMode.Overflow;

                Button sBtn = CreateCleanButton(
                    "StickerPrintBtn", card.transform, CleanSurfaceKind.ButtonPrimary,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(-172f, 0f), new Vector2(300f, 92f),
                    "สั่งปริ้นสติ๊กเกอร์", fontBold, 25, CleanUITheme.TextOnAmber, out Text sBtnLbl);

                sRows.Add(card);
                sNames.Add(sName);
                sMetas.Add(sMeta);
                sBtns.Add(sBtn);
                sBtnLabels.Add(sBtnLbl);
            }

            GameObject stickerTipCard = CreateLayoutCard("StickerUsageTipCard", stickerContent, CleanSurfaceKind.GlassCard, 250f);
            CreateText(
                "StickerUsageTipTitle", stickerTipCard.transform,
                new Vector2(28f, 188f), new Vector2(-28f, -18f),
                "คำแนะนำการติดสติ๊กเกอร์ปลอมและปิดความเสี่ยง", fontBold, 24, TextAnchor.MiddleLeft, CleanUITheme.TextAmber);
            Text tipBody = CreateText(
                "StickerUsageTipBody", stickerTipCard.transform,
                new Vector2(28f, 18f), new Vector2(-28f, -66f),
                "• ใช้อะไหล่ตลาดมืดช่วยประหยัดทุนได้มาก แต่หากลูกค้าตรวจพบจะถูกปรับเงินเต็มจำนวนและเพิ่ม Heat\n" +
                "• แปะสติ๊กเกอร์ลงบนชิ้นส่วนตลาดมืดก่อนส่งงานเพื่อซ่อนสายตาลูกค้า (เกรดพรีเมียมช่วยลด Heat ด้วย)\n" +
                "• ระวังขับกระแทกแรงเกินไประหว่างทาง เพราะแรงสั่นสะเทือนอาจทำให้สติ๊กเกอร์หลุดลอกได้",
                fontRegular, 21, TextAnchor.UpperLeft, CleanUITheme.TextSecondary);
            tipBody.horizontalOverflow = HorizontalWrapMode.Wrap;

            stickerPanel.SetActive(false);

            // === TAB VIEW 3: CAREER LEDGER (Scrollable) ===
            GameObject ledgerPanel = new GameObject("CareerLedgerPanel");
            ledgerPanel.transform.SetParent(window.transform, false);
            RectTransform lpRt = ledgerPanel.AddComponent<RectTransform>();
            lpRt.anchorMin = Vector2.zero;
            lpRt.anchorMax = Vector2.one;
            lpRt.offsetMin = new Vector2(28f, 24f);
            lpRt.offsetMax = new Vector2(-28f, -270f);

            (ScrollRect ledgerScroll, RectTransform ledgerContent) = CreateStandardScrollView(
                "LedgerScrollView", ledgerPanel.transform,
                Vector2.zero, Vector2.zero,
                useGridLayout: false,
                padding: new RectOffset(12, 12, 12, 20),
                verticalSpacing: 18f);

            GameObject summaryCard = CreateLayoutCard("LedgerSummaryCard", ledgerContent, CleanSurfaceKind.GlassCard, 210f);
            Text ledgerDay = CreateText("LedgerDay", summaryCard.transform, new Vector2(28f, 142f), new Vector2(-28f, -16f), "วันที่ 1/30 ของรอบอาชีพ", fontBold, 32, TextAnchor.MiddleLeft, CleanUITheme.TextAmber);
            Text ledgerScore = CreateText("LedgerScore", summaryCard.transform, new Vector2(28f, 84f), new Vector2(-28f, -74f), string.Empty, fontSemiBold, 25, TextAnchor.MiddleLeft, CleanUITheme.TextPrimary);
            Text ledgerGrade = CreateText("LedgerGrade", summaryCard.transform, new Vector2(28f, 20f), new Vector2(-28f, -132f), string.Empty, fontRegular, 22, TextAnchor.MiddleLeft, CleanUITheme.TextSecondary);

            GameObject goalsCard = CreateLayoutCard("LedgerGoalsCard", ledgerContent, CleanSurfaceKind.GlassCard, 300f);
            CreateText("LedgerGoalsHeader", goalsCard.transform, new Vector2(28f, 242f), new Vector2(-28f, -16f), "เป้าหมายรอบอาชีพ (6 ข้อ)", fontBold, 24, TextAnchor.MiddleLeft, CleanUITheme.TextAmber);
            Text ledgerGoals = CreateText("LedgerGoals", goalsCard.transform, new Vector2(28f, 18f), new Vector2(-28f, -64f), string.Empty, fontRegular, 23, TextAnchor.UpperLeft, CleanUITheme.TextPrimary);
            ledgerGoals.horizontalOverflow = HorizontalWrapMode.Wrap;

            GameObject countersCard = CreateLayoutCard("LedgerCountersCard", ledgerContent, CleanSurfaceKind.GlassCard, 260f);
            CreateText("LedgerCountersHeader", countersCard.transform, new Vector2(28f, 202f), new Vector2(-28f, -16f), "สถิติรวมของอู่", fontBold, 24, TextAnchor.MiddleLeft, CleanUITheme.TextAmber);
            Text ledgerCounters = CreateText("LedgerCounters", countersCard.transform, new Vector2(28f, 18f), new Vector2(-28f, -64f), string.Empty, fontRegular, 22, TextAnchor.UpperLeft, CleanUITheme.TextSecondary);
            ledgerCounters.horizontalOverflow = HorizontalWrapMode.Wrap;

            ledgerPanel.SetActive(false);
            modalBackdrop.SetActive(false);

            if (terminalUi != null)
            {
                terminalUi.ConfigureReferences(
                    controller, modalBackdrop, moneyTxt, repTxt, activeJobBar,
                    orderMainTab, orderMainLbl, null, null,
                    subBar, hwSubBtn, hwSubLbl, bmSubBtn, bmSubLbl, refreshBtn, closeBtn,
                    partsGrid, null,
                    pRows, pIcons, pNames, pMetas, pBtns, pBtnLabels,
                    new List<GameObject>(), new List<Text>(), new List<Text>(), new List<Button>(), new List<Text>(),
                    stickerPrinter, stickerMainTab, stickerMainLbl, stickerPanel,
                    sRows, sNames, sMetas, sBtns, sBtnLabels);

                terminalUi.ConfigureScrollAndAbandon(abandonJobBtn, partsScroll, stickerScroll, ledgerScroll);
                terminalUi.RegisterLedgerTab(ledgerMainTab, ledgerMainLbl, ledgerPanel, ledgerUi);
                EditorUtility.SetDirty(terminalUi);
            }

            if (ledgerUi != null)
            {
                ledgerUi.ConfigureReferences(career, ledgerPanel, ledgerDay, ledgerScore, ledgerGrade, ledgerGoals, ledgerCounters);
                EditorUtility.SetDirty(ledgerUi);
            }
        }

        private static void RebuildWiringPanel(Transform root, WiringHUD wiringHud, WorkshopController controller, Font fontRegular, Font fontSemiBold)
        {
            DestroyImmediateIfFound(root, "WiringHUD_Panel");

            GameObject panel = CreateCleanSurface(
                "WiringHUD_Panel", root, CleanSurfaceKind.GlassPanel,
                new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-524f, -640f), new Vector2(-24f, -20f));
            // Use explicit pivot (1, 1) and pos (-24, -20), size (500, 620)
            RectTransform panelRt = panel.GetComponent<RectTransform>();
            panelRt.pivot = new Vector2(1f, 1f);
            panelRt.anchoredPosition = new Vector2(-24f, -20f);
            panelRt.sizeDelta = new Vector2(500f, 620f);

            Text header = CreateAnchoredText("Header", panel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(452f, 40f), "ขั้นที่ 1: คลิกเบาะคนขับ หรือ สวิตช์ควบคุม", fontSemiBold, 21, TextAnchor.MiddleLeft, CleanUITheme.TextPrimary);
            Text bindTxt = CreateAnchoredText("Binding", panel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(452f, 30f), "สัญญาณ [Q/E/ลูกกลิ้ง]: คันเร่ง", fontRegular, 19, TextAnchor.MiddleLeft, CleanUITheme.TextSecondary);

            List<Button> bindBtns = new List<Button>();
            List<Image> bindBgs = new List<Image>();
            for (int i = 0; i < InputBindings.All.Length; i++)
            {
                int col = i % 3;
                int row = i / 3;
                float bx = -152f + col * 152f;
                float by = -126f - row * 68f;
                bool isFirst = i == 0;
                Button b = CreateCleanButton(
                    $"Bind_{InputBindings.All[i]}", panel.transform,
                    isFirst ? CleanSurfaceKind.ButtonPrimary : CleanSurfaceKind.ButtonSecondary,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(bx, by), new Vector2(144f, 60f),
                    CleanUITheme.LocalizeBindingName(InputBindings.All[i]),
                    fontSemiBold, 19, isFirst ? CleanUITheme.TextOnAmber : CleanUITheme.TextPrimary, out _);
                bindBtns.Add(b);
                bindBgs.Add(b.GetComponent<Image>());
            }

            Button clearSrcBtn = CreateCleanButton("ClearSource", panel.transform, CleanSurfaceKind.ButtonSecondary, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-114f, -338f), new Vector2(216f, 66f), "ล้างจุดต้นทาง", fontSemiBold, 20, CleanUITheme.TextPrimary, out _);
            Button exitBtn = CreateCleanButton("ExitWire", panel.transform, CleanSurfaceKind.ButtonPrimary, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(114f, -338f), new Vector2(216f, 66f), "เสร็จสิ้น [C]", fontSemiBold, 20, CleanUITheme.TextOnAmber, out _);

            CreateHairlineDivider("WireDivider", panel.transform, new Vector2(24f, -384f), new Vector2(-24f, -382f));

            (ScrollRect wireScroll, RectTransform wireContent) = CreateStandardScrollView(
                "Wiring_WireListScrollView", panel.transform,
                new Vector2(20f, 18f), new Vector2(-20f, -392f),
                useGridLayout: false,
                padding: new RectOffset(6, 6, 4, 8),
                verticalSpacing: 8f);

            Text wireList = CreateLayoutText("WireList", wireContent, "ยังไม่มีสายควบคุมที่เชื่อมต่อ", fontRegular, 19, TextAnchor.UpperLeft, CleanUITheme.TextSecondary, minHeight: 160f);

            panel.SetActive(false);

            if (wiringHud != null)
            {
                wiringHud.ConfigureReferences(controller, panel, header, bindTxt, wireList, clearSrcBtn, exitBtn, bindBtns, bindBgs);
                wiringHud.ConfigureScrollView(wireScroll);
                SerializedObject soWiring = new SerializedObject(wiringHud);
                SerializedProperty offsetProp = soWiring.FindProperty("mobileTopOffsetY");
                if (offsetProp != null)
                {
                    offsetProp.floatValue = 116f;
                    soWiring.ApplyModifiedPropertiesWithoutUndo();
                }
                EditorUtility.SetDirty(wiringHud);
            }
        }

        private static void RebuildCatPanelModal(
            Transform root,
            CatPanelUI catPanelUi,
            CatCareManager catCare,
            WorkshopController controller,
            Font fontRegular,
            Font fontSemiBold,
            Font fontBold)
        {
            DestroyImmediateIfFound(root, "CatPanel_Panel");

            GameObject backdrop = CreateBackdropDim("CatPanel_Panel", root);
            GameObject card = CreateCleanSurface("Cat_Card", backdrop.transform, CleanSurfaceKind.GlassPanel,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-490f, -430f), new Vector2(490f, 430f));

            Text title = CreateAnchoredText("CatTitle", card.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -44f), new Vector2(540f, 48f), "แมวอู่: ส้ม", fontBold, 32, TextAnchor.MiddleCenter, CleanUITheme.TextAmber);
            Text money = CreateAnchoredText("CatMoney", card.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(180f, -44f), new Vector2(280f, 36f), string.Empty, fontSemiBold, 22, TextAnchor.MiddleLeft, CleanUITheme.TextSecondary);
            Text sickBadge = CreateAnchoredText("CatSickBadge", card.transform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-120f, -44f), new Vector2(180f, 36f), "ป่วย", fontSemiBold, 22, TextAnchor.MiddleRight, CleanUITheme.TextDanger);

            Image healthFill = CreateTimerBar(card.transform, "CatHealthFill", Vector2.zero, Vector2.zero);
            Image fatnessFill = CreateTimerBar(card.transform, "CatFatnessFill", Vector2.zero, Vector2.zero);
            Image moodFill = CreateTimerBar(card.transform, "CatMoodFill", Vector2.zero, Vector2.zero);

            CreateCatBarRow(card.transform, "CatHealthRow", "สุขภาพ", 110f, fontSemiBold, healthFill, CleanUITheme.SuccessEmerald, out Text healthValue);
            CreateCatBarRow(card.transform, "CatFatnessRow", "ความอ้วน", 156f, fontSemiBold, fatnessFill, CleanUITheme.AmberPrimary, out Text fatnessValue);
            CreateCatBarRow(card.transform, "CatMoodRow", "อารมณ์", 202f, fontSemiBold, moodFill, new Color(0.45f, 0.72f, 0.95f), out Text moodValue);

            Text fatnessLevel = CreateAnchoredText("CatFatnessLevel", card.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -248f), new Vector2(900f, 34f), string.Empty, fontSemiBold, 22, TextAnchor.MiddleCenter, CleanUITheme.TextPrimary);
            Text hint = CreateAnchoredText("CatHint", card.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -284f), new Vector2(900f, 30f), string.Empty, fontRegular, 20, TextAnchor.MiddleCenter, CleanUITheme.TextMuted);

            (ScrollRect shopScroll, RectTransform shopContent) = CreateStandardScrollView(
                "CatShopScrollView", card.transform,
                new Vector2(36f, 174f), new Vector2(-36f, -310f),
                useGridLayout: false,
                padding: new RectOffset(8, 8, 8, 12),
                verticalSpacing: 14f);

            Button[] buyButtons = new Button[4];
            Text[] buyLabels = new Text[4];
            for (int i = 0; i < 4; i++)
            {
                buyButtons[i] = CreateScrollButton($"CatBuyBtn_{i}", shopContent, CleanSurfaceKind.ButtonSecondary, 84f, string.Empty, fontSemiBold, 24, CleanUITheme.TextPrimary, out Text label);
                label.alignment = TextAnchor.MiddleLeft;
                label.rectTransform.offsetMin = new Vector2(24f, 6f);
                label.rectTransform.offsetMax = new Vector2(-24f, -6f);
                buyLabels[i] = label;
            }

            Button playBtn = CreateCleanButton("CatPlayBtn", card.transform, CleanSurfaceKind.ButtonPrimary,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-290f, 108f), new Vector2(280f, 80f),
                "เล่นกับแมว", fontBold, 23, CleanUITheme.TextOnAmber, out _);
            Button ridesBtn = CreateCleanButton("CatRidesBtn", card.transform, CleanSurfaceKind.ButtonSecondary,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(36f, 108f), new Vector2(340f, 80f),
                string.Empty, fontSemiBold, 23, CleanUITheme.TextPrimary, out Text ridesLabel);
            Button closeBtn = CreateCleanButton("CatCloseBtn", card.transform, CleanSurfaceKind.ButtonSecondary,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(328f, 108f), new Vector2(210f, 80f),
                "ปิด", fontSemiBold, 23, CleanUITheme.TextPrimary, out _);

            Text rank = CreateAnchoredText("CatRank", card.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 36f), new Vector2(900f, 34f), string.Empty, fontRegular, 20, TextAnchor.MiddleCenter, CleanUITheme.TextSecondary);

            backdrop.SetActive(false);

            if (catPanelUi != null)
            {
                catPanelUi.ConfigureReferences(
                    catCare, controller, backdrop, title, sickBadge, fatnessLevel, hint, rank, money,
                    healthFill, fatnessFill, moodFill, healthValue, fatnessValue, moodValue,
                    buyButtons, buyLabels, playBtn, ridesBtn, ridesLabel, closeBtn);
                catPanelUi.ConfigureScrollView(shopScroll);
                EditorUtility.SetDirty(catPanelUi);
            }
        }

        private static void RebuildCallbackPhoneModal(
            Transform root,
            CallbackPhoneUI phoneUi,
            CallbackComplaintManager manager,
            WorkshopController controller,
            Font fontRegular,
            Font fontSemiBold,
            Font fontBold,
            Sprite phoneSprite,
            Sprite phoneMissedSprite)
        {
            DestroyImmediateIfFound(root, "CallbackPhone_Panel");

            GameObject backdrop = CreateBackdropDim("CallbackPhone_Panel", root);
            GameObject card = CreateCleanSurface("Callback_Card", backdrop.transform, CleanSurfaceKind.GlassPanel,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-540f, -410f), new Vector2(540f, 410f));

            // ---------- RING PHASE ----------
            GameObject ringPhase = CreatePhaseRoot("RingPhase", card.transform);
            Text ringHeader = CreateAnchoredText("RingHeader", ringPhase.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -56f), new Vector2(960f, 52f), "สายเข้าจาก ลูกค้า", fontBold, 34, TextAnchor.MiddleCenter, CleanUITheme.TextAmber);
            Text ringSub = CreateAnchoredText("RingSub", ringPhase.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -112f), new Vector2(960f, 38f), "ลูกค้าโทรกลับมาหลังส่งงาน — รับสายก่อนสายตัด", fontRegular, 22, TextAnchor.MiddleCenter, CleanUITheme.TextSecondary);
            Image phoneIcon = CreateAnchoredIcon("PhoneIcon", ringPhase.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 60f), new Vector2(140f, 140f), phoneSprite).GetComponent<Image>();
            Image ringFill = CreateTimerBar(ringPhase.transform, "RingTimerFill", new Vector2(0f, 200f), new Vector2(860f, 12f));
            Text ringTimer = CreateAnchoredText("RingTimerText", ringPhase.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 232f), new Vector2(220f, 36f), "12 วิ", fontSemiBold, 22, TextAnchor.MiddleCenter, CleanUITheme.TextSecondary);
            Button acceptBtn = CreateCleanButton("AcceptCallBtn", ringPhase.transform, CleanSurfaceKind.ButtonPrimary,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-190f, 92f), new Vector2(320f, 92f),
                "รับสาย", fontBold, 28, CleanUITheme.TextOnAmber, out _);
            Button declineBtn = CreateCleanButton("DeclineCallBtn", ringPhase.transform, CleanSurfaceKind.ButtonSecondary,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(190f, 92f), new Vector2(320f, 92f),
                "ไม่รับ", fontSemiBold, 28, CleanUITheme.TextPrimary, out _);

            // ---------- ANSWER PHASE (Scrollable) ----------
            GameObject answerPhase = CreatePhaseRoot("AnswerPhase", card.transform);
            CreateAnchoredText("AnswerHeader", answerPhase.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -44f), new Vector2(980f, 44f), "เรื่องที่ลูกค้าฟ้อง", fontBold, 28, TextAnchor.MiddleCenter, CleanUITheme.TextAmber);
            Text contractLabel = CreateAnchoredText("ContractLabel", answerPhase.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -86f), new Vector2(980f, 32f), string.Empty, fontSemiBold, 21, TextAnchor.MiddleCenter, CleanUITheme.TextSecondary);
            Text answerHint = CreateAnchoredText("AnswerHint", answerPhase.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -120f), new Vector2(980f, 28f), "เลือกข้อที่ลูกค้าจะเชื่อที่สุด (ความเนียนถูกซ่อนไว้จนวางสาย)", fontRegular, 20, TextAnchor.MiddleCenter, CleanUITheme.TextMuted);

            (ScrollRect answerScroll, RectTransform answerContent) = CreateStandardScrollView(
                "Callback_AnswerScrollView", answerPhase.transform,
                new Vector2(36f, 84f), new Vector2(-36f, -148f),
                useGridLayout: false,
                padding: new RectOffset(8, 8, 8, 12),
                verticalSpacing: 16f);

            Text complaint = CreateLayoutText("ComplaintText", answerContent, string.Empty, fontRegular, 24, TextAnchor.UpperLeft, CleanUITheme.TextPrimary, minHeight: 110f);

            Button[] answerButtons = new Button[CallbackComplaints.AnswerCount];
            Text[] answerLabels = new Text[CallbackComplaints.AnswerCount];
            for (int i = 0; i < CallbackComplaints.AnswerCount; i++)
            {
                answerButtons[i] = CreateScrollButton($"AnswerBtn_{i}", answerContent, CleanSurfaceKind.ButtonSecondary, 112f, string.Empty, fontRegular, 23, CleanUITheme.TextPrimary, out Text label);
                label.alignment = TextAnchor.MiddleLeft;
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                label.verticalOverflow = VerticalWrapMode.Overflow;
                label.rectTransform.offsetMin = new Vector2(22f, 8f);
                label.rectTransform.offsetMax = new Vector2(-22f, -8f);
                answerLabels[i] = label;
            }

            Image answerFill = CreateTimerBar(answerPhase.transform, "AnswerTimerFill", new Vector2(0f, 54f), new Vector2(940f, 12f));
            Text answerTimer = CreateAnchoredText("AnswerTimerText", answerPhase.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 24f), new Vector2(200f, 30f), "20 วิ", fontSemiBold, 22, TextAnchor.MiddleCenter, CleanUITheme.TextSecondary);

            // ---------- RESULT PHASE (Scrollable) ----------
            GameObject resultPhase = CreatePhaseRoot("ResultPhase", card.transform);
            Image resultIcon = CreateAnchoredIcon("ResultStatusIcon", resultPhase.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-220f, -64f), new Vector2(64f, 64f), phoneSprite).GetComponent<Image>();
            Text resultTitle = CreateAnchoredText("ResultTitle", resultPhase.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(40f, -64f), new Vector2(620f, 52f), "ลูกค้าเชื่อ", fontBold, 34, TextAnchor.MiddleCenter, CleanUITheme.SuccessEmerald);

            (ScrollRect resultScroll, RectTransform resultContent) = CreateStandardScrollView(
                "Callback_ResultScrollView", resultPhase.transform,
                new Vector2(48f, 148f), new Vector2(-48f, -124f),
                useGridLayout: false,
                padding: new RectOffset(12, 12, 16, 16),
                verticalSpacing: 20f);

            Text resultSmoothness = CreateLayoutText("ResultSmoothness", resultContent, string.Empty, fontRegular, 23, TextAnchor.MiddleCenter, CleanUITheme.TextSecondary, minHeight: 96f);
            Text resultStats = CreateLayoutText("ResultStats", resultContent, string.Empty, fontSemiBold, 25, TextAnchor.MiddleCenter, CleanUITheme.TextAmber, minHeight: 54f);
            Text resultSummary = CreateLayoutText("ResultSummary", resultContent, string.Empty, fontRegular, 23, TextAnchor.UpperCenter, CleanUITheme.TextPrimary, minHeight: 110f);

            Button hangupBtn = CreateCleanButton("HangupBtn", resultPhase.transform, CleanSurfaceKind.ButtonSecondary,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 76f), new Vector2(320f, 88f),
                "วางสาย", fontBold, 26, CleanUITheme.TextPrimary, out _);

            // ---------- COVER-UP PHASE (Scrollable) ----------
            GameObject coverUpPhase = CreatePhaseRoot("CoverUpPhase", card.transform);
            Text coverUpHeader = CreateAnchoredText("CoverUpHeader", coverUpPhase.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -52f), new Vector2(960f, 44f), "ลูกค้าจับได้! จะปิดเรื่องยังไง?", fontBold, 28, TextAnchor.MiddleCenter, CleanUITheme.TextDanger);
            Text coverUpHint = CreateAnchoredText("CoverUpHint", coverUpPhase.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -96f), new Vector2(960f, 32f), string.Empty, fontRegular, 21, TextAnchor.MiddleCenter, CleanUITheme.TextMuted);

            (ScrollRect coverUpScroll, RectTransform coverUpContent) = CreateStandardScrollView(
                "Callback_CoverUpScrollView", coverUpPhase.transform,
                new Vector2(36f, 42f), new Vector2(-36f, -132f),
                useGridLayout: false,
                padding: new RectOffset(8, 8, 12, 16),
                verticalSpacing: 18f);

            Button[] coverUpButtons = new Button[3];
            Text[] coverUpLabels = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                coverUpButtons[i] = CreateScrollButton($"CoverUpBtn_{i}", coverUpContent, CleanSurfaceKind.ButtonSecondary, 128f, string.Empty, fontSemiBold, 24, CleanUITheme.TextPrimary, out Text coverLabel);
                coverLabel.alignment = TextAnchor.MiddleLeft;
                coverLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
                coverLabel.verticalOverflow = VerticalWrapMode.Overflow;
                coverLabel.rectTransform.offsetMin = new Vector2(22f, 8f);
                coverLabel.rectTransform.offsetMax = new Vector2(-22f, -8f);
                coverUpLabels[i] = coverLabel;
            }

            coverUpPhase.SetActive(false);
            ringPhase.SetActive(false);
            answerPhase.SetActive(false);
            resultPhase.SetActive(false);
            backdrop.SetActive(false);

            GameObject audioObj = new GameObject("CallbackPhoneAudio");
            audioObj.transform.SetParent(card.transform, false);
            AudioSource phoneAudio = audioObj.AddComponent<AudioSource>();
            phoneAudio.playOnAwake = false;
            phoneAudio.spatialBlend = 0f;
            phoneAudio.loop = false;

            if (manager != null)
            {
                SerializedObject soMgr = new SerializedObject(manager);
                SimulationManager sim = soMgr.FindProperty("simulationManager")?.objectReferenceValue as SimulationManager;
                manager.ConfigureReferences(
                    controller, sim, controller != null ? controller.Contracts : null,
                    controller != null ? controller.Economy : null,
                    controller != null ? controller.Heat : null,
                    phoneAudio,
                    LoadClip("SFX_PhoneRing.wav"),
                    LoadClip("SFX_PhoneHangup.wav"),
                    LoadClip("SFX_CustomerSigh.wav"));
                EditorUtility.SetDirty(manager);
            }

            if (phoneUi != null)
            {
                phoneUi.ConfigureReferences(
                    manager, controller, backdrop, ringPhase, answerPhase, resultPhase,
                    phoneIcon, ringHeader, ringSub, ringFill, ringTimer, acceptBtn, declineBtn,
                    complaint, contractLabel, answerHint, answerFill, answerTimer,
                    answerButtons, answerLabels,
                    resultTitle, resultSmoothness, resultStats, resultSummary, hangupBtn,
                    coverUpPhase, coverUpHeader, coverUpHint, coverUpButtons, coverUpLabels,
                    resultIcon, phoneSprite, phoneMissedSprite);
                phoneUi.ConfigureScrollViews(answerScroll, coverUpScroll, resultScroll);
                EditorUtility.SetDirty(phoneUi);
            }
        }

        private static void RebuildContractResultModal(
            Transform root,
            ContractResultUI resultUi,
            WorkshopController controller,
            Font fontRegular,
            Font fontSemiBold,
            Font fontBold,
            Sprite passSprite,
            Sprite failSprite)
        {
            DestroyImmediateIfFound(root, "ContractResultModal_Panel");

            GameObject backdrop = CreateBackdropDim("ContractResultModal_Panel", root);
            GameObject modal = CreateCleanSurface("Result_Card", backdrop.transform, CleanSurfaceKind.GlassPanel,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-480f, -340f), new Vector2(480f, 340f));

            Image badge = CreateAnchoredIcon("Badge", modal.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(72f, -64f), new Vector2(72f, 72f), passSprite).GetComponent<Image>();
            Text header = CreateAnchoredText("Header", modal.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(48f, -64f), new Vector2(720f, 52f), "ส่งงานสำเร็จ!", fontBold, 32, TextAnchor.MiddleLeft, CleanUITheme.SuccessEmerald);

            (ScrollRect resultScroll, RectTransform resultContent) = CreateStandardScrollView(
                "Result_ScrollView", modal.transform,
                new Vector2(40f, 196f), new Vector2(-40f, -124f),
                useGridLayout: false,
                padding: new RectOffset(8, 8, 8, 12),
                verticalSpacing: 12f);

            Text summary = CreateLayoutText("Summary", resultContent, string.Empty, fontRegular, 24, TextAnchor.UpperLeft, CleanUITheme.TextPrimary, minHeight: 220f);
            Text payout = CreateAnchoredText("Payout", modal.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 152f), new Vector2(840f, 44f), string.Empty, fontBold, 26, TextAnchor.MiddleCenter, CleanUITheme.TextAmber);
            Button closeBtn = CreateCleanButton("CloseResultBtn", modal.transform, CleanSurfaceKind.ButtonPrimary, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 74f), new Vector2(340f, 88f), "ดำเนินการต่อ", fontBold, 28, CleanUITheme.TextOnAmber, out _);

            backdrop.SetActive(false);

            if (resultUi != null)
            {
                resultUi.ConfigureReferences(controller, backdrop, badge, passSprite, failSprite, header, payout, summary, closeBtn);
                resultUi.ConfigureScrollView(resultScroll);
                EditorUtility.SetDirty(resultUi);
            }
        }

        private static void RebuildDisputeModal(
            Transform root,
            DisputeModalUI disputeUi,
            WorkshopController controller,
            Font fontRegular,
            Font fontSemiBold,
            Font fontBold,
            Sprite failSprite,
            Sprite heatSprite)
        {
            DestroyImmediateIfFound(root, "DisputeModal_Panel");

            GameObject backdrop = CreateBackdropDim("DisputeModal_Panel", root);
            GameObject modal = CreateCleanSurface("Dispute_Card", backdrop.transform, CleanSurfaceKind.GlassPanel,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-540f, -410f), new Vector2(540f, 410f));

            CreateAnchoredIcon("FailIcon", modal.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(64f, -56f), new Vector2(64f, 64f), failSprite);
            CreateAnchoredIcon("HeatIcon", modal.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-64f, -56f), new Vector2(56f, 56f), heatSprite);
            Text header = CreateAnchoredText("Header", modal.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -56f), new Vector2(780f, 50f), "ข้อพิพาทกับลูกค้า", fontBold, 32, TextAnchor.MiddleCenter, CleanUITheme.TextDanger);

            (ScrollRect disputeScroll, RectTransform disputeContent) = CreateStandardScrollView(
                "Dispute_ScrollView", modal.transform,
                new Vector2(36f, 32f), new Vector2(-36f, -110f),
                useGridLayout: false,
                padding: new RectOffset(8, 8, 8, 16),
                verticalSpacing: 16f);

            Text summary = CreateLayoutText("Summary", disputeContent, string.Empty, fontRegular, 23, TextAnchor.UpperLeft, CleanUITheme.TextPrimary, minHeight: 160f);

            Button payBtn = CreateScrollButton("Choice_PayFine", disputeContent, CleanSurfaceKind.ButtonSecondary, 108f, "จ่ายค่าปรับ", fontSemiBold, 23, CleanUITheme.TextPrimary, out Text payTxt);
            Button fleeBtn = CreateScrollButton("Choice_RefuseFlee", disputeContent, CleanSurfaceKind.ButtonPrimary, 108f, "ปฏิเสธแล้วหนี", fontBold, 23, CleanUITheme.TextOnAmber, out Text fleeTxt);
            Button gangBtn = CreateScrollButton("Choice_HireGang", disputeContent, CleanSurfaceKind.ButtonDanger, 108f, "จ้างแก๊งทวงเงิน", fontSemiBold, 23, CleanUITheme.TextPrimary, out Text gangTxt);

            backdrop.SetActive(false);

            if (disputeUi != null)
            {
                disputeUi.ConfigureReferences(controller, backdrop, header, summary, payBtn, payTxt, fleeBtn, fleeTxt, gangBtn, gangTxt);
                disputeUi.ConfigureScrollView(disputeScroll);
                EditorUtility.SetDirty(disputeUi);
            }
        }

        private static void RebuildRouteEventBanner(
            Transform root,
            RouteEventBannerUI bannerUi,
            RouteEventDirector director,
            Font fontRegular,
            Font fontSemiBold,
            Font fontBold)
        {
            DestroyImmediateIfFound(root, "RouteEventBanner");
            DestroyImmediateIfFound(root, "RouteEventChoiceCard");

            GameObject banner = CreateCleanSurface("RouteEventBanner", root, CleanSurfaceKind.GlassPill,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-380f, -108f), new Vector2(380f, -20f));
            Text bannerTitle = CreateAnchoredText("BannerTitle", banner.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -30f), new Vector2(720f, 38f), string.Empty, fontBold, 24, TextAnchor.MiddleCenter, CleanUITheme.TextAmber);
            Text bannerSub = CreateAnchoredText("BannerSub", banner.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -64f), new Vector2(720f, 28f), string.Empty, fontRegular, 18, TextAnchor.MiddleCenter, CleanUITheme.TextSecondary);
            banner.SetActive(false);

            GameObject choice = CreateCleanSurface("RouteEventChoiceCard", root, CleanSurfaceKind.GlassPanel,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-470f, -290f), new Vector2(470f, 290f));
            Text choiceTitle = CreateAnchoredText("ChoiceTitle", choice.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -44f), new Vector2(860f, 44f), string.Empty, fontBold, 30, TextAnchor.MiddleCenter, CleanUITheme.TextAmber);
            Text choicePrompt = CreateAnchoredText("ChoicePrompt", choice.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -94f), new Vector2(860f, 40f), string.Empty, fontRegular, 23, TextAnchor.MiddleCenter, CleanUITheme.TextPrimary);

            Button[] buttons = new Button[3];
            Text[] labels = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                float y = -182f - i * 102f;
                buttons[i] = CreateCleanButton($"RouteChoiceBtn_{i}", choice.transform, CleanSurfaceKind.ButtonSecondary,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(860f, 88f),
                    string.Empty, fontSemiBold, 24, CleanUITheme.TextPrimary, out Text label);
                labels[i] = label;
            }

            Image timerFill = CreateTimerBar(choice.transform, "RouteChoiceTimer", new Vector2(0f, 24f), new Vector2(860f, 10f));
            choice.SetActive(false);

            if (bannerUi != null)
            {
                bannerUi.ConfigureReferences(director, banner, bannerTitle, bannerSub, choice, choiceTitle, choicePrompt, buttons, labels, timerFill);
                EditorUtility.SetDirty(bannerUi);
            }
        }

        private static void RebuildCareerEndingModal(
            Transform root,
            CareerEndingUI endingUi,
            CareerProgressManager career,
            WorkshopController controller,
            Font fontRegular,
            Font fontSemiBold,
            Font fontBold)
        {
            DestroyImmediateIfFound(root, "CareerEnding_Panel");

            GameObject backdrop = CreateBackdropDim("CareerEnding_Panel", root);
            GameObject card = CreateCleanSurface("CareerEnding_Card", backdrop.transform, CleanSurfaceKind.GlassPanel,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-560f, -420f), new Vector2(560f, 420f));

            Text grade = CreateAnchoredText("EndingGrade", card.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -56f), new Vector2(960f, 68f), "อันดับ S", fontBold, 48, TextAnchor.MiddleCenter, CleanUITheme.SuccessEmerald);
            Text endingLine = CreateAnchoredText("EndingLine", card.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -124f), new Vector2(960f, 44f), string.Empty, fontRegular, 24, TextAnchor.MiddleCenter, CleanUITheme.TextPrimary);

            (ScrollRect endingScroll, RectTransform endingContent) = CreateStandardScrollView(
                "Ending_ScrollView", card.transform,
                new Vector2(44f, 152f), new Vector2(-44f, -162f),
                useGridLayout: false,
                padding: new RectOffset(12, 12, 12, 16),
                verticalSpacing: 18f);

            Text rows = CreateLayoutText("EndingRows", endingContent, string.Empty, fontRegular, 23, TextAnchor.UpperLeft, CleanUITheme.TextSecondary, minHeight: 190f);
            Text score = CreateLayoutText("EndingScore", endingContent, string.Empty, fontSemiBold, 25, TextAnchor.MiddleLeft, CleanUITheme.TextAmber, minHeight: 54f);
            Text lies = CreateLayoutText("EndingLies", endingContent, string.Empty, fontRegular, 22, TextAnchor.MiddleLeft, CleanUITheme.TextSecondary, minHeight: 48f);
            Text reward = CreateLayoutText("EndingReward", endingContent, string.Empty, fontSemiBold, 24, TextAnchor.MiddleLeft, CleanUITheme.TextAmber, minHeight: 48f);

            Button restart = CreateCleanButton("EndingRestartBtn", card.transform, CleanSurfaceKind.ButtonPrimary,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-216f, 76f), new Vector2(380f, 88f),
                "เริ่มรอบใหม่", fontBold, 26, CleanUITheme.TextOnAmber, out _);
            Button endless = CreateCleanButton("EndingEndlessBtn", card.transform, CleanSurfaceKind.ButtonSecondary,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(216f, 76f), new Vector2(380f, 88f),
                "เล่นต่อไม่มีวันจบ", fontSemiBold, 26, CleanUITheme.TextPrimary, out _);

            backdrop.SetActive(false);

            if (endingUi != null)
            {
                endingUi.ConfigureReferences(career, controller, backdrop, grade, endingLine, rows, score, lies, reward, restart, endless);
                endingUi.ConfigureScrollView(endingScroll);
                EditorUtility.SetDirty(endingUi);
            }
        }

        private static void RebuildCustomerJobCallUi(
            Transform root,
            CustomerJobCallUI jobCallUi,
            CustomerJobCallManager jobCallManager,
            WorkshopController controller,
            Sprite phoneSprite,
            Font fontRegular,
            Font fontSemiBold,
            Font fontBold)
        {
            DestroyImmediateIfFound(root, "CustomerJobCall_StatusPill");
            DestroyImmediateIfFound(root, "CustomerJobCall_RingBanner");
            DestroyImmediateIfFound(root, "CustomerJobCall_OfferModal");

            // 1. Status Pill (top-left below ModeStatusBadge: x 24..390, y -88..-160 -> 366x72)
            GameObject statusPill = CreateCleanSurface(
                "CustomerJobCall_StatusPill", root, CleanSurfaceKind.GlassPill,
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(24f, -160f), new Vector2(390f, -88f));
            RectTransform pillRt = statusPill.GetComponent<RectTransform>();
            pillRt.pivot = new Vector2(0f, 1f);
            pillRt.anchoredPosition = new Vector2(24f, -88f);
            pillRt.sizeDelta = new Vector2(366f, 72f);

            Button pillBtn = statusPill.AddComponent<Button>();
            pillBtn.targetGraphic = statusPill.GetComponent<Image>();
            CleanRoundedSurface pillSurface = statusPill.GetComponent<CleanRoundedSurface>();

            Image pillIcon = CreateIcon("StatusPhoneIcon", statusPill.transform, new Vector2(34f, 0f), new Vector2(36f, 36f), phoneSprite);
            pillIcon.color = CleanUITheme.AmberPrimary;

            Text pillText = CreateText(
                "StatusPillText", statusPill.transform,
                new Vector2(62f, 0f), new Vector2(-16f, 0f),
                "รอสายลูกค้า (แตะรับสาย)", fontSemiBold, 20, TextAnchor.MiddleLeft, CleanUITheme.TextPrimary);

            // 2. Ring Banner (top-center y = -116, size 920x140 — non-modal, clear of TopBar & StatusPill)
            GameObject ringBanner = CreateCleanSurface(
                "CustomerJobCall_RingBanner", root, CleanSurfaceKind.GlassPanel,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-460f, -256f), new Vector2(460f, -116f));
            RectTransform bannerRt = ringBanner.GetComponent<RectTransform>();
            bannerRt.pivot = new Vector2(0.5f, 1f);
            bannerRt.anchoredPosition = new Vector2(0f, -116f);
            bannerRt.sizeDelta = new Vector2(920f, 140f);

            Image bannerIcon = CreateIcon("RingPhoneIcon", ringBanner.transform, new Vector2(64f, 0f), new Vector2(88f, 88f), phoneSprite);
            bannerIcon.color = CleanUITheme.AmberPrimary;

            Text bannerCaller = CreateText("RingCallerText", ringBanner.transform, new Vector2(124f, 74f), new Vector2(-384f, -16f), "สายเข้าจาก ลูกค้า", fontBold, 25, TextAnchor.MiddleLeft, CleanUITheme.TextAmber);
            Text bannerJob = CreateText("RingJobText", ringBanner.transform, new Vector2(124f, 36f), new Vector2(-384f, -66f), "งานลูกค้า • รางวัล ฿180", fontSemiBold, 21, TextAnchor.MiddleLeft, CleanUITheme.TextPrimary);

            GameObject timerTrack = CreateCleanSurface("RingTimerTrack", ringBanner.transform, CleanSurfaceKind.GlassCard,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(124f, 18f), new Vector2(456f, 28f));
            Image bannerTimerFill = new GameObject("RingTimerFill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            bannerTimerFill.transform.SetParent(timerTrack.transform, false);
            RectTransform fillRt = bannerTimerFill.rectTransform;
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            bannerTimerFill.sprite = CleanUITheme.GetSprite(CleanSurfaceKind.StatusDot);
            bannerTimerFill.color = CleanUITheme.AmberPrimary;
            bannerTimerFill.type = Image.Type.Filled;
            bannerTimerFill.fillMethod = Image.FillMethod.Horizontal;
            bannerTimerFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            bannerTimerFill.fillAmount = 1f;
            bannerTimerFill.raycastTarget = false;

            Text bannerTimerText = CreateAnchoredText("RingTimerText", ringBanner.transform,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(494f, 23f), new Vector2(76f, 28f),
                "18 วิ", fontSemiBold, 18, TextAnchor.MiddleLeft, CleanUITheme.TextSecondary);

            Button answerBtn = CreateCleanButton(
                "Ring_AnswerBtn", ringBanner.transform, CleanSurfaceKind.ButtonPrimary,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-276f, 0f), new Vector2(184f, 92f),
                "รับสาย [Y]", fontBold, 24, CleanUITheme.TextOnAmber, out Text answerLbl);
            CleanRoundedSurface answerSurf = answerBtn.GetComponent<CleanRoundedSurface>();
            if (answerSurf != null)
            {
                answerSurf.SetStyleWithColor(CleanSurfaceKind.ButtonPrimary, CleanUITheme.SuccessEmerald);
            }
            ColorBlock answerCb = answerBtn.colors;
            answerCb.normalColor = CleanUITheme.SuccessEmerald;
            answerCb.highlightedColor = new Color32(52, 211, 153, 255);
            answerCb.pressedColor = new Color32(5, 150, 105, 255);
            answerBtn.colors = answerCb;
            answerLbl.color = CleanUITheme.TextOnAmber;

            Button declineBtn = CreateCleanButton(
                "Ring_DeclineBtn", ringBanner.transform, CleanSurfaceKind.ButtonDanger,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-98f, 0f), new Vector2(156f, 92f),
                "ไม่รับ [N]", fontBold, 23, CleanUITheme.TextPrimary, out Text declineLbl);

            ringBanner.SetActive(false);

            // 3. Offer Modal (1120x840)
            GameObject offerModal = CreateBackdropDim("CustomerJobCall_OfferModal", root);
            GameObject offerCard = CreateCleanSurface("Offer_Card", offerModal.transform, CleanSurfaceKind.GlassPanel,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-560f, -420f), new Vector2(560f, 420f));

            // Fixed Header (116px)
            Image modalIcon = CreateIcon("OfferPhoneIcon", offerCard.transform, new Vector2(0f, 1f), new Vector2(64f, -58f), new Vector2(72f, 72f), phoneSprite);
            modalIcon.color = CleanUITheme.AmberPrimary;

            Text modalClient = CreateAnchoredText("OfferClientText", offerCard.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(400f, -44f), new Vector2(560f, 44f),
                "สายจาก: ลูกค้า", fontBold, 32, TextAnchor.MiddleLeft, CleanUITheme.TextAmber);

            Text modalArchetype = CreateAnchoredText("OfferArchetypeText", offerCard.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(240f, -86f), new Vector2(240f, 30f),
                "เป้าหมาย", fontSemiBold, 20, TextAnchor.MiddleLeft, CleanUITheme.TextSecondary);

            GameObject rewardBadge = CreateCleanSurface("OfferRewardBadge", offerCard.transform, CleanSurfaceKind.GlassCard,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-416f, -88f), new Vector2(-32f, -24f));
            Text modalReward = CreateText("OfferRewardText", rewardBadge.transform, new Vector2(14f, 0f), new Vector2(-14f, 0f),
                "+฿180 | ชื่อเสียง +8", fontBold, 24, TextAnchor.MiddleCenter, CleanUITheme.TextAmber);

            CreateHairlineDivider("OfferHeaderDivider", offerCard.transform, new Vector2(32f, -116f), new Vector2(-32f, -114f));

            // Scrollable Body
            (ScrollRect offerScroll, RectTransform offerContent) = CreateStandardScrollView(
                "Offer_ScrollView", offerCard.transform,
                new Vector2(32f, 140f), new Vector2(-32f, -124f),
                useGridLayout: false,
                padding: new RectOffset(12, 12, 12, 20),
                verticalSpacing: 18f);

            Text modalTitle = CreateLayoutText("OfferTitleText", offerContent, "ชื่องาน", fontBold, 34, TextAnchor.MiddleLeft, CleanUITheme.TextPrimary, minHeight: 54f);

            GameObject speechCard = CreateLayoutCard("OfferSpeechCard", offerContent, CleanSurfaceKind.GlassCard, 150f);
            Text modalSpeech = CreateText("OfferSpeechText", speechCard.transform, new Vector2(24f, 18f), new Vector2(-24f, -18f), "\"สวัสดีช่าง!\"", fontRegular, 24, TextAnchor.UpperLeft, CleanUITheme.TextPrimary);
            modalSpeech.horizontalOverflow = HorizontalWrapMode.Wrap;

            GameObject condCard = CreateLayoutCard("OfferConditionsCard", offerContent, CleanSurfaceKind.GlassCard, 270f);
            Text modalZone = CreateText("OfferZoneText", condCard.transform, new Vector2(24f, 210f), new Vector2(-24f, -16f), "จุดส่งมอบ: ท่าเรือ A", fontBold, 24, TextAnchor.MiddleLeft, CleanUITheme.TextAmber);
            Text modalConditions = CreateText("OfferConditionsText", condCard.transform, new Vector2(24f, 16f), new Vector2(-24f, -64f), "เงื่อนไขงาน:", fontRegular, 23, TextAnchor.UpperLeft, CleanUITheme.TextPrimary);
            modalConditions.horizontalOverflow = HorizontalWrapMode.Wrap;

            GameObject payoutCard = CreateLayoutCard("OfferPayoutCard", offerContent, CleanSurfaceKind.GlassCard, 120f);
            Text modalPayout = CreateText("OfferPayoutSummaryText", payoutCard.transform, new Vector2(24f, 16f), new Vector2(-24f, -16f), "ค่าจ้างเมื่อส่งสำเร็จ: ฿180", fontSemiBold, 23, TextAnchor.MiddleLeft, CleanUITheme.TextAmber);
            modalPayout.horizontalOverflow = HorizontalWrapMode.Wrap;

            // Fixed Footer (132px)
            CreateHairlineDivider("OfferFooterDivider", offerCard.transform, new Vector2(32f, 134f), new Vector2(-32f, 132f));

            Button acceptJobBtn = CreateCleanButton("AcceptJobBtn", offerCard.transform, CleanSurfaceKind.ButtonPrimary,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-258f, 68f), new Vector2(480f, 96f),
                "รับงานนี้", fontBold, 30, CleanUITheme.TextOnAmber, out Text acceptJobLbl);
            CleanRoundedSurface acceptJobSurf = acceptJobBtn.GetComponent<CleanRoundedSurface>();

            Button declineJobBtn = CreateCleanButton("DeclineJobBtn", offerCard.transform, CleanSurfaceKind.ButtonDanger,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(258f, 68f), new Vector2(480f, 96f),
                "ไม่รับงาน", fontBold, 30, CleanUITheme.TextPrimary, out Text declineJobLbl);
            CleanRoundedSurface declineJobSurf = declineJobBtn.GetComponent<CleanRoundedSurface>();

            offerModal.SetActive(false);

            if (jobCallUi != null)
            {
                jobCallUi.ConfigureReferences(
                    jobCallManager, controller, phoneSprite,
                    statusPill, pillBtn, pillSurface, pillIcon, pillText,
                    ringBanner, bannerIcon, bannerCaller, bannerJob, bannerTimerFill, bannerTimerText, answerBtn, answerLbl, declineBtn, declineLbl,
                    offerModal, offerScroll, modalIcon, modalClient, modalArchetype, modalReward, modalTitle, modalSpeech, modalZone, modalConditions, modalPayout,
                    acceptJobBtn, acceptJobLbl, acceptJobSurf, declineJobBtn, declineJobLbl, declineJobSurf);
                EditorUtility.SetDirty(jobCallUi);
            }
        }

        private static void EnforceHudCanvasSiblingOrder(Transform canvasRoot)
        {
            string[] orderedNames =
            {
                "ModeStatusBadge",
                "HoldingPartBadge",
                "Crosshair",
                "InteractPromptPill",
                "ToastPill",
                "RouteEventBanner",
                "MobileControlsRoot",
                "CustomerJobCall_StatusPill",
                "CustomerJobCall_RingBanner",
                "RouteEventChoiceCard",
                "WiringHUD_Panel",
                "WorkshopPC_TerminalModal",
                "CustomerJobCall_OfferModal",
                "CatPanel_Panel",
                "ContractResultModal_Panel",
                "DisputeModal_Panel",
                "CallbackPhone_Panel",
                "CareerEnding_Panel",
                "PauseMenu_Modal"
            };

            int nextIndex = 0;
            for (int i = 0; i < orderedNames.Length; i++)
            {
                Transform child = canvasRoot.Find(orderedNames[i]);
                if (child != null)
                {
                    child.SetSiblingIndex(nextIndex++);
                }
            }
        }

        private static (ScrollRect scrollRect, RectTransform content) CreateStandardScrollView(
            string name,
            Transform parent,
            Vector2 offsetMin,
            Vector2 offsetMax,
            bool useGridLayout,
            int gridColumns = 2,
            Vector2 gridCellSize = default,
            Vector2 gridSpacing = default,
            RectOffset padding = null,
            float verticalSpacing = 14f)
        {
            GameObject svObj = new GameObject(name);
            svObj.transform.SetParent(parent, false);
            RectTransform svRt = svObj.AddComponent<RectTransform>();
            svRt.anchorMin = Vector2.zero;
            svRt.anchorMax = Vector2.one;
            svRt.offsetMin = offsetMin;
            svRt.offsetMax = offsetMax;

            ScrollRect scroll = svObj.AddComponent<ScrollRect>();
            scroll.vertical = true;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.elasticity = 0.1f;
            scroll.inertia = true;
            scroll.decelerationRate = 0.135f;
            scroll.scrollSensitivity = 36f;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            scroll.verticalScrollbarSpacing = 0f;

            // Viewport with RectMask2D + raycast guard
            GameObject vpObj = new GameObject("Viewport");
            vpObj.transform.SetParent(svObj.transform, false);
            RectTransform vpRt = vpObj.AddComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = Vector2.zero;
            vpRt.offsetMax = new Vector2(-18f, 0f);

            Image vpImg = vpObj.AddComponent<Image>();
            vpImg.color = new Color(0f, 0f, 0f, 0.004f);
            vpImg.raycastTarget = true;
            vpImg.canvasRenderer.cullTransparentMesh = false;
            ScrollViewportRaycastGuard guard = vpObj.AddComponent<ScrollViewportRaycastGuard>();
            guard.Enforce();
            vpObj.AddComponent<RectMask2D>();

            // Content
            GameObject contentObj = new GameObject("Content");
            contentObj.transform.SetParent(vpObj.transform, false);
            RectTransform contentRt = contentObj.AddComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = Vector2.zero;

            if (useGridLayout)
            {
                GridLayoutGroup grid = contentObj.AddComponent<GridLayoutGroup>();
                grid.cellSize = gridCellSize;
                grid.spacing = gridSpacing;
                grid.padding = padding ?? new RectOffset(12, 12, 12, 16);
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = Mathf.Max(1, gridColumns);
                grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
                grid.startAxis = GridLayoutGroup.Axis.Horizontal;
                grid.childAlignment = TextAnchor.UpperCenter;
            }
            else
            {
                VerticalLayoutGroup vlg = contentObj.AddComponent<VerticalLayoutGroup>();
                vlg.padding = padding ?? new RectOffset(8, 8, 8, 12);
                vlg.spacing = verticalSpacing;
                vlg.childAlignment = TextAnchor.UpperCenter;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;
            }

            ContentSizeFitter csf = contentObj.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Slim 14px Vertical Scrollbar
            GameObject sbObj = new GameObject($"{name}_Scrollbar");
            sbObj.transform.SetParent(svObj.transform, false);
            RectTransform sbRt = sbObj.AddComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(1f, 0f);
            sbRt.anchorMax = new Vector2(1f, 1f);
            sbRt.pivot = new Vector2(1f, 0.5f);
            sbRt.anchoredPosition = Vector2.zero;
            sbRt.sizeDelta = new Vector2(14f, 0f);

            Image sbTrack = sbObj.AddComponent<Image>();
            CleanUITheme.ApplyToImage(sbTrack, CleanSurfaceKind.GlassPill);
            sbTrack.color = new Color(1f, 1f, 1f, 0.12f);

            GameObject slideArea = new GameObject("Sliding Area");
            slideArea.transform.SetParent(sbObj.transform, false);
            RectTransform slideRt = slideArea.AddComponent<RectTransform>();
            slideRt.anchorMin = Vector2.zero;
            slideRt.anchorMax = Vector2.one;
            slideRt.offsetMin = new Vector2(2f, 2f);
            slideRt.offsetMax = new Vector2(-2f, -2f);

            GameObject handleObj = new GameObject("Handle");
            handleObj.transform.SetParent(slideArea.transform, false);
            RectTransform handleRt = handleObj.AddComponent<RectTransform>();
            handleRt.anchorMin = Vector2.zero;
            handleRt.anchorMax = Vector2.one;
            handleRt.offsetMin = Vector2.zero;
            handleRt.offsetMax = Vector2.zero;

            Image handleImg = handleObj.AddComponent<Image>();
            CleanUITheme.ApplyToImage(handleImg, CleanSurfaceKind.AmberPill);
            handleImg.color = new Color(0.96f, 0.62f, 0.04f, 0.78f);

            Scrollbar scrollbar = sbObj.AddComponent<Scrollbar>();
            scrollbar.handleRect = handleRt;
            scrollbar.targetGraphic = handleImg;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.value = 1f;

            scroll.viewport = vpRt;
            scroll.content = contentRt;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalNormalizedPosition = 1f;

            return (scroll, contentRt);
        }

        private static GameObject CreateLayoutCard(string name, Transform parent, CleanSurfaceKind kind, float minHeight)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            go.AddComponent<Image>();
            CleanRoundedSurface surf = go.AddComponent<CleanRoundedSurface>();
            surf.SetStyle(kind);
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.minHeight = minHeight;
            le.preferredHeight = minHeight;
            return go;
        }

        private static Text CreateLayoutText(
            string name,
            Transform parent,
            string textValue,
            Font font,
            int fontSize,
            TextAnchor alignment,
            Color color,
            float minHeight)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            Text txt = go.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.alignment = alignment;
            txt.color = color;
            txt.text = textValue ?? string.Empty;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;

            LayoutElement le = go.AddComponent<LayoutElement>();
            le.minHeight = minHeight;
            le.flexibleHeight = 0f;
            return txt;
        }

        private static Button CreateScrollButton(
            string name,
            Transform parent,
            CleanSurfaceKind kind,
            float height,
            string textValue,
            Font font,
            int fontSize,
            Color textColor,
            out Text label)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            go.AddComponent<Image>();
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            CleanRoundedSurface surf = go.AddComponent<CleanRoundedSurface>();
            surf.SetStyle(kind);

            LayoutElement le = go.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;

            label = CreateText("Label", go.transform, new Vector2(18f, 6f), new Vector2(-18f, -6f), textValue, font, fontSize, TextAnchor.MiddleCenter, textColor);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return btn;
        }

        private static Button CreateLayoutHorizontalButton(
            string name,
            Transform parent,
            CleanSurfaceKind kind,
            Vector2 size,
            string textValue,
            Font font,
            int fontSize,
            Color textColor,
            out Text label)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = size;
            go.AddComponent<Image>();
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            CleanRoundedSurface surf = go.AddComponent<CleanRoundedSurface>();
            surf.SetStyle(kind);
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.preferredWidth = size.x;
            le.preferredHeight = size.y;

            label = CreateText("Label", go.transform, new Vector2(14f, 4f), new Vector2(-14f, -4f), textValue, font, fontSize, TextAnchor.MiddleCenter, textColor);
            return btn;
        }

        private static Slider CreateLargeSlider(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            float initialValue,
            float handleDim)
        {
            GameObject sliderObj = new GameObject(name);
            sliderObj.transform.SetParent(parent, false);
            RectTransform rt = sliderObj.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            Slider slider = sliderObj.AddComponent<Slider>();
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;

            CreateCleanSurface(
                "Background", sliderObj.transform, CleanSurfaceKind.GlassElevated,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(0f, -10f), new Vector2(0f, 10f));

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderObj.transform, false);
            RectTransform faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.5f);
            faRt.anchorMax = new Vector2(1f, 0.5f);
            faRt.offsetMin = new Vector2(4f, -10f);
            faRt.offsetMax = new Vector2(-4f, 10f);

            GameObject fillObj = CreateCleanSurface(
                "Fill", fillArea.transform, CleanSurfaceKind.AmberPill,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            RectTransform fillRt = fillObj.GetComponent<RectTransform>();

            float halfHandle = handleDim * 0.5f;
            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(sliderObj.transform, false);
            RectTransform haRt = handleArea.AddComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(halfHandle, 0f);
            haRt.offsetMax = new Vector2(-halfHandle, 0f);

            GameObject handleObj = CreateCleanSurface(
                "Handle", handleArea.transform, CleanSurfaceKind.StatusDot,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(-halfHandle, -halfHandle), new Vector2(halfHandle, halfHandle));
            Image handleImg = handleObj.GetComponent<Image>();
            handleImg.color = CleanUITheme.TextPrimary;
            RectTransform handleRt = handleObj.GetComponent<RectTransform>();

            slider.fillRect = fillRt;
            slider.handleRect = handleRt;
            slider.targetGraphic = handleImg;

            ColorBlock cb = slider.colors;
            cb.normalColor = CleanUITheme.TextPrimary;
            cb.highlightedColor = CleanUITheme.AmberHover;
            cb.pressedColor = CleanUITheme.AmberPrimary;
            cb.selectedColor = CleanUITheme.TextPrimary;
            slider.colors = cb;

            slider.SetValueWithoutNotify(Mathf.Clamp01(initialValue));
            return slider;
        }

        private static void CreateCatBarRow(
            Transform parent, string name, string label, float yFromTop, Font font,
            Image fill, Color fillColor, out Text valueText)
        {
            CreateAnchoredText($"{name}_Label", parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-330f, -yFromTop), new Vector2(180f, 34f), label, font, 22, TextAnchor.MiddleLeft, CleanUITheme.TextPrimary);

            GameObject track = CreateCleanSurface($"{name}_Track", parent, CleanSurfaceKind.GlassCard,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-220f, -yFromTop - 9f), new Vector2(280f, -yFromTop + 9f));
            track.GetComponent<Image>().raycastTarget = false;

            RectTransform rect = fill.rectTransform;
            rect.SetParent(parent, false);
            rect.SetAsLastSibling();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(30f, -yFromTop);
            rect.sizeDelta = new Vector2(500f, 18f);
            fill.color = fillColor;
            fill.fillAmount = 1f;

            valueText = CreateAnchoredText($"{name}_Value", parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(340f, -yFromTop), new Vector2(90f, 34f), "0", font, 22, TextAnchor.MiddleRight, CleanUITheme.TextPrimary);
        }

        private static GameObject CreatePhaseRoot(string name, Transform parent)
        {
            GameObject phase = new GameObject(name, typeof(RectTransform));
            phase.transform.SetParent(parent, false);
            RectTransform rect = phase.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return phase;
        }

        private static Image CreateTimerBar(Transform parent, string name, Vector2 anchoredPos, Vector2 size)
        {
            GameObject barObj = new GameObject(name, typeof(RectTransform), typeof(Image));
            barObj.transform.SetParent(parent, false);
            RectTransform rect = barObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            Image image = barObj.GetComponent<Image>();
            image.color = CleanUITheme.AmberPrimary;
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillOrigin = (int)Image.OriginHorizontal.Left;
            image.fillAmount = 1f;
            image.raycastTarget = false;
            return image;
        }

        private static GameObject CreateBackdropDim(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.color = CleanUITheme.BackdropDim;
            img.raycastTarget = true;
            return go;
        }

        private static GameObject CreateCleanSurface(
            string name, Transform parent, CleanSurfaceKind kind,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            go.AddComponent<Image>();
            CleanRoundedSurface surf = go.AddComponent<CleanRoundedSurface>();
            surf.SetStyle(kind);
            return go;
        }

        private static Button CreateCleanButton(
            string name, Transform parent, CleanSurfaceKind kind,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size,
            string labelText, Font font, int fontSize, Color textColor, out Text label)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            go.AddComponent<Image>();
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            CleanRoundedSurface surf = go.AddComponent<CleanRoundedSurface>();
            surf.SetStyle(kind);

            label = CreateText("Label", go.transform, new Vector2(14f, 4f), new Vector2(-14f, -4f), labelText, font, fontSize, TextAnchor.MiddleCenter, textColor);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return btn;
        }

        private static Text CreateText(
            string name, Transform parent, Vector2 offsetMin, Vector2 offsetMax,
            string textValue, Font font, int fontSize, TextAnchor alignment, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            Text txt = go.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.alignment = alignment;
            txt.color = color;
            txt.text = textValue ?? string.Empty;
            txt.raycastTarget = false;
            return txt;
        }

        private static Text CreateAnchoredText(
            string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 size, string textValue, Font font, int fontSize,
            TextAnchor alignment, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            Text txt = go.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.alignment = alignment;
            txt.color = color;
            txt.text = textValue ?? string.Empty;
            txt.raycastTarget = false;
            return txt;
        }

        private static Image CreateIcon(string name, Transform parent, Vector2 anchoredPos, Vector2 size, Sprite sprite)
        {
            return CreateIcon(name, parent, new Vector2(0f, 0.5f), anchoredPos, size, sprite);
        }

        private static Image CreateIcon(string name, Transform parent, Vector2 anchor, Vector2 anchoredPos, Vector2 size, Sprite sprite)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.enabled = sprite != null;
            return img;
        }

        private static GameObject CreateAnchoredIcon(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Sprite sprite)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return go;
        }

        private static void CreateHairlineDivider(string name, Transform parent, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            Image img = go.AddComponent<Image>();
            img.color = CleanUITheme.HairlineDivider;
            img.raycastTarget = false;
        }

        private static void DestroyImmediateIfFound(Transform parent, string childName)
        {
            if (parent == null) return;
            Transform found = parent.Find(childName);
            if (found != null)
            {
                UnityEngine.Object.DestroyImmediate(found.gameObject);
            }
        }

        private static Canvas FindHudCanvas()
        {
            Canvas[] canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < canvases.Length; i++)
            {
                if (canvases[i] != null && canvases[i].name == "WorkshopHUD_Canvas")
                {
                    return canvases[i];
                }
            }
            return canvases.Length > 0 ? canvases[0] : null;
        }

        private static void AssertNoCityRoof2InActiveScene()
        {
            Transform[] allTransforms = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allTransforms.Length; i++)
            {
                if (allTransforms[i] != null && allTransforms[i].name == "StageV3_CityRoof_2")
                {
                    throw new InvalidOperationException("[ITGI UI v0.2.2] Regression guard triggered: StageV3_CityRoof_2 found in Vehicle_Sandbox!");
                }
            }
        }

        private static T FindComponentOnOrInScene<T>(GameObject preferredHost) where T : Component
        {
            T comp = preferredHost != null ? preferredHost.GetComponent<T>() : null;
            if (comp == null)
            {
                comp = UnityEngine.Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
            }
            return comp;
        }

        private static T GetOrAddComponent<T>(GameObject host) where T : Component
        {
            T comp = host.GetComponent<T>();
            if (comp == null)
            {
                comp = host.AddComponent<T>();
            }
            return comp;
        }

        private static void LoadPromptFonts(out Font regular, out Font medium, out Font semiBold, out Font bold)
        {
            regular = AssetDatabase.LoadAssetAtPath<Font>(CleanUITheme.PromptRegularPath);
            medium = AssetDatabase.LoadAssetAtPath<Font>(CleanUITheme.PromptMediumPath);
            if (medium == null) medium = regular;
            semiBold = AssetDatabase.LoadAssetAtPath<Font>(CleanUITheme.PromptSemiBoldPath);
            if (semiBold == null) semiBold = medium;
            bold = AssetDatabase.LoadAssetAtPath<Font>(CleanUITheme.PromptBoldPath);
            if (bold == null) bold = semiBold;
        }

        private static Sprite LoadSprite(string fileName) => AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtUiPath}/{fileName}");
        private static AudioClip LoadClip(string fileName) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioPath}/{fileName}");
    }
}

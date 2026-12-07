using System;
using System.IO;
using ITGI.Core;
using ITGI.Gameplay;
using ITGI.UI;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ITGI.Editor
{
    /// <summary>
    /// Strictly ADDITIVE editor setup for Mobile Playability & Touch Controls (Mobile_Touch_Controls_v1).
    /// Configures the 14 mobile icon sprites, locks Mobile orientation to Landscape + Android Package ID,
    /// and injects MobileControlsUI + PauseMenu mobile toggle into existing HUD canvases without
    /// touching or regenerating any 3D scene geometry (preserving StageV3_CityRoof_2 deletion).
    /// </summary>
    public static class MobileControlsSetup
    {
        public const string AndroidPackageId = "com.ITGIStudio.IThinkIGotIt";
        public const string MobileIconsFolder = "Assets/_Project/Art/UI/Mobile";

        private static readonly string[] TargetScenePaths =
        {
            "Assets/_Project/Scenes/Vehicle_Sandbox.unity",
            "Assets/_Project/Scenes/Town_Greybox_MVP.unity",
            "Assets/_Project/Scenes/Workshop_Test.unity"
        };

        public static readonly string[] ExpectedMobileIconFiles =
        {
            "Icon_Mobile_JoystickBase.png",
            "Icon_Mobile_JoystickKnob.png",
            "Icon_Mobile_SteerLeft.png",
            "Icon_Mobile_SteerRight.png",
            "Icon_Mobile_Gas.png",
            "Icon_Mobile_Reverse.png",
            "Icon_Mobile_Brake.png",
            "Icon_Mobile_Jump.png",
            "Icon_Mobile_Grab.png",
            "Icon_Mobile_Weld.png",
            "Icon_Mobile_Rotate.png",
            "Icon_Mobile_Camera.png",
            "Icon_Mobile_Pause.png",
            "Icon_Mobile_Wire.png"
        };

        [MenuItem("ITGI/Mobile/Apply Mobile Controls (Additive to Scenes + Android Settings)")]
        public static void ApplyAllAdditive()
        {
            ImportMobileIconsAsSprites();
            ConfigureMobileProjectSettings();
            ApplyMobileControlsAdditiveToAllScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("[ITGI Mobile] Completed additive mobile controls setup across all HUD scenes.");
        }

        [MenuItem("ITGI/Mobile/Import 14 Mobile Icons as Sprite (2D and UI)")]
        public static void ImportMobileIconsAsSprites()
        {
            int configured = 0;
            for (int i = 0; i < ExpectedMobileIconFiles.Length; i++)
            {
                string assetPath = $"{MobileIconsFolder}/{ExpectedMobileIconFiles[i]}";
                if (!File.Exists(Path.Combine(Directory.GetParent(Application.dataPath)?.FullName ?? ".", assetPath)))
                {
                    Debug.LogWarning($"[ITGI Mobile] Missing icon file: {assetPath} (UI will fallback to Thai text)");
                    continue;
                }

                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null)
                {
                    continue;
                }

                bool dirty = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    dirty = true;
                }

                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    dirty = true;
                }

                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    dirty = true;
                }

                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    dirty = true;
                }

                if (importer.filterMode != FilterMode.Bilinear)
                {
                    importer.filterMode = FilterMode.Bilinear;
                    dirty = true;
                }

                if (importer.wrapMode != TextureWrapMode.Clamp)
                {
                    importer.wrapMode = TextureWrapMode.Clamp;
                    dirty = true;
                }

                if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    dirty = true;
                }

                if (dirty)
                {
                    importer.SaveAndReimport();
                }

                configured++;
            }

            AssetDatabase.Refresh();
            Debug.Log($"[ITGI Mobile] Configured {configured}/{ExpectedMobileIconFiles.Length} mobile icons as Sprite (2D and UI).");
        }

        [MenuItem("ITGI/Mobile/Configure Mobile ProjectSettings (Landscape + Android Package ID)")]
        public static void ConfigureMobileProjectSettings()
        {
            PlayerSettings.companyName = "ITGI Studio";
            PlayerSettings.productName = "I THINK I GOT IT.";
            PlayerSettings.bundleVersion = "0.2.0";

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AndroidPackageId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, AndroidPackageId);

            // Android APK release-ready settings: IL2CPP + ARM64 & ARMv7 + debug signing + APK (not AAB)
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.Android.bundleVersionCode = 2;
            PlayerSettings.Android.useCustomKeystore = false;

            AssetDatabase.SaveAssets();
            Debug.Log($"[ITGI Mobile] Configured Landscape-only orientation, IL2CPP (ARM64|ARMv7), v0.2.0 (code 2), & Android Package ID: {AndroidPackageId}");
        }

        public static void ApplyMobileControlsAdditiveToAllScenes()
        {
            string previousScenePath = SceneManager.GetActiveScene().path;

            for (int i = 0; i < TargetScenePaths.Length; i++)
            {
                string scenePath = TargetScenePaths[i];
                if (!File.Exists(Path.Combine(Directory.GetParent(Application.dataPath)?.FullName ?? ".", scenePath)))
                {
                    Debug.LogWarning($"[ITGI Mobile] Scene not found, skipping: {scenePath}");
                    continue;
                }

                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                if (!scene.IsValid())
                {
                    Debug.LogWarning($"[ITGI Mobile] Failed to open scene: {scenePath}");
                    continue;
                }

                // Safety regression guard: never allow StageV3_CityRoof_2 in Vehicle_Sandbox.unity
                if (scenePath.EndsWith("Vehicle_Sandbox.unity", StringComparison.OrdinalIgnoreCase))
                {
                    AssertNoCityRoof2InActiveScene();
                }

                EnsureEventSystemHasInputSystemModule();
                EnsureMobileControlsInActiveScene();
                EnsurePauseMenuMobileToggleInActiveScene();

                if (scenePath.EndsWith("Vehicle_Sandbox.unity", StringComparison.OrdinalIgnoreCase))
                {
                    AssertNoCityRoof2InActiveScene();
                }

                EditorSceneManager.MarkSceneDirty(scene);
                bool saved = EditorSceneManager.SaveScene(scene);
                Debug.Log($"[ITGI Mobile] Additive update for {scenePath} -> saved={saved}");
            }

            if (!string.IsNullOrEmpty(previousScenePath) &&
                File.Exists(Path.Combine(Directory.GetParent(Application.dataPath)?.FullName ?? ".", previousScenePath)))
            {
                EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
            }
        }

        private static void AssertNoCityRoof2InActiveScene()
        {
            Transform[] allTransforms = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allTransforms.Length; i++)
            {
                if (allTransforms[i] != null && allTransforms[i].name == "StageV3_CityRoof_2")
                {
                    throw new InvalidOperationException("[ITGI Mobile] Regression guard triggered: StageV3_CityRoof_2 found in Vehicle_Sandbox!");
                }
            }
        }

        private static void EnsureEventSystemHasInputSystemModule()
        {
            EventSystem es = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            if (es == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                es = esObj.AddComponent<EventSystem>();
                esObj.AddComponent<InputSystemUIInputModule>();
                return;
            }

            if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private static void EnsureMobileControlsInActiveScene()
        {
            Canvas hudCanvas = FindTargetHudCanvas();
            if (hudCanvas == null)
            {
                Debug.LogWarning($"[ITGI Mobile] No HUD Canvas found in {SceneManager.GetActiveScene().name}.");
                return;
            }

            WorkshopController controller = UnityEngine.Object.FindFirstObjectByType<WorkshopController>();
            PauseMenuUI pauseMenu = UnityEngine.Object.FindFirstObjectByType<PauseMenuUI>();
            WorkshopComputerTerminalUI computerTerminal = UnityEngine.Object.FindFirstObjectByType<WorkshopComputerTerminalUI>();

            // Remove existing MobileControlsRoot for clean idempotent re-runs
            Transform existingRoot = hudCanvas.transform.Find("MobileControlsRoot");
            if (existingRoot != null)
            {
                UnityEngine.Object.DestroyImmediate(existingRoot.gameObject);
            }

            MobileControlsUI mobileUi = hudCanvas.GetComponent<MobileControlsUI>();
            if (mobileUi == null)
            {
                mobileUi = hudCanvas.gameObject.AddComponent<MobileControlsUI>();
            }

            Font fontMedium = LoadPromptFont(CleanUITheme.PromptMediumPath);
            Font fontSemiBold = LoadPromptFont(CleanUITheme.PromptSemiBoldPath);
            Font fontBold = LoadPromptFont(CleanUITheme.PromptBoldPath);

            // Load 14 minimal white Sprite icons (null-safe fallback to Thai text)
            Sprite sprJoyBase = LoadMobileIcon("Icon_Mobile_JoystickBase.png");
            Sprite sprJoyKnob = LoadMobileIcon("Icon_Mobile_JoystickKnob.png");
            Sprite sprSteerLeft = LoadMobileIcon("Icon_Mobile_SteerLeft.png");
            Sprite sprSteerRight = LoadMobileIcon("Icon_Mobile_SteerRight.png");
            Sprite sprGas = LoadMobileIcon("Icon_Mobile_Gas.png");
            Sprite sprReverse = LoadMobileIcon("Icon_Mobile_Reverse.png");
            Sprite sprBrake = LoadMobileIcon("Icon_Mobile_Brake.png");
            Sprite sprJump = LoadMobileIcon("Icon_Mobile_Jump.png");
            Sprite sprGrab = LoadMobileIcon("Icon_Mobile_Grab.png");
            Sprite sprWeld = LoadMobileIcon("Icon_Mobile_Weld.png");
            Sprite sprRotate = LoadMobileIcon("Icon_Mobile_Rotate.png");
            Sprite sprCamera = LoadMobileIcon("Icon_Mobile_Camera.png");
            Sprite sprPause = LoadMobileIcon("Icon_Mobile_Pause.png");
            Sprite sprWire = LoadMobileIcon("Icon_Mobile_Wire.png");

            // Root container fitted to Safe Area
            GameObject root = new GameObject("MobileControlsRoot");
            root.transform.SetParent(hudCanvas.transform, false);
            RectTransform rootRt = root.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            MobileSafeAreaFitter safeArea = root.AddComponent<MobileSafeAreaFitter>();

            // Place right before WiringHUD_Panel / PauseMenu_Modal so modals and wiring panel remain above touch pad
            int insertIndex = FindInsertSiblingIndexBeforeModals(hudCanvas.transform);
            root.transform.SetSiblingIndex(insertIndex);

            // 1. TouchLookPad (bottom-most inside MobileControlsRoot, captures drag on open area)
            //    Disable cullTransparentMesh + tiny non-zero alpha so GraphicRaycaster never skips it.
            GameObject lookPadObj = new GameObject("TouchLookPad");
            lookPadObj.transform.SetParent(root.transform, false);
            RectTransform lookRt = lookPadObj.AddComponent<RectTransform>();
            lookRt.anchorMin = Vector2.zero;
            lookRt.anchorMax = Vector2.one;
            lookRt.offsetMin = Vector2.zero;
            lookRt.offsetMax = Vector2.zero;
            Image lookImg = lookPadObj.AddComponent<Image>();
            lookImg.color = new Color(0f, 0f, 0f, 0.004f);
            lookImg.raycastTarget = true;
            lookImg.canvasRenderer.cullTransparentMesh = false;
            MobileTouchLookPad touchLookPad = lookPadObj.AddComponent<MobileTouchLookPad>();
            touchLookPad.EnsureRaycastableSurface();

            // 2. Shared Virtual Joystick (bottom-left, centered pivot 0.5/0.5 for full 360-degree input)
            GameObject joyRoot = new GameObject("Mobile_VirtualJoystick");
            joyRoot.transform.SetParent(root.transform, false);
            RectTransform joyRt = joyRoot.AddComponent<RectTransform>();
            joyRt.anchorMin = new Vector2(0f, 0f);
            joyRt.anchorMax = new Vector2(0f, 0f);
            joyRt.pivot = new Vector2(0.5f, 0.5f);
            joyRt.sizeDelta = new Vector2(210f, 210f);
            joyRt.anchoredPosition = new Vector2(149f, 149f);

            Image joyBaseImg = joyRoot.AddComponent<Image>();
            if (sprJoyBase != null)
            {
                joyBaseImg.sprite = sprJoyBase;
                joyBaseImg.color = new Color(0.95f, 0.97f, 1f, 0.42f);
                joyBaseImg.preserveAspect = true;
            }
            else
            {
                CleanUITheme.ApplyToImage(joyBaseImg, CleanSurfaceKind.StatusDot);
                joyBaseImg.color = new Color(0.12f, 0.16f, 0.22f, 0.62f);
            }

            GameObject joyKnobObj = new GameObject("JoystickKnob");
            joyKnobObj.transform.SetParent(joyRoot.transform, false);
            RectTransform knobRt = joyKnobObj.AddComponent<RectTransform>();
            knobRt.anchorMin = new Vector2(0.5f, 0.5f);
            knobRt.anchorMax = new Vector2(0.5f, 0.5f);
            knobRt.pivot = new Vector2(0.5f, 0.5f);
            knobRt.anchoredPosition = Vector2.zero;
            knobRt.sizeDelta = new Vector2(84f, 84f);

            Image knobImg = joyKnobObj.AddComponent<Image>();
            if (sprJoyKnob != null)
            {
                knobImg.sprite = sprJoyKnob;
                knobImg.color = new Color(0.98f, 0.99f, 1f, 0.88f);
                knobImg.preserveAspect = true;
            }
            else
            {
                CleanUITheme.ApplyToImage(knobImg, CleanSurfaceKind.StatusDot);
                knobImg.color = CleanUITheme.AmberPrimary;
            }
            knobImg.raycastTarget = false;

            MobileVirtualJoystick virtualJoystick = joyRoot.AddComponent<MobileVirtualJoystick>();
            virtualJoystick.Configure(joyRt, knobRt, 72f, 0.08f);

            // 3. Top-Right Utility Bar
            GameObject topBar = new GameObject("Mobile_TopUtilityBar");
            topBar.transform.SetParent(root.transform, false);
            RectTransform topBarRt = topBar.AddComponent<RectTransform>();
            topBarRt.anchorMin = new Vector2(1f, 1f);
            topBarRt.anchorMax = new Vector2(1f, 1f);
            topBarRt.pivot = new Vector2(1f, 1f);
            topBarRt.anchoredPosition = new Vector2(-24f, -24f);
            topBarRt.sizeDelta = new Vector2(540f, 58f);

            HorizontalLayoutGroup topLayout = topBar.AddComponent<HorizontalLayoutGroup>();
            topLayout.spacing = 10f;
            topLayout.childAlignment = TextAnchor.MiddleRight;
            topLayout.childControlWidth = false;
            topLayout.childControlHeight = false;
            topLayout.childForceExpandWidth = false;
            topLayout.childForceExpandHeight = false;

            Button undoBtn = CreateCompactButton("Mobile_UndoBtn", topBar.transform, new Vector2(58f, 54f), CleanSurfaceKind.ButtonSecondary, null, "↩", fontBold, 20, out _, out _, out _);
            Button redoBtn = CreateCompactButton("Mobile_RedoBtn", topBar.transform, new Vector2(58f, 54f), CleanSurfaceKind.ButtonSecondary, null, "↪", fontBold, 20, out _, out _, out _);
            Button wireBtn = CreateCompactButton("Mobile_WiringBtn", topBar.transform, new Vector2(124f, 54f), CleanSurfaceKind.ButtonSecondary, sprWire, "เดินสาย", fontSemiBold, 15, out CleanRoundedSurface wireSurface, out Text wireLbl, out Image wireIcon);
            Button modeBtn = CreateCompactButton("Mobile_ModeToggleBtn", topBar.transform, new Vector2(144f, 54f), CleanSurfaceKind.ButtonPrimary, null, "ขับทดสอบ", fontBold, 16, out CleanRoundedSurface modeSurface, out Text modeLbl, out _);
            Button pauseBtn = CreateCompactButton("Mobile_PauseBtn", topBar.transform, new Vector2(58f, 54f), CleanSurfaceKind.ButtonSecondary, sprPause, sprPause != null ? string.Empty : "☰", fontBold, 20, out _, out _, out _);

            // 4. Group 1: Build Empty (Bottom-Right)
            GameObject buildEmptyGroup = CreateFullAnchorGroup("Mobile_Group_BuildEmpty", root.transform);
            Button buildPrimaryBtn = CreateActionButton(
                "Mobile_PrimaryActionBtn", buildEmptyGroup.transform,
                new Vector2(1f, 0f), new Vector2(-110f, 114f), new Vector2(132f, 132f),
                CleanSurfaceKind.ButtonPrimary, sprGrab, "หยิบ", fontBold, 18,
                out Text buildPrimaryLbl, out Image buildPrimaryIcon);

            Button buildJumpBtn = CreateActionButton(
                "Mobile_BuildJumpBtn", buildEmptyGroup.transform,
                new Vector2(1f, 0f), new Vector2(-264f, 96f), new Vector2(108f, 108f),
                CleanSurfaceKind.ButtonSecondary, sprJump, "กระโดด", fontSemiBold, 15,
                out _, out _);

            Button buildSecondaryBtn = CreateActionButton(
                "Mobile_SecondaryUnweldBtn", buildEmptyGroup.transform,
                new Vector2(1f, 0f), new Vector2(-114f, 240f), new Vector2(140f, 68f),
                CleanSurfaceKind.ButtonDanger, null, "ถอดเชื่อม", fontSemiBold, 15,
                out Text buildSecondaryLbl, out _);

            Button classicRotateBtn = CreateActionButton(
                "Mobile_ClassicRotateBtn", buildEmptyGroup.transform,
                new Vector2(1f, 0f), new Vector2(-264f, 224f), new Vector2(108f, 68f),
                CleanSurfaceKind.ButtonSecondary, sprRotate, "หมุน", fontSemiBold, 14,
                out _, out _);
            classicRotateBtn.gameObject.SetActive(false);

            // 5. Group 2: Build Carrying (Bottom-Right)
            GameObject buildCarryGroup = CreateFullAnchorGroup("Mobile_Group_BuildCarrying", root.transform);
            Button weldBtn = CreateActionButton(
                "Mobile_WeldBtn", buildCarryGroup.transform,
                new Vector2(1f, 0f), new Vector2(-112f, 116f), new Vector2(136f, 136f),
                CleanSurfaceKind.ButtonPrimary, sprWeld, "เชื่อมติด", fontBold, 17,
                out Text weldLbl, out _);
            CanvasGroup weldCg = weldBtn.gameObject.AddComponent<CanvasGroup>();

            Button dropBtn = CreateActionButton(
                "Mobile_DropBtn", buildCarryGroup.transform,
                new Vector2(1f, 0f), new Vector2(-264f, 144f), new Vector2(114f, 72f),
                CleanSurfaceKind.ButtonSecondary, null, "วางลง", fontSemiBold, 15,
                out _, out _);

            Button returnBtn = CreateActionButton(
                "Mobile_ReturnBtn", buildCarryGroup.transform,
                new Vector2(1f, 0f), new Vector2(-264f, 62f), new Vector2(114f, 68f),
                CleanSurfaceKind.ButtonDanger, null, "เก็บคืน", fontSemiBold, 15,
                out _, out _);

            MobileHoldButton rotateYawHold = CreateHoldActionButton(
                "Mobile_RotateYawBtn", buildCarryGroup.transform,
                new Vector2(1f, 0f), new Vector2(-94f, 246f), new Vector2(104f, 64f),
                CleanSurfaceKind.ButtonSecondary, sprRotate, "หมุน ↻", fontMedium, 14);

            MobileHoldButton rotatePitchHold = CreateHoldActionButton(
                "Mobile_RotatePitchBtn", buildCarryGroup.transform,
                new Vector2(1f, 0f), new Vector2(-208f, 246f), new Vector2(104f, 64f),
                CleanSurfaceKind.ButtonSecondary, sprRotate, "เอียง ⟳", fontMedium, 14);

            MobileHoldButton freeRotateHold = CreateHoldActionButton(
                "Mobile_FreeRotateBtn", buildCarryGroup.transform,
                new Vector2(1f, 0f), new Vector2(-322f, 246f), new Vector2(108f, 64f),
                CleanSurfaceKind.ButtonSubtle, sprRotate, "หมุนอิสระ", fontMedium, 13);

            Button distCloserBtn = CreateActionButton(
                "Mobile_DistCloserBtn", buildCarryGroup.transform,
                new Vector2(1f, 0f), new Vector2(-208f, 320f), new Vector2(104f, 54f),
                CleanSurfaceKind.ButtonSubtle, null, "ใกล้ -", fontSemiBold, 14,
                out _, out _);

            Button distFartherBtn = CreateActionButton(
                "Mobile_DistFartherBtn", buildCarryGroup.transform,
                new Vector2(1f, 0f), new Vector2(-94f, 320f), new Vector2(104f, 54f),
                CleanSurfaceKind.ButtonSubtle, null, "ไกล +", fontSemiBold, 14,
                out _, out _);

            // 6. Group 3: Build Wiring (Bottom-Right, safely below WiringHUD_Panel)
            GameObject buildWireGroup = CreateFullAnchorGroup("Mobile_Group_BuildWiring", root.transform);
            Button wireConnectBtn = CreateActionButton(
                "Mobile_WireConnectBtn", buildWireGroup.transform,
                new Vector2(1f, 0f), new Vector2(-112f, 114f), new Vector2(136f, 136f),
                CleanSurfaceKind.ButtonPrimary, sprWire, "เลือกต้นทาง", fontBold, 16,
                out Text wireConnectLbl, out _);

            Button wireCancelBtn = CreateActionButton(
                "Mobile_WireCancelBtn", buildWireGroup.transform,
                new Vector2(1f, 0f), new Vector2(-268f, 102f), new Vector2(124f, 80f),
                CleanSurfaceKind.ButtonDanger, null, "ถอดสาย", fontSemiBold, 15,
                out Text wireCancelLbl, out _);

            // Signal switcher pill (< | Signal Name | >)
            GameObject signalBar = CreateSurfaceBox(
                "Mobile_WireSignalBar", buildWireGroup.transform, CleanSurfaceKind.GlassCard,
                new Vector2(1f, 0f), new Vector2(-190f, 232f), new Vector2(292f, 60f));

            Button wirePrevBtn = CreateActionButton(
                "Mobile_WirePrevBtn", signalBar.transform,
                new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(56f, 46f),
                CleanSurfaceKind.ButtonSecondary, null, "<", fontBold, 20,
                out _, out _);

            Button wireNextBtn = CreateActionButton(
                "Mobile_WireNextBtn", signalBar.transform,
                new Vector2(1f, 0.5f), new Vector2(-36f, 0f), new Vector2(56f, 46f),
                CleanSurfaceKind.ButtonSecondary, null, ">", fontBold, 20,
                out _, out _);

            Text wireActiveLbl = CreateCenteredLabel("Mobile_WireBindingLabel", signalBar.transform, "คันเร่ง", fontSemiBold, 16, CleanUITheme.TextAmber);
            RectTransform wireLblRt = wireActiveLbl.rectTransform;
            wireLblRt.anchorMin = new Vector2(0f, 0f);
            wireLblRt.anchorMax = new Vector2(1f, 1f);
            wireLblRt.offsetMin = new Vector2(68f, 4f);
            wireLblRt.offsetMax = new Vector2(-68f, -4f);

            // 7. Group 4: Simulate Seated (Driving Controls)
            GameObject simSeatedGroup = CreateFullAnchorGroup("Mobile_Group_SimulateSeated", root.transform);

            MobileHoldButton steerLeftHold = CreateHoldActionButton(
                "Mobile_SteerLeftBtn", simSeatedGroup.transform,
                new Vector2(0f, 0f), new Vector2(114f, 106f), new Vector2(140f, 120f),
                CleanSurfaceKind.ButtonSecondary, sprSteerLeft, "ซ้าย", fontBold, 17);

            MobileHoldButton steerRightHold = CreateHoldActionButton(
                "Mobile_SteerRightBtn", simSeatedGroup.transform,
                new Vector2(0f, 0f), new Vector2(272f, 106f), new Vector2(140f, 120f),
                CleanSurfaceKind.ButtonSecondary, sprSteerRight, "ขวา", fontBold, 17);

            MobileHoldButton gasHold = CreateHoldActionButton(
                "Mobile_GasBtn", simSeatedGroup.transform,
                new Vector2(1f, 0f), new Vector2(-104f, 122f), new Vector2(128f, 150f),
                CleanSurfaceKind.ButtonPrimary, sprGas, "คันเร่ง", fontBold, 17);

            MobileHoldButton reverseHold = CreateHoldActionButton(
                "Mobile_ReverseBtn", simSeatedGroup.transform,
                new Vector2(1f, 0f), new Vector2(-240f, 102f), new Vector2(112f, 112f),
                CleanSurfaceKind.ButtonSecondary, sprReverse, "ถอย", fontSemiBold, 16);

            MobileHoldButton brakeHold = CreateHoldActionButton(
                "Mobile_BrakeBtn", simSeatedGroup.transform,
                new Vector2(1f, 0f), new Vector2(-366f, 102f), new Vector2(112f, 112f),
                CleanSurfaceKind.ButtonDanger, sprBrake, "เบรก", fontBold, 16);

            // Right compact utility row above pedals
            Button cameraBtn = CreateActionButton(
                "Mobile_CameraBtn", simSeatedGroup.transform,
                new Vector2(1f, 0f), new Vector2(-92f, 248f), new Vector2(104f, 64f),
                CleanSurfaceKind.ButtonSubtle, sprCamera, "มุมกล้อง", fontMedium, 13,
                out _, out _);

            Button exitSeatBtn = CreateActionButton(
                "Mobile_ExitSeatBtn", simSeatedGroup.transform,
                new Vector2(1f, 0f), new Vector2(-206f, 248f), new Vector2(104f, 64f),
                CleanSurfaceKind.ButtonSubtle, null, "ลงรถ", fontSemiBold, 14,
                out _, out _);

            Button towSeatedBtn = CreateActionButton(
                "Mobile_TowSeatedBtn", simSeatedGroup.transform,
                new Vector2(1f, 0f), new Vector2(-320f, 248f), new Vector2(104f, 64f),
                CleanSurfaceKind.ButtonSubtle, null, "ลากกลับ", fontSemiBold, 14,
                out _, out _);

            // Compact horn / lights / conditional gadgets row
            MobileHoldButton hornHold = CreateHoldActionButton(
                "Mobile_HornBtn", simSeatedGroup.transform,
                new Vector2(1f, 0f), new Vector2(-92f, 322f), new Vector2(104f, 52f),
                CleanSurfaceKind.ButtonSubtle, null, "แตร", fontMedium, 14);

            MobileHoldButton lightsHold = CreateHoldActionButton(
                "Mobile_LightsBtn", simSeatedGroup.transform,
                new Vector2(1f, 0f), new Vector2(-206f, 322f), new Vector2(104f, 52f),
                CleanSurfaceKind.ButtonSubtle, null, "ไฟ", fontMedium, 14);

            MobileHoldButton action1Hold = CreateHoldActionButton(
                "Mobile_Action1Btn", simSeatedGroup.transform,
                new Vector2(1f, 0f), new Vector2(-320f, 322f), new Vector2(104f, 52f),
                CleanSurfaceKind.ButtonSecondary, null, "แอคชัน 1", fontMedium, 13);

            MobileHoldButton action2Hold = CreateHoldActionButton(
                "Mobile_Action2Btn", simSeatedGroup.transform,
                new Vector2(1f, 0f), new Vector2(-92f, 384f), new Vector2(104f, 52f),
                CleanSurfaceKind.ButtonSecondary, null, "แอคชัน 2", fontMedium, 13);

            MobileHoldButton winchInHold = CreateHoldActionButton(
                "Mobile_WinchInBtn", simSeatedGroup.transform,
                new Vector2(1f, 0f), new Vector2(-206f, 384f), new Vector2(104f, 52f),
                CleanSurfaceKind.ButtonSecondary, null, "ดึงรอก", fontMedium, 13);

            MobileHoldButton winchOutHold = CreateHoldActionButton(
                "Mobile_WinchOutBtn", simSeatedGroup.transform,
                new Vector2(1f, 0f), new Vector2(-320f, 384f), new Vector2(104f, 52f),
                CleanSurfaceKind.ButtonSecondary, null, "ปล่อยรอก", fontMedium, 13);

            // 8. Group 5: Simulate On Foot (Bottom-Right)
            GameObject simFootGroup = CreateFullAnchorGroup("Mobile_Group_SimulateOnFoot", root.transform);
            Button footBoardBtn = CreateActionButton(
                "Mobile_FootBoardBtn", simFootGroup.transform,
                new Vector2(1f, 0f), new Vector2(-112f, 114f), new Vector2(136f, 136f),
                CleanSurfaceKind.ButtonPrimary, sprGrab, "ขึ้นรถ/สวิตช์", fontBold, 15,
                out _, out _);

            Button footJumpBtn = CreateActionButton(
                "Mobile_FootJumpBtn", simFootGroup.transform,
                new Vector2(1f, 0f), new Vector2(-264f, 96f), new Vector2(108f, 108f),
                CleanSurfaceKind.ButtonSecondary, sprJump, "กระโดด", fontSemiBold, 15,
                out _, out _);

            Button footTowBtn = CreateActionButton(
                "Mobile_FootTowBtn", simFootGroup.transform,
                new Vector2(1f, 0f), new Vector2(-112f, 240f), new Vector2(136f, 68f),
                CleanSurfaceKind.ButtonSecondary, null, "ลากกลับ", fontSemiBold, 15,
                out _, out _);

            // Wire references onto MobileControlsUI
            mobileUi.ConfigureCoreReferences(controller, pauseMenu, computerTerminal, root, safeArea, touchLookPad, joyRoot, virtualJoystick);
            mobileUi.ConfigureTopBar(topBar, pauseBtn, modeBtn, modeSurface, modeLbl, wireBtn, wireSurface, wireLbl, wireIcon, undoBtn, redoBtn);
            mobileUi.ConfigureBuildEmptyGroup(buildEmptyGroup, buildJumpBtn, buildPrimaryBtn, buildPrimaryLbl, buildPrimaryIcon, buildSecondaryBtn, buildSecondaryLbl, classicRotateBtn);
            mobileUi.ConfigureBuildCarryingGroup(buildCarryGroup, weldBtn, weldLbl, weldCg, dropBtn, returnBtn, rotateYawHold, rotatePitchHold, freeRotateHold, distCloserBtn, distFartherBtn);
            mobileUi.ConfigureBuildWiringGroup(buildWireGroup, wireConnectBtn, wireConnectLbl, wireCancelBtn, wireCancelLbl, wirePrevBtn, wireNextBtn, wireActiveLbl);
            mobileUi.ConfigureSimulateSeatedGroup(simSeatedGroup, steerLeftHold, steerRightHold, gasHold, reverseHold, brakeHold, cameraBtn, exitSeatBtn, towSeatedBtn, hornHold, lightsHold, action1Hold, action2Hold, winchInHold, winchOutHold);
            mobileUi.ConfigureSimulateOnFootGroup(simFootGroup, footJumpBtn, footBoardBtn, footTowBtn);

            // Default hidden in edit mode (activated automatically at runtime when MobileInputBridge.IsMobileControlsActive)
            root.SetActive(false);
            EditorUtility.SetDirty(mobileUi);
        }

        private static void EnsurePauseMenuMobileToggleInActiveScene()
        {
            PauseMenuUI pauseMenu = UnityEngine.Object.FindFirstObjectByType<PauseMenuUI>();
            if (pauseMenu == null)
            {
                return;
            }

            Transform pauseModal = pauseMenu.transform.Find("PauseMenu_Modal");
            if (pauseModal == null)
            {
                Canvas hudCanvas = FindTargetHudCanvas();
                if (hudCanvas != null)
                {
                    pauseModal = hudCanvas.transform.Find("PauseMenu_Modal");
                }
            }

            if (pauseModal == null)
            {
                return;
            }

            Transform card = pauseModal.Find("Pause_Card");
            if (card == null)
            {
                return;
            }

            // Expand Pause_Card slightly to cleanly fit the Mobile Controls toggle below Music Controls
            RectTransform cardRt = card as RectTransform;
            if (cardRt != null)
            {
                cardRt.offsetMin = new Vector2(-194f, -298f);
                cardRt.offsetMax = new Vector2(194f, 298f);
            }

            // Remove previous button if re-running setup
            Transform existingBtn = card.Find("Pause_MobileControlsBtn");
            if (existingBtn != null)
            {
                UnityEngine.Object.DestroyImmediate(existingBtn.gameObject);
            }

            Font fontSemiBold = LoadPromptFont(CleanUITheme.PromptSemiBoldPath);

            Button mobileToggleBtn = CreateActionButton(
                "Pause_MobileControlsBtn",
                card,
                new Vector2(0.5f, 1f),
                new Vector2(0f, -476f),
                new Vector2(316f, 42f),
                CleanSurfaceKind.ButtonSecondary,
                null,
                "ปุ่มมือถือ: อัตโนมัติ",
                fontSemiBold,
                15,
                out Text mobileToggleLbl,
                out _);

            // Move Quit button down slightly below the new mobile toggle button
            Transform quitTr = card.Find("Pause_QuitBtn");
            if (quitTr is RectTransform quitRt)
            {
                quitRt.anchoredPosition = new Vector2(0f, -536f);
            }

            pauseMenu.ConfigureMobileControlsToggle(mobileToggleBtn, mobileToggleLbl);
            EditorUtility.SetDirty(pauseMenu);
        }

        private static Canvas FindTargetHudCanvas()
        {
            DiegeticWorkshopHUD diegetic = UnityEngine.Object.FindFirstObjectByType<DiegeticWorkshopHUD>();
            if (diegetic != null)
            {
                Canvas c = diegetic.GetComponentInParent<Canvas>();
                if (c != null) return c;
            }

            WorkshopHUD workshopHud = UnityEngine.Object.FindFirstObjectByType<WorkshopHUD>();
            if (workshopHud != null)
            {
                Canvas c = workshopHud.GetComponentInParent<Canvas>();
                if (c != null) return c;
            }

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

        private static int FindInsertSiblingIndexBeforeModals(Transform canvasRoot)
        {
            for (int i = 0; i < canvasRoot.childCount; i++)
            {
                string n = canvasRoot.GetChild(i).name;
                if (n == "WiringHUD_Panel" || n.EndsWith("_Modal", StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return canvasRoot.childCount;
        }

        private static Font LoadPromptFont(string path)
        {
            Font font = AssetDatabase.LoadAssetAtPath<Font>(path);
            if (font == null)
            {
                font = AssetDatabase.LoadAssetAtPath<Font>(CleanUITheme.PromptRegularPath);
            }
            return font;
        }

        private static Sprite LoadMobileIcon(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{MobileIconsFolder}/{fileName}");
        }

        private static GameObject CreateFullAnchorGroup(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        private static GameObject CreateSurfaceBox(
            string name,
            Transform parent,
            CleanSurfaceKind kind,
            Vector2 anchor,
            Vector2 anchoredPos,
            Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            go.AddComponent<Image>();
            CleanRoundedSurface surf = go.AddComponent<CleanRoundedSurface>();
            surf.SetStyle(kind);
            return go;
        }

        private static Button CreateCompactButton(
            string name,
            Transform parent,
            Vector2 size,
            CleanSurfaceKind kind,
            Sprite iconSprite,
            string labelText,
            Font font,
            int fontSize,
            out CleanRoundedSurface surface,
            out Text label,
            out Image iconImg)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = size;

            Image bg = go.AddComponent<Image>();
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            surface = go.AddComponent<CleanRoundedSurface>();
            surface.SetStyle(kind);

            Color fg = kind == CleanSurfaceKind.ButtonPrimary ? CleanUITheme.TextOnAmber : CleanUITheme.TextPrimary;
            iconImg = null;
            label = null;

            bool hasIcon = iconSprite != null;
            bool hasText = !string.IsNullOrEmpty(labelText);

            if (hasIcon && hasText)
            {
                iconImg = CreateIconImage("Icon", go.transform, iconSprite, fg, new Vector2(24f, 24f), new Vector2(-34f, 0f));
                label = CreateCenteredLabel("Label", go.transform, labelText, font, fontSize, fg);
                label.rectTransform.anchoredPosition = new Vector2(14f, 0f);
            }
            else if (hasIcon)
            {
                iconImg = CreateIconImage("Icon", go.transform, iconSprite, fg, new Vector2(28f, 28f), Vector2.zero);
            }
            else
            {
                label = CreateCenteredLabel("Label", go.transform, labelText ?? string.Empty, font, fontSize, fg);
            }

            return btn;
        }

        private static Button CreateActionButton(
            string name,
            Transform parent,
            Vector2 anchor,
            Vector2 anchoredPos,
            Vector2 size,
            CleanSurfaceKind kind,
            Sprite iconSprite,
            string labelText,
            Font font,
            int fontSize,
            out Text label,
            out Image iconImg)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image bg = go.AddComponent<Image>();
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            CleanRoundedSurface surf = go.AddComponent<CleanRoundedSurface>();
            surf.SetStyle(kind);

            Color fg = kind == CleanSurfaceKind.ButtonPrimary ? CleanUITheme.TextOnAmber : CleanUITheme.TextPrimary;
            PopulateIconAndLabel(go.transform, size, iconSprite, labelText, font, fontSize, fg, out label, out iconImg);
            return btn;
        }

        private static MobileHoldButton CreateHoldActionButton(
            string name,
            Transform parent,
            Vector2 anchor,
            Vector2 anchoredPos,
            Vector2 size,
            CleanSurfaceKind kind,
            Sprite iconSprite,
            string labelText,
            Font font,
            int fontSize)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image bg = go.AddComponent<Image>();
            GetHoldPalette(kind, out Color normal, out Color pressed, out Color fg);
            CleanRoundedSurface surf = go.AddComponent<CleanRoundedSurface>();
            surf.SetStyleWithColor(kind, normal);

            MobileHoldButton hold = go.AddComponent<MobileHoldButton>();
            hold.ConfigureColors(bg, normal, pressed);

            PopulateIconAndLabel(go.transform, size, iconSprite, labelText, font, fontSize, fg, out _, out _);
            return hold;
        }

        private static void PopulateIconAndLabel(
            Transform parent,
            Vector2 buttonSize,
            Sprite iconSprite,
            string labelText,
            Font font,
            int fontSize,
            Color fg,
            out Text label,
            out Image iconImg)
        {
            iconImg = null;
            bool hasIcon = iconSprite != null;
            bool tallEnoughForStack = buttonSize.y >= 88f;

            if (hasIcon && tallEnoughForStack)
            {
                float iconDim = Mathf.Clamp(buttonSize.y * 0.40f, 30f, 52f);
                iconImg = CreateIconImage("Icon", parent, iconSprite, fg, new Vector2(iconDim, iconDim), new Vector2(0f, buttonSize.y * 0.14f));
                label = CreateCenteredLabel("Label", parent, labelText, font, fontSize, fg);
                label.rectTransform.anchorMin = new Vector2(0f, 0f);
                label.rectTransform.anchorMax = new Vector2(1f, 0.42f);
                label.rectTransform.offsetMin = new Vector2(6f, 4f);
                label.rectTransform.offsetMax = new Vector2(-6f, 0f);
            }
            else if (hasIcon)
            {
                iconImg = CreateIconImage("Icon", parent, iconSprite, fg, new Vector2(22f, 22f), new Vector2(-buttonSize.x * 0.28f, 0f));
                label = CreateCenteredLabel("Label", parent, labelText, font, fontSize, fg);
                label.rectTransform.anchorMin = new Vector2(0.28f, 0f);
                label.rectTransform.anchorMax = new Vector2(1f, 1f);
                label.rectTransform.offsetMin = new Vector2(4f, 2f);
                label.rectTransform.offsetMax = new Vector2(-6f, -2f);
            }
            else
            {
                label = CreateCenteredLabel("Label", parent, labelText, font, fontSize, fg);
            }
        }

        private static Image CreateIconImage(string name, Transform parent, Sprite sprite, Color tint, Vector2 size, Vector2 pos)
        {
            GameObject iconObj = new GameObject(name);
            iconObj.transform.SetParent(parent, false);
            RectTransform rt = iconObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = iconObj.AddComponent<Image>();
            img.sprite = sprite;
            img.color = tint;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        private static Text CreateCenteredLabel(string name, Transform parent, string textValue, Font font, int fontSize, Color color)
        {
            GameObject txtObj = new GameObject(name);
            txtObj.transform.SetParent(parent, false);
            RectTransform rt = txtObj.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(6f, 4f);
            rt.offsetMax = new Vector2(-6f, -4f);

            Text txt = txtObj.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.text = textValue ?? string.Empty;
            txt.raycastTarget = false;
            return txt;
        }

        private static void GetHoldPalette(CleanSurfaceKind kind, out Color normal, out Color pressed, out Color fg)
        {
            switch (kind)
            {
                case CleanSurfaceKind.ButtonPrimary:
                    normal = CleanUITheme.AmberPrimary;
                    pressed = CleanUITheme.AmberPressed;
                    fg = CleanUITheme.TextOnAmber;
                    break;
                case CleanSurfaceKind.ButtonDanger:
                    normal = CleanUITheme.DangerRed;
                    pressed = CleanUITheme.DangerRedPressed;
                    fg = CleanUITheme.TextPrimary;
                    break;
                case CleanSurfaceKind.ButtonSubtle:
                    normal = CleanUITheme.ButtonSubtle;
                    pressed = CleanUITheme.ButtonSubtlePressed;
                    fg = CleanUITheme.TextPrimary;
                    break;
                default:
                    normal = CleanUITheme.ButtonSecondary;
                    pressed = CleanUITheme.ButtonSecondaryPressed;
                    fg = CleanUITheme.TextPrimary;
                    break;
            }
        }
    }
}

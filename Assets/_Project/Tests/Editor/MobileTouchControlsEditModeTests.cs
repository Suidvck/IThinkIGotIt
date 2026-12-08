using ITGI.Core;
using ITGI.Gameplay;
using ITGI.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ITGI.Tests.Editor
{
    public class MobileTouchControlsEditModeTests
    {
        private MobileControlsDisplayMode originalDisplayMode;
        private bool hadSavedDisplayMode;

        private static readonly string[] ExpectedIconPaths =
        {
            "Assets/_Project/Art/UI/Mobile/Icon_Mobile_JoystickBase.png",
            "Assets/_Project/Art/UI/Mobile/Icon_Mobile_JoystickKnob.png",
            "Assets/_Project/Art/UI/Mobile/Icon_Mobile_SteerLeft.png",
            "Assets/_Project/Art/UI/Mobile/Icon_Mobile_SteerRight.png",
            "Assets/_Project/Art/UI/Mobile/Icon_Mobile_Gas.png",
            "Assets/_Project/Art/UI/Mobile/Icon_Mobile_Reverse.png",
            "Assets/_Project/Art/UI/Mobile/Icon_Mobile_Brake.png",
            "Assets/_Project/Art/UI/Mobile/Icon_Mobile_Jump.png",
            "Assets/_Project/Art/UI/Mobile/Icon_Mobile_Grab.png",
            "Assets/_Project/Art/UI/Mobile/Icon_Mobile_Weld.png",
            "Assets/_Project/Art/UI/Mobile/Icon_Mobile_Rotate.png",
            "Assets/_Project/Art/UI/Mobile/Icon_Mobile_Camera.png",
            "Assets/_Project/Art/UI/Mobile/Icon_Mobile_Pause.png",
            "Assets/_Project/Art/UI/Mobile/Icon_Mobile_Wire.png"
        };

        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();
            hadSavedDisplayMode = PlayerPrefs.HasKey(MobileInputBridge.DisplayModePrefKey);
            originalDisplayMode = MobileInputBridge.DisplayMode;
            MobileInputBridge.SetAutoDetectOverrideForTests(null);
            MobileInputBridge.ClearActiveOverride();
            MobileInputBridge.ResetAllInputs();
        }

        [TearDown]
        public void TearDown()
        {
            MobileInputBridge.SetAutoDetectOverrideForTests(null);
            MobileInputBridge.ClearActiveOverride();
            MobileInputBridge.ResetAllInputs();
            if (hadSavedDisplayMode)
            {
                MobileInputBridge.SetDisplayMode(originalDisplayMode, persist: true);
            }
            else
            {
                PlayerPrefs.DeleteKey(MobileInputBridge.DisplayModePrefKey);
                MobileInputBridge.ReloadDisplayModeFromPrefs();
            }
            EventBus.ClearAll();
        }

        [Test]
        public void MobileInputBridge_DisplayMode_PersistsAndEvaluatesAutoForceOnForceOff()
        {
            MobileInputBridge.SetDisplayMode(MobileControlsDisplayMode.Auto, persist: true);
            Assert.AreEqual(0, PlayerPrefs.GetInt(MobileInputBridge.DisplayModePrefKey));

            MobileInputBridge.SetAutoDetectOverrideForTests(false);
            Assert.IsFalse(MobileInputBridge.IsMobileControlsActive);

            MobileInputBridge.SetAutoDetectOverrideForTests(true);
            Assert.IsTrue(MobileInputBridge.IsMobileControlsActive);

            MobileInputBridge.SetAutoDetectOverrideForTests(false);
            MobileInputBridge.SetDisplayMode(MobileControlsDisplayMode.ForceOn, persist: true);
            Assert.AreEqual(1, PlayerPrefs.GetInt(MobileInputBridge.DisplayModePrefKey));
            Assert.IsTrue(MobileInputBridge.IsMobileControlsActive);

            MobileInputBridge.MoveAxis = new Vector2(0.5f, 0.9f);
            MobileInputBridge.ThrottleAxis = 1f;
            MobileInputBridge.SteerAxis = -1f;
            MobileInputBridge.BrakePressed = true;
            MobileInputBridge.AddLookDelta(new Vector2(12f, -4f));
            MobileInputBridge.TriggerJump();

            Assert.AreEqual(new Vector2(12f, -4f), MobileInputBridge.ConsumeLookDelta());
            Assert.AreEqual(Vector2.zero, MobileInputBridge.ConsumeLookDelta());
            Assert.IsTrue(MobileInputBridge.ConsumeJumpPressed());
            Assert.IsFalse(MobileInputBridge.ConsumeJumpPressed());

            MobileInputBridge.SetDisplayMode(MobileControlsDisplayMode.ForceOff, persist: true);
            Assert.AreEqual(2, PlayerPrefs.GetInt(MobileInputBridge.DisplayModePrefKey));
            Assert.IsFalse(MobileInputBridge.IsMobileControlsActive);
            Assert.AreEqual(Vector2.zero, MobileInputBridge.MoveAxis);
            Assert.AreEqual(0f, MobileInputBridge.ThrottleAxis);
            Assert.IsFalse(MobileInputBridge.BrakePressed);

            // Cycle: ForceOff -> Auto -> ForceOn -> ForceOff
            Assert.AreEqual(MobileControlsDisplayMode.Auto, MobileInputBridge.CycleDisplayMode());
            Assert.AreEqual(MobileControlsDisplayMode.ForceOn, MobileInputBridge.CycleDisplayMode());
            Assert.AreEqual(MobileControlsDisplayMode.ForceOff, MobileInputBridge.CycleDisplayMode());
        }

        [Test]
        public void MobileIcons_All14Files_ImportedAsSpriteWithAlphaTransparency()
        {
            for (int i = 0; i < ExpectedIconPaths.Length; i++)
            {
                string path = ExpectedIconPaths[i];
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.IsNotNull(importer, $"Missing TextureImporter for mobile icon: {path}");
                Assert.AreEqual(TextureImporterType.Sprite, importer.textureType, $"Icon must be Sprite (2D and UI): {path}");
                Assert.IsTrue(importer.alphaIsTransparency, $"Icon must enable alphaIsTransparency: {path}");

                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                Assert.IsNotNull(sprite, $"Failed to load Sprite asset at {path}");
            }
        }

        [Test]
        public void MobileInputBridge_AutoMode_IsFalseOnDesktopAndTrueOnSimulatedMobile()
        {
            MobileInputBridge.SetAutoDetectOverrideForTests(null);
            MobileInputBridge.SetDisplayMode(MobileControlsDisplayMode.Auto, persist: false);
            if (!Application.isMobilePlatform && SystemInfo.deviceType != DeviceType.Handheld)
            {
                Assert.IsFalse(MobileInputBridge.DetectAutoMobilePlatform(),
                    "Auto mode must NOT activate mobile controls on Windows/Desktop PC.");
                Assert.IsFalse(MobileInputBridge.IsMobileControlsActive,
                    "IsMobileControlsActive must be false in Auto mode on Desktop PC.");
            }

            MobileInputBridge.SetAutoDetectOverrideForTests(true);
            Assert.IsTrue(MobileInputBridge.IsMobileControlsActive,
                "Auto mode must activate mobile controls on Mobile/Handheld devices.");
        }

        [Test]
        public void MobileProjectSettings_LandscapeOnlyAndAndroidPackageIdConfigured()
        {
            Assert.AreEqual(UIOrientation.AutoRotation, PlayerSettings.defaultInterfaceOrientation);
            Assert.IsFalse(PlayerSettings.allowedAutorotateToPortrait, "Portrait orientation must be disabled for mobile.");
            Assert.IsFalse(PlayerSettings.allowedAutorotateToPortraitUpsideDown, "PortraitUpsideDown must be disabled for mobile.");
            Assert.IsTrue(PlayerSettings.allowedAutorotateToLandscapeLeft, "LandscapeLeft must be enabled.");
            Assert.IsTrue(PlayerSettings.allowedAutorotateToLandscapeRight, "LandscapeRight must be enabled.");
            Assert.AreEqual(
                "com.ITGIStudio.IThinkIGotIt",
                PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android),
                "Android Package ID must be com.ITGIStudio.IThinkIGotIt.");
            Assert.IsFalse(EditorUserBuildSettings.buildAppBundle, "Android build must output APK (buildAppBundle=false).");
            Assert.AreEqual(
                ScriptingImplementation.IL2CPP,
                PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android),
                "Android scripting backend must be IL2CPP.");
            Assert.IsTrue(
                (PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) != 0,
                "Android targetArchitectures must include ARM64.");
            Assert.GreaterOrEqual(PlayerSettings.Android.bundleVersionCode, 3);
            Assert.AreEqual("0.2.1", PlayerSettings.bundleVersion);
            Assert.IsTrue(PlayerSettings.stripEngineCode, "stripEngineCode must be enabled for Android APK optimization.");
        }

        [Test]
        public void MobileOptimizationV2_URPAsset_MaterialsInstancing_AndOptimizerHelper_MeetSpec()
        {
            RenderPipelineAsset mobileRp = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            Assert.IsNotNull(mobileRp, "Mobile_RPAsset.asset must exist.");
            SerializedObject rpSo = new SerializedObject(mobileRp);
            Assert.IsFalse(rpSo.FindProperty("m_SupportsHDR").boolValue, "Mobile URP must disable HDR.");
            Assert.AreEqual(1, rpSo.FindProperty("m_MSAA").intValue, "Mobile URP must disable MSAA (1x).");
            Assert.AreEqual(0.7f, rpSo.FindProperty("m_RenderScale").floatValue, 0.01f, "Mobile URP renderScale must be 0.7.");
            Assert.AreEqual(512, rpSo.FindProperty("m_MainLightShadowmapResolution").intValue, "Mobile URP shadowmap must be 512.");
            Assert.AreEqual(28f, rpSo.FindProperty("m_ShadowDistance").floatValue, 0.1f, "Mobile URP shadowDistance must be 28.");
            Assert.AreEqual(1, rpSo.FindProperty("m_ShadowCascadeCount").intValue, "Mobile URP shadowCascadeCount must be 1.");
            Assert.IsFalse(rpSo.FindProperty("m_SoftShadowsSupported").boolValue, "Mobile URP must disable Soft Shadows.");
            Assert.AreEqual(1, rpSo.FindProperty("m_AdditionalLightsPerObjectLimit").intValue, "Mobile URP maxAdditionalLightsCount must be 1.");
            Assert.IsTrue(rpSo.FindProperty("m_UseSRPBatcher").boolValue, "Mobile URP must keep SRP Batcher enabled.");
            Assert.IsTrue(rpSo.FindProperty("m_SupportsDynamicBatching").boolValue, "Mobile URP must enable Dynamic Batching.");

            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/_Project" });
            int checkedMatCount = 0;
            for (int i = 0; i < matGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(matGuids[i]);
                if (!path.EndsWith(".mat", System.StringComparison.OrdinalIgnoreCase)) continue;
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                Assert.IsNotNull(mat);
                Assert.IsTrue(mat.enableInstancing, $"Material '{path}' must enable GPU Instancing.");
                checkedMatCount++;
            }
            Assert.GreaterOrEqual(checkedMatCount, 50, "Expected at least 50 .mat files under Assets/_Project.");

            GameObject camObj = new GameObject("TempMobileOptCam");
            try
            {
                Camera cam = camObj.AddComponent<Camera>();
                cam.farClipPlane = 1000f;
                cam.allowHDR = true;
                cam.allowMSAA = true;
                MobilePerformanceOptimizer.ApplyToCamera(cam);
                Assert.LessOrEqual(cam.farClipPlane, 260f);
                Assert.IsFalse(cam.allowHDR);
                Assert.IsFalse(cam.allowMSAA);
            }
            finally
            {
                Object.DestroyImmediate(camObj);
            }
        }

        [Test]
        public void VehicleSandbox_HasMobileControlsUI_PauseToggle_PromptFonts_AndNoCityRoof2()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Vehicle_Sandbox.unity", OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            // Regression guard: StageV3_CityRoof_2 must remain deleted!
            Transform[] allTransforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allTransforms.Length; i++)
            {
                Assert.AreNotEqual("StageV3_CityRoof_2", allTransforms[i].name,
                    "Regression: StageV3_CityRoof_2 must NOT exist in Vehicle_Sandbox.unity!");
            }

            MobileControlsUI mobileUi = Object.FindFirstObjectByType<MobileControlsUI>(FindObjectsInactive.Include);
            Assert.IsNotNull(mobileUi, "MobileControlsUI must be wired additively in Vehicle_Sandbox.unity.");
            Assert.IsNotNull(mobileUi.ControlsRoot);
            Assert.IsNotNull(mobileUi.SafeAreaFitter);
            Assert.IsNotNull(mobileUi.TouchLookPad);
            Assert.IsNotNull(mobileUi.VirtualJoystick);
            Assert.IsNotNull(mobileUi.TopUtilityBar);
            Assert.IsNotNull(mobileUi.BuildEmptyGroup);
            Assert.IsNotNull(mobileUi.BuildCarryingGroup);
            Assert.IsNotNull(mobileUi.BuildWiringGroup);
            Assert.IsNotNull(mobileUi.SimulateSeatedGroup);
            Assert.IsNotNull(mobileUi.SimulateOnFootGroup);

            // QA Fix 1: TouchLookPad must NOT cull transparent mesh and must remain raycastable
            Image lookImg = mobileUi.TouchLookPad.GetComponent<Image>();
            Assert.IsNotNull(lookImg);
            Assert.IsTrue(lookImg.raycastTarget, "TouchLookPad Image must have raycastTarget=true.");
            Assert.IsFalse(lookImg.canvasRenderer.cullTransparentMesh, "TouchLookPad must disable cullTransparentMesh.");
            Assert.Greater(lookImg.color.a, 0f, "TouchLookPad should keep tiny non-zero alpha so GraphicRaycaster never culls it.");

            // QA Fix 2 & v2 Sizing: VirtualJoystick must have centered pivot (0.5, 0.5) and enlarged 290x290 size
            RectTransform joyRt = mobileUi.VirtualJoystick.GetComponent<RectTransform>();
            Assert.IsNotNull(joyRt);
            Assert.AreEqual(0.5f, joyRt.pivot.x, 0.001f, "VirtualJoystick pivot.x must be 0.5.");
            Assert.AreEqual(0.5f, joyRt.pivot.y, 0.001f, "VirtualJoystick pivot.y must be 0.5.");
            Assert.AreEqual(290f, joyRt.sizeDelta.x, 0.5f, "v2 VirtualJoystick width must be 290.");
            Assert.AreEqual(290f, joyRt.sizeDelta.y, 0.5f, "v2 VirtualJoystick height must be 290.");

            // v2 Ergonomic sizing & Nested Canvas isolation checks
            Canvas nestedCanvas = mobileUi.ControlsRoot.GetComponent<Canvas>();
            GraphicRaycaster nestedRaycaster = mobileUi.ControlsRoot.GetComponent<GraphicRaycaster>();
            Assert.IsNotNull(nestedCanvas, "v2 Optimization: MobileControlsRoot must have a nested Canvas.");
            Assert.IsNotNull(nestedRaycaster, "v2 Optimization: MobileControlsRoot must have its own GraphicRaycaster.");
            Assert.IsFalse(nestedCanvas.overrideSorting, "Nested Canvas must keep overrideSorting=false so modals stay on top.");

            RectTransform topBarRt = mobileUi.TopUtilityBar.GetComponent<RectTransform>();
            Assert.AreEqual(84f, topBarRt.sizeDelta.y, 0.5f, "v2 TopUtilityBar height must be 84px.");
            RectTransform primaryRt = mobileUi.BuildPrimaryActionButton.GetComponent<RectTransform>();
            Assert.AreEqual(196f, primaryRt.sizeDelta.x, 0.5f, "v2 Primary action button must be 196x196.");
            RectTransform steerLeftRt = mobileUi.SteerLeftHold.GetComponent<RectTransform>();
            Assert.AreEqual(200f, steerLeftRt.sizeDelta.x, 0.5f, "v2 SteerLeft button must be 200x172.");
            Assert.AreEqual(172f, steerLeftRt.sizeDelta.y, 0.5f);
            RectTransform gasRt = mobileUi.GasHold.GetComponent<RectTransform>();
            Assert.AreEqual(184f, gasRt.sizeDelta.x, 0.5f, "v2 Gas pedal must be 184x214.");
            Assert.AreEqual(214f, gasRt.sizeDelta.y, 0.5f);

            PlayerFPSController fpsPlayer = Object.FindFirstObjectByType<PlayerFPSController>(FindObjectsInactive.Include);
            Assert.IsNotNull(fpsPlayer);
            Assert.AreEqual(3.6f, fpsPlayer.MobileWalkSpeed, 0.05f, "v2 mobileWalkSpeed must be 3.6 m/s.");
            Assert.AreEqual(6f, fpsPlayer.WalkSpeed, 0.05f, "PC walkSpeed must remain 6 m/s.");
            Assert.AreEqual(10f, fpsPlayer.SprintSpeed, 0.05f, "PC sprintSpeed must remain 10 m/s.");

            // QA Fix 3: All MobileHoldButton controls must NOT be pure white initially (CleanRoundedSurface preserves tinted normalColor)
            MobileHoldButton[] holdButtons = mobileUi.ControlsRoot.GetComponentsInChildren<MobileHoldButton>(true);
            Assert.GreaterOrEqual(holdButtons.Length, 10, "Expected mobile hold buttons in Vehicle_Sandbox.");
            for (int i = 0; i < holdButtons.Length; i++)
            {
                CleanRoundedSurface surf = holdButtons[i].GetComponent<CleanRoundedSurface>();
                Assert.IsNotNull(surf, $"HoldButton '{holdButtons[i].name}' missing CleanRoundedSurface.");
                surf.Apply();
                Image img = holdButtons[i].GetComponent<Image>();
                Assert.IsNotNull(img);
                Assert.AreNotEqual(Color.white, img.color,
                    $"HoldButton '{holdButtons[i].name}' must NOT turn pure white after CleanRoundedSurface.Apply()!");
            }

            PauseMenuUI pauseMenu = Object.FindFirstObjectByType<PauseMenuUI>(FindObjectsInactive.Include);
            Assert.IsNotNull(pauseMenu);
            Assert.IsNotNull(pauseMenu.MobileControlsModeButton, "PauseMenuUI must have Mobile Controls toggle button.");
            Assert.IsNotNull(pauseMenu.MobileControlsModeButtonLabel, "PauseMenuUI must have Mobile Controls toggle label.");
            Assert.IsTrue(
                pauseMenu.MobileControlsModeButtonLabel.text.StartsWith("ปุ่มมือถือ:"),
                $"Unexpected Pause mobile toggle label: {pauseMenu.MobileControlsModeButtonLabel.text}");

            // All Text components including MobileControlsUI and PauseMenu toggle must use Prompt font
            Text[] allTexts = Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allTexts.Length; i++)
            {
                Assert.IsNotNull(allTexts[i].font, $"Null font on '{allTexts[i].name}'.");
                Assert.IsTrue(allTexts[i].font.name.StartsWith("Prompt"),
                    $"Text '{allTexts[i].name}' uses '{allTexts[i].font.name}' instead of Prompt.");
            }
        }

        [Test]
        public void TownAndWorkshopTestScenes_HaveMobileControlsUI()
        {
            string[] scenes =
            {
                "Assets/_Project/Scenes/Town_Greybox_MVP.unity",
                "Assets/_Project/Scenes/Workshop_Test.unity"
            };

            for (int i = 0; i < scenes.Length; i++)
            {
                Scene scene = EditorSceneManager.OpenScene(scenes[i], OpenSceneMode.Single);
                Assert.IsTrue(scene.IsValid(), $"Failed to open {scenes[i]}");

                MobileControlsUI mobileUi = Object.FindFirstObjectByType<MobileControlsUI>(FindObjectsInactive.Include);
                Assert.IsNotNull(mobileUi, $"MobileControlsUI missing in {scenes[i]}.");
                Assert.IsNotNull(mobileUi.SafeAreaFitter, $"MobileSafeAreaFitter missing in {scenes[i]}.");
                Assert.IsNotNull(mobileUi.TouchLookPad, $"MobileTouchLookPad missing in {scenes[i]}.");
                Assert.IsNotNull(mobileUi.VirtualJoystick, $"MobileVirtualJoystick missing in {scenes[i]}.");
            }
        }
    }
}

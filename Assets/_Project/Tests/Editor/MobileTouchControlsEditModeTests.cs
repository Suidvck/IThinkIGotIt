using ITGI.Core;
using ITGI.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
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
            Assert.GreaterOrEqual(PlayerSettings.Android.bundleVersionCode, 2);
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

            // QA Fix 2: VirtualJoystick must have centered pivot (0.5, 0.5)
            RectTransform joyRt = mobileUi.VirtualJoystick.GetComponent<RectTransform>();
            Assert.IsNotNull(joyRt);
            Assert.AreEqual(0.5f, joyRt.pivot.x, 0.001f, "VirtualJoystick pivot.x must be 0.5.");
            Assert.AreEqual(0.5f, joyRt.pivot.y, 0.001f, "VirtualJoystick pivot.y must be 0.5.");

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

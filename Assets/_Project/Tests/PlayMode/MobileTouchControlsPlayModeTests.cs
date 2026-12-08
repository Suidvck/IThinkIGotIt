using System.Collections;
using System.Collections.Generic;
using ITGI.BuildSystem;
using ITGI.Core;
using ITGI.Gameplay;
using ITGI.Simulation;
using ITGI.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ITGI.Tests.PlayMode
{
    public class MobileTouchControlsPlayModeTests
    {
        private MobileControlsDisplayMode originalDisplayMode;
        private bool hadSavedDisplayMode;

        [SetUp]
        public void SetUp()
        {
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
        }

        private static IEnumerator LoadVehicleSandbox()
        {
            AsyncOperation op = SceneManager.LoadSceneAsync("Vehicle_Sandbox", LoadSceneMode.Single);
            Assert.IsNotNull(op);
            while (!op.isDone)
            {
                yield return null;
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator MobileMode_WalkSprintJumpAndLook_WorksWithoutCursorLock()
        {
            MobileInputBridge.SetDisplayMode(MobileControlsDisplayMode.ForceOn, persist: false);
            yield return LoadVehicleSandbox();

            PlayerFPSController player = Object.FindFirstObjectByType<PlayerFPSController>();
            MobileControlsUI mobileUi = Object.FindFirstObjectByType<MobileControlsUI>();
            DiegeticWorkshopHUD hud = Object.FindFirstObjectByType<DiegeticWorkshopHUD>();

            Assert.IsNotNull(player);
            Assert.IsNotNull(mobileUi);
            Assert.IsNotNull(hud);

            // Disable MobileControlsUI Update overriding MoveAxis from untouched joystick while feeding bridge directly
            mobileUi.RefreshAllState();
            Assert.IsTrue(mobileUi.IsControlsRootVisible, "MobileControlsRoot must be visible when ForceOn.");
            Assert.AreEqual(MobileControlContext.BuildEmpty, mobileUi.CurrentContext);
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState, "Cursor must stay unlocked when Mobile controls are active.");
            Assert.IsTrue(Cursor.visible, "Cursor must stay visible when Mobile controls are active.");
            Assert.GreaterOrEqual(hud.InteractPromptRect.anchoredPosition.y, 130f,
                "DiegeticWorkshopHUD must elevate InteractPromptPill to y=136 when Mobile v2 controls are active.");

            // Test Look rotation without Cursor Lock
            float initialYaw = player.transform.eulerAngles.y;
            float initialPitch = player.CameraPivot.localEulerAngles.x;
            MobileInputBridge.AddLookDelta(new Vector2(60f, 20f));
            yield return null;

            float yawDelta = Mathf.Abs(Mathf.DeltaAngle(initialYaw, player.transform.eulerAngles.y));
            float pitchDelta = Mathf.Abs(Mathf.DeltaAngle(initialPitch, player.CameraPivot.localEulerAngles.x));
            Assert.Greater(yawDelta, 5f, "Player yaw must rotate from MobileInputBridge look delta without Cursor Lock.");
            Assert.Greater(pitchDelta, 1f, "Camera pitch must rotate from MobileInputBridge look delta without Cursor Lock.");

            // Test Movement at comfortable mobileWalkSpeed (3.6 m/s, NO auto-sprint at full tilt) & Jump without Cursor Lock
            // Pause MobileControlsUI pushing untouched joystick zero during direct bridge input test
            mobileUi.enabled = false;
            Vector3 startPos = player.transform.position;
            MobileInputBridge.MoveAxis = new Vector2(0f, 1f);
            float moveStartTime = Time.time;
            int safetyFrames = 0;
            while (Time.time - moveStartTime < 0.35f && safetyFrames < 5000)
            {
                safetyFrames++;
                yield return null;
            }
            float moveElapsed = Mathf.Max(0.05f, Time.time - moveStartTime);
            MobileInputBridge.MoveAxis = Vector2.zero;

            float horizDist = Vector2.Distance(
                new Vector2(startPos.x, startPos.z),
                new Vector2(player.transform.position.x, player.transform.position.z));
            float measuredSpeed = horizDist / moveElapsed;
            Assert.Greater(horizDist, 0.25f, "Player must walk forward via MobileInputBridge.MoveAxis.");
            Assert.Less(measuredSpeed, 5.2f,
                $"v2 Mobile walk speed must stay comfortable (~3.6 m/s, no 10 m/s auto-sprint), measured={measuredSpeed:F2} m/s.");

            // Ensure grounded deterministically (PlayerFPSController moves CharacterController in Update;
            // in -nographics batchmode, framerate can exceed 2000 FPS so cap by simulated time, not a low frame count)
            CharacterController cc = player.GetComponent<CharacterController>();
            Assert.IsNotNull(cc);
            float groundWaitStart = Time.time;
            int groundWaitFrames = 0;
            while (!cc.isGrounded && Time.time - groundWaitStart < 2.0f && groundWaitFrames < 10000)
            {
                groundWaitFrames++;
                yield return null;
            }
            Assert.IsTrue(
                cc.isGrounded,
                $"Player must reach grounded state before jump test (pos={player.transform.position}, dt={Time.deltaTime:F5}, frames={groundWaitFrames}, elapsed={Time.time - groundWaitStart:F3}s).");

            float groundY = player.transform.position.y;
            float peakY = groundY;
            MobileInputBridge.TriggerJump();
            float jumpStart = Time.time;
            int jumpFrames = 0;
            while (Time.time - jumpStart < 0.45f && jumpFrames < 5000)
            {
                jumpFrames++;
                yield return null;
                if (player.transform.position.y > peakY)
                {
                    peakY = player.transform.position.y;
                }
            }
            Assert.Greater(peakY - groundY, 0.15f, "Player must jump via MobileInputBridge.TriggerJump().");
        }

        [UnityTest]
        public IEnumerator MobileMode_DrivingControls_ThrottleReverseSteerBrake_AndTpsOrbitLook()
        {
            MobileInputBridge.SetDisplayMode(MobileControlsDisplayMode.ForceOn, persist: false);
            yield return LoadVehicleSandbox();

            WorkshopController workshop = Object.FindFirstObjectByType<WorkshopController>();
            BuildManager buildManager = Object.FindFirstObjectByType<BuildManager>();
            LocalInputSource localInput = Object.FindFirstObjectByType<LocalInputSource>();
            CameraModeController camController = Object.FindFirstObjectByType<CameraModeController>();
            MobileControlsUI mobileUi = Object.FindFirstObjectByType<MobileControlsUI>();

            Assert.IsNotNull(workshop);
            Assert.IsNotNull(buildManager);
            Assert.IsNotNull(localInput);
            Assert.IsNotNull(camController);
            Assert.IsNotNull(mobileUi);

            buildManager.InputEnabled = false;
            Assert.IsTrue(workshop.SpawnStarterCar());
            yield return null;

            workshop.ToggleBuildSimulate();
            yield return null;

            Assert.AreEqual(WorkshopMode.Simulate, workshop.CurrentMode);
            Assert.IsTrue(workshop.IsSeated);
            mobileUi.RefreshAllState();
            Assert.AreEqual(MobileControlContext.SimulateSeated, mobileUi.CurrentContext);

            // Disable UI push so we can feed MobileInputBridge directly
            mobileUi.enabled = false;

            // Verify LocalInputSource reads all mobile driving channels
            MobileInputBridge.ThrottleAxis = 1f;
            MobileInputBridge.SteerAxis = -0.8f;
            MobileInputBridge.BrakePressed = true;
            MobileInputBridge.HornPressed = true;
            MobileInputBridge.LightsPressed = true;
            MobileInputBridge.Action1Axis = 1f;
            MobileInputBridge.WinchAxis = -1f;

            Assert.AreEqual(1f, localInput.GetAxis(InputBindings.Throttle), 0.001f);
            Assert.AreEqual(-0.8f, localInput.GetAxis(InputBindings.Steer), 0.001f);
            Assert.IsTrue(localInput.GetButton(InputBindings.Brake));
            Assert.IsTrue(localInput.GetButton(InputBindings.Horn));
            Assert.IsTrue(localInput.GetButton(InputBindings.Lights));
            Assert.AreEqual(1f, localInput.GetAxis(InputBindings.Action1), 0.001f);
            Assert.AreEqual(-1f, localInput.GetAxis(InputBindings.Winch), 0.001f);

            // Verify simulatedAxes still takes priority over MobileInputBridge
            localInput.SetSimulatedAxis(InputBindings.Throttle, -0.5f);
            Assert.AreEqual(-0.5f, localInput.GetAxis(InputBindings.Throttle), 0.001f,
                "simulatedAxes must retain priority over MobileInputBridge for existing tests.");
            localInput.ClearSimulatedInputs();

            // Drive forward with Mobile Throttle only
            MobileInputBridge.ResetAllInputs();
            for (int i = 0; i < 20; i++) yield return new WaitForFixedUpdate();

            ContraptionPart chassis = buildManager.GetPartById("starter_chassis");
            Assert.IsNotNull(chassis);
            Vector3 startPos = chassis.transform.position;

            MobileInputBridge.ThrottleAxis = 1f;
            for (int i = 0; i < 45; i++) yield return new WaitForFixedUpdate();

            float drivenDist = Vector3.Distance(startPos, chassis.transform.position);
            Assert.Greater(drivenDist, 1.0f, "Starter Car must drive forward via MobileInputBridge.ThrottleAxis.");

            // TPS Orbit Camera rotates via MobileInputBridge.AddLookDelta without Cursor Lock
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState);
            Assert.AreEqual(CameraViewMode.ThirdPerson, camController.CurrentCameraMode);
            MobileInputBridge.ThrottleAxis = 0f;
            Vector3 camBefore = Camera.main.transform.position;
            MobileInputBridge.AddLookDelta(new Vector2(180f, 30f));
            float orbitStart = Time.time;
            int orbitFrames = 0;
            while (Time.time - orbitStart < 0.2f && orbitFrames < 120)
            {
                orbitFrames++;
                yield return null;
            }
            Vector3 camAfter = Camera.main.transform.position;
            Assert.Greater(Vector3.Distance(camBefore, camAfter), 0.2f,
                "TPS Orbit camera must move from MobileInputBridge look delta without Cursor Lock.");
        }

        [UnityTest]
        public IEnumerator MobileMode_GrabToggle_RotateWeldDrop_AndModalHidesControls()
        {
            MobileInputBridge.SetDisplayMode(MobileControlsDisplayMode.ForceOn, persist: false);
            yield return LoadVehicleSandbox();

            WorkshopController workshop = Object.FindFirstObjectByType<WorkshopController>();
            BuildManager buildManager = Object.FindFirstObjectByType<BuildManager>();
            PhysicsPartCarrier carrier = Object.FindFirstObjectByType<PhysicsPartCarrier>();
            MobileControlsUI mobileUi = Object.FindFirstObjectByType<MobileControlsUI>();
            PauseMenuUI pauseMenu = Object.FindFirstObjectByType<PauseMenuUI>();

            Assert.IsNotNull(workshop);
            Assert.IsNotNull(buildManager);
            Assert.IsNotNull(carrier);
            Assert.IsNotNull(mobileUi);
            Assert.IsNotNull(pauseMenu);

            buildManager.ClearAllParts();
            yield return null;

            // Find a steel beam shelf and grab using mobile ToggleE mode
            ShelfPartPickup[] shelves = Object.FindObjectsByType<ShelfPartPickup>(FindObjectsSortMode.None);
            ShelfPartPickup targetShelf = null;
            for (int i = 0; i < shelves.Length; i++)
            {
                if (shelves[i].PartId == "steel_beam" && shelves[i].CurrentShelfPart != null)
                {
                    targetShelf = shelves[i];
                    break;
                }
            }
            Assert.IsNotNull(targetShelf, "Could not find steel_beam shelf in Vehicle_Sandbox.");

            Assert.IsTrue(workshop.GrabLoosePart(targetShelf.CurrentShelfPart, GrabInputMode.ToggleE, trackLiveMouseButton: false));
            yield return null;

            Assert.IsTrue(workshop.IsCarryingPhysicsPart);
            Assert.AreEqual(GrabInputMode.ToggleE, carrier.CurrentGrabMode);
            Assert.AreEqual(MobileControlContext.BuildCarrying, mobileUi.CurrentContext);
            Assert.IsTrue(mobileUi.BuildCarryingGroup.activeSelf);

            // Distance adjust buttons (Closer then Farther so starting at maxHoldDistance is handled cleanly)
            float distInitial = carrier.HoldDistance;
            mobileUi.DistCloserButton.onClick.Invoke();
            float distAfterCloser = carrier.HoldDistance;
            Assert.Less(distAfterCloser, distInitial, "DistCloser button must decrease hold distance.");
            mobileUi.DistFartherButton.onClick.Invoke();
            Assert.Greater(carrier.HoldDistance, distAfterCloser, "DistFarther button must increase hold distance.");

            // Rotate Yaw & FreeRotate without Cursor Lock
            mobileUi.enabled = false;
            Quaternion rotBefore = carrier.TargetRotation;
            MobileInputBridge.RotateYawHeld = true;
            float rotStart = Time.time;
            int rotFrames = 0;
            while (Time.time - rotStart < 0.1f && rotFrames < 60)
            {
                rotFrames++;
                yield return null;
            }
            MobileInputBridge.RotateYawHeld = false;
            Assert.Greater(Quaternion.Angle(rotBefore, carrier.TargetRotation), 0.5f,
                "RotateYawHeld must rotate carried part without Cursor Lock.");

            Quaternion rotBeforeFree = carrier.TargetRotation;
            MobileInputBridge.FreeRotateHeld = true;
            MobileInputBridge.AddLookDelta(new Vector2(60f, 30f));
            yield return null;
            MobileInputBridge.FreeRotateHeld = false;
            Assert.Greater(Quaternion.Angle(rotBeforeFree, carrier.TargetRotation), 2f,
                "FreeRotateHeld + LookDelta must rotate carried part without Cursor Lock.");

            // Place over build pad and weld via Mobile Weld button
            carrier.SetCarriedWorldPoseForTest(new Vector3(0f, 0.5f, 0f), Quaternion.identity);
            Assert.IsTrue(carrier.CanWeldNow, "Carried part over build pad must be weldable.");
            mobileUi.WeldButton.onClick.Invoke();
            yield return null;

            Assert.IsFalse(workshop.IsCarryingPhysicsPart, "Weld must consume carried part.");
            Assert.AreEqual(1, buildManager.PartCount, "Welded part must be added to BuildManager.");

            // Grab another shelf part and test Drop button
            ShelfPartPickup secondShelf = null;
            for (int i = 0; i < shelves.Length; i++)
            {
                if (shelves[i].PartId == "wood_plank" && shelves[i].CurrentShelfPart != null)
                {
                    secondShelf = shelves[i];
                    break;
                }
            }
            Assert.IsNotNull(secondShelf);
            Assert.IsTrue(workshop.GrabLoosePart(secondShelf.CurrentShelfPart, GrabInputMode.ToggleE, trackLiveMouseButton: false));
            mobileUi.DropButton.onClick.Invoke();
            yield return null;
            Assert.IsFalse(workshop.IsCarryingPhysicsPart, "Drop button must release carried part.");

            // Open Pause Modal -> MobileControlsRoot hides & inputs reset immediately
            mobileUi.enabled = true;
            mobileUi.RefreshAllState();
            Assert.IsTrue(mobileUi.IsControlsRootVisible);

            MobileInputBridge.MoveAxis = new Vector2(0.8f, 0.8f);
            MobileInputBridge.ThrottleAxis = 1f;
            pauseMenu.OpenPause();
            yield return null;

            Assert.IsFalse(mobileUi.IsControlsRootVisible, "MobileControlsRoot must hide immediately when Pause opens.");
            Assert.AreEqual(Vector2.zero, MobileInputBridge.MoveAxis, "Opening Pause must reset MoveAxis.");
            Assert.AreEqual(0f, MobileInputBridge.ThrottleAxis, "Opening Pause must reset ThrottleAxis.");

            // Pause toggle button cycles display mode and updates Thai label
            Assert.AreEqual("ปุ่มมือถือ: เปิด", pauseMenu.MobileControlsModeButtonLabel.text);
            pauseMenu.MobileControlsModeButton.onClick.Invoke();
            Assert.AreEqual(MobileControlsDisplayMode.ForceOff, MobileInputBridge.DisplayMode);
            Assert.AreEqual("ปุ่มมือถือ: ปิด", pauseMenu.MobileControlsModeButtonLabel.text);
            pauseMenu.MobileControlsModeButton.onClick.Invoke();
            Assert.AreEqual(MobileControlsDisplayMode.Auto, MobileInputBridge.DisplayMode);
            Assert.AreEqual("ปุ่มมือถือ: อัตโนมัติ", pauseMenu.MobileControlsModeButtonLabel.text);

            pauseMenu.ClosePause();
        }

        [UnityTest]
        public IEnumerator DesktopMode_ForceOff_PreservesPcBehaviorAndHidesMobileControls()
        {
            MobileInputBridge.SetDisplayMode(MobileControlsDisplayMode.ForceOff, persist: false);
            yield return LoadVehicleSandbox();

            MobileControlsUI mobileUi = Object.FindFirstObjectByType<MobileControlsUI>();
            DiegeticWorkshopHUD hud = Object.FindFirstObjectByType<DiegeticWorkshopHUD>();
            LocalInputSource localInput = Object.FindFirstObjectByType<LocalInputSource>();

            Assert.IsNotNull(mobileUi);
            Assert.IsNotNull(hud);
            Assert.IsNotNull(localInput);

            Assert.IsFalse(MobileInputBridge.IsMobileControlsActive);
            Assert.IsFalse(mobileUi.IsControlsRootVisible, "MobileControlsRoot must remain hidden when ForceOff.");
            Assert.AreEqual(26f, hud.InteractPromptRect.anchoredPosition.y, 0.5f,
                "InteractPromptPill must remain at desktop height (26px) when mobile controls are inactive.");

            // Mobile bridge values are ignored when mobile controls are inactive
            MobileInputBridge.ThrottleAxis = 1f;
            Assert.AreEqual(0f, localInput.GetAxis(InputBindings.Throttle), 0.001f);

            // Simulated inputs still work for PC/automated tests
            localInput.SetSimulatedAxis(InputBindings.Throttle, 1f);
            Assert.AreEqual(1f, localInput.GetAxis(InputBindings.Throttle), 0.001f);
            localInput.ClearSimulatedInputs();
        }

        [UnityTest]
        public IEnumerator MobileQA_AllFiveBugFixes_VerifiedAtRuntime()
        {
            // Bug 5: Auto mode on Desktop PC must stay inactive
            MobileInputBridge.SetAutoDetectOverrideForTests(null);
            MobileInputBridge.SetDisplayMode(MobileControlsDisplayMode.Auto, persist: false);
            yield return LoadVehicleSandbox();

            MobileControlsUI mobileUi = Object.FindFirstObjectByType<MobileControlsUI>();
            WorkshopController workshop = Object.FindFirstObjectByType<WorkshopController>();
            PlayerFPSController player = Object.FindFirstObjectByType<PlayerFPSController>();
            WiringHUD wiringHud = Object.FindFirstObjectByType<WiringHUD>();

            Assert.IsNotNull(mobileUi);
            Assert.IsNotNull(workshop);
            Assert.IsNotNull(player);
            Assert.IsNotNull(wiringHud);

            if (!Application.isMobilePlatform && SystemInfo.deviceType != DeviceType.Handheld)
            {
                Assert.IsFalse(MobileInputBridge.IsMobileControlsActive,
                    "Bug 5 fix: Auto mode must stay inactive on Windows Desktop.");
                Assert.IsFalse(mobileUi.IsControlsRootVisible,
                    "Bug 5 fix: MobileControlsRoot must remain hidden in Auto mode on Desktop.");
            }

            float desktopWiringY = wiringHud.WiringPanelRect.anchoredPosition.y;

            // Enable ForceOn to verify Bugs 1-4
            MobileInputBridge.SetDisplayMode(MobileControlsDisplayMode.ForceOn, persist: false);
            yield return null;
            Assert.IsTrue(mobileUi.IsControlsRootVisible);

            // Bug 1: TouchLookPad must be raycastable by GraphicRaycaster and rotate camera on drag
            Image lookImg = mobileUi.TouchLookPad.GetComponent<Image>();
            Assert.IsNotNull(lookImg);
            Assert.IsFalse(lookImg.canvasRenderer.cullTransparentMesh, "Bug 1 fix: cullTransparentMesh must be false.");
            Assert.IsFalse(lookImg.canvasRenderer.cull, "Bug 1 fix: CanvasRenderer must NOT be culled.");

            GraphicRaycaster raycaster = mobileUi.TouchLookPad.GetComponentInParent<GraphicRaycaster>();
            Assert.IsNotNull(raycaster, "TouchLookPad must have a parent GraphicRaycaster on MobileControlsRoot nested Canvas.");

            EventSystem es = EventSystem.current;
            Assert.IsNotNull(es);
            PointerEventData centerClick = new PointerEventData(es)
            {
                pointerId = 10,
                position = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f)
            };
            List<RaycastResult> hits = new List<RaycastResult>();
            raycaster.Raycast(centerClick, hits);
            bool hitLookPad = false;
            for (int i = 0; i < hits.Count; i++)
            {
                if (hits[i].gameObject == mobileUi.TouchLookPad.gameObject)
                {
                    hitLookPad = true;
                    break;
                }
            }
            Assert.IsTrue(hitLookPad, "Bug 1 fix: GraphicRaycaster must hit TouchLookPad on open screen center.");

            float yawBeforeDrag = player.transform.eulerAngles.y;
            PointerEventData dragEvt = new PointerEventData(es)
            {
                pointerId = 11,
                position = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f),
                delta = new Vector2(80f, 0f)
            };
            mobileUi.TouchLookPad.OnPointerDown(dragEvt);
            mobileUi.TouchLookPad.OnDrag(dragEvt);
            mobileUi.TouchLookPad.OnPointerUp(dragEvt);
            yield return null;
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(yawBeforeDrag, player.transform.eulerAngles.y)), 5f,
                "Bug 1 fix: Dragging TouchLookPad must rotate player camera.");

            // Bug 2: MobileVirtualJoystick must output negative & positive values in all 4 directions
            MobileVirtualJoystick joy = mobileUi.VirtualJoystick;
            RectTransform joyRt = joy.GetComponent<RectTransform>();
            Vector3[] corners = new Vector3[4];
            joyRt.GetWorldCorners(corners);
            Vector2 joyCenterScreen = (corners[0] + corners[2]) * 0.5f;
            float offsetPx = Mathf.Max(40f, (corners[2].x - corners[0].x) * 0.4f);

            // Right (+X)
            joy.OnPointerDown(new PointerEventData(es) { pointerId = 20, position = joyCenterScreen + new Vector2(offsetPx, 0f) });
            Assert.Greater(joy.Value.x, 0.4f, "Bug 2 fix: Joystick right must produce positive X.");
            joy.OnPointerUp(new PointerEventData(es) { pointerId = 20 });

            // Left (-X)
            joy.OnPointerDown(new PointerEventData(es) { pointerId = 21, position = joyCenterScreen + new Vector2(-offsetPx, 0f) });
            Assert.Less(joy.Value.x, -0.4f, "Bug 2 fix: Joystick left must produce negative X.");
            joy.OnPointerUp(new PointerEventData(es) { pointerId = 21 });

            // Up (+Y)
            joy.OnPointerDown(new PointerEventData(es) { pointerId = 22, position = joyCenterScreen + new Vector2(0f, offsetPx) });
            Assert.Greater(joy.Value.y, 0.4f, "Bug 2 fix: Joystick up must produce positive Y.");
            joy.OnPointerUp(new PointerEventData(es) { pointerId = 22 });

            // Down (-Y)
            joy.OnPointerDown(new PointerEventData(es) { pointerId = 23, position = joyCenterScreen + new Vector2(0f, -offsetPx) });
            Assert.Less(joy.Value.y, -0.4f, "Bug 2 fix: Joystick down must produce negative Y.");
            joy.OnPointerUp(new PointerEventData(es) { pointerId = 23 });

            // Bug 4 & v2: WiringHUD_Panel must shift downward 116px below top-right 84px mobile utility bar
            workshop.ToggleWiringMode();
            yield return null;
            Assert.IsTrue(workshop.IsWiringMode);
            float mobileWiringY = wiringHud.WiringPanelRect.anchoredPosition.y;
            Assert.LessOrEqual(mobileWiringY, desktopWiringY - 110f,
                $"Bug 4 & v2 fix: WiringHUD_Panel must shift below 84px mobile top bar (desktopY={desktopWiringY}, mobileY={mobileWiringY}).");
            workshop.ToggleWiringMode();
            yield return null;

            // Bug 3: MobileHoldButtons in Driving mode must NOT be pure white before being touched
            Assert.IsTrue(workshop.SpawnStarterCar());
            yield return null;
            workshop.ToggleBuildSimulate();
            yield return null;
            Assert.AreEqual(MobileControlContext.SimulateSeated, mobileUi.CurrentContext);

            MobileHoldButton[] driveHolds =
            {
                mobileUi.SteerLeftHold,
                mobileUi.SteerRightHold,
                mobileUi.GasHold,
                mobileUi.ReverseHold,
                mobileUi.BrakeHold
            };
            for (int i = 0; i < driveHolds.Length; i++)
            {
                Assert.IsNotNull(driveHolds[i]);
                Image img = driveHolds[i].GetComponent<Image>();
                Assert.IsNotNull(img);
                Assert.AreNotEqual(Color.white, img.color,
                    $"Bug 3 fix: HoldButton '{driveHolds[i].name}' must render with its theme color (not pure white) before touch.");
            }

            // Switching to ForceOff must restore WiringHUD_Panel to desktop Y
            MobileInputBridge.SetDisplayMode(MobileControlsDisplayMode.ForceOff, persist: false);
            yield return null;
            Assert.AreEqual(desktopWiringY, wiringHud.WiringPanelRect.anchoredPosition.y, 0.5f,
                "Bug 4 fix: WiringHUD_Panel must return to desktop position when mobile controls turn off.");
        }
    }
}

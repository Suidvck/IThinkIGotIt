using System.Collections;
using ITGI.BuildSystem;
using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay;
using ITGI.Gameplay.Contracts;
using ITGI.Simulation;
using ITGI.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ITGI.Tests.PlayMode
{
    public class VehicleSandboxPlayModeTests
    {
        [UnityTest]
        public IEnumerator PlayMode_MainMenu_LoadsAndStartsIntoDiegeticWorkshop()
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
            Assert.IsNotNull(loadOp, "MainMenu must be registered in Build Settings.");
            while (!loadOp.isDone)
            {
                yield return null;
            }

            yield return null;

            MainMenuUI menuUi = Object.FindFirstObjectByType<MainMenuUI>();
            Assert.IsNotNull(menuUi, "MainMenuUI must exist in MainMenu scene.");
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState, "Cursor must be unlocked on Main Menu.");

            Text[] menuTexts = Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < menuTexts.Length; i++)
            {
                Assert.IsTrue(menuTexts[i].font != null && menuTexts[i].font.name.StartsWith("Prompt"),
                    $"MainMenu Text '{menuTexts[i].name}' must use Prompt font.");
            }

            menuUi.StartGame();
            yield return null;
            yield return null;

            Assert.AreEqual("Vehicle_Sandbox", SceneManager.GetActiveScene().name, "Start Game must load Vehicle_Sandbox.");
            Assert.IsNotNull(Object.FindFirstObjectByType<DiegeticWorkshopHUD>());
        }

        [UnityTest]
        public IEnumerator PlayMode_DiegeticWorkshop_ShelfPickup_ComputerOrderAndJob_AndDrive()
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync("Vehicle_Sandbox", LoadSceneMode.Single);
            Assert.IsNotNull(loadOp, "Vehicle_Sandbox must be registered in Build Settings.");
            while (!loadOp.isDone)
            {
                yield return null;
            }

            yield return null;

            WorkshopController workshop = Object.FindFirstObjectByType<WorkshopController>();
            BuildManager buildManager = Object.FindFirstObjectByType<BuildManager>();
            SimulationManager simManager = Object.FindFirstObjectByType<SimulationManager>();
            LocalInputSource localInput = Object.FindFirstObjectByType<LocalInputSource>();
            CameraModeController camController = Object.FindFirstObjectByType<CameraModeController>();
            WorkshopInteractor interactor = Object.FindFirstObjectByType<WorkshopInteractor>();
            PhysicsPartCarrier carrier = Object.FindFirstObjectByType<PhysicsPartCarrier>();
            DiegeticWorkshopHUD hud = Object.FindFirstObjectByType<DiegeticWorkshopHUD>();
            WorkshopComputerTerminalUI computerTerminal = Object.FindFirstObjectByType<WorkshopComputerTerminalUI>();
            PauseMenuUI pauseMenu = Object.FindFirstObjectByType<PauseMenuUI>();

            Assert.IsNotNull(workshop);
            Assert.IsNotNull(buildManager);
            Assert.IsNotNull(simManager);
            Assert.IsNotNull(localInput);
            Assert.IsNotNull(camController);
            Assert.IsNotNull(interactor);
            Assert.IsNotNull(carrier);
            Assert.IsNotNull(hud);
            Assert.IsNotNull(computerTerminal);
            Assert.IsNotNull(pauseMenu);

            buildManager.InputEnabled = false;

            // 1. Starts empty-handed with 100% Physics Drag-Carry mode & ZERO Ghost Preview anywhere!
            Assert.IsTrue(workshop.IsPhysicsCarryMode);
            Assert.IsFalse(carrier.IsCarrying, "Diegetic Workshop must start empty-handed.");
            Assert.IsFalse(hud.IsHoldingBadgeVisible);
            Assert.IsFalse(buildManager.HasGhostPreviewObject, "No GhostPreview may exist in Vehicle_Sandbox.");
            Assert.IsFalse(buildManager.SelectPartByIndex(0), "Legacy SelectPartByIndex must be blocked.");
            Assert.IsFalse(buildManager.SelectPartById("small_wheel"), "Legacy SelectPartById must be blocked.");
            Assert.IsFalse(buildManager.TryPlaceSelectedPart(), "Legacy TryPlaceSelectedPart must be blocked.");
            Assert.IsFalse(buildManager.HasGhostPreviewObject, "GhostPreview must never be spawned in Vehicle_Sandbox.");

            // 2. Real 3D physical parts sit directly on PartShelfRacks -> Hold-LMB drag right off shelf!
            ShelfPartPickup beamShelf = FindShelfPickup("steel_beam");
            ShelfPartPickup seatShelf = FindShelfPickup("driver_seat");
            ShelfPartPickup wheelShelf = FindShelfPickup("small_wheel");
            Assert.IsNotNull(beamShelf, "Steel Beam 3D shelf bay must exist.");
            Assert.IsNotNull(seatShelf, "Driver Seat 3D shelf bay must exist.");
            Assert.IsNotNull(wheelShelf, "Small Wheel 3D shelf bay must exist.");

            LoosePhysicsPart shelfBeam = beamShelf.CurrentShelfPart;
            LoosePhysicsPart shelfSeat = seatShelf.CurrentShelfPart;
            LoosePhysicsPart shelfWheel = wheelShelf.CurrentShelfPart;
            Assert.IsNotNull(shelfBeam, "Real physical Steel Beam must rest directly on the shelf.");
            Assert.IsNotNull(shelfSeat, "Real physical Driver Seat must rest directly on the shelf.");
            Assert.IsNotNull(shelfWheel, "Real physical Small Wheel must rest directly on the shelf.");
            Assert.IsTrue(shelfBeam.IsRestingOnShelf);

            string wheelShelfPrompt = shelfWheel.GetInteractPrompt(workshop);
            Assert.IsTrue(wheelShelfPrompt.Contains("[คลิกซ้ายค้าง] ลาก ล้อเล็ก ออกจากชั้น"),
                $"Expected Hold-LMB Thai shelf prompt, got: {wheelShelfPrompt}");

            int beamStockBefore = workshop.GetAvailablePartCount("steel_beam");
            int seatStockBefore = workshop.GetAvailablePartCount("driver_seat");
            int wheelStockBefore = workshop.GetAvailablePartCount("small_wheel");
            Assert.Greater(beamStockBefore, 1, "Starter kit must have >1 steel beam to verify auto-restock.");
            Assert.AreEqual(1, seatStockBefore, "Starter kit has 1 driver seat to verify empty-bay when out of stock.");
            Assert.Greater(wheelStockBefore, 0);

            // Position player realistically in front of the West shelf rack (within reach ~2.4m)
            if (workshop.PlayerController != null)
            {
                CharacterController cc = workshop.PlayerController.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                Vector3 inFront = beamShelf.RestWorldPosition + beamShelf.transform.forward * 2.4f;
                workshop.PlayerController.transform.position = new Vector3(inFront.x, 1.1f, inFront.z);
                workshop.PlayerController.transform.LookAt(new Vector3(beamShelf.RestWorldPosition.x, workshop.PlayerController.transform.position.y, beamShelf.RestWorldPosition.z));
                if (cc != null) cc.enabled = true;
            }

            // Hold-LMB grab the EXACT physical Steel Beam straight off the shelf!
            Assert.IsTrue(workshop.GrabLoosePart(shelfBeam, GrabInputMode.HoldLeftMouse, trackLiveMouseButton: false));
            Assert.IsFalse(beamShelf.HasPartOnShelf, "Shelf bay must stay empty until pulled > 0.6m away.");
            yield return null;

            Assert.IsTrue(carrier.IsCarrying, "Hold-LMB grabbing from shelf must carry that exact LoosePhysicsPart.");
            Assert.AreSame(shelfBeam, carrier.CarriedPart, "Must drag the real 3D object directly off the shelf, not spawn a separate ghost.");
            Assert.IsFalse(shelfBeam.IsRestingOnShelf);
            Assert.IsFalse(shelfBeam.Body.isKinematic, "Dragged part must use live non-kinematic Rigidbody (Physics Spring follow).");
            Assert.IsTrue(shelfBeam.MainCollider.enabled, "Dragged part must keep active solid collider.");
            Assert.IsTrue(carrier.IsGrabIndicatorVisible, "Dead Rails Grab Ring + Beam indicator must appear while dragging.");
            Assert.AreEqual(beamStockBefore - 1, workshop.GetAvailablePartCount("steel_beam"), "Stock must reserve on shelf grab.");
            Assert.IsTrue(hud.IsHoldingBadgeVisible, "Holding badge must appear while dragging.");

            // Test distance (Scroll pull-closer & push-farther) + free-form rotation (R/Q/T + RMB Mouse delta)
            float distBefore = carrier.HoldDistance;
            carrier.AdjustHoldDistance(0.5f);
            Assert.Greater(carrier.HoldDistance, distBefore);
            float distAfterPush = carrier.HoldDistance;
            carrier.AdjustHoldDistance(-0.5f);
            Assert.Less(carrier.HoldDistance, distAfterPush);
            Quaternion rotBefore = carrier.TargetRotation;
            carrier.RotateCarriedByMouseDelta(new Vector2(35f, -20f));
            carrier.RotateCarriedRollStep(12.5f);
            Assert.Greater(Quaternion.Angle(rotBefore, carrier.TargetRotation), 5f, "Free-form mouse/roll rotation must rotate target pose freely.");

            // Pull Steel Beam > 0.6m away from shelf -> shelf must AUTO-RESTOCK a fresh physical Steel Beam!
            Vector3 pulledBeamPos = beamShelf.RestWorldPosition + beamShelf.transform.forward * 1.15f + Vector3.up * 0.25f;
            carrier.SetCarriedWorldPoseForTest(pulledBeamPos, Quaternion.identity);
            yield return null;
            Assert.IsTrue(beamShelf.HasPartOnShelf, "Pulling part > 0.6m from shelf with stock remaining must auto-restock the shelf bay.");
            Assert.AreNotSame(shelfBeam, beamShelf.CurrentShelfPart, "Restocked shelf part must be a new physical instance.");

            // Release LMB -> drops to floor with real gravity & physics (never disappears!)
            Assert.IsTrue(carrier.DropCarriedPart());
            yield return null;
            Assert.IsFalse(carrier.IsCarrying);
            Assert.IsFalse(carrier.IsGrabIndicatorVisible);
            Assert.IsFalse(hud.IsHoldingBadgeVisible);
            Assert.IsFalse(shelfBeam.Body.isKinematic, "Released part must have live non-kinematic Rigidbody.");
            Assert.IsTrue(shelfBeam.Body.useGravity, "Released part must fall under gravity.");
            Assert.IsTrue(shelfBeam.MainCollider.enabled, "Released part must have active solid collider.");

            for (int i = 0; i < 15; i++)
            {
                yield return new WaitForFixedUpdate();
            }
            Assert.IsFalse(float.IsNaN(shelfBeam.transform.position.y));
            Assert.Greater(shelfBeam.transform.position.y, -0.5f, "Dropped loose part must not fall through workshop floor.");

            // Grab dropped Steel Beam back off floor -> stock must NOT double-deduct
            Assert.IsTrue(shelfBeam.GetInteractPrompt(workshop).Contains("[คลิกซ้ายค้าง] ลาก คานเหล็ก"));
            Assert.IsTrue(workshop.GrabLoosePart(shelfBeam, GrabInputMode.HoldLeftMouse, trackLiveMouseButton: false));
            yield return null;
            Assert.IsTrue(carrier.IsCarrying);
            Assert.AreSame(shelfBeam, carrier.CarriedPart);
            Assert.AreEqual(beamStockBefore - 1, workshop.GetAvailablePartCount("steel_beam"));

            // Free-form Weld on Build Pad at an arbitrary non-grid position & tilted angle -> press [Z]!
            Vector3 freeBeamPos = new Vector3(0.14f, 0.72f, -0.09f);
            Quaternion freeBeamRot = Quaternion.Euler(0f, 17.5f, 0f);
            carrier.SetCarriedWorldPoseForTest(freeBeamPos, freeBeamRot);
            Assert.IsTrue(carrier.CanWeldNow, "First part over yellow Build Pad must be weldable.");
            Assert.IsTrue(carrier.GetCarryPromptText().Contains("[Z] เชื่อมติดฐานรถ"));
            Assert.IsTrue(carrier.TryWeldCarriedPart(out ContraptionPart weldedBeam));
            yield return null;
            Assert.IsNotNull(weldedBeam);
            Assert.IsFalse(carrier.IsCarrying);
            Assert.AreEqual(1, buildManager.PartCount);
            Assert.Less(Vector3.Distance(weldedBeam.transform.position, freeBeamPos), 0.01f, "Free-form Weld must keep exact dragged position without grid snapping.");
            Assert.Less(Quaternion.Angle(weldedBeam.transform.rotation, freeBeamRot), 0.5f, "Free-form Weld must keep exact dragged angle without grid snapping.");

            // 3. Drag the ONLY Driver Seat off shelf (> 0.6m) -> shelf bay must stay EMPTY when stock hits 0!
            Assert.IsTrue(workshop.GrabLoosePart(shelfSeat, GrabInputMode.HoldLeftMouse, trackLiveMouseButton: false));
            yield return null;
            Quaternion freeSeatRot = Quaternion.Euler(0f, 17.5f, 0f);
            Vector3 freeSeatPos = freeBeamPos + freeSeatRot * new Vector3(0f, 0.60f, -0.10f);
            carrier.SetCarriedWorldPoseForTest(freeSeatPos, freeSeatRot);
            yield return null;
            Assert.AreEqual(0, workshop.GetAvailablePartCount("driver_seat"));
            Assert.IsFalse(seatShelf.HasPartOnShelf, "Shelf bay must remain empty when stock is 0.");
            Assert.IsTrue(seatShelf.GetInteractPrompt(workshop).Contains("ของหมด"));

            Assert.IsTrue(carrier.CanWeldNow, "Driver Seat dragged onto Steel Beam must be weldable.");
            Assert.AreEqual(weldedBeam, carrier.CurrentWeldTarget);
            Assert.IsTrue(carrier.GetCarryPromptText().Contains("[Z] เชื่อมติดกับ คานเหล็ก"));
            Assert.IsTrue(carrier.TryWeldCarriedPart(out ContraptionPart weldedSeat));
            yield return null;
            Assert.IsNotNull(weldedSeat);
            Assert.AreEqual(2, buildManager.PartCount);
            Assert.GreaterOrEqual(buildManager.ConnectionCount, 1);

            // Drag Small Wheel off shelf -> free-form weld onto beam -> verify Auto-Wire!
            Assert.IsTrue(workshop.GrabLoosePart(shelfWheel, GrabInputMode.HoldLeftMouse, trackLiveMouseButton: false));
            yield return null;
            Assert.AreEqual(wheelStockBefore - 1, workshop.GetAvailablePartCount("small_wheel"));
            carrier.SetCarriedWorldPoseForTest(freeBeamPos + freeBeamRot * new Vector3(-0.34f, 0f, 0.45f), freeBeamRot);
            Assert.IsTrue(carrier.CanWeldNow, "Small Wheel dragged beside Steel Beam must be weldable.");
            Assert.IsTrue(carrier.TryWeldCarriedPart(out ContraptionPart weldedWheel));
            yield return null;
            Assert.IsNotNull(weldedWheel);
            Assert.AreEqual(3, buildManager.PartCount);
            Assert.GreaterOrEqual(buildManager.ConnectionCount, 2);
            Assert.IsFalse(buildManager.HasGhostPreviewObject, "Zero GhostPreview throughout entire build flow.");

            // Auto-Wire verification: Seat -> Wheel (Throttle, Brake, Steer)
            Assert.IsTrue(buildManager.HasWire(weldedSeat.InstanceId, weldedWheel.InstanceId, InputBindings.Throttle),
                "Welding a wheel with a seat present must Auto-Wire Throttle.");
            Assert.IsTrue(buildManager.HasWire(weldedSeat.InstanceId, weldedWheel.InstanceId, InputBindings.Brake),
                "Welding a wheel with a seat present must Auto-Wire Brake.");
            Assert.IsTrue(buildManager.HasWire(weldedSeat.InstanceId, weldedWheel.InstanceId, InputBindings.Steer),
                "Welding a front wheel must Auto-Wire Steer.");

            // 4. [X] Unweld wheel -> converts back into live dynamic LoosePhysicsPart -> Hold-LMB re-grab -> [Backspace] returns to stock!
            Assert.IsTrue(carrier.TryUnweldPart(weldedWheel, out LoosePhysicsPart unweldedWheel));
            yield return null;
            Assert.IsNotNull(unweldedWheel);
            Assert.AreEqual(2, buildManager.PartCount);
            Assert.IsFalse(unweldedWheel.Body.isKinematic, "Unwelded part must drop as live dynamic physics object.");
            Assert.IsTrue(unweldedWheel.Body.useGravity);

            Assert.IsTrue(workshop.GrabLoosePart(unweldedWheel, GrabInputMode.HoldLeftMouse, trackLiveMouseButton: false));
            yield return null;
            Assert.IsTrue(carrier.ReturnCarriedPartToStock());
            yield return null;
            Assert.IsFalse(carrier.IsCarrying);
            Assert.AreEqual(wheelStockBefore, workshop.GetAvailablePartCount("small_wheel"), "Returning carried part via Backspace must restore inventory stock.");

            // 5. Interact with 3D Workshop Computer ([E]) -> opens Clean Thai PC App & unlocks cursor
            WorkshopComputer computer = Object.FindFirstObjectByType<WorkshopComputer>();
            Assert.IsNotNull(computer);
            Assert.AreEqual("[E] เปิดคอมพิวเตอร์โรงรถ", computer.GetInteractPrompt(workshop));
            Assert.IsFalse(computerTerminal.IsOpen);

            Assert.IsTrue(interactor.TryInteractWith(computer));
            yield return null;

            Assert.IsTrue(computerTerminal.IsOpen, "Interacting with 3D Workshop Computer must open PC Terminal UI.");
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState, "Opening PC Terminal must unlock mouse cursor.");

            // 6. Order Driver Seat & Small Wheel via PC Hardware Store -> empty Driver Seat shelf MUST auto-restock!
            PartDataSO driverSeatData = buildManager.PartCatalog.GetById("driver_seat");
            Assert.IsTrue(workshop.BuyFromHardwareStore(driverSeatData));
            yield return null;
            Assert.IsTrue(seatShelf.HasPartOnShelf, "Ordering an out-of-stock part from PC must auto-restock its empty shelf bay.");

            int moneyBefore = workshop.CurrentMoney;
            PartDataSO smallWheelData = buildManager.PartCatalog.GetById("small_wheel");
            int hwPrice = workshop.GetHardwarePrice(smallWheelData);
            Assert.IsTrue(workshop.BuyFromHardwareStore(smallWheelData));
            Assert.AreEqual(moneyBefore - hwPrice, workshop.CurrentMoney);
            Assert.AreEqual(wheelStockBefore + 1, workshop.GetAvailablePartCount("small_wheel"));

            // 7. Verify ClientJobs tab was removed & redirected to OrderHardware, then accept job via incoming Customer Phone Call!
            Assert.IsNull(GameObject.Find("Tab_ClientJobs"), "Tab_ClientJobs must be removed from PC Terminal.");
            Assert.IsNull(GameObject.Find("ClientJobsList"), "ClientJobsList must be removed from PC Terminal.");
            computerTerminal.SelectTab(WorkshopComputerTerminalUI.TerminalTab.ClientJobs);
            Assert.AreEqual(WorkshopComputerTerminalUI.TerminalTab.OrderHardware, computerTerminal.ActiveTab,
                "Legacy SelectTab(ClientJobs) must redirect to OrderHardware.");

            // 8. Close PC Terminal -> customer calls in -> Decline -> Second call (different job) -> Accept!
            computerTerminal.CloseTerminal();
            yield return null;
            Assert.IsFalse(computerTerminal.IsOpen);

            CustomerJobCallManager jobCallMgr = Object.FindFirstObjectByType<CustomerJobCallManager>();
            CustomerJobCallUI jobCallUi = Object.FindFirstObjectByType<CustomerJobCallUI>();
            Assert.IsNotNull(jobCallMgr, "CustomerJobCallManager must exist on WorkshopSystems.");
            Assert.IsNotNull(jobCallUi, "CustomerJobCallUI must exist on WorkshopHUD_Canvas.");

            Assert.IsTrue(jobCallMgr.TriggerIncomingCallNow(), "First customer job call must trigger cleanly.");
            yield return null;
            Assert.IsTrue(jobCallUi.IsRingBannerVisible, "Ring banner must appear on incoming job call.");
            string firstOfferedId = jobCallMgr.CurrentOffer.ContractId;

            Assert.IsTrue(jobCallMgr.AnswerRing(), "Answering ring must open offer modal.");
            yield return null;
            Assert.IsTrue(jobCallUi.IsModalOpen, "Job Offer Modal must open after answering.");
            jobCallMgr.DeclineCall();
            yield return null;
            Assert.IsFalse(jobCallUi.IsModalOpen);
            Assert.IsNull(workshop.ActiveContract);

            ContractSO preferredJob = workshop.ContractCatalog.GetById("contract_01_dock_run");
            Assert.IsNotNull(preferredJob);
            Assert.IsTrue(jobCallMgr.TriggerIncomingCallNow(), "Second customer call must trigger after decline.");
            yield return null;
            Assert.AreNotEqual(firstOfferedId, jobCallMgr.CurrentOffer.ContractId,
                "Smart job selection must not immediately repeat the previously offered contract.");
            Assert.IsTrue(jobCallMgr.AnswerRing());
            yield return null;
            Assert.IsTrue(jobCallMgr.AcceptOfferedJob(), "Accepting job call offer must start contract.");
            yield return null;
            Assert.IsNotNull(workshop.ActiveContract, "ActiveContract must be set after accepting phone offer.");
            Assert.IsFalse(jobCallUi.IsModalOpen);

            // 9. Pause Menu -> Spawn Starter Car -> Enter โหมดขับทดสอบ -> Auto-board & Drive!
            pauseMenu.OpenPause();
            Assert.IsTrue(pauseMenu.IsOpen);
            Assert.IsTrue(workshop.SpawnStarterCar());
            pauseMenu.ClosePause();
            yield return null;
            Assert.IsFalse(pauseMenu.IsOpen);
            Assert.AreEqual(11, buildManager.PartCount);

            workshop.ToggleBuildSimulate();
            Assert.AreEqual(WorkshopMode.Simulate, simManager.CurrentMode);
            Assert.IsTrue(workshop.IsSeated, "Entering Drive Mode must auto-board Driver Seat.");
            Assert.AreEqual(CameraViewMode.ThirdPerson, camController.CurrentCameraMode);

            ContraptionPart chassis = buildManager.GetPartById("starter_chassis");
            Vector3 startPos = chassis.transform.position;

            localInput.SetSimulatedAxis(InputBindings.Throttle, 1f);
            float maxForwardDeltaZ = 0f;
            for (int i = 0; i < 60; i++)
            {
                yield return new WaitForFixedUpdate();
                float deltaZ = chassis.transform.position.z - startPos.z;
                if (deltaZ > maxForwardDeltaZ) maxForwardDeltaZ = deltaZ;
            }

            Vector3 endPos = chassis.transform.position;
            Assert.IsFalse(float.IsNaN(endPos.x) || float.IsNaN(endPos.y) || float.IsNaN(endPos.z));
            Assert.Greater(maxForwardDeltaZ, 0.5f, $"Starter Car must accelerate forward (+Z). MaxDeltaZ={maxForwardDeltaZ:F3}");

            localInput.ClearSimulatedInputs();
            workshop.ToggleBuildSimulate();
            yield return null;
            Assert.AreEqual(WorkshopMode.Build, simManager.CurrentMode);
        }

        private static ShelfPartPickup FindShelfPickup(string partId)
        {
            foreach (ShelfPartPickup pickup in Object.FindObjectsByType<ShelfPartPickup>(FindObjectsSortMode.None))
            {
                if (pickup.PartId == partId)
                {
                    return pickup;
                }
            }
            return null;
        }

        [UnityTest]
        public IEnumerator PlayMode_MusicManager_CrossfadesMainMenuBuildDrive_AndPersistsVolumeMute()
        {
            // Clean start: reset PlayerPrefs and remove any existing persistent MusicManager
            if (MusicManager.Instance != null)
            {
                Object.Destroy(MusicManager.Instance.gameObject);
                yield return null;
            }
            PlayerPrefs.DeleteKey(MusicManager.VolumePrefKey);
            PlayerPrefs.DeleteKey(MusicManager.MutedPrefKey);
            PlayerPrefs.Save();

            // 1. Load MainMenu -> plays BGM_MainMenu at default 0.40f looping
            AsyncOperation loadMenu = SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
            Assert.IsNotNull(loadMenu);
            while (!loadMenu.isDone) yield return null;
            yield return null;

            MusicManager music = MusicManager.Instance;
            Assert.IsNotNull(music, "MusicManager singleton must initialize in MainMenu.");
            Assert.AreEqual(MusicTrackKind.MainMenu, music.CurrentTrack);
            Assert.IsNotNull(music.CurrentClip);
            Assert.AreEqual("BGM_MainMenu", music.CurrentClip.name);
            Assert.IsTrue(music.ActiveSource.loop);
            Assert.AreEqual(0.40f, music.Volume, 0.001f);
            Assert.AreEqual(0.40f, music.ActiveSource.volume, 0.02f);

            // Verify MainMenu clean bottom-right mute button toggles mute & updates Thai label
            MainMenuUI menuUi = Object.FindFirstObjectByType<MainMenuUI>();
            Assert.IsNotNull(menuUi);
            Assert.AreEqual("ปิดเสียงเพลง", menuUi.MusicMuteButtonLabel.text);
            menuUi.ToggleMusicMute();
            Assert.IsTrue(music.IsMuted);
            Assert.AreEqual(0f, music.ActiveSource.volume, 0.001f);
            Assert.AreEqual("เปิดเสียงเพลง", menuUi.MusicMuteButtonLabel.text);
            Assert.AreEqual(1, PlayerPrefs.GetInt(MusicManager.MutedPrefKey));
            menuUi.ToggleMusicMute();
            Assert.IsFalse(music.IsMuted);
            Assert.AreEqual("ปิดเสียงเพลง", menuUi.MusicMuteButtonLabel.text);

            // 2. Start Game -> Vehicle_Sandbox (DontDestroyOnLoad singleton preserved without duplicates, crossfades to BGM_WorkshopBuild)
            menuUi.StartGame();
            yield return null;
            yield return null;

            Assert.AreEqual("Vehicle_Sandbox", SceneManager.GetActiveScene().name);
            MusicManager[] allManagers = Object.FindObjectsByType<MusicManager>(FindObjectsSortMode.None);
            Assert.AreEqual(1, allManagers.Length, "MusicManager DontDestroyOnLoad must not duplicate across scenes.");
            Assert.AreSame(music, allManagers[0]);
            Assert.AreEqual(MusicTrackKind.WorkshopBuild, music.CurrentTrack);
            Assert.AreEqual("BGM_WorkshopBuild", music.CurrentClip.name);
            Assert.IsTrue(music.IsCrossfading, "Transitioning MainMenu -> Workshop Build must trigger Dual-AudioSource crossfade.");

            yield return new WaitForSecondsRealtime(0.95f);
            Assert.IsFalse(music.IsCrossfading, "Crossfade (~0.8s) must complete smoothly.");
            Assert.AreEqual(0.40f, music.ActiveSource.volume, 0.02f);
            Assert.AreEqual(0f, music.SecondarySource.volume, 0.01f);

            // 3. Enter Drive Test (Simulate) -> crossfades to BGM_DriveTest
            WorkshopController workshop = Object.FindFirstObjectByType<WorkshopController>();
            Assert.IsNotNull(workshop);
            Assert.IsTrue(workshop.SpawnStarterCar());
            workshop.ToggleBuildSimulate();
            yield return null;

            Assert.AreEqual(WorkshopMode.Simulate, workshop.CurrentMode);
            Assert.AreEqual(MusicTrackKind.DriveTest, music.CurrentTrack);
            Assert.AreEqual("BGM_DriveTest", music.CurrentClip.name);
            Assert.IsTrue(music.IsCrossfading, "Transitioning Build -> Drive Test must crossfade to BGM_DriveTest.");

            // Crossfade length is realtime and frame-rate dependent: wait until it actually settles.
            float waitedMusic = 0f;
            while (music.IsCrossfading && waitedMusic < 3f)
            {
                waitedMusic += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsFalse(music.IsCrossfading, $"Crossfade must finish (waited {waitedMusic:F2} s).");
            Assert.AreEqual(0.40f, music.ActiveSource.volume, 0.02f);

            // 4. Return to Build Mode -> crossfades back to BGM_WorkshopBuild
            workshop.ToggleBuildSimulate();
            yield return null;

            Assert.AreEqual(WorkshopMode.Build, workshop.CurrentMode);
            Assert.AreEqual(MusicTrackKind.WorkshopBuild, music.CurrentTrack);
            Assert.AreEqual("BGM_WorkshopBuild", music.CurrentClip.name);
            Assert.IsTrue(music.IsCrossfading, "Transitioning Drive Test -> Build must crossfade back to BGM_WorkshopBuild.");

            // Crossfade length is realtime and frame-rate dependent: wait until it actually settles.
            float waitedMusic2 = 0f;
            while (music.IsCrossfading && waitedMusic2 < 3f)
            {
                waitedMusic2 += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsFalse(music.IsCrossfading, $"Crossfade must finish (waited {waitedMusic2:F2} s).");
            Assert.AreEqual(0.40f, music.ActiveSource.volume, 0.02f);

            // 5. PauseMenuUI Thai volume slider & mute button + PlayerPrefs persistence
            PauseMenuUI pauseMenu = Object.FindFirstObjectByType<PauseMenuUI>();
            Assert.IsNotNull(pauseMenu);
            pauseMenu.OpenPause();
            yield return null;

            Assert.AreEqual("ระดับเสียงเพลง  40%", pauseMenu.MusicVolumeLabel.text);
            pauseMenu.SetMusicVolume(0.75f);
            Assert.AreEqual(0.75f, music.Volume, 0.001f);
            Assert.AreEqual(0.75f, music.ActiveSource.volume, 0.02f);
            Assert.AreEqual("ระดับเสียงเพลง  75%", pauseMenu.MusicVolumeLabel.text);
            Assert.AreEqual(0.75f, PlayerPrefs.GetFloat(MusicManager.VolumePrefKey), 0.001f);

            pauseMenu.ToggleMusicMute();
            Assert.IsTrue(music.IsMuted);
            Assert.AreEqual(0f, music.ActiveSource.volume, 0.001f);
            Assert.AreEqual("เปิดเสียงเพลง", pauseMenu.MusicMuteButtonLabel.text);
            Assert.AreEqual(1, PlayerPrefs.GetInt(MusicManager.MutedPrefKey));

            // Restore clean default prefs after test
            music.ResetPreferencesToDefault();
            Assert.IsFalse(music.IsMuted);
            Assert.AreEqual(0.40f, music.Volume, 0.001f);
            Assert.AreEqual("ปิดเสียงเพลง", pauseMenu.MusicMuteButtonLabel.text);
            pauseMenu.ClosePause();
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using ITGI.BuildSystem;
using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay;
using ITGI.Simulation;
using ITGI.Simulation.Actuators;
using ITGI.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ITGI.Tests.Editor
{
    public class Milestone2SystemsTests
    {
        private string tempSaveDir;

        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();
            tempSaveDir = Path.Combine(Path.GetTempPath(), "ITGI_M2_Tests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempSaveDir);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.ClearAll();
            if (Directory.Exists(tempSaveDir))
            {
                Directory.Delete(tempSaveDir, true);
            }
        }

        [Test]
        public void Catalog_ContainsAll33Parts_WithValidPrefabsAndIcons()
        {
            PartCatalogSO catalog = AssetDatabase.LoadAssetAtPath<PartCatalogSO>("Assets/_Project/Data/PartCatalog_M1.asset");
            Assert.IsNotNull(catalog);
            Assert.AreEqual(33, catalog.Count, "Expected 24 vehicle/contraption parts + 9 Stage v3 parts.");

            string[] m2Ids =
            {
                "small_wheel", "large_wheel",
                "electric_motor", "gas_engine",
                "hinge", "bearing", "spring", "piston",
                "rope_cable", "winch_hook",
                "driver_seat", "control_switch", "headlight_horn"
            };

            for (int i = 0; i < m2Ids.Length; i++)
            {
                PartDataSO part = catalog.GetById(m2Ids[i]);
                Assert.IsNotNull(part, $"Missing M2 PartDataSO: {m2Ids[i]}");
                Assert.IsNotNull(part.Prefab, $"Missing Prefab on {m2Ids[i]}");
                Assert.IsNotNull(part.Icon, $"Missing Icon Sprite on {m2Ids[i]}");
            }

            Assert.IsTrue(catalog.GetById("driver_seat").IsControlSource);
            Assert.IsTrue(catalog.GetById("control_switch").IsControlSource);
            Assert.IsTrue(catalog.GetById("small_wheel").IsActuator);
            Assert.IsTrue(catalog.GetById("electric_motor").IsActuator);
            Assert.AreEqual(JointTypeNames.Hinge, catalog.GetById("hinge").DefaultJointType);
            Assert.AreEqual(JointTypeNames.Hinge, catalog.GetById("bearing").DefaultJointType);
            Assert.AreEqual(JointTypeNames.Spring, catalog.GetById("spring").DefaultJointType);
            Assert.AreEqual(JointTypeNames.Piston, catalog.GetById("piston").DefaultJointType);
            Assert.AreEqual(JointTypeNames.Rope, catalog.GetById("rope_cable").DefaultJointType);
            Assert.AreEqual(JointTypeNames.Rope, catalog.GetById("winch_hook").DefaultJointType);
        }

        [Test]
        public void WorkshopTestScene_HasAllMilestone2SystemsWired()
        {
            Scene opened = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Workshop_Test.unity", OpenSceneMode.Single);
            Assert.IsTrue(opened.IsValid());

            BuildManager bm = UnityEngine.Object.FindFirstObjectByType<BuildManager>();
            WiringManager wm = UnityEngine.Object.FindFirstObjectByType<WiringManager>();
            SimulationManager sm = UnityEngine.Object.FindFirstObjectByType<SimulationManager>();
            LocalInputSource lis = UnityEngine.Object.FindFirstObjectByType<LocalInputSource>();
            CameraModeController camCtrl = UnityEngine.Object.FindFirstObjectByType<CameraModeController>();
            WorkshopController wc = UnityEngine.Object.FindFirstObjectByType<WorkshopController>();
            WorkshopHUD hud = UnityEngine.Object.FindFirstObjectByType<WorkshopHUD>();
            WiringHUD wiringHud = UnityEngine.Object.FindFirstObjectByType<WiringHUD>();

            Assert.IsNotNull(bm);
            Assert.IsNotNull(wm);
            Assert.IsNotNull(sm);
            Assert.IsNotNull(lis);
            Assert.IsNotNull(camCtrl);
            Assert.IsNotNull(wc);
            Assert.IsNotNull(hud);
            Assert.IsNotNull(wiringHud);
            Assert.AreSame(wm, bm.WiringManager);
            Assert.AreEqual(33, bm.PartCatalog.Count);
        }

        [Test]
        public void WiringManager_ConnectRemoveUndoRedo_And_BlueprintJsonWiresRoundTrip()
        {
            PartCatalogSO catalog = AssetDatabase.LoadAssetAtPath<PartCatalogSO>("Assets/_Project/Data/PartCatalog_M1.asset");
            Assert.IsNotNull(catalog);

            GameObject host = new GameObject("WiringTestHost");
            GameObject root = new GameObject("ContraptionRoot");

            try
            {
                SimulationManager sim = host.AddComponent<SimulationManager>();
                SurfaceSnapper snapper = host.AddComponent<SurfaceSnapper>();
                BuildManager bm = host.AddComponent<BuildManager>();
                WiringManager wm = host.AddComponent<WiringManager>();

                bm.ConfigureReferences(catalog, snapper, sim, null, root.transform, null, null, null, null, null, null);
                bm.ConfigureWiringManager(wm);
                wm.ConfigureReferences(bm, null, null, null, null, null);

                BlueprintData seed = new BlueprintData { blueprintId = "bp_wire", name = "WireBuggy", version = 1 };
                BlueprintPartData seat = new BlueprintPartData { instanceId = "p_seat", partDataId = "driver_seat" };
                seat.SetPosition(new Vector3(0f, 1f, 0f));
                BlueprintPartData wheel = new BlueprintPartData { instanceId = "p_wheel", partDataId = "small_wheel" };
                wheel.SetPosition(new Vector3(1f, 0.5f, 0f));
                BlueprintPartData beam = new BlueprintPartData { instanceId = "p_beam", partDataId = "steel_beam" };
                beam.SetPosition(new Vector3(0f, 0.5f, 0f));

                seed.parts.Add(seat);
                seed.parts.Add(wheel);
                seed.parts.Add(beam);

                bm.LoadBlueprint(seed);
                Assert.AreEqual(3, bm.PartCount);

                // Connect Throttle & Steer from Seat -> Wheel
                Assert.IsTrue(wm.TryConnectWire("p_seat", "p_wheel", InputBindings.Throttle));
                Assert.IsTrue(wm.TryConnectWire("p_seat", "p_wheel", InputBindings.Steer));
                Assert.AreEqual(2, bm.WireCount);

                // Duplicate wire must be rejected
                Assert.IsFalse(wm.TryConnectWire("p_seat", "p_wheel", InputBindings.Throttle));

                // Non-actuator target (Steel Beam) must be rejected
                Assert.IsFalse(wm.TryConnectWire("p_seat", "p_beam", InputBindings.Throttle));

                // Undo / Redo wiring
                Assert.IsTrue(bm.Undo());
                Assert.AreEqual(1, bm.WireCount);
                Assert.IsTrue(bm.Redo());
                Assert.AreEqual(2, bm.WireCount);

                // Blueprint JSON Save & Load round-trip
                BlueprintData exported = bm.ExportCurrentBlueprint("WireBuggy_Saved");
                Assert.IsTrue(BlueprintSerializer.Validate(exported, out string err), err);
                Assert.AreEqual(2, exported.wires.Count);

                BlueprintSerializer.SaveToFile(exported, "wire_buggy_test", tempSaveDir);
                Assert.IsTrue(BlueprintSerializer.TryLoadFromFile("wire_buggy_test", out BlueprintData loaded, tempSaveDir));
                Assert.AreEqual(2, loaded.wires.Count);
                Assert.AreEqual("p_seat", loaded.wires[0].sourcePartId);
                Assert.AreEqual("p_wheel", loaded.wires[0].targetPartId);
                Assert.AreEqual(InputBindings.Throttle, loaded.wires[0].bindingName);
                Assert.AreEqual(InputBindings.Steer, loaded.wires[1].bindingName);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void SeatController_And_LocalInputSource_DispatchToAllActuators()
        {
            GameObject inputObj = new GameObject("InputSrc");
            GameObject seatObj = new GameObject("Seat");
            GameObject wheelObj = new GameObject("Wheel");
            GameObject motorObj = new GameObject("Motor");
            GameObject pistonObj = new GameObject("Piston");
            GameObject hingeObj = new GameObject("Hinge");
            GameObject winchObj = new GameObject("Winch");
            GameObject hornObj = new GameObject("HornLight");

            try
            {
                LocalInputSource input = inputObj.AddComponent<LocalInputSource>();
                seatObj.AddComponent<Rigidbody>();
                seatObj.AddComponent<ContraptionPart>();
                SeatController seat = seatObj.AddComponent<SeatController>();

                wheelObj.AddComponent<Rigidbody>();
                wheelObj.AddComponent<ContraptionPart>();
                WheelCollider wc = wheelObj.AddComponent<WheelCollider>();
                WheelActuator wheel = wheelObj.AddComponent<WheelActuator>();
                wheel.Configure(wc, null, null, 500f, 900f, 30f, 0.35f, 0.2f);
                wheel.OnSimulationStart(60f);

                motorObj.AddComponent<Rigidbody>();
                motorObj.AddComponent<ContraptionPart>();
                MotorActuator motor = motorObj.AddComponent<MotorActuator>();
                motor.OnSimulationStart(60f);

                pistonObj.AddComponent<Rigidbody>();
                pistonObj.AddComponent<ContraptionPart>();
                PistonActuator piston = pistonObj.AddComponent<PistonActuator>();
                piston.OnSimulationStart(60f);

                hingeObj.AddComponent<Rigidbody>();
                hingeObj.AddComponent<ContraptionPart>();
                HingeActuator hinge = hingeObj.AddComponent<HingeActuator>();
                hinge.OnSimulationStart(60f);

                winchObj.AddComponent<Rigidbody>();
                winchObj.AddComponent<ContraptionPart>();
                WinchActuator winch = winchObj.AddComponent<WinchActuator>();
                winch.Configure(false, 0.4f, 10f, 4f, 2f, null, null, null);
                winch.OnSimulationStart(60f);

                hornObj.AddComponent<Rigidbody>();
                hornObj.AddComponent<ContraptionPart>();
                Light spot = hornObj.AddComponent<Light>();
                HornLightActuator horn = hornObj.AddComponent<HornLightActuator>();
                horn.Configure(spot, null, null);
                horn.OnSimulationStart(60f);

                seat.AddWire(wheel, InputBindings.Throttle);
                seat.AddWire(wheel, InputBindings.Steer);
                seat.AddWire(motor, InputBindings.Throttle);
                seat.AddWire(piston, InputBindings.Action1);
                seat.AddWire(hinge, InputBindings.Action1);
                seat.AddWire(winch, InputBindings.Winch);
                seat.AddWire(horn, InputBindings.Horn);
                seat.AddWire(horn, InputBindings.Lights);

                input.SetSimulatedAxis(InputBindings.Throttle, 0.8f);
                input.SetSimulatedAxis(InputBindings.Steer, -0.5f);
                input.SetSimulatedAxis(InputBindings.Action1, 1.0f);
                input.SetSimulatedAxis(InputBindings.Winch, 1.0f);
                input.SetSimulatedButton(InputBindings.Horn, true);
                input.SetSimulatedButton(InputBindings.Lights, true);

                Assert.IsTrue(seat.EnterSeat(input));
                seat.TickControl();

                Assert.AreEqual(400f, wheel.CurrentMotorTorque, 0.1f);
                Assert.AreEqual(-15f, wheel.CurrentSteerAngle, 0.1f);
                Assert.AreEqual(0.8f, motor.LastCommandValue, 0.001f);
                piston.StepPiston(0.5f);
                Assert.Greater(piston.CurrentExtension, 0.5f);
                Assert.AreEqual(180f, hinge.CurrentTargetVelocity, 0.1f);
                float lenBefore = winch.CurrentCableLength;
                winch.StepWinch(0.5f);
                Assert.Less(winch.CurrentCableLength, lenBefore);
                Assert.IsTrue(horn.IsHeadlightOn);
                Assert.AreEqual(1, horn.HornTriggerCount);

                seat.ExitSeat();
                Assert.IsFalse(seat.IsOccupied);
                Assert.AreEqual(0f, wheel.CurrentMotorTorque, 0.001f);
                Assert.AreEqual(0f, wheel.CurrentSteerAngle, 0.001f);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(inputObj);
                UnityEngine.Object.DestroyImmediate(seatObj);
                UnityEngine.Object.DestroyImmediate(wheelObj);
                UnityEngine.Object.DestroyImmediate(motorObj);
                UnityEngine.Object.DestroyImmediate(pistonObj);
                UnityEngine.Object.DestroyImmediate(hingeObj);
                UnityEngine.Object.DestroyImmediate(winchObj);
                UnityEngine.Object.DestroyImmediate(hornObj);
            }
        }

        [Test]
        public void ControlSwitchController_TogglesWiredActuatorState()
        {
            GameObject swObj = new GameObject("Switch");
            GameObject hornObj = new GameObject("HornLight");

            try
            {
                swObj.AddComponent<Rigidbody>();
                swObj.AddComponent<ContraptionPart>();
                ControlSwitchController sw = swObj.AddComponent<ControlSwitchController>();
                sw.OnSimulationStart(20f);

                hornObj.AddComponent<Rigidbody>();
                hornObj.AddComponent<ContraptionPart>();
                Light spot = hornObj.AddComponent<Light>();
                HornLightActuator horn = hornObj.AddComponent<HornLightActuator>();
                horn.Configure(spot, null, null);
                horn.OnSimulationStart(20f);

                sw.AddWire(horn, InputBindings.Lights);
                Assert.IsFalse(sw.IsSwitchedOn);
                Assert.IsFalse(horn.IsHeadlightOn);

                sw.ToggleSwitch();
                Assert.IsTrue(sw.IsSwitchedOn);
                Assert.IsTrue(horn.IsHeadlightOn);

                sw.ToggleSwitch();
                Assert.IsFalse(sw.IsSwitchedOn);
                Assert.IsTrue(horn.IsHeadlightOn); // Lights toggles on rising edge
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(swObj);
                UnityEngine.Object.DestroyImmediate(hornObj);
            }
        }

        [Test]
        public void CameraModeController_SwitchesBetweenFpsAndTps_OnSeatEvents()
        {
            GameObject playerObj = new GameObject("Player");
            GameObject camObj = new GameObject("MainCam");
            GameObject seatObj = new GameObject("Seat");
            GameObject ctrlObj = new GameObject("CamCtrl");

            try
            {
                camObj.transform.SetParent(playerObj.transform, false);
                Camera cam = camObj.AddComponent<Camera>();
                playerObj.AddComponent<CharacterController>();
                PlayerFPSController fps = playerObj.AddComponent<PlayerFPSController>();
                fps.ConfigureCameraPivot(camObj.transform);

                CameraModeController camCtrl = ctrlObj.AddComponent<CameraModeController>();
                camCtrl.ConfigureReferences(cam, fps, playerObj.transform);

                Assert.AreEqual(CameraViewMode.FirstPerson, camCtrl.CurrentCameraMode);

                camCtrl.AttachToSeat(seatObj.transform);
                Assert.AreEqual(CameraViewMode.ThirdPerson, camCtrl.CurrentCameraMode);
                Assert.IsTrue(camCtrl.IsSeated);
                Assert.IsFalse(fps.MovementAndLookEnabled);

                camCtrl.ToggleCameraMode();
                Assert.AreEqual(CameraViewMode.FirstPerson, camCtrl.CurrentCameraMode);
                Assert.IsTrue(camCtrl.IsSeated);

                camCtrl.DetachFromSeat();
                Assert.AreEqual(CameraViewMode.FirstPerson, camCtrl.CurrentCameraMode);
                Assert.IsFalse(camCtrl.IsSeated);
                Assert.IsTrue(fps.MovementAndLookEnabled);
                Assert.AreSame(playerObj.transform, cam.transform.parent);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(ctrlObj);
                UnityEngine.Object.DestroyImmediate(seatObj);
                UnityEngine.Object.DestroyImmediate(playerObj);
            }
        }
    }
}

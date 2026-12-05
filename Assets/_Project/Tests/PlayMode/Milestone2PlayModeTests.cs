using System.Collections;
using ITGI.BuildSystem;
using ITGI.Core;
using ITGI.Gameplay;
using ITGI.Simulation;
using ITGI.Simulation.Actuators;
using ITGI.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ITGI.Tests.PlayMode
{
    public class Milestone2PlayModeTests
    {
        [UnityTest]
        public IEnumerator PlayMode_WorkshopScene_InitializesAndDrivesWheeledContraption()
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync("Workshop_Test", LoadSceneMode.Single);
            Assert.IsNotNull(loadOp, "Workshop_Test must be registered in Build Settings.");
            while (!loadOp.isDone)
            {
                yield return null;
            }

            yield return null;

            WorkshopController workshop = Object.FindFirstObjectByType<WorkshopController>();
            BuildManager buildManager = Object.FindFirstObjectByType<BuildManager>();
            WiringManager wiringManager = Object.FindFirstObjectByType<WiringManager>();
            SimulationManager simManager = Object.FindFirstObjectByType<SimulationManager>();
            LocalInputSource localInput = Object.FindFirstObjectByType<LocalInputSource>();
            CameraModeController camController = Object.FindFirstObjectByType<CameraModeController>();
            WorkshopHUD hud = Object.FindFirstObjectByType<WorkshopHUD>();
            WiringHUD wiringHud = Object.FindFirstObjectByType<WiringHUD>();

            Assert.IsNotNull(workshop);
            Assert.IsNotNull(buildManager);
            Assert.IsNotNull(wiringManager);
            Assert.IsNotNull(simManager);
            Assert.IsNotNull(localInput);
            Assert.IsNotNull(camController);
            Assert.IsNotNull(hud);
            Assert.IsNotNull(wiringHud);

            // Disable hardware input polling interference during automated PlayMode test
            buildManager.InputEnabled = false;

            // Build a 4-wheel drivable buggy blueprint + electric motor + driver seat + wires
            BlueprintData vehicleBp = new BlueprintData
            {
                blueprintId = "bp_playmode_buggy",
                name = "PlayMode Buggy",
                version = 1
            };

            AddPart(vehicleBp, "p_chassis", "metal_plate", new Vector3(0f, 0.72f, 0f));
            AddPart(vehicleBp, "p_seat", "driver_seat", new Vector3(0f, 1.28f, -0.1f));
            AddPart(vehicleBp, "p_motor", "electric_motor", new Vector3(0f, 1.08f, 0.45f));
            AddPart(vehicleBp, "p_fl", "small_wheel", new Vector3(-0.92f, 0.50f, 0.65f));
            AddPart(vehicleBp, "p_fr", "small_wheel", new Vector3(0.92f, 0.50f, 0.65f));
            AddPart(vehicleBp, "p_rl", "small_wheel", new Vector3(-0.92f, 0.50f, -0.65f));
            AddPart(vehicleBp, "p_rr", "small_wheel", new Vector3(0.92f, 0.50f, -0.65f));

            AddConnection(vehicleBp, "c_1", "p_seat", "p_chassis", JointTypeNames.Fixed);
            AddConnection(vehicleBp, "c_2", "p_motor", "p_chassis", JointTypeNames.Fixed);
            AddConnection(vehicleBp, "c_3", "p_fl", "p_chassis", JointTypeNames.Fixed);
            AddConnection(vehicleBp, "c_4", "p_fr", "p_chassis", JointTypeNames.Fixed);
            AddConnection(vehicleBp, "c_5", "p_rl", "p_chassis", JointTypeNames.Fixed);
            AddConnection(vehicleBp, "c_6", "p_rr", "p_chassis", JointTypeNames.Fixed);

            AddWire(vehicleBp, "p_seat", "p_fl", InputBindings.Throttle);
            AddWire(vehicleBp, "p_seat", "p_fr", InputBindings.Throttle);
            AddWire(vehicleBp, "p_seat", "p_rl", InputBindings.Throttle);
            AddWire(vehicleBp, "p_seat", "p_rr", InputBindings.Throttle);
            AddWire(vehicleBp, "p_seat", "p_fl", InputBindings.Steer);
            AddWire(vehicleBp, "p_seat", "p_fr", InputBindings.Steer);
            AddWire(vehicleBp, "p_seat", "p_motor", InputBindings.Throttle);

            buildManager.LoadBlueprint(vehicleBp);
            Assert.AreEqual(7, buildManager.PartCount);
            Assert.AreEqual(6, buildManager.ConnectionCount);
            Assert.AreEqual(7, buildManager.WireCount);

            // Toggle Wiring mode on and off cleanly in Build Mode
            wiringManager.ToggleWiringMode();
            Assert.IsTrue(wiringManager.IsWiringMode);
            wiringManager.ToggleWiringMode();
            Assert.IsFalse(wiringManager.IsWiringMode);

            // Enter Simulate Mode
            workshop.ToggleBuildSimulate();
            Assert.AreEqual(WorkshopMode.Simulate, simManager.CurrentMode);
            Assert.AreEqual(7, simManager.ActiveWireCount);
            Assert.AreEqual(1, simManager.ActiveSeats.Count);

            // Board Driver Seat -> CameraModeController auto-switches to ThirdPerson
            SeatController seat = simManager.ActiveSeats[0];
            Assert.IsTrue(seat.EnterSeat(localInput));
            Assert.AreEqual(CameraViewMode.ThirdPerson, camController.CurrentCameraMode);

            // Toggle FPS/TPS camera while seated
            camController.ToggleCameraMode();
            Assert.AreEqual(CameraViewMode.FirstPerson, camController.CurrentCameraMode);
            camController.ToggleCameraMode();
            Assert.AreEqual(CameraViewMode.ThirdPerson, camController.CurrentCameraMode);

            ContraptionPart chassis = buildManager.GetPartById("p_chassis");
            Vector3 startPos = chassis.transform.position;

            // Apply forward throttle through decoupled IInputSource for ~0.8s of physics
            localInput.SetSimulatedAxis(InputBindings.Throttle, 1f);
            for (int i = 0; i < 40; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            Vector3 endPos = chassis.transform.position;
            Assert.IsFalse(float.IsNaN(endPos.x) || float.IsNaN(endPos.y) || float.IsNaN(endPos.z), "Physics produced NaN.");
            Assert.Greater(endPos.z - startPos.z, 0.35f, $"Expected vehicle to drive forward (+Z). DeltaZ={endPos.z - startPos.z:F3}");

            localInput.ClearSimulatedInputs();

            // Exit Simulate Mode -> seat exits, camera returns to FirstPerson, blueprint restores 100%
            workshop.ToggleBuildSimulate();
            yield return null;

            Assert.AreEqual(WorkshopMode.Build, simManager.CurrentMode);
            Assert.AreEqual(CameraViewMode.FirstPerson, camController.CurrentCameraMode);
            Assert.AreEqual(7, buildManager.PartCount);
            Assert.AreEqual(7, buildManager.WireCount);
            ContraptionPart restoredChassis = buildManager.GetPartById("p_chassis");
            Assert.AreEqual(0f, restoredChassis.transform.position.z, 0.01f);
        }

        [UnityTest]
        public IEnumerator PlayMode_Actuators_PistonHingeWinchHornLight_RespondInSimulation()
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync("Workshop_Test", LoadSceneMode.Single);
            while (!loadOp.isDone)
            {
                yield return null;
            }
            yield return null;

            BuildManager buildManager = Object.FindFirstObjectByType<BuildManager>();
            SimulationManager simManager = Object.FindFirstObjectByType<SimulationManager>();
            LocalInputSource localInput = Object.FindFirstObjectByType<LocalInputSource>();
            buildManager.InputEnabled = false;

            BlueprintData bp = new BlueprintData
            {
                blueprintId = "bp_playmode_gadgets",
                name = "Gadget Rig",
                version = 1
            };

            AddPart(bp, "p_base", "weight_block", new Vector3(0f, 0.5f, 0f));
            AddPart(bp, "p_seat", "driver_seat", new Vector3(0f, 1.38f, 0f));
            AddPart(bp, "p_piston", "piston", new Vector3(0.8f, 0.9f, 0f));
            AddPart(bp, "p_hinge", "hinge", new Vector3(-0.8f, 0.9f, 0f));
            AddPart(bp, "p_winch", "winch_hook", new Vector3(0f, 0.9f, 1.0f));
            AddPart(bp, "p_horn", "headlight_horn", new Vector3(0f, 1.3f, 0.9f));

            AddConnection(bp, "c_1", "p_seat", "p_base", JointTypeNames.Fixed);
            AddConnection(bp, "c_2", "p_piston", "p_base", JointTypeNames.Piston);
            AddConnection(bp, "c_3", "p_hinge", "p_base", JointTypeNames.Hinge);
            AddConnection(bp, "c_4", "p_winch", "p_base", JointTypeNames.Rope);
            AddConnection(bp, "c_5", "p_horn", "p_base", JointTypeNames.Fixed);

            AddWire(bp, "p_seat", "p_piston", InputBindings.Action1);
            AddWire(bp, "p_seat", "p_hinge", InputBindings.Action1);
            AddWire(bp, "p_seat", "p_winch", InputBindings.Winch);
            AddWire(bp, "p_seat", "p_horn", InputBindings.Horn);
            AddWire(bp, "p_seat", "p_horn", InputBindings.Lights);

            buildManager.LoadBlueprint(bp);
            buildManager.ToggleBuildSimulate();

            Assert.AreEqual(WorkshopMode.Simulate, simManager.CurrentMode);
            SeatController seat = simManager.ActiveSeats[0];
            PistonActuator piston = buildManager.GetPartById("p_piston").GetComponent<PistonActuator>();
            HingeActuator hinge = buildManager.GetPartById("p_hinge").GetComponent<HingeActuator>();
            WinchActuator winch = buildManager.GetPartById("p_winch").GetComponent<WinchActuator>();
            HornLightActuator horn = buildManager.GetPartById("p_horn").GetComponent<HornLightActuator>();

            Assert.IsNotNull(piston.BoundJoint, "Piston ConfigurableJoint must be bound.");
            Assert.IsNotNull(hinge.BoundJoint, "Hinge HingeJoint must be bound.");
            Assert.IsNotNull(winch.BoundJoint, "Winch ConfigurableJoint must be bound.");

            float initialCable = winch.CurrentCableLength;
            seat.EnterSeat(localInput);
            localInput.SetSimulatedAxis(InputBindings.Action1, 1f);
            localInput.SetSimulatedAxis(InputBindings.Winch, 1f);
            localInput.SetSimulatedButton(InputBindings.Horn, true);
            localInput.SetSimulatedButton(InputBindings.Lights, true);

            for (int i = 0; i < 20; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            Assert.Greater(piston.CurrentExtension, 0.2f);
            Assert.IsTrue(hinge.BoundJoint.useMotor);
            Assert.Less(winch.CurrentCableLength, initialCable);
            Assert.IsTrue(horn.IsHeadlightOn);
            Assert.GreaterOrEqual(horn.HornTriggerCount, 1);

            localInput.ClearSimulatedInputs();
            buildManager.ToggleBuildSimulate();
            yield return null;
            Assert.AreEqual(WorkshopMode.Build, simManager.CurrentMode);
        }

        private static void AddPart(BlueprintData bp, string id, string partDataId, Vector3 pos)
        {
            BlueprintPartData p = new BlueprintPartData
            {
                instanceId = id,
                partDataId = partDataId
            };
            p.SetPosition(pos);
            p.SetRotation(Quaternion.identity);
            bp.parts.Add(p);
        }

        private static void AddConnection(BlueprintData bp, string connId, string partA, string partB, string jointType)
        {
            BlueprintConnectionData c = new BlueprintConnectionData
            {
                connectionId = connId,
                partAId = partA,
                partBId = partB,
                jointType = jointType
            };
            c.SetAxis(Vector3.up);
            bp.connections.Add(c);
        }

        private static void AddWire(BlueprintData bp, string sourceId, string targetId, string binding)
        {
            bp.wires.Add(new BlueprintWireData
            {
                sourcePartId = sourceId,
                targetPartId = targetId,
                bindingName = binding
            });
        }
    }
}

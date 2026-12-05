using System.Collections;
using ITGI.BuildSystem;
using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay;
using ITGI.Simulation;
using ITGI.Simulation.Actuators;
using ITGI.Simulation.Defects;
using ITGI.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ITGI.Tests.PlayMode
{
    public class Milestone3PlayModeTests
    {
        [UnityTest]
        public IEnumerator PlayMode_BlackMarketPurchase_InventoryDiscovery_And_LiveDefectSimulation()
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync("Workshop_Test", LoadSceneMode.Single);
            Assert.IsNotNull(loadOp);
            while (!loadOp.isDone)
            {
                yield return null;
            }
            yield return null;

            WorkshopController workshop = Object.FindFirstObjectByType<WorkshopController>();
            BuildManager buildManager = Object.FindFirstObjectByType<BuildManager>();
            SimulationManager simManager = Object.FindFirstObjectByType<SimulationManager>();
            DefectMonitor defectMonitor = Object.FindFirstObjectByType<DefectMonitor>();
            InventoryManager inventory = Object.FindFirstObjectByType<InventoryManager>();
            ShopManager shop = Object.FindFirstObjectByType<ShopManager>();
            LocalInputSource localInput = Object.FindFirstObjectByType<LocalInputSource>();
            ShopUI shopUi = Object.FindFirstObjectByType<ShopUI>();
            InventoryUI invUi = Object.FindFirstObjectByType<InventoryUI>();

            Assert.IsNotNull(workshop);
            Assert.IsNotNull(defectMonitor);
            Assert.IsNotNull(inventory);
            Assert.IsNotNull(shop);
            Assert.IsNotNull(shopUi);
            Assert.IsNotNull(invUi);

            buildManager.InputEnabled = false;

            // Open & close ShopUI and InventoryUI cleanly
            shopUi.OpenShop(ShopVendorType.BlackMarket);
            Assert.IsTrue(shopUi.IsOpen);
            shopUi.CloseShop(restoreCursor: false);
            Assert.IsFalse(shopUi.IsOpen);

            invUi.OpenInventory();
            Assert.IsTrue(invUi.IsOpen);
            invUi.CloseInventory(restoreCursor: false);
            Assert.IsFalse(invUi.IsOpen);

            // Purchase a Black Market Electric Motor and confirm 40-60% discount + hidden trait rolled
            PartDataSO motorData = workshop.PartCatalog.GetById("electric_motor");
            int cashBefore = shop.CurrentMoney;
            Assert.IsTrue(shop.TryBuyFromBlackMarket(motorData, out PartInstance bmPurchased, discountOverride: 0.50f, rng: new System.Random(7)));
            Assert.AreEqual(cashBefore - ShopManager.CalculateDiscountedPrice(motorData.BasePrice, 0.50f), shop.CurrentMoney);
            Assert.IsTrue(bmPurchased.IsFromBlackMarket);
            Assert.IsNotNull(bmPurchased.HiddenTrait);
            Assert.IsFalse(bmPurchased.IsTraitDiscovered);

            // Create a dedicated tracked Overheat Electric Motor instance in inventory to verify live trait discovery
            HiddenTraitSO overheatTrait = defectMonitor.TraitCatalog.GetByType(HiddenTraitType.Overheat);
            PartInstance overheatInst = inventory.CreateAndAddPart(motorData, overheatTrait, fromBlackMarket: true, pricePaid: 35);
            Assert.IsFalse(overheatInst.IsTraitDiscovered);

            // Build a live test rig containing Overheat motor, OverSpec motor, Misaligned wheel, Brittle beam, and Driver Seat
            BlueprintData rigBp = new BlueprintData
            {
                blueprintId = "bp_m3_playmode",
                name = "Shady Contraption Mk3",
                version = 1
            };

            AddPart(rigBp, "p_plate", "metal_plate", new Vector3(0f, 0.8f, 0f), null);
            AddPart(rigBp, "p_seat", "driver_seat", new Vector3(0f, 1.35f, 0f), null);
            AddPart(rigBp, overheatInst.InstanceId, "electric_motor", new Vector3(-0.45f, 1.15f, 0.45f), "trait_overheat");
            AddPart(rigBp, "p_overspec_motor", "electric_motor", new Vector3(0.45f, 1.15f, 0.45f), "trait_over_spec");
            AddPart(rigBp, "p_misalign_wheel", "small_wheel", new Vector3(-0.95f, 0.52f, 0.55f), "trait_wheel_misalignment");
            AddPart(rigBp, "p_brittle_beam", "steel_beam", new Vector3(0f, 0.9f, -1.2f), "trait_brittle");

            AddConn(rigBp, "c1", "p_seat", "p_plate");
            AddConn(rigBp, "c2", overheatInst.InstanceId, "p_plate");
            AddConn(rigBp, "c3", "p_overspec_motor", "p_plate");
            AddConn(rigBp, "c4", "p_misalign_wheel", "p_plate");
            AddConn(rigBp, "c5", "p_brittle_beam", "p_plate");

            AddWire(rigBp, "p_seat", overheatInst.InstanceId, InputBindings.Throttle);
            AddWire(rigBp, "p_seat", "p_overspec_motor", InputBindings.Throttle);
            AddWire(rigBp, "p_seat", "p_misalign_wheel", InputBindings.Throttle);

            buildManager.LoadBlueprint(rigBp);
            workshop.ToggleBuildSimulate();

            Assert.AreEqual(WorkshopMode.Simulate, simManager.CurrentMode);
            Assert.IsTrue(defectMonitor.IsMonitoring);
            Assert.AreEqual(4, defectMonitor.TrackedPartCount);

            SeatController seat = simManager.ActiveSeats[0];
            seat.EnterSeat(localInput);
            localInput.SetSimulatedAxis(InputBindings.Throttle, 1f);

            // Simulate ~1.4 seconds of full throttle under physics so Overheat triggers smoke & discovery
            for (int i = 0; i < 70; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            DefectMonitor.TrackedDefectState overheatState = defectMonitor.GetState(overheatInst.InstanceId);
            MotorActuator overSpecMotor = buildManager.GetPartById("p_overspec_motor").GetComponent<MotorActuator>();
            WheelActuator misalignedWheel = buildManager.GetPartById("p_misalign_wheel").GetComponent<WheelActuator>();

            Assert.Greater(overheatState.Heat, overheatTrait.CueThreshold, "Overheat motor must accumulate heat past cue threshold.");
            Assert.IsTrue(overheatState.CueController.IsSmokeActive, "Overheat smoke VFX must activate.");
            Assert.IsTrue(overheatInst.IsTraitDiscovered, "InventoryManager must automatically mark trait discovered once observed.");
            Assert.AreEqual(1.45f, overSpecMotor.PerformanceMultiplier, 0.01f, "OverSpec motor must have +45% boost.");
            Assert.IsTrue(misalignedWheel.HasMisalignment, "WheelMisalignment must remain active on wheel.");

            localInput.ClearSimulatedInputs();
            workshop.ToggleBuildSimulate();
            yield return null;

            Assert.AreEqual(WorkshopMode.Build, simManager.CurrentMode);
            Assert.IsFalse(defectMonitor.IsMonitoring);
        }

        private static void AddPart(BlueprintData bp, string id, string partDataId, Vector3 pos, string traitId)
        {
            BlueprintPartData p = new BlueprintPartData
            {
                instanceId = id,
                partDataId = partDataId,
                hiddenTraitId = traitId
            };
            p.SetPosition(pos);
            p.SetRotation(Quaternion.identity);
            bp.parts.Add(p);
        }

        private static void AddConn(BlueprintData bp, string connId, string a, string b)
        {
            BlueprintConnectionData c = new BlueprintConnectionData
            {
                connectionId = connId,
                partAId = a,
                partBId = b,
                jointType = JointTypeNames.Fixed
            };
            c.SetAxis(Vector3.up);
            bp.connections.Add(c);
        }

        private static void AddWire(BlueprintData bp, string src, string dst, string binding)
        {
            bp.wires.Add(new BlueprintWireData
            {
                sourcePartId = src,
                targetPartId = dst,
                bindingName = binding
            });
        }
    }
}

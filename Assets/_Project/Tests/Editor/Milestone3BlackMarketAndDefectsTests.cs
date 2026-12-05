using System;
using System.Collections.Generic;
using System.IO;
using ITGI.BuildSystem;
using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay;
using ITGI.Simulation;
using ITGI.Simulation.Actuators;
using ITGI.Simulation.Defects;
using ITGI.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ITGI.Tests.Editor
{
    public class Milestone3BlackMarketAndDefectsTests
    {
        private string tempSaveDir;

        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();
            tempSaveDir = Path.Combine(Path.GetTempPath(), "ITGI_M3_Tests_" + Guid.NewGuid().ToString("N"));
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
        public void TraitCatalog_And_WorkshopScene_HaveAllMilestone3AssetsWired()
        {
            TraitCatalogSO traitCatalog = AssetDatabase.LoadAssetAtPath<TraitCatalogSO>("Assets/_Project/Data/TraitCatalog_M3.asset");
            Assert.IsNotNull(traitCatalog, "TraitCatalog_M3.asset must exist.");
            Assert.AreEqual(5, traitCatalog.Count, "Expected 4 Defects + 1 OverSpec trait.");

            HiddenTraitSO overheat = traitCatalog.GetByType(HiddenTraitType.Overheat);
            HiddenTraitSO looseBolt = traitCatalog.GetByType(HiddenTraitType.LooseBolt);
            HiddenTraitSO brittle = traitCatalog.GetByType(HiddenTraitType.Brittle);
            HiddenTraitSO misalign = traitCatalog.GetByType(HiddenTraitType.WheelMisalignment);
            HiddenTraitSO overSpec = traitCatalog.GetByType(HiddenTraitType.OverSpec);

            Assert.IsNotNull(overheat);
            Assert.IsNotNull(looseBolt);
            Assert.IsNotNull(brittle);
            Assert.IsNotNull(misalign);
            Assert.IsNotNull(overSpec);

            Assert.IsFalse(overheat.IsPositive);
            Assert.IsFalse(brittle.IsPositive);
            Assert.IsTrue(overSpec.IsPositive);
            Assert.LessOrEqual(brittle.BreakForceMultiplier, 0.40f, "Brittle must cut breakForce by 60-75%.");
            Assert.GreaterOrEqual(brittle.BreakForceMultiplier, 0.25f, "Brittle must cut breakForce by 60-75%.");
            Assert.Greater(overSpec.TorqueMultiplier, 1.2f);

            Scene opened = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Workshop_Test.unity", OpenSceneMode.Single);
            Assert.IsTrue(opened.IsValid());

            Assert.IsNotNull(UnityEngine.Object.FindFirstObjectByType<InventoryManager>());
            Assert.IsNotNull(UnityEngine.Object.FindFirstObjectByType<ShopManager>());
            Assert.IsNotNull(UnityEngine.Object.FindFirstObjectByType<DefectMonitor>());
            Assert.IsNotNull(UnityEngine.Object.FindFirstObjectByType<ShopUI>());
            Assert.IsNotNull(UnityEngine.Object.FindFirstObjectByType<InventoryUI>());
        }

        [Test]
        public void ShopManager_HardwareStoreVsBlackMarket_DiscountsAndHiddenTraits()
        {
            PartCatalogSO partCatalog = AssetDatabase.LoadAssetAtPath<PartCatalogSO>("Assets/_Project/Data/PartCatalog_M1.asset");
            TraitCatalogSO traitCatalog = AssetDatabase.LoadAssetAtPath<TraitCatalogSO>("Assets/_Project/Data/TraitCatalog_M3.asset");
            PartDataSO motorPart = partCatalog.GetById("electric_motor");
            PartDataSO wheelPart = partCatalog.GetById("small_wheel");

            GameObject host = new GameObject("ShopTestHost");
            try
            {
                InventoryManager inv = host.AddComponent<InventoryManager>();
                inv.ConfigureReferences(partCatalog, traitCatalog, enforceInventory: true, seedStarter: false);

                ShopManager shop = host.AddComponent<ShopManager>();
                shop.ConfigureReferences(partCatalog, traitCatalog, inv, null, null, initialFunds: 500);

                // Hardware Store: 100% price, zero hidden traits
                Assert.IsTrue(shop.TryBuyFromHardwareStore(motorPart, out PartInstance hwMotor));
                Assert.IsNotNull(hwMotor);
                Assert.IsFalse(hwMotor.IsFromBlackMarket);
                Assert.IsNull(hwMotor.HiddenTrait);
                Assert.AreEqual(500 - motorPart.BasePrice, shop.CurrentMoney);

                // Black Market: 40-60% discount + rolled HiddenTraitSO
                System.Random rng = new System.Random(42);
                int moneyBeforeBm = shop.CurrentMoney;
                Assert.IsTrue(shop.TryBuyFromBlackMarket(wheelPart, out PartInstance bmWheel, discountOverride: null, rng: rng));
                Assert.IsNotNull(bmWheel);
                Assert.IsTrue(bmWheel.IsFromBlackMarket);
                Assert.IsNotNull(bmWheel.HiddenTrait, "Black Market part must roll a HiddenTraitSO.");
                Assert.IsFalse(bmWheel.IsTraitDiscovered, "Trait starts hidden until observed in Simulate Mode.");

                int paid = moneyBeforeBm - shop.CurrentMoney;
                int minExpected = ShopManager.CalculateDiscountedPrice(wheelPart.BasePrice, ShopManager.MaxBlackMarketDiscount);
                int maxExpected = ShopManager.CalculateDiscountedPrice(wheelPart.BasePrice, ShopManager.MinBlackMarketDiscount);
                Assert.GreaterOrEqual(paid, minExpected);
                Assert.LessOrEqual(paid, maxExpected);

                // Insufficient funds rejected cleanly
                shop.SetMoney(5);
                Assert.IsFalse(shop.TryBuyFromHardwareStore(motorPart, out _));
                Assert.AreEqual(2, inv.TotalOwnedCount);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void InventoryManager_BuildManager_UndoRedo_And_BlueprintTraitJsonRoundTrip()
        {
            PartCatalogSO partCatalog = AssetDatabase.LoadAssetAtPath<PartCatalogSO>("Assets/_Project/Data/PartCatalog_M1.asset");
            TraitCatalogSO traitCatalog = AssetDatabase.LoadAssetAtPath<TraitCatalogSO>("Assets/_Project/Data/TraitCatalog_M3.asset");
            PartDataSO motorPart = partCatalog.GetById("electric_motor");
            HiddenTraitSO overheatTrait = traitCatalog.GetByType(HiddenTraitType.Overheat);

            GameObject host = new GameObject("InvBuildHost");
            GameObject root = new GameObject("ContraptionRoot");

            try
            {
                SimulationManager sim = host.AddComponent<SimulationManager>();
                SurfaceSnapper snapper = host.AddComponent<SurfaceSnapper>();
                InventoryManager inv = host.AddComponent<InventoryManager>();
                inv.ConfigureReferences(partCatalog, traitCatalog, enforceInventory: true, seedStarter: false);

                BuildManager bm = host.AddComponent<BuildManager>();
                bm.ConfigureReferences(partCatalog, snapper, sim, null, root.transform, null, null, null, null, null, null);
                bm.SetInventoryProvider(inv);

                // Out-of-stock placement blocked
                Assert.IsFalse(bm.TryPlacePartDirectly(motorPart, Vector3.up, Quaternion.identity));

                // Add one Black Market motor with Overheat trait & equip it
                PartInstance bmMotor = inv.CreateAndAddPart(motorPart, overheatTrait, fromBlackMarket: true, pricePaid: 35);
                Assert.AreEqual(1, inv.GetAvailableCount("electric_motor"));
                Assert.IsTrue(inv.SelectSpecificInstance(bmMotor.InstanceId));

                // Place through BuildManager -> consumes stock and stamps hiddenTraitId
                Assert.IsTrue(bm.TryPlacePartDirectly(motorPart, new Vector3(0f, 1.5f, 0f), Quaternion.identity));
                Assert.AreEqual(0, inv.GetAvailableCount("electric_motor"));
                Assert.AreEqual(1, bm.PartCount);

                ContraptionPart spawned = bm.GetPartById(bmMotor.InstanceId);
                Assert.IsNotNull(spawned);
                Assert.AreEqual(overheatTrait.TraitId, spawned.HiddenTraitId);

                // Undo returns exact PartInstance to inventory; Redo re-places it with hiddenTraitId intact
                Assert.IsTrue(bm.Undo());
                Assert.AreEqual(1, inv.GetAvailableCount("electric_motor"));
                Assert.AreEqual(0, bm.PartCount);

                Assert.IsTrue(bm.Redo());
                Assert.AreEqual(0, inv.GetAvailableCount("electric_motor"));
                Assert.AreEqual(1, bm.PartCount);

                // Blueprint JSON round-trip preserves hiddenTraitId
                BlueprintData exported = bm.ExportCurrentBlueprint("TraitCheckBP");
                Assert.AreEqual(overheatTrait.TraitId, exported.parts[0].hiddenTraitId);

                BlueprintSerializer.SaveToFile(exported, "trait_bp_test", tempSaveDir);
                Assert.IsTrue(BlueprintSerializer.TryLoadFromFile("trait_bp_test", out BlueprintData loaded, tempSaveDir));
                Assert.AreEqual(overheatTrait.TraitId, loaded.parts[0].hiddenTraitId);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void DefectMonitor_Overheat_LooseBolt_Brittle_Misalignment_OverSpec_AllTrigger()
        {
            PartCatalogSO partCatalog = AssetDatabase.LoadAssetAtPath<PartCatalogSO>("Assets/_Project/Data/PartCatalog_M1.asset");
            TraitCatalogSO traitCatalog = AssetDatabase.LoadAssetAtPath<TraitCatalogSO>("Assets/_Project/Data/TraitCatalog_M3.asset");

            GameObject host = new GameObject("DefectSimHost");
            List<GameObject> spawnedObjs = new List<GameObject>();

            try
            {
                DefectMonitor monitor = host.AddComponent<DefectMonitor>();
                monitor.ConfigureReferences(traitCatalog, null, null, null, null, null);
                SimulationManager sim = host.AddComponent<SimulationManager>();
                sim.ConfigureDefectMonitor(monitor);

                // Spawn 6 parts covering all 5 traits + 1 anchor base
                ContraptionPart anchor = SpawnTestPart(spawnedObjs, "p_anchor", partCatalog.GetById("weight_block"), null, Vector3.zero);
                ContraptionPart overheatMotorPart = SpawnTestPart(spawnedObjs, "p_overheat", partCatalog.GetById("electric_motor"), "trait_overheat", new Vector3(1f, 0f, 0f));
                ContraptionPart looseBeamPart = SpawnTestPart(spawnedObjs, "p_loose", partCatalog.GetById("steel_beam"), "trait_loose_bolt", new Vector3(2f, 0f, 0f));
                ContraptionPart brittleBeamPart = SpawnTestPart(spawnedObjs, "p_brittle", partCatalog.GetById("steel_beam"), "trait_brittle", new Vector3(3f, 0f, 0f));
                ContraptionPart misalignWheelPart = SpawnTestPart(spawnedObjs, "p_wheel", partCatalog.GetById("small_wheel"), "trait_wheel_misalignment", new Vector3(4f, 0f, 0f));
                ContraptionPart overSpecMotorPart = SpawnTestPart(spawnedObjs, "p_overspec", partCatalog.GetById("electric_motor"), "trait_over_spec", new Vector3(5f, 0f, 0f));

                Dictionary<string, ContraptionPart> map = new Dictionary<string, ContraptionPart>
                {
                    ["p_anchor"] = anchor,
                    ["p_overheat"] = overheatMotorPart,
                    ["p_loose"] = looseBeamPart,
                    ["p_brittle"] = brittleBeamPart,
                    ["p_wheel"] = misalignWheelPart,
                    ["p_overspec"] = overSpecMotorPart
                };

                BlueprintData bp = new BlueprintData { blueprintId = "bp_defects", name = "DefectLab", version = 1 };
                foreach (ContraptionPart p in map.Values)
                {
                    bp.parts.Add(p.ToBlueprintPartData());
                }

                bp.connections.Add(new BlueprintConnectionData { connectionId = "c_loose", partAId = "p_loose", partBId = "p_anchor", jointType = JointTypeNames.Fixed });
                bp.connections.Add(new BlueprintConnectionData { connectionId = "c_brittle", partAId = "p_brittle", partBId = "p_anchor", jointType = JointTypeNames.Fixed });

                List<DefectCueTriggeredEvent> receivedCues = new List<DefectCueTriggeredEvent>();
                EventBus.Subscribe<DefectCueTriggeredEvent>(e => receivedCues.Add(e));

                Assert.IsTrue(sim.EnterSimulateMode(bp, map));
                Assert.AreEqual(5, monitor.TrackedPartCount);

                // 1. Verify Brittle reduced joint breakForce immediately by 70%
                DefectMonitor.TrackedDefectState brittleState = monitor.GetState("p_brittle");
                Assert.AreEqual(1, brittleState.AttachedJoints.Count);
                Assert.Less(brittleState.AttachedJoints[0].breakForce, brittleBeamPart.PartData.DefaultBreakForce * 0.45f);

                // Impact triggers sparks & snaps brittle joint
                monitor.ReportImpact(brittleBeamPart, 15f);
                Assert.Greater(brittleState.CueController.SparkBurstCount, 0);
                Assert.IsNull(brittleState.AttachedJoints[0], "Brittle joint should snap on heavy impact.");

                // 2. Verify OverSpec boosted MotorActuator performance multiplier (+45%)
                MotorActuator overSpecMotor = overSpecMotorPart.GetComponent<MotorActuator>();
                Assert.AreEqual(1.45f, overSpecMotor.PerformanceMultiplier, 0.01f);
                overSpecMotor.Activate(1f);

                // 3. Verify WheelMisalignment applied steer bias & drag
                WheelActuator wheel = misalignWheelPart.GetComponent<WheelActuator>();
                Assert.IsTrue(wheel.HasMisalignment);
                Assert.Greater(Mathf.Abs(wheel.MisalignmentSteerBias), 5f);
                Assert.Greater(wheel.CurrentBrakeTorque, 50f);
                wheel.Activate(1f);

                // 4. Drive Overheat motor at full load & vibrate LooseBolt part
                MotorActuator overheatMotor = overheatMotorPart.GetComponent<MotorActuator>();
                overheatMotor.Activate(1f);
                looseBeamPart.Rigidbody.angularVelocity = new Vector3(0f, 8f, 0f);

                DefectMonitor.TrackedDefectState looseState = monitor.GetState("p_loose");
                float initialLooseBreakForce = looseState.AttachedJoints[0].breakForce;

                for (int step = 0; step < 30; step++)
                {
                    monitor.StepMonitoring(0.1f);
                }

                DefectMonitor.TrackedDefectState overheatState = monitor.GetState("p_overheat");
                Assert.IsTrue(overheatState.IsOverheatedStall, "Overheat motor must enter thermal stall.");
                Assert.IsTrue(overheatMotor.IsThermallyStalled);
                Assert.IsTrue(overheatState.CueController.IsSmokeActive);

                Assert.Greater(looseState.CueController.RattleCueCount, 0);
                Assert.IsTrue(looseState.BoltsSheared || looseState.AttachedJoints[0].breakForce < initialLooseBreakForce * 0.5f);
                Assert.GreaterOrEqual(receivedCues.Count, 4, "Multiple distinct defect cues should have been published.");

                Assert.IsTrue(sim.ExitSimulateMode(_ => { }));
                Assert.IsFalse(monitor.IsMonitoring);
            }
            finally
            {
                for (int i = 0; i < spawnedObjs.Count; i++)
                {
                    if (spawnedObjs[i] != null) UnityEngine.Object.DestroyImmediate(spawnedObjs[i]);
                }
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        private static ContraptionPart SpawnTestPart(
            List<GameObject> tracker,
            string instanceId,
            PartDataSO data,
            string traitId,
            Vector3 position)
        {
            GameObject go = UnityEngine.Object.Instantiate(data.Prefab, position, Quaternion.identity);
            tracker.Add(go);
            ContraptionPart cp = go.GetComponent<ContraptionPart>();
            cp.Initialize(instanceId, data, traitId);
            cp.SetBuildModeState();
            return cp;
        }
    }
}

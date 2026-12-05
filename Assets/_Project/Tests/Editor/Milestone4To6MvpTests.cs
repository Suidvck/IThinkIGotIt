using System.Collections.Generic;
using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay;
using ITGI.Gameplay.Contracts;
using ITGI.Gameplay.Economy;
using ITGI.Gameplay.World;
using ITGI.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ITGI.Tests.Editor
{
    public class Milestone4To6MvpTests
    {
        [SetUp]
        public void SetUp() => EventBus.ClearAll();

        [TearDown]
        public void TearDown() => EventBus.ClearAll();

        [Test]
        public void ContractCatalog_And_TownGreyboxScene_AreCompleteAndClean()
        {
            ContractCatalogSO catalog = AssetDatabase.LoadAssetAtPath<ContractCatalogSO>("Assets/_Project/Data/ContractCatalog_M5.asset");
            Assert.IsNotNull(catalog, "ContractCatalog_M5.asset must exist.");
            Assert.GreaterOrEqual(catalog.Count, 6, "Expected 6 starter contracts.");

            bool hasGoal = false, hasSpec = false, hasSituation = false;
            for (int i = 0; i < catalog.Count; i++)
            {
                ContractSO c = catalog.GetAt(i);
                Assert.IsNotNull(c);
                if (c.Archetype == ContractArchetype.GoalBased) hasGoal = true;
                if (c.Archetype == ContractArchetype.SpecificationBased) hasSpec = true;
                if (c.Archetype == ContractArchetype.SituationBased) hasSituation = true;
            }
            Assert.IsTrue(hasGoal && hasSpec && hasSituation, "Catalog must cover Goal, Spec, and Situation contracts.");

            Scene townScene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Town_Greybox_MVP.unity", OpenSceneMode.Single);
            Assert.IsTrue(townScene.IsValid());

            GameObject ground = GameObject.Find("TownGround_1000x1000");
            Assert.IsNotNull(ground, "1x1km town ground must exist.");
            Assert.GreaterOrEqual(ground.transform.localScale.x, 999f);
            Assert.GreaterOrEqual(ground.transform.localScale.z, 999f);

            DeliveryZone[] deliveryZones = Object.FindObjectsByType<DeliveryZone>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(deliveryZones.Length, 4, "Expected at least 4 Delivery Zones in Town_Greybox_MVP.");

            RoadHazardMarker[] hazards = Object.FindObjectsByType<RoadHazardMarker>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(hazards.Length, 4, "Expected SpeedBumps, NarrowBridge, SteepHill, and Hairpin hazards.");

            Assert.IsNotNull(Object.FindFirstObjectByType<EconomyManager>());
            Assert.IsNotNull(Object.FindFirstObjectByType<HeatManager>());
            Assert.IsNotNull(Object.FindFirstObjectByType<DisputeManager>());
            Assert.IsNotNull(Object.FindFirstObjectByType<ContractManager>());
            Assert.IsNotNull(Object.FindFirstObjectByType<ContractBoardUI>());
            Assert.IsNotNull(Object.FindFirstObjectByType<ContractResultUI>());
            Assert.IsNotNull(Object.FindFirstObjectByType<DisputeModalUI>());

            WorkshopHUD hud = Object.FindFirstObjectByType<WorkshopHUD>();
            Assert.IsNotNull(hud);
            Assert.IsFalse(hud.IsHelpPanelOpen, "Controls Help panel must be hidden by default for clean UX.");
        }

        [Test]
        public void ContractEvaluator_GoalSpecSituation_EvaluatesPassPartialAndFail()
        {
            ContractCatalogSO catalog = AssetDatabase.LoadAssetAtPath<ContractCatalogSO>("Assets/_Project/Data/ContractCatalog_M5.asset");
            ContractSO goalContract = catalog.GetById("contract_01_dock_run");
            ContractSO specContract = catalog.GetById("contract_02_four_wheeler");
            ContractSO situationContract = catalog.GetById("contract_05_dummy_lift");

            // 1. Goal-Based Pass & Fail
            ContractTelemetry t = new ContractTelemetry();
            ContractEvaluationResult failGoal = ContractEvaluator.Evaluate(goalContract, t);
            Assert.AreEqual(ContractOutcome.Fail, failGoal.Outcome);

            t.RecordZonePresence("Zone_DockA", 0.5f, 1.0f, true);
            ContractEvaluationResult passGoal = ContractEvaluator.Evaluate(goalContract, t);
            Assert.AreEqual(ContractOutcome.Pass, passGoal.Outcome);
            Assert.AreEqual(goalContract.RewardMoney, passGoal.CalculatedPayout);

            // 2. Spec-Based: Pass vs PartialPass (4 wheels + zone met, optional speed missed)
            ContractTelemetry tSpec = new ContractTelemetry();
            tSpec.RecordZonePresence("Zone_DockA", 0.5f, 1.0f, true);
            tSpec.SetPartCount(PartCategory.Wheel, 4);
            tSpec.RecordKinematics(3.0f, 1.2f);
            ContractEvaluationResult partialSpec = ContractEvaluator.Evaluate(specContract, tSpec);
            Assert.AreEqual(ContractOutcome.PartialPass, partialSpec.Outcome);

            tSpec.RecordKinematics(8.5f, 1.5f);
            ContractEvaluationResult passSpec = ContractEvaluator.Evaluate(specContract, tSpec);
            Assert.AreEqual(ContractOutcome.Pass, passSpec.Outcome);

            // 3. Situation-Based (Crane Lift >= 2.5m, G <= 4.5G, Hold 3s)
            ContractTelemetry tSit = new ContractTelemetry();
            tSit.RecordZonePresence("Zone_CraneLiftPad", 3.1f, 3.2f, true);
            tSit.RecordKinematics(1.0f, 2.1f);
            ContractEvaluationResult passSit = ContractEvaluator.Evaluate(situationContract, tSit);
            Assert.AreEqual(ContractOutcome.Pass, passSit.Outcome);

            tSit.RecordKinematics(1.0f, 6.2f); // Spike exceeds 4.5G -> Fail
            ContractEvaluationResult failSit = ContractEvaluator.Evaluate(situationContract, tSit);
            Assert.AreEqual(ContractOutcome.PartialPass, failSit.Outcome); // Goal + 2/4 passed -> triggers Dispute
        }

        [Test]
        public void EconomyManager_WeeklyRentDebt_And_HeatManager_Scaling()
        {
            GameObject host = new GameObject("EconomyHeatTest");
            try
            {
                EconomyManager econ = host.AddComponent<EconomyManager>();
                econ.Configure(initialMoney: 200, initialReputation: 50, weeklyRent: 250);

                HeatManager heat = host.AddComponent<HeatManager>();
                heat.Configure(null, null, initialHeat: 0);

                // Advance 6 days (Day 1 -> 7): no rent yet
                for (int d = 0; d < 6; d++)
                {
                    Assert.IsFalse(econ.AdvanceDay());
                }
                Assert.AreEqual(7, econ.CurrentDay);
                Assert.AreEqual(200, econ.CurrentMoney);

                // Next day triggers Weekly Rent ($250): drains $200 cash and creates $50 debt
                Assert.IsTrue(econ.AdvanceDay());
                Assert.AreEqual(0, econ.CurrentMoney);
                Assert.AreEqual(50, econ.CurrentDebt);

                // Earn cash and pay off debt
                econ.AddMoney(300);
                Assert.IsTrue(econ.TryPayDebt(50));
                Assert.AreEqual(0, econ.CurrentDebt);
                Assert.AreEqual(250, econ.CurrentMoney);

                // Heat 0 -> 3 clamping & pricing surcharges
                Assert.AreEqual(1.0f, heat.GetHardwarePriceMultiplier(), 0.001f);
                heat.AddHeat(2, "Test");
                Assert.AreEqual(2, heat.CurrentHeat);
                Assert.AreEqual(1.30f, heat.GetHardwarePriceMultiplier(), 0.001f);
                Assert.AreEqual(100, heat.GetTowFee(50));

                heat.AddHeat(5, "Clamp check");
                Assert.AreEqual(3, heat.CurrentHeat);
                Assert.IsTrue(heat.IsMaxHeat);

                Assert.IsTrue(heat.TryPayBailToReduceHeat(econ));
                Assert.AreEqual(2, heat.CurrentHeat);
                Assert.AreEqual(100, econ.CurrentMoney);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void DisputeManager_AllThreeChoices_UpdateMoneyHeatAndReputation()
        {
            ContractCatalogSO catalog = AssetDatabase.LoadAssetAtPath<ContractCatalogSO>("Assets/_Project/Data/ContractCatalog_M5.asset");
            ContractSO contract = catalog.GetById("contract_01_dock_run");

            GameObject host = new GameObject("DisputeTest");
            try
            {
                EconomyManager econ = host.AddComponent<EconomyManager>();
                econ.Configure(initialMoney: 400, initialReputation: 60, weeklyRent: 250);
                HeatManager heat = host.AddComponent<HeatManager>();
                heat.Configure(null, null, initialHeat: 0);
                DisputeManager dispute = host.AddComponent<DisputeManager>();
                dispute.ConfigureReferences(econ, heat);

                ContractEvaluationResult failEval = new ContractEvaluationResult
                {
                    Contract = contract,
                    Outcome = ContractOutcome.Fail,
                    CalculatedFine = contract.FineAmount
                };

                // Choice 1: Pay Fine
                dispute.OpenDispute(contract, failEval);
                Assert.IsTrue(dispute.HasPendingDispute);
                Assert.IsTrue(dispute.ResolveDispute(DisputeChoice.PayFine));
                Assert.AreEqual(400 - contract.FineAmount, econ.CurrentMoney);
                Assert.AreEqual(0, heat.CurrentHeat);
                Assert.AreEqual(55, econ.CurrentReputation);

                // Choice 2: Refuse & Flee (+1 Heat)
                int moneyBeforeFlee = econ.CurrentMoney;
                dispute.OpenDispute(contract, failEval);
                Assert.IsTrue(dispute.ResolveDispute(DisputeChoice.RefuseAndFlee));
                Assert.AreEqual(moneyBeforeFlee, econ.CurrentMoney);
                Assert.AreEqual(1, heat.CurrentHeat);
                Assert.AreEqual(43, econ.CurrentReputation);

                // Choice 3: Hire Gang (+2 Heat, net partial reward minus gang cut)
                int moneyBeforeGang = econ.CurrentMoney;
                dispute.OpenDispute(contract, failEval);
                int expectedNet = dispute.PendingPartialReward - dispute.PendingGangCut;
                Assert.IsTrue(dispute.ResolveDispute(DisputeChoice.HireGang));
                Assert.AreEqual(moneyBeforeGang + expectedNet, econ.CurrentMoney);
                Assert.AreEqual(3, heat.CurrentHeat);
                Assert.AreEqual(25, econ.CurrentReputation);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void PainterlyTheme_ShadersMaterialsSkyboxAndStorybookHud_AreConfigured()
        {
            Shader painterly = Shader.Find("Custom/ITGI/PainterlyWatercolor");
            Shader skybox = Shader.Find("Custom/ITGI/StorybookSkybox");
            Shader ghost = Shader.Find("Custom/ITGI/PainterlyGhost");

            Assert.IsNotNull(painterly, "Custom/ITGI/PainterlyWatercolor shader must exist and compile.");
            Assert.IsNotNull(skybox, "Custom/ITGI/StorybookSkybox shader must exist and compile.");
            Assert.IsNotNull(ghost, "Custom/ITGI/PainterlyGhost shader must exist and compile.");
            Assert.IsFalse(ShaderUtil.ShaderHasError(painterly), "PainterlyWatercolor shader must have 0 compile errors.");
            Assert.IsFalse(ShaderUtil.ShaderHasError(skybox), "StorybookSkybox shader must have 0 compile errors.");
            Assert.IsFalse(ShaderUtil.ShaderHasError(ghost), "PainterlyGhost shader must have 0 compile errors.");

            Material woodMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_WoodPlank.mat");
            Material floorMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_WorkshopFloor.mat");
            Material grassMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_TownGrass.mat");
            Material skyMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_StorybookSkybox.mat");

            Assert.IsNotNull(woodMat);
            Assert.AreEqual("Custom/ITGI/PainterlyWatercolor", woodMat.shader.name);
            Assert.IsNotNull(woodMat.GetTexture("_BaseMap"), "Mat_WoodPlank must have watercolor albedo texture assigned.");
            Assert.IsNotNull(woodMat.GetTexture("_PaperGrainMap"), "Mat_WoodPlank must have paper grain overlay assigned.");

            Assert.IsNotNull(floorMat);
            Assert.AreEqual("Custom/ITGI/PainterlyWatercolor", floorMat.shader.name);
            Assert.IsNotNull(grassMat);
            Assert.AreEqual("Custom/ITGI/PainterlyWatercolor", grassMat.shader.name);
            Assert.IsNotNull(skyMat);
            Assert.AreEqual("Custom/ITGI/StorybookSkybox", skyMat.shader.name);

            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Town_Greybox_MVP.unity", OpenSceneMode.Single);
            Assert.IsNotNull(RenderSettings.skybox, "Town scene must assign Storybook Skybox.");
            Assert.AreEqual("Custom/ITGI/StorybookSkybox", RenderSettings.skybox.shader.name);

            GameObject invBtn = GameObject.Find("InventoryBtn");
            Assert.IsNotNull(invBtn, "InventoryBtn must exist on HUD.");
            RectTransform invRt = invBtn.GetComponent<RectTransform>();
            Assert.IsNotNull(invRt);
            Assert.LessOrEqual(invRt.anchoredPosition.x, -100f, "InventoryBtn must be shifted left of the screen corner.");
            Assert.GreaterOrEqual(invRt.anchoredPosition.y, 80f, "InventoryBtn must be shifted above the bottom-right corner/watermark.");
        }
    }
}

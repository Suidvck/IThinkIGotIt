using System;
using System.Collections.Generic;
using System.IO;
using ITGI.BuildSystem;
using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay;
using ITGI.Simulation;
using ITGI.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ITGI.Tests.Editor
{
    public class Milestone1CoreAndPhysicsTests
    {
        private string tempSaveDir;

        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();
            tempSaveDir = Path.Combine(Path.GetTempPath(), "ITGI_Tests_" + Guid.NewGuid().ToString("N"));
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
        public void EventBus_SubscribePublishUnsubscribe_WorksCleanly()
        {
            int receivedCount = 0;
            WorkshopMode lastMode = WorkshopMode.Build;

            void Handler(ModeChangedEvent evt)
            {
                receivedCount++;
                lastMode = evt.CurrentMode;
            }

            EventBus.Subscribe<ModeChangedEvent>(Handler);
            EventBus.Publish(new ModeChangedEvent(WorkshopMode.Build, WorkshopMode.Simulate));

            Assert.AreEqual(1, receivedCount);
            Assert.AreEqual(WorkshopMode.Simulate, lastMode);

            EventBus.Unsubscribe<ModeChangedEvent>(Handler);
            EventBus.Publish(new ModeChangedEvent(WorkshopMode.Simulate, WorkshopMode.Build));
            Assert.AreEqual(1, receivedCount);
        }

        [Test]
        public void SaveSystem_And_BlueprintSerializer_RoundTripSchema()
        {
            BlueprintData original = new BlueprintData
            {
                blueprintId = "bp_001",
                name = "Mad Hauler Mk1",
                version = 1
            };

            BlueprintPartData partA = new BlueprintPartData { instanceId = "p_101", partDataId = "steel_beam", hiddenTraitId = null };
            partA.SetPosition(new Vector3(0f, 1.2f, 0f));
            partA.SetRotation(Quaternion.identity);

            BlueprintPartData partB = new BlueprintPartData { instanceId = "p_102", partDataId = "weight_block", hiddenTraitId = null };
            partB.SetPosition(new Vector3(1.0f, 1.2f, 0f));
            partB.SetRotation(Quaternion.Euler(0f, 90f, 0f));

            original.parts.Add(partA);
            original.parts.Add(partB);

            BlueprintConnectionData conn = new BlueprintConnectionData
            {
                connectionId = "c_201",
                partAId = "p_101",
                partBId = "p_102",
                jointType = JointTypeNames.Fixed
            };
            conn.SetAnchorA(new Vector3(0.5f, 0f, 0f));
            conn.SetAnchorB(new Vector3(-0.5f, 0f, 0f));
            conn.SetAxis(Vector3.up);
            original.connections.Add(conn);

            Assert.IsTrue(BlueprintSerializer.Validate(original, out string validationError), validationError);

            string savedPath = BlueprintSerializer.SaveToFile(original, "mad_hauler_test", tempSaveDir);
            Assert.IsTrue(File.Exists(savedPath));

            bool loadedOk = BlueprintSerializer.TryLoadFromFile("mad_hauler_test", out BlueprintData loaded, tempSaveDir);
            Assert.IsTrue(loadedOk);
            Assert.IsNotNull(loaded);
            Assert.AreEqual("bp_001", loaded.blueprintId);
            Assert.AreEqual("Mad Hauler Mk1", loaded.name);
            Assert.AreEqual(2, loaded.parts.Count);
            Assert.AreEqual(1, loaded.connections.Count);
            Assert.AreEqual(JointTypeNames.Fixed, loaded.connections[0].jointType);
            Assert.AreEqual(1.2f, loaded.parts[0].GetPosition().y, 0.001f);
            Assert.IsNull(loaded.parts[0].hiddenTraitId);
        }

        [Test]
        public void UndoRedoManager_ExecuteUndoRedoAndBranchClear_Works()
        {
            UndoRedoManager mgr = new UndoRedoManager();
            int counter = 0;

            IBuildCommand cmd1 = new ActionBuildCommand("Inc 1", () => counter += 1, () => counter -= 1);
            IBuildCommand cmd2 = new ActionBuildCommand("Inc 10", () => counter += 10, () => counter -= 10);

            mgr.ExecuteCommand(cmd1);
            mgr.ExecuteCommand(cmd2);
            Assert.AreEqual(11, counter);
            Assert.IsTrue(mgr.CanUndo);
            Assert.IsFalse(mgr.CanRedo);

            Assert.IsTrue(mgr.Undo());
            Assert.AreEqual(1, counter);
            Assert.IsTrue(mgr.CanRedo);

            Assert.IsTrue(mgr.Redo());
            Assert.AreEqual(11, counter);
            Assert.IsFalse(mgr.CanRedo);

            Assert.IsTrue(mgr.Undo());
            mgr.ExecuteCommand(new ActionBuildCommand("Inc 5", () => counter += 5, () => counter -= 5));
            Assert.AreEqual(6, counter);
            Assert.IsFalse(mgr.CanRedo);
        }

        [Test]
        public void PhysicsStabilityHelper_EnforcesSolverIterationsAndMassRatioClamp()
        {
            PhysicsStabilityHelper.ApplyGlobalSolverSettings();
            Assert.AreEqual(12, Physics.defaultSolverIterations);
            Assert.AreEqual(4, Physics.defaultSolverVelocityIterations);

            // 80 kg Weight Block vs 4 kg Wood Plank = 20:1 -> must clamp to <= 10:1
            PhysicsStabilityHelper.CalculateClampedMassScales(80f, 4f, 10f, out float ms1, out float cms1);
            float effective1 = PhysicsStabilityHelper.GetEffectiveMassRatio(80f, 4f, ms1, cms1);
            Assert.LessOrEqual(effective1, 10.001f);

            // 1 kg vs 100 kg = 1:100 -> must clamp to <= 10:1
            PhysicsStabilityHelper.CalculateClampedMassScales(1f, 100f, 10f, out float ms2, out float cms2);
            float effective2 = PhysicsStabilityHelper.GetEffectiveMassRatio(1f, 100f, ms2, cms2);
            Assert.LessOrEqual(effective2, 10.001f);

            // 15 kg vs 12 kg = 1.25:1 -> scales stay 1.0
            PhysicsStabilityHelper.CalculateClampedMassScales(15f, 12f, 10f, out float ms3, out float cms3);
            Assert.AreEqual(1f, ms3, 0.0001f);
            Assert.AreEqual(1f, cms3, 0.0001f);
        }

        [Test]
        public void SurfaceSnapper_ComputeAlignedPose_OffsetsAlongNormalAndRotates()
        {
            Vector3 hitPoint = new Vector3(1f, 0f, 2f);
            Vector3 normal = Vector3.up;
            Vector3 size = new Vector3(0.4f, 0.5f, 2.0f);

            SurfaceSnapper.ComputeAlignedPose(hitPoint, normal, 90f, size, out Vector3 pos, out Quaternion rot);
            Assert.AreEqual(0.25f, pos.y, 0.001f);
            Assert.AreEqual(1f, pos.x, 0.001f);
            Assert.AreEqual(2f, pos.z, 0.001f);
            Assert.Greater(Vector3.Dot(rot * Vector3.up, Vector3.up), 0.999f);
            Assert.Greater(Vector3.Dot(rot * Vector3.forward, Vector3.right), 0.999f);
        }

        [Test]
        public void JointFactory_And_SimulationManager_BuildToSimulateAndRestore()
        {
            GameObject simGo = new GameObject("SimMgrTest");
            GameObject goA = new GameObject("PartA");
            GameObject goB = new GameObject("PartB");

            try
            {
                SimulationManager simMgr = simGo.AddComponent<SimulationManager>();
                PartDataSO heavyData = ScriptableObject.CreateInstance<PartDataSO>();
                heavyData.ConfigureRuntime("weight_block", "Weight Block", PartCategory.Structural, null, null, Vector3.one, 80f, 40, 25000f, 20000f);
                PartDataSO lightData = ScriptableObject.CreateInstance<PartDataSO>();
                lightData.ConfigureRuntime("wood_plank", "Wood Plank", PartCategory.Structural, null, null, Vector3.one, 4f, 10, 5500f, 4000f);

                goA.transform.position = new Vector3(0f, 1f, 0f);
                goB.transform.position = new Vector3(1f, 1f, 0f);
                ContraptionPart partA = goA.AddComponent<ContraptionPart>();
                ContraptionPart partB = goB.AddComponent<ContraptionPart>();
                partA.Initialize("p_001", heavyData);
                partB.Initialize("p_002", lightData);
                partA.SetBuildModeState();
                partB.SetBuildModeState();

                BlueprintData bp = new BlueprintData { blueprintId = "bp_sim", name = "SimTest", version = 1 };
                bp.parts.Add(partA.ToBlueprintPartData());
                bp.parts.Add(partB.ToBlueprintPartData());

                BlueprintConnectionData conn = new BlueprintConnectionData
                {
                    connectionId = "c_001",
                    partAId = "p_001",
                    partBId = "p_002",
                    jointType = JointTypeNames.Fixed
                };
                conn.SetAnchorA(new Vector3(0.5f, 0f, 0f));
                conn.SetAnchorB(new Vector3(-0.5f, 0f, 0f));
                bp.connections.Add(conn);

                Dictionary<string, ContraptionPart> map = new Dictionary<string, ContraptionPart>
                {
                    ["p_001"] = partA,
                    ["p_002"] = partB
                };

                Assert.IsTrue(simMgr.EnterSimulateMode(bp, map));
                Assert.AreEqual(WorkshopMode.Simulate, simMgr.CurrentMode);
                Assert.AreEqual(1, simMgr.ActiveJoints.Count);
                Assert.IsFalse(partA.Rigidbody.isKinematic);
                Assert.IsFalse(partB.Rigidbody.isKinematic);
                Assert.AreEqual(GameLayers.Contraption, goA.layer);

                FixedJoint fixedJoint = simMgr.ActiveJoints[0] as FixedJoint;
                Assert.IsNotNull(fixedJoint);
                Assert.AreEqual(5500f, fixedJoint.breakForce, 0.1f);
                Assert.IsFalse(fixedJoint.enablePreprocessing);
                Assert.IsFalse(fixedJoint.enableCollision);

                float effectiveRatio = PhysicsStabilityHelper.GetEffectiveMassRatio(
                    partA.Rigidbody.mass,
                    partB.Rigidbody.mass,
                    fixedJoint.massScale,
                    fixedJoint.connectedMassScale);
                Assert.LessOrEqual(effectiveRatio, 10.001f);

                BlueprintData restored = null;
                Assert.IsTrue(simMgr.ExitSimulateMode(data => restored = data));
                Assert.AreEqual(WorkshopMode.Build, simMgr.CurrentMode);
                Assert.IsNotNull(restored);
                Assert.AreEqual(2, restored.parts.Count);
                Assert.AreEqual(1, restored.connections.Count);
                Assert.IsTrue(partA.Rigidbody.isKinematic);

                UnityEngine.Object.DestroyImmediate(heavyData);
                UnityEngine.Object.DestroyImmediate(lightData);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(simGo);
                UnityEngine.Object.DestroyImmediate(goA);
                UnityEngine.Object.DestroyImmediate(goB);
            }
        }

        [Test]
        public void Milestone1Assets_CatalogPartsAndWorkshopScene_ExistAndAreValid()
        {
            PartCatalogSO catalog = AssetDatabase.LoadAssetAtPath<PartCatalogSO>("Assets/_Project/Data/PartCatalog_M1.asset");
            Assert.IsNotNull(catalog, "PartCatalog_M1.asset must exist.");
            Assert.GreaterOrEqual(catalog.Count, 5, "Catalog must include all 5 Structural parts.");
            Assert.AreEqual(5, catalog.GetByCategory(PartCategory.Structural).Count, "Must have 5 Structural parts.");

            string[] requiredIds = { "steel_beam", "wood_plank", "metal_plate", "weight_block", "rubber_bumper" };
            for (int i = 0; i < requiredIds.Length; i++)
            {
                PartDataSO part = catalog.GetById(requiredIds[i]);
                Assert.IsNotNull(part, $"Missing PartDataSO for {requiredIds[i]}");
                Assert.AreEqual(PartCategory.Structural, part.Category);
                Assert.IsNotNull(part.Prefab, $"Missing prefab on {requiredIds[i]}");
                Assert.IsNotNull(part.Icon, $"Missing icon sprite on {requiredIds[i]}");
            }

            SceneAsset workshopScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/_Project/Scenes/Workshop_Test.unity");
            Assert.IsNotNull(workshopScene, "Workshop_Test.unity scene must exist.");

            Scene opened = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Workshop_Test.unity", OpenSceneMode.Single);
            Assert.IsTrue(opened.IsValid());

            BuildManager bm = UnityEngine.Object.FindFirstObjectByType<BuildManager>();
            SimulationManager sm = UnityEngine.Object.FindFirstObjectByType<SimulationManager>();
            SurfaceSnapper snapper = UnityEngine.Object.FindFirstObjectByType<SurfaceSnapper>();
            WorkshopController wc = UnityEngine.Object.FindFirstObjectByType<WorkshopController>();
            PlayerFPSController fps = UnityEngine.Object.FindFirstObjectByType<PlayerFPSController>();
            WorkshopHUD hud = UnityEngine.Object.FindFirstObjectByType<WorkshopHUD>();

            Assert.IsNotNull(bm, "BuildManager missing in Workshop_Test");
            Assert.IsNotNull(sm, "SimulationManager missing in Workshop_Test");
            Assert.IsNotNull(snapper, "SurfaceSnapper missing in Workshop_Test");
            Assert.IsNotNull(wc, "WorkshopController missing in Workshop_Test");
            Assert.IsNotNull(fps, "PlayerFPSController missing in Workshop_Test");
            Assert.IsNotNull(hud, "WorkshopHUD missing in Workshop_Test");
            Assert.IsNotNull(bm.PartCatalog, "BuildManager.PartCatalog is null");
            Assert.GreaterOrEqual(bm.PartCatalog.Count, 5);
            Assert.IsNotNull(fps.CameraPivot, "PlayerFPSController.CameraPivot is null");
        }

        private sealed class ActionBuildCommand : IBuildCommand
        {
            private readonly Action executeAction;
            private readonly Action undoAction;
            public string Description { get; }

            public ActionBuildCommand(string description, Action execute, Action undo)
            {
                Description = description;
                executeAction = execute;
                undoAction = undo;
            }

            public void Execute() => executeAction?.Invoke();
            public void Undo() => undoAction?.Invoke();
        }
    }
}

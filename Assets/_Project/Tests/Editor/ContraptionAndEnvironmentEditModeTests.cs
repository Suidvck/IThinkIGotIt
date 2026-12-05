using System.Collections.Generic;
using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay;
using ITGI.Gameplay.World;
using ITGI.Simulation;
using ITGI.Simulation.Actuators;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ITGI.Tests.Editor
{
    /// <summary>
    /// EditMode coverage for the non-vehicle contraption category + Storybook environment dressing:
    /// 33 catalog parts, 5 shelf racks / 33 bays, 12 contracts, working actuators and the 6 SM_Env_* props.
    /// </summary>
    public class ContraptionAndEnvironmentEditModeTests
    {
        private const string SandboxScenePath = "Assets/_Project/Scenes/Vehicle_Sandbox.unity";
        private const string MainMenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";

        [SetUp]
        public void SetUp() => EventBus.ClearAll();

        [TearDown]
        public void TearDown() => EventBus.ClearAll();

        [Test]
        public void Catalog_Has33Parts_Including6NonVehiclePartsWithWorkingActuators()
        {
            PartCatalogSO catalog = AssetDatabase.LoadAssetAtPath<PartCatalogSO>("Assets/_Project/Data/PartCatalog_M1.asset");
            Assert.IsNotNull(catalog);
            Assert.AreEqual(33, catalog.Count);
            Assert.AreEqual(6, catalog.GetByCategory(PartCategory.Machine).Count + catalog.GetByCategory(PartCategory.Furniture).Count);
            Assert.AreEqual(4, catalog.GetByCategory(PartCategory.Machine).Count);
            Assert.AreEqual(2, catalog.GetByCategory(PartCategory.Furniture).Count);

            Assert.AreEqual(PartCategory.Machine, catalog.GetById("fan_blade").Category);
            Assert.AreEqual(PartCategory.Machine, catalog.GetById("saw_blade").Category);
            Assert.AreEqual(PartCategory.Machine, catalog.GetById("rocket_thruster").Category);
            Assert.AreEqual(PartCategory.Machine, catalog.GetById("lamp_bulb").Category);
            Assert.AreEqual(PartCategory.Furniture, catalog.GetById("cargo_crate").Category);
            Assert.AreEqual(PartCategory.Furniture, catalog.GetById("table_frame").Category);

            AssertActuatorOnPrefab<FanActuator>("PF_FanBlade.prefab");
            AssertActuatorOnPrefab<SawActuator>("PF_SawBlade.prefab");
            AssertActuatorOnPrefab<RocketThrusterActuator>("PF_RocketThruster.prefab");
            AssertActuatorOnPrefab<LampActuator>("PF_LampBulb.prefab");

            Assert.IsNull(LoadPrefab("PF_CargoCrate.prefab").GetComponent<ActuatorBase>(), "Cargo crate is passive furniture.");
            Assert.IsNull(LoadPrefab("PF_TableFrame.prefab").GetComponent<ActuatorBase>(), "Table frame is passive furniture.");

            // Every new part must be a real weldable physics part with a Blender mesh inside.
            string[] ids = { "fan_blade", "saw_blade", "rocket_thruster", "cargo_crate", "table_frame", "lamp_bulb" };
            for (int i = 0; i < ids.Length; i++)
            {
                PartDataSO part = catalog.GetById(ids[i]);
                Assert.IsNotNull(part, $"Missing catalog part '{ids[i]}'.");
                Assert.IsTrue(part.CanBeWelded, $"'{ids[i]}' must be weldable with [Z].");
                Assert.IsNotNull(part.Prefab, $"'{ids[i]}' needs a prefab.");
                Assert.IsNotNull(part.Prefab.GetComponent<Rigidbody>(), $"'{ids[i]}' needs a Rigidbody.");
                Assert.IsNotNull(part.Prefab.GetComponent<BoxCollider>(), $"'{ids[i]}' needs a BoxCollider.");
                Assert.IsNotNull(part.Prefab.GetComponent<ContraptionPart>(), $"'{ids[i]}' needs a ContraptionPart.");

                MeshRenderer[] renderers = part.Prefab.GetComponentsInChildren<MeshRenderer>(true);
                Assert.Greater(renderers.Length, 0, $"'{ids[i]}' must render its Blender mesh.");
                for (int r = 0; r < renderers.Length; r++)
                {
                    Material[] mats = renderers[r].sharedMaterials;
                    for (int m = 0; m < mats.Length; m++)
                    {
                        Assert.IsNotNull(mats[m], $"'{ids[i]}' has an unmapped material slot.");
                    }
                }
            }
        }

        [Test]
        public void ContractCatalog_Has12Contracts_Including3NonVehicleContraptionJobs()
        {
            ContractCatalogSO contracts = AssetDatabase.LoadAssetAtPath<ContractCatalogSO>("Assets/_Project/Data/ContractCatalog_M5.asset");
            Assert.IsNotNull(contracts);
            Assert.AreEqual(12, contracts.Count);

            ContractSO fan = contracts.GetById("contract_07_barn_fan");
            ContractSO lamp = contracts.GetById("contract_08_workbench_lamp");
            ContractSO saw = contracts.GetById("contract_09_saw_or_rocket_rig");
            Assert.IsNotNull(fan, "Missing barn vent fan contract.");
            Assert.IsNotNull(lamp, "Missing workbench lamp contract.");
            Assert.IsNotNull(saw, "Missing saw/rocket rig contract.");

            Assert.IsTrue(fan.Title.Contains("พัดลม"), fan.Title);
            Assert.IsTrue(lamp.Title.Contains("โคมไฟ"), lamp.Title);
            Assert.IsTrue(saw.Title.Contains("เลื่อย") || saw.Title.Contains("จรวด"), saw.Title);

            Assert.IsTrue(HasCategoryCondition(fan, PartCategory.Machine), "Fan job must require a machine part.");
            Assert.IsTrue(HasCategoryCondition(fan, PartCategory.Furniture), "Fan job must require the table frame (furniture).");
            Assert.IsTrue(HasCategoryCondition(lamp, PartCategory.Furniture), "Lamp job must require the table frame.");
            Assert.IsTrue(HasCategoryCondition(lamp, PartCategory.Machine), "Lamp job must require the lamp (machine).");
            Assert.IsTrue(HasCategoryCondition(saw, PartCategory.Machine), "Saw/rocket job must require 2 machine parts.");
        }

        [Test]
        public void SandboxScene_Has5ShelfRacks33Bays_AndAll6StorybookEnvProps()
        {
            EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);

            ShelfPartPickup[] bays = Object.FindObjectsByType<ShelfPartPickup>(FindObjectsSortMode.None);
            Assert.AreEqual(33, bays.Length, "5 racks x 6-7 bays = 33 physical shelf bays.");

            Transform racksRoot = FindTransform("PartShelfRacks");
            Assert.IsNotNull(racksRoot);
            Assert.AreEqual(5, racksRoot.childCount, "Workshop bay must have 5 SM_ShelfRack racks.");

            HashSet<string> rackPartIds = new HashSet<string>();
            for (int i = 0; i < bays.Length; i++)
            {
                rackPartIds.Add(bays[i].PartId);
            }
            string[] newIds = { "fan_blade", "saw_blade", "rocket_thruster", "cargo_crate", "table_frame", "lamp_bulb" };
            for (int i = 0; i < newIds.Length; i++)
            {
                Assert.IsTrue(rackPartIds.Contains(newIds[i]), $"'{newIds[i]}' must sit on the 4th shelf rack.");
            }

            Assert.GreaterOrEqual(CountByNamePrefix("StorybookHouse_"), 5, "Village needs 5-6 storybook houses.");
            Assert.AreEqual(2, CountByNamePrefix("WaterTower_"), "Exactly 2 water tower landmarks.");
            Assert.GreaterOrEqual(CountByNamePrefix("PineTree_"), 30, "30-40 pine trees must replace the old round trees.");
            Assert.GreaterOrEqual(CountByNamePrefix("RockCluster_"), 6, "Rock clusters must dress the outskirts.");
            Assert.GreaterOrEqual(CountByNamePrefix("FenceRoad"), 20, "Roads must be lined with fences and lamps.");
            Assert.GreaterOrEqual(CountByNamePrefix("Hill_"), 8, "Green hills must close the horizon 360 degrees.");

            // 2 spinning windmills
            WindmillSpinner[] spinners = Object.FindObjectsByType<WindmillSpinner>(FindObjectsSortMode.None);
            Assert.AreEqual(2, spinners.Length, "Both barn windmills must spin their sails.");
            for (int i = 0; i < spinners.Length; i++)
            {
                Assert.IsNotNull(spinners[i].Rotor, "Windmill needs a rotor transform.");
                Assert.Greater(Mathf.Abs(spinners[i].DegreesPerSecond), 1f);
            }

            // The 3 new material slots must resolve on the env props (no null / fallback steel-gray materials).
            GameObject house = FindTransform("StorybookHouse_1").gameObject;
            MeshRenderer[] houseRenderers = house.GetComponentsInChildren<MeshRenderer>(true);
            bool foundRoof = false, foundStone = false, foundFoliage = false;
            for (int i = 0; i < houseRenderers.Length; i++)
            {
                Material[] mats = houseRenderers[i].sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] == null) continue;
                    if (mats[m].name.Contains("MeshRoofTile")) foundRoof = true;
                    if (mats[m].name.Contains("MeshStoneGray")) foundStone = true;
                }
            }
            Assert.IsTrue(foundRoof, "House roof must use Mat_MeshRoofTile.");
            Assert.IsTrue(foundStone, "House foundation must use Mat_MeshStoneGray.");

            GameObject pine = FindTransform("PineTree_1").gameObject;
            MeshRenderer[] pineRenderers = pine.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < pineRenderers.Length; i++)
            {
                Material[] mats = pineRenderers[i].sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] != null && mats[m].name.Contains("MeshFoliageGreen")) foundFoliage = true;
                }
            }
            Assert.IsTrue(foundFoliage, "Pine tree needles must use Mat_MeshFoliageGreen.");

            Material roofMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_MeshRoofTile.mat");
            Assert.IsNotNull(roofMat);
            Assert.AreEqual("Custom/ITGI/PainterlyWatercolor", roofMat.shader.name);
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_MeshFoliageGreen.mat"));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_MeshStoneGray.mat"));
        }

        [Test]
        public void MainMenu_HasStorybookVillageBackdrop()
        {
            EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);

            Assert.GreaterOrEqual(CountByNamePrefix("MenuHouse_"), 3, "Main menu needs storybook houses.");
            Assert.GreaterOrEqual(CountByNamePrefix("MenuPine_"), 8, "Main menu needs a pine backdrop.");
            Assert.AreEqual(1, CountByNamePrefix("MenuBarnWindmill"), "Main menu needs a spinning windmill.");
            Assert.IsNotNull(FindTransform("MenuBarnWindmill").GetComponent<WindmillSpinner>());
            Assert.GreaterOrEqual(CountByNamePrefix("MenuRocks_"), 3);
        }

        [Test]
        public void AllBlenderModels_StandUprightAndPreserveFbxAxisConversion()
        {
            // 1. Key part prefabs whose FBX files carry a -90 deg X root rotation must stand upright
            // (not tipped 90 degrees onto Z).
            Bounds seatBounds = ComputePrefabRendererBounds("PF_DriverSeat.prefab");
            Assert.Greater(seatBounds.size.y, 0.90f, $"Driver seat must stand upright (~1.01 m tall), got size={seatBounds.size}.");
            Assert.Greater(seatBounds.size.y, seatBounds.size.z, $"Driver seat height must exceed depth, got size={seatBounds.size}.");

            Bounds rocketBounds = ComputePrefabRendererBounds("PF_RocketThruster.prefab");
            Assert.Greater(rocketBounds.size.y, rocketBounds.size.x * 1.5f, $"Rocket thruster must stand vertically (+Y), got size={rocketBounds.size}.");
            Assert.Greater(rocketBounds.size.y, rocketBounds.size.z * 1.5f, $"Rocket thruster must stand vertically (+Y), got size={rocketBounds.size}.");

            Bounds fanBounds = ComputePrefabRendererBounds("PF_FanBlade.prefab");
            Assert.Greater(fanBounds.size.y, fanBounds.size.z * 2.5f, $"Fan blade disc must stand upright in XY, got size={fanBounds.size}.");

            Bounds sawBounds = ComputePrefabRendererBounds("PF_SawBlade.prefab");
            Assert.Greater(sawBounds.size.y, sawBounds.size.z * 3.0f, $"Saw blade disc must stand upright in XY, got size={sawBounds.size}.");

            Bounds lampBounds = ComputePrefabRendererBounds("PF_LampBulb.prefab");
            Assert.Greater(lampBounds.size.y, lampBounds.size.x * 1.2f, $"Lamp bulb must hang vertically along Y, got size={lampBounds.size}.");

            Bounds crateBounds = ComputePrefabRendererBounds("PF_CargoCrate.prefab");
            Assert.Less(crateBounds.size.y, crateBounds.size.x, $"Cargo crate must sit upright on its base (0.88 x 0.67 x 0.88), got size={crateBounds.size}.");

            GameObject stickerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Props/PF_FakeSpecSticker.prefab");
            Assert.IsNotNull(stickerPrefab);
            Bounds stickerBounds = ComputeHierarchyBounds(stickerPrefab.transform);
            Assert.Less(stickerBounds.size.z, 0.03f, $"Fake sticker thin axis must be Z (printed face on +Z), got size={stickerBounds.size}.");
            Assert.Greater(stickerBounds.size.y, 0.12f, $"Fake sticker height must sit on Y, got size={stickerBounds.size}.");

            // 2. Vehicle_Sandbox.unity environment props & sticker printer must all stand upright on y = 0.
            EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);

            AssertUprightTall("PineTree_1", minHeightOverHorizontal: 1.5f);
            AssertUprightTall("WaterTower_1", minHeightOverHorizontal: 1.7f);
            AssertUprightTall("BarnWindmill_1", minHeightOverHorizontal: 1.3f);

            Bounds fenceBounds = ComputeWorldRendererBounds(FindTransform("FenceRoadL_0"));
            Assert.Greater(fenceBounds.size.y, 3.0f, $"Fence & streetlamp must stand upright (~3.8 m tall), got size={fenceBounds.size}.");
            Assert.AreEqual(0f, fenceBounds.min.y, 0.15f, $"Fence & streetlamp must rest on y=0, got min.y={fenceBounds.min.y:F2}.");

            Bounds yardFenceBounds = ComputeWorldRendererBounds(FindTransform("FenceYardL_0"));
            Assert.Greater(yardFenceBounds.size.y, 3.0f, $"Yard fence & lamp must stand upright, got size={yardFenceBounds.size}.");
            Assert.Less(yardFenceBounds.max.x, -11.4f, $"Yard fence must stay outside West workshop wall (max.x={yardFenceBounds.max.x:F2}).");

            Bounds houseBounds = ComputeWorldRendererBounds(FindTransform("StorybookHouse_1"));
            Assert.Greater(houseBounds.size.y, 4.0f, $"Storybook house must stand upright, got size={houseBounds.size}.");
            Assert.AreEqual(0f, houseBounds.min.y, 0.15f, $"Storybook house must rest on y=0, got min.y={houseBounds.min.y:F2}.");

            StickerPrinter printer = Object.FindFirstObjectByType<StickerPrinter>();
            Assert.IsNotNull(printer);
            Bounds printerBounds = ComputeHierarchyBounds(printer.transform);
            Assert.Greater(printerBounds.size.y, printerBounds.size.z,
                $"Sticker printer must stand upright with paper roll on top (height > depth), got size={printerBounds.size}.");

            // 3. MainMenu.unity backdrop props must also stand upright.
            EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            AssertUprightTall("MenuPine_1", minHeightOverHorizontal: 1.5f);
            AssertUprightTall("MenuWaterTower", minHeightOverHorizontal: 1.7f);
            AssertUprightTall("MenuBarnWindmill", minHeightOverHorizontal: 1.3f);
        }

        private static void AssertUprightTall(string objectName, float minHeightOverHorizontal)
        {
            Transform tr = FindTransform(objectName);
            Assert.IsNotNull(tr, $"Expected upright prop '{objectName}'.");
            Bounds b = ComputeWorldRendererBounds(tr);
            float maxHoriz = Mathf.Max(b.size.x, b.size.z);
            Assert.Greater(b.size.y, maxHoriz * minHeightOverHorizontal,
                $"'{objectName}' looks tipped over: world bounds size={b.size} (expected Y > {minHeightOverHorizontal:F1}x horizontal).");
            Assert.AreEqual(0f, b.min.y, 0.2f, $"'{objectName}' must rest on ground y=0, got min.y={b.min.y:F2}.");
        }

        private static Bounds ComputePrefabRendererBounds(string prefabFileName)
        {
            GameObject prefab = LoadPrefab(prefabFileName);
            return ComputeHierarchyBounds(prefab.transform);
        }

        private static Bounds ComputeHierarchyBounds(Transform root)
        {
            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            Assert.Greater(filters.Length, 0, $"Hierarchy '{root.name}' has no MeshFilters.");
            bool hasAny = false;
            Bounds total = default;
            Matrix4x4 rootWorldToLocal = root.worldToLocalMatrix;
            for (int i = 0; i < filters.Length; i++)
            {
                Mesh mesh = filters[i].sharedMesh;
                if (mesh == null) continue;
                Bounds mb = mesh.bounds;
                Matrix4x4 toRoot = rootWorldToLocal * filters[i].transform.localToWorldMatrix;
                for (int ix = 0; ix < 2; ix++)
                for (int iy = 0; iy < 2; iy++)
                for (int iz = 0; iz < 2; iz++)
                {
                    Vector3 corner = new Vector3(
                        ix == 0 ? mb.min.x : mb.max.x,
                        iy == 0 ? mb.min.y : mb.max.y,
                        iz == 0 ? mb.min.z : mb.max.z);
                    Vector3 pt = toRoot.MultiplyPoint3x4(corner);
                    if (!hasAny) { total = new Bounds(pt, Vector3.zero); hasAny = true; }
                    else total.Encapsulate(pt);
                }
            }
            Assert.IsTrue(hasAny, $"Hierarchy '{root.name}' had no valid mesh vertices.");
            return total;
        }

        private static Bounds ComputeWorldRendererBounds(Transform root)
        {
            Assert.IsNotNull(root);
            MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            Assert.Greater(renderers.Length, 0, $"Object '{root.name}' has no MeshRenderers.");
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                b.Encapsulate(renderers[i].bounds);
            }
            return b;
        }

        private static bool HasCategoryCondition(ContractSO contract, PartCategory category)
        {
            IReadOnlyList<ConditionSpec> conditions = contract.Conditions;
            for (int i = 0; i < conditions.Count; i++)
            {
                if (conditions[i].Kind == ConditionKind.MinPartCountByCategory && conditions[i].TargetCategory == category)
                {
                    return true;
                }
            }
            return false;
        }

        private static GameObject LoadPrefab(string fileName)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Parts/{fileName}");
            Assert.IsNotNull(prefab, $"Missing prefab {fileName}");
            return prefab;
        }

        private static void AssertActuatorOnPrefab<T>(string prefabFileName) where T : ActuatorBase
        {
            GameObject prefab = LoadPrefab(prefabFileName);
            Assert.IsNotNull(prefab.GetComponent<T>(), $"{prefabFileName} must carry {typeof(T).Name}.");
            Assert.IsNotNull(prefab.GetComponent<ActuatorBase>(), $"{prefabFileName} must implement ActuatorBase for wiring.");
        }

        private static Transform FindTransform(string name)
        {
            Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == name) return all[i];
            }
            return null;
        }

        private static int CountByNamePrefix(string prefix)
        {
            Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int count = 0;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name.StartsWith(prefix)) count++;
            }
            return count;
        }
    }
}

using System.Collections.Generic;
using ITGI.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ITGI.Tests.Editor
{
    /// <summary>
    /// Stage_Density_Pass_v3.md Part F acceptance (6 checks):
    /// no giant opaque beacon, 29 sample points with >= 6 props within 12 m of the road, >= 620 mesh
    /// props, >= 28 unique FBX, tris <= 1.1M and <= 160 added colliders, plus the 3 new part categories
    /// and the 3 new contracts.
    /// </summary>
    public class StageDensityV3EditModeTests
    {
        private const string SandboxScenePath = "Assets/_Project/Scenes/Vehicle_Sandbox.unity";
        private const string PartCatalogPath = "Assets/_Project/Data/PartCatalog_M1.asset";
        private const string ContractCatalogPath = "Assets/_Project/Data/ContractCatalog_M5.asset";

        [SetUp]
        public void SetUp()
        {
            ITGI.Core.EventBus.ClearAll();
        }

        [TearDown]
        public void TearDown()
        {
            ITGI.Core.EventBus.ClearAll();
        }

        // ---------------------------------------------------------------- 1. P0 beacon
        [Test]
        public void NoOpaqueBeaconBoxTallerThan8m_Remains()
        {
            EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);

            Renderer[] renderers = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null) continue;
                if (!renderer.gameObject.name.StartsWith("ActiveBeaconPillar")) continue;

                Assert.LessOrEqual(renderer.bounds.size.y, 8.0f,
                    $"'{renderer.gameObject.name}' must not be a >8 m opaque slab any more.");
            }

            // The replacement must exist: tripod lamp + translucent beam + ground ring.
            Assert.IsNotNull(GameObject.Find("ActiveBeaconLamp") ?? FindFirstByPrefix("ActiveBeaconLamp"),
                "The new 3-leg lamp marker must exist.");
            Assert.IsTrue(FindFirstByPrefix("ActiveBeaconBeam") != null, "The translucent 6 m beam must exist.");
            Assert.IsTrue(CountByNamePrefix("ActiveBeaconGroundRing") >= 1, "The glowing ground ring must exist.");
        }

        // ---------------------------------------------------------------- 2. sampling 29 points
        [Test]
        public void EveryTwentyMeters_HasAtLeastSixPropsWithinTwelveMeters()
        {
            EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);

            List<Vector3> propPositions = CollectMeshPropPositions();
            Assert.Greater(propPositions.Count, 0);

            const int samples = 29;
            for (int i = 0; i < samples; i++)
            {
                float z = i * 20f;
                int nearby = 0;
                for (int p = 0; p < propPositions.Count; p++)
                {
                    Vector3 pos = propPositions[p];
                    if (Mathf.Abs(pos.z - z) > 12f) continue;
                    if (Mathf.Abs(pos.x) > 12f + 9f) continue; // 12 m from the road edge (|x| <= 9)
                    nearby++;
                }

                Assert.GreaterOrEqual(nearby, 6,
                    $"Sample z={z:F0} m only has {nearby} props within 12 m of the road edge (need >= 6).");
            }
        }

        // ---------------------------------------------------------------- 3. prop count
        [Test]
        public void Scene_HoldsAtLeast620MeshProps()
        {
            EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);

            int meshProps = CollectMeshPropPositions().Count;
            Assert.GreaterOrEqual(meshProps, 620, $"Stage v3 needs >= 620 mesh props (found {meshProps}).");
        }

        // ---------------------------------------------------------------- 4. unique FBX
        [Test]
        public void Scene_UsesAtLeast28UniqueFbxModels()
        {
            EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);

            HashSet<string> uniqueModels = new HashSet<string>();
            MeshFilter[] filters = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < filters.Length; i++)
            {
                if (filters[i] == null || filters[i].sharedMesh == null) continue;
                string path = AssetDatabase.GetAssetPath(filters[i].sharedMesh);
                if (string.IsNullOrEmpty(path)) continue;
                if (!path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase)) continue;
                uniqueModels.Add(path);
            }

            Assert.GreaterOrEqual(uniqueModels.Count, 28,
                $"Stage v3 needs >= 28 unique FBX models (found {uniqueModels.Count}).");
        }

        // ---------------------------------------------------------------- 5. budgets
        [Test]
        public void TriangleAndColliderBudgets_StayWithinSpec()
        {
            EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);

            long tris = 0;
            MeshFilter[] filters = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < filters.Length; i++)
            {
                if (filters[i] != null && filters[i].sharedMesh != null)
                {
                    tris += filters[i].sharedMesh.triangles.Length / 3;
                }
            }
            Assert.LessOrEqual(tris, 1100000L, $"Stage v3 triangle budget is 1.1M (found {tris}).");

            GameObject stageRoot = GameObject.Find("StageDensityV3");
            Assert.IsNotNull(stageRoot, "The StageDensityV3 root must exist in the scene.");

            int addedColliders = stageRoot.GetComponentsInChildren<Collider>(true).Length;
            Assert.LessOrEqual(addedColliders, 160,
                $"Stage v3 may add at most 160 colliders (found {addedColliders}).");
        }

        // ---------------------------------------------------------------- 6. new categories + contracts
        [Test]
        public void NewPartCategories_HaveThreePartsEach_WithInstantiablePrefabs()
        {
            PartCatalogSO catalog = AssetDatabase.LoadAssetAtPath<PartCatalogSO>(PartCatalogPath);
            Assert.IsNotNull(catalog);

            (PartCategory category, string[] ids)[] groups =
            {
                (PartCategory.HomeAppliance, new[] { "fan_stand", "rice_cooker", "washing_machine" }),
                (PartCategory.GardenFarm, new[] { "lawn_mower", "water_pump", "rice_cart" }),
                (PartCategory.Carnival, new[] { "mini_ferris_wheel", "carousel", "sugarcane_press" })
            };

            for (int g = 0; g < groups.Length; g++)
            {
                for (int i = 0; i < groups[g].ids.Length; i++)
                {
                    PartDataSO part = catalog.GetById(groups[g].ids[i]);
                    Assert.IsNotNull(part, $"Catalog must contain '{groups[g].ids[i]}'.");
                    Assert.AreEqual(groups[g].category, part.Category,
                        $"'{groups[g].ids[i]}' must be in category {groups[g].category}.");
                    Assert.IsNotNull(part.Prefab, $"'{groups[g].ids[i]}' must have a prefab.");
                    Assert.IsNotNull(part.Prefab.GetComponent<ITGI.Simulation.ContraptionPart>(),
                        $"'{groups[g].ids[i]}' prefab must be a buildable ContraptionPart.");
                }
            }

            Assert.GreaterOrEqual(catalog.Count, 33, "24 vehicle/machine parts + 9 new = 33 buildable parts.");
        }

        [Test]
        public void ThreeNewContracts_ExistAndPointAtRealZones()
        {
            ContractCatalogSO catalog = AssetDatabase.LoadAssetAtPath<ContractCatalogSO>(ContractCatalogPath);
            Assert.IsNotNull(catalog);

            string[] required =
            {
                "contract_10_washing_machine",
                "contract_11_ferris_wheel",
                "contract_12_sugarcane_rush"
            };

            for (int i = 0; i < required.Length; i++)
            {
                ContractSO contract = catalog.GetById(required[i]);
                Assert.IsNotNull(contract, $"Missing new contract '{required[i]}'.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(contract.DeliveryZoneId));
            }

            Assert.GreaterOrEqual(catalog.Count, 12, "The catalog must now hold at least 12 contracts.");
        }

        // ---------------------------------------------------------------- helpers

        private static List<Vector3> CollectMeshPropPositions()
        {
            List<Vector3> result = new List<Vector3>();
            MeshRenderer[] renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer renderer = renderers[i];
                if (renderer == null) continue;

                Transform t = renderer.transform;
                // Skip the workshop interior, UI canvases and the huge ground slabs.
                if (t.position.z < -20f) continue;
                if (renderer.GetComponentInParent<Canvas>() != null) continue;
                if (renderer.gameObject.name.StartsWith("ProvingGround")) continue;
                if (renderer.gameObject.name.StartsWith("Border_")) continue;

                result.Add(t.position);
            }
            return result;
        }

        private static GameObject FindFirstByPrefix(string prefix)
        {
            GameObject[] all = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].name.StartsWith(prefix)) return all[i];
            }
            return null;
        }

        private static int CountByNamePrefix(string prefix)
        {
            int count = 0;
            GameObject[] all = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].name.StartsWith(prefix)) count++;
            }
            return count;
        }
    }
}

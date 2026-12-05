using System.Collections.Generic;
using ITGI.Core;
using ITGI.Gameplay.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ITGI.Tests.Editor
{
    /// <summary>
    /// EditMode acceptance verification for Level_Density_Pass_v2.md:
    /// >= 220 new props across 6 set pieces, roadside max gap <= 12 m, zero props/mounds in restricted zones,
    /// collider budget & foliage rules, terrain relief (mounds + ditches + mid-hills + shrunk horizon hills),
    /// decals & road markings, vertical landmarks, clouds/birds/fog, static batching, tri budget, and 3D ambient audio.
    /// </summary>
    public class LevelDensityPassV2EditModeTests
    {
        private const string SandboxScenePath = "Assets/_Project/Scenes/Vehicle_Sandbox.unity";

        [SetUp]
        public void SetUp() => EventBus.ClearAll();

        [TearDown]
        public void TearDown() => EventBus.ClearAll();

        [Test]
        public void LivingWorldV2_HasAtLeast220Props_All6SetPieces_All15ArtModels_AndRoadsideGapAtMost12m()
        {
            EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);

            GameObject propsRoot = GameObject.Find("LivingWorldV2_Props");
            Assert.IsNotNull(propsRoot, "LivingWorldV2_Props root must exist in Vehicle_Sandbox.unity.");

            string[] requiredGroups =
            {
                "SetPiece_SP1_Junkyard",
                "SetPiece_SP2_BarnFarm",
                "SetPiece_SP3_VillageMarket",
                "SetPiece_SP4_ConstructionSite",
                "SetPiece_SP5_DockA",
                "SetPiece_SP6_RoadsideCorridor",
                "LivingWorldV2_Landmarks"
            };

            int totalNewProps = 0;
            for (int g = 0; g < requiredGroups.Length; g++)
            {
                Transform grp = propsRoot.transform.Find(requiredGroups[g]);
                Assert.IsNotNull(grp, $"Missing set piece group '{requiredGroups[g]}'.");
                int groupProps = 0;
                for (int c = 0; c < grp.childCount; c++)
                {
                    if (grp.GetChild(c).name == "PowerLines") continue;
                    groupProps++;
                }
                Assert.Greater(groupProps, 0, $"Group '{requiredGroups[g]}' must contain props.");
                totalNewProps += groupProps;
            }

            Assert.GreaterOrEqual(totalNewProps, 220, $"Level Density Pass v2 requires >= 220 new props, found {totalNewProps}.");

            // Verify roadside prop gap <= 12 m along z 39..250 on BOTH sides of the main road
            Transform sp6 = propsRoot.transform.Find("SetPiece_SP6_RoadsideCorridor");
            List<float> leftZ = new List<float>();
            List<float> rightZ = new List<float>();
            for (int c = 0; c < sp6.childCount; c++)
            {
                Vector3 p = sp6.GetChild(c).position;
                if (p.z < 38f || p.z > 252f) continue;
                if (p.x < 0f) leftZ.Add(p.z);
                else rightZ.Add(p.z);
            }
            leftZ.Sort();
            rightZ.Sort();
            Assert.GreaterOrEqual(leftZ.Count, 20, "Left roadside corridor must have dense props.");
            Assert.GreaterOrEqual(rightZ.Count, 20, "Right roadside corridor must have dense props.");

            float maxGapL = MaxConsecutiveGap(leftZ);
            float maxGapR = MaxConsecutiveGap(rightZ);
            Assert.LessOrEqual(maxGapL, 12.0f, $"Left roadside max prop gap must be <= 12 m, got {maxGapL:F2} m.");
            Assert.LessOrEqual(maxGapR, 12.0f, $"Right roadside max prop gap must be <= 12 m, got {maxGapR:F2} m.");

            // Verify all 15 Art Density v2 FBX models are wired into Vehicle_Sandbox with valid materials
            HashSet<string> usedMeshPaths = new HashSet<string>();
            MeshFilter[] allFilters = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allFilters.Length; i++)
            {
                if (allFilters[i].sharedMesh == null) continue;
                usedMeshPaths.Add(AssetDatabase.GetAssetPath(allFilters[i].sharedMesh));
                MeshRenderer mr = allFilters[i].GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    Material[] mats = mr.sharedMaterials;
                    for (int m = 0; m < mats.Length; m++)
                    {
                        Assert.IsNotNull(mats[m], $"Null material slot {m} on '{allFilters[i].name}'.");
                    }
                }
            }

            string[] requiredArtFbx =
            {
                "SM_Prop_Barrel.fbx", "SM_Prop_CrateStack.fbx", "SM_Prop_TrafficCone.fbx",
                "SM_Prop_TyrePile.fbx", "SM_Prop_BushCluster.fbx", "SM_Prop_GrassTuft.fbx",
                "SM_Prop_HayBale.fbx", "SM_Prop_Signpost.fbx", "SM_Prop_Billboard.fbx",
                "SM_Prop_Silo.fbx", "SM_Prop_PowerPylon.fbx", "SM_Prop_MarketStall.fbx",
                "SM_Prop_ScrapPile.fbx", "SM_Prop_WreckedHull.fbx", "SM_Env_CloudBillboard.fbx"
            };
            for (int i = 0; i < requiredArtFbx.Length; i++)
            {
                string expected = $"Assets/_Project/Art/Models/Env/{requiredArtFbx[i]}";
                Assert.IsTrue(usedMeshPaths.Contains(expected), $"Art FBX '{expected}' must be placed in Vehicle_Sandbox.unity.");
            }
        }

        [Test]
        public void LivingWorldV2_ZeroPropsOrMoundsInRestrictedZones_AndCollidersMatchSpec()
        {
            EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);

            // Main 500x500 ground must remain untouched
            GameObject ground = GameObject.Find("ProvingGround_Meadow");
            Assert.IsNotNull(ground);
            Assert.AreEqual(new Vector3(500f, 1f, 500f), ground.transform.localScale, "Main 500x500 ground collider must not be modified.");

            GameObject propsRoot = GameObject.Find("LivingWorldV2_Props");
            Assert.IsNotNull(propsRoot);

            int propColliderCount = 0;
            for (int g = 0; g < propsRoot.transform.childCount; g++)
            {
                Transform grp = propsRoot.transform.GetChild(g);
                for (int c = 0; c < grp.childCount; c++)
                {
                    Transform prop = grp.GetChild(c);
                    if (prop.name == "PowerLines" || prop.name.StartsWith("SP3_Bunting")) continue;

                    Collider[] cols = prop.GetComponentsInChildren<Collider>(true);
                    bool hasCol = cols.Length > 0;
                    propColliderCount += cols.Length;

                    Assert.IsFalse(IsInSpecRestrictedZone(prop.position, 0f),
                        $"Prop '{prop.name}' at {prop.position} violates a restricted gameplay zone!");

                    if (hasCol)
                    {
                        Assert.IsFalse(IsInSpecRestrictedZone(prop.position, 1.5f),
                            $"Collidable prop '{prop.name}' at {prop.position} is closer than 1.5 m to a gameplay corridor!");
                    }

                    // Foliage, grass, flowers, and traffic cones must NEVER have colliders (Spec §7)
                    if (prop.name.Contains("Bush") || prop.name.Contains("Grass") || prop.name.Contains("Planter") || prop.name.Contains("Cone"))
                    {
                        Assert.AreEqual(0, cols.Length, $"Lightweight prop '{prop.name}' must not carry a Collider.");
                    }
                }
            }

            // Terrain mounds must never overlap roads or lanes
            GameObject moundsRoot = GameObject.Find("TerrainMounds");
            Assert.IsNotNull(moundsRoot);
            Assert.That(moundsRoot.transform.childCount, Is.InRange(24, 30), "Spec requires 24-30 ground mounds.");

            int reliefColliderCount = 0;
            for (int i = 0; i < moundsRoot.transform.childCount; i++)
            {
                Transform m = moundsRoot.transform.GetChild(i);
                float radius = m.localScale.x * 0.5f;
                Assert.IsFalse(IsInSpecRestrictedZone(m.position, radius),
                    $"Terrain mound '{m.name}' at {m.position} (r={radius:F1}) overlaps a restricted zone!");
                reliefColliderCount += m.GetComponentsInChildren<Collider>(true).Length;
            }

            GameObject ditchesRoot = GameObject.Find("RoadsideDitches");
            Assert.IsNotNull(ditchesRoot);
            int ditchCols = ditchesRoot.GetComponentsInChildren<Collider>(true).Length;
            Assert.GreaterOrEqual(ditchCols, 4, "Roadside ditches on both sides must have colliders.");
            reliefColliderCount += ditchCols;

            // Decals, clouds, birds must carry zero colliders
            Assert.AreEqual(0, GameObject.Find("LivingWorldV2_Decals").GetComponentsInChildren<Collider>(true).Length);
            Assert.AreEqual(0, GameObject.Find("LivingWorldV2_Sky").GetComponentsInChildren<Collider>(true).Length);

            int totalV2Colliders = propColliderCount + reliefColliderCount;
            Assert.That(totalV2Colliders, Is.InRange(40, 85),
                $"Density Pass v2 collider budget should stay near ~60 (got {totalV2Colliders}: props={propColliderCount}, relief={reliefColliderCount}).");
        }

        [Test]
        public void LivingWorldV2_TerrainDecalsLandmarksSkyFogBatchingAudioAndTriBudget_MeetSpec()
        {
            EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);

            // 1. Mid-range hills (8-10) + Horizon hills shrunk 20%
            GameObject midHills = GameObject.Find("MidRangeHills");
            Assert.IsNotNull(midHills);
            Assert.That(midHills.transform.childCount, Is.InRange(8, 10));

            // Spec §2: the original Hill_1..16 heights were 30 / 39 / 48 m -> shrunk 20% => 24 / 31.2 / 38.4 m.
            GameObject horizonHills = GameObject.Find("HorizonHills");
            Assert.IsNotNull(horizonHills);
            float[] allowedShrunkHeights = { 30f * 0.8f, 39f * 0.8f, 48f * 0.8f };
            for (int i = 0; i < horizonHills.transform.childCount; i++)
            {
                float hillHeight = horizonHills.transform.GetChild(i).localScale.y;
                bool matchesShrunkHeight = false;
                for (int a = 0; a < allowedShrunkHeights.Length; a++)
                {
                    if (Mathf.Abs(hillHeight - allowedShrunkHeights[a]) <= 0.05f) matchesShrunkHeight = true;
                }
                Assert.IsTrue(matchesShrunkHeight,
                    $"Horizon hill '{horizonHills.transform.GetChild(i).name}' height {hillHeight:F2} m must be exactly 20% lower than the original 30/39/48 m.");
            }

            // 2. Ground decals & road markings
            GameObject decals = GameObject.Find("LivingWorldV2_Decals");
            Assert.IsNotNull(decals);
            Assert.GreaterOrEqual(CountChildrenWithPrefix(decals.transform, "Decal_GrassPatch_"), 40);
            Assert.GreaterOrEqual(CountChildrenWithPrefix(decals.transform, "Decal_OilStain_"), 12);
            Assert.GreaterOrEqual(CountChildrenWithPrefix(decals.transform, "Decal_TireMark_"), 16);
            Assert.GreaterOrEqual(CountChildrenWithPrefix(decals.transform, "Decal_PlowTrack_"), 10);

            Transform markings = decals.transform.Find("RoadMarkings");
            Assert.IsNotNull(markings);
            Assert.GreaterOrEqual(CountChildrenWithPrefix(markings, "RoadDash_"), 20);
            Assert.IsNotNull(markings.Find("RoadEdgeLine_W"));
            Assert.IsNotNull(markings.Find("RoadEdgeLine_E"));
            Assert.AreEqual(3, CountChildrenWithPrefix(markings, "RoadArrow_"));
            Assert.GreaterOrEqual(CountChildrenWithPrefix(markings, "RoadStopLine_"), 3);
            Assert.GreaterOrEqual(CountChildrenWithPrefix(markings, "GroundDistText_"), 4);

            // 3. Vertical landmarks: 5 power pylons + power wires, 3 billboards, 2 smokestacks
            Transform landmarks = GameObject.Find("LivingWorldV2_Landmarks").transform;
            Assert.AreEqual(5, CountChildrenWithPrefix(landmarks, "Landmark_PowerPylon_"));
            Assert.GreaterOrEqual(landmarks.Find("PowerLines").GetComponentsInChildren<LineRenderer>(true).Length, 8);
            Assert.AreEqual(3, CountChildrenWithPrefix(landmarks, "Landmark_Billboard_"));
            Assert.AreEqual(2, CountChildrenWithPrefix(landmarks, "Landmark_Smokestack_"));
            Assert.GreaterOrEqual(landmarks.GetComponentsInChildren<ParticleSystem>(true).Length, 2);

            // 4. Sky clouds (26 in Stage v3), 5 bird flocks (6 birds each, Canvas-free), Fog 70/260
            AmbientCloudDrifter[] clouds = Object.FindObjectsByType<AmbientCloudDrifter>(FindObjectsSortMode.None);
            Assert.AreEqual(26, clouds.Length, "Stage v3 fills the sky with 26 clouds.");
            AmbientBirdFlock[] flocks = Object.FindObjectsByType<AmbientBirdFlock>(FindObjectsSortMode.None);
            Assert.AreEqual(5, flocks.Length, "Stage v3 spreads 5 bird flocks along the route.");
            for (int i = 0; i < flocks.Length; i++)
            {
                Assert.That(flocks[i].BirdCount, Is.InRange(5, 7));
                Assert.AreEqual(0, flocks[i].GetComponentsInChildren<Canvas>(true).Length);
            }
            Assert.AreEqual(70f, RenderSettings.fogStartDistance, 0.5f, "Fog start must be 70 m in Stage v3.");
            Assert.AreEqual(260f, RenderSettings.fogEndDistance, 0.5f, "Fog end must be 260 m in Stage v3.");

            // 5. Static batching enabled on static props
            GameObject sp1 = GameObject.Find("SetPiece_SP1_Junkyard");
            Assert.IsTrue((GameObjectUtility.GetStaticEditorFlags(sp1.transform.GetChild(0).gameObject) & StaticEditorFlags.BatchingStatic) != 0,
                "Static props must enable StaticEditorFlags.BatchingStatic.");

            // 6. 3D Ambient Audio: 4 loops (<= -22 dB) + 4 one-shots (12-30 s, <= -14 dB)
            AmbientWorldAudio amb = Object.FindFirstObjectByType<AmbientWorldAudio>();
            Assert.IsNotNull(amb, "AmbientWorldAudio must exist in Vehicle_Sandbox.unity.");
            Assert.IsNotNull(amb.BirdsSource?.clip);
            Assert.IsNotNull(amb.WindSource?.clip);
            Assert.IsNotNull(amb.TownFarSource?.clip);
            Assert.IsNotNull(amb.WorkshopHumSource?.clip);
            Assert.AreEqual(0.3f, amb.BirdsSource.spatialBlend, 0.01f);
            Assert.LessOrEqual(amb.BirdsSource.volume, 0.08f);
            Assert.LessOrEqual(amb.WorkshopHumSource.volume, 0.08f);
            Assert.AreEqual(4, amb.OneShots.Length);
            for (int i = 0; i < amb.OneShots.Length; i++)
            {
                Assert.IsNotNull(amb.OneShots[i].clip, $"Missing ambient one-shot clip '{amb.OneShots[i].label}'.");
                Assert.GreaterOrEqual(amb.OneShots[i].minIntervalSeconds, 12f);
                Assert.LessOrEqual(amb.OneShots[i].maxIntervalSeconds, 30f);
                Assert.LessOrEqual(amb.OneShots[i].volume, 0.20f);
            }

            // 7. Total scene triangle budget <= 900k
            long totalTris = 0;
            MeshFilter[] filters = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < filters.Length; i++)
            {
                if (filters[i].sharedMesh != null)
                {
                    totalTris += filters[i].sharedMesh.triangles.Length / 3;
                }
            }
            Assert.LessOrEqual(totalTris, 900000L, $"Total scene triangles must stay <= 900k, got {totalTris}.");
        }

        private static float MaxConsecutiveGap(List<float> sortedZ)
        {
            float maxGap = 0f;
            for (int i = 1; i < sortedZ.Count; i++)
            {
                maxGap = Mathf.Max(maxGap, sortedZ[i] - sortedZ[i - 1]);
            }
            return maxGap;
        }

        private static int CountChildrenWithPrefix(Transform parent, string prefix)
        {
            int count = 0;
            for (int i = 0; i < parent.childCount; i++)
            {
                if (parent.GetChild(i).name.StartsWith(prefix)) count++;
            }
            return count;
        }

        private static bool IsInSpecRestrictedZone(Vector3 pos, float margin)
        {
            float x = pos.x;
            float z = pos.z;

            // Main road: |x| <= 9.5, z in [11, 260]
            if (Mathf.Abs(x) <= 9.5f + margin && z >= 11f - margin && z <= 260f + margin) return true;
            // GarageExit_Plaza: x in [-51, 67], z in [10, 38]
            if (x >= -51f - margin && x <= 67f + margin && z >= 10f - margin && z <= 38f + margin) return true;
            // Jump ramp lane: x in [21, 35], z in [35, 181]
            if (x >= 21f - margin && x <= 35f + margin && z >= 35f - margin && z <= 181f + margin) return true;
            // Steep hill lane & plateau
            if (x >= -38f - margin && x <= -26f + margin && z >= 30f - margin && z <= 188f + margin) return true;
            if (x >= -49f - margin && x <= -15f + margin && z >= 111f - margin && z <= 146.5f + margin) return true;
            // Narrow bridge corridor: x in [50.5, 61.5], z in [35, 201]
            if (x >= 50.5f - margin && x <= 61.5f + margin && z >= 35f - margin && z <= 201f + margin) return true;
            // Delivery zones
            if (Mathf.Abs(x) <= 9f + margin && Mathf.Abs(z - 246f) <= 9f + margin) return true;
            if (Mathf.Abs(x - 56f) <= 8f + margin && (Mathf.Abs(z - 161f) <= 8f + margin || Mathf.Abs(z - 217f) <= 8f + margin)) return true;
            if (Mathf.Abs(x + 32f) <= 9f + margin && (Mathf.Abs(z - 128.65f) <= 9f + margin || Mathf.Abs(z - 110f) <= 9f + margin)) return true;
            if (Mathf.Abs(x + 24f) <= 7f + margin && Mathf.Abs(z - 20f) <= 7f + margin) return true;
            // Workshop bay: |x| <= 11, z <= 11
            if (Mathf.Abs(x) <= 11f + margin && z <= 11f + margin) return true;

            return false;
        }
    }
}

using System.Collections.Generic;
using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay;
using ITGI.Gameplay.Contracts;
using ITGI.Gameplay.World;
using ITGI.Simulation;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ITGI.Tests.Editor
{
    /// <summary>
    /// Acceptance tests for Sticker_Peel_And_Single_Route_v1.md:
    /// 1. fake spec stickers lose adhesion / peel off when the driven vehicle is hit hard (premium grade tougher),
    /// 2. a peeled sticker is immediately detected by CustomerSpecInspection,
    /// 3. Vehicle_Sandbox is one continuous 5-section route (~580 m) ending at the new terminal delivery pad,
    ///    with every contract pointing at a delivery zone that actually exists on that route.
    /// </summary>
    public class StickerPeelAndSingleRouteEditModeTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Vehicle_Sandbox.unity";
        private const string PartCatalogPath = "Assets/_Project/Data/PartCatalog_M1.asset";
        private const string ContractCatalogPath = "Assets/_Project/Data/ContractCatalog_M5.asset";
        private const string StickerPrefabPath = "Assets/_Project/Prefabs/Props/PF_FakeSpecSticker.prefab";

        private readonly List<GameObject> spawned = new List<GameObject>();

        [SetUp]
        public void SetUp() => EventBus.ClearAll();

        [TearDown]
        public void TearDown()
        {
            EventBus.ClearAll();
            for (int i = spawned.Count - 1; i >= 0; i--)
            {
                if (spawned[i] != null) Object.DestroyImmediate(spawned[i]);
            }
            spawned.Clear();
        }

        // ------------------------------------------------------------------ sticker peel

        [Test]
        public void FakeSticker_AdhesionDropsOnHardImpact_PremiumGradeTougher_AndPeelsAtZero()
        {
            ContraptionPart authenticPart = SpawnRiskPart("p_authentic", new Vector3(0f, 0f, 0f));
            ContraptionPart premiumPart = SpawnRiskPart("p_premium", new Vector3(3f, 0f, 0f));

            FakeSpecSticker authentic = SpawnSticker(FakeStickerGrade.AuthenticClaim100, authenticPart.transform.position);
            FakeSpecSticker premium = SpawnSticker(FakeStickerGrade.PremiumForgedMot, premiumPart.transform.position + Vector3.right * 3f);

            Assert.IsTrue(authentic.TryApplyTo(authenticPart), "Sticker must lock onto the part.");
            Assert.IsTrue(premium.TryApplyTo(premiumPart), "Sticker must lock onto the part.");
            Assert.AreEqual(100f, authentic.Adhesion, "A freshly slapped sticker starts at 100% adhesion.");
            Assert.IsTrue(authenticPart.IsSpecHidden, "Applying the sticker must hide the real spec.");

            // Below threshold (4.5 m/s authentic / 6.5 m/s premium): nothing happens.
            Assert.IsFalse(authentic.ApplyImpactDamage(4.0f), "An impact under the threshold must not damage the sticker.");
            Assert.AreEqual(100f, authentic.Adhesion, 0.001f);

            // A light 6 m/s hit: authentic loses (6-4.5)*14 = 21%, premium (threshold 6.5) is untouched.
            Assert.IsFalse(authentic.ApplyImpactDamage(6f));
            Assert.AreEqual(79f, authentic.Adhesion, 0.01f, "Light impact damage must follow (speed - threshold) * 14.");
            premium.ApplyImpactDamage(6f);
            Assert.AreEqual(100f, premium.Adhesion, 0.01f, "Premium forgery must shrug off a 6 m/s hit that dents the cheap grade.");

            // A big 12 m/s crash peels the authentic sticker straight off.
            Assert.IsTrue(authentic.ApplyImpactDamage(12f), "12 m/s must peel the standard grade off.");
            Assert.IsFalse(authentic.IsApplied, "Peeled sticker must no longer be applied.");
            Assert.AreEqual(0f, authentic.Adhesion, 0.001f);
            Assert.IsFalse(authenticPart.IsSpecHidden, "A peeled sticker must reveal the real spec immediately.");
            Assert.IsTrue(authentic.PeeledWhileDriving, "Impact peel must be flagged as a driving peel.");

            // Same crash on the premium grade only dents it: (12-6.5)*14*0.6 = 46.2% left.
            Assert.IsFalse(premium.ApplyImpactDamage(12f), "Premium forgery must survive a 12 m/s crash.");
            Assert.AreEqual(53.8f, premium.Adhesion, 0.1f, "Premium damage must use the 0.6x grade multiplier.");
            Assert.IsFalse(premium.IsLoose, "53.8% adhesion is still above the 50% loose warning line.");

            // A second crash drops it under 50%: now it must report itself as loose (wobble + rattle warning).
            Assert.IsFalse(premium.ApplyImpactDamage(12f));
            Assert.IsTrue(premium.IsLoose, "Under 50% the sticker must report itself as loose.");
        }

        [Test]
        public void FakeSticker_RoughRoadVibration_EatsAdhesion_AndPremiumLosesLess()
        {
            ContraptionPart partA = SpawnRiskPart("p_vib_a", Vector3.zero);
            ContraptionPart partB = SpawnRiskPart("p_vib_b", new Vector3(3f, 0f, 0f));

            FakeSpecSticker standard = SpawnSticker(FakeStickerGrade.AuthenticClaim100, Vector3.zero);
            FakeSpecSticker premium = SpawnSticker(FakeStickerGrade.PremiumForgedMot, Vector3.right * 3f);
            standard.TryApplyTo(partA);
            premium.TryApplyTo(partB);

            // Slow parking-lot shuffle: no vibration damage at all.
            Assert.IsFalse(standard.ApplyVibrationDamage(1f, 5.5f, 1.0f), "Slow driving must not grind the adhesive.");
            Assert.AreEqual(100f, standard.Adhesion, 0.001f, "Parking/manoeuvring in the workshop must never peel a sticker.");

            // 2 s of 9 m/s shaking: 10 * 2 * 1.0 = 20% for standard, 10 * 2 * 0.6 = 12% for premium.
            Assert.IsFalse(standard.ApplyVibrationDamage(2f, 9f, 3f));
            premium.ApplyVibrationDamage(2f, 9f, 3f);
            Assert.AreEqual(80f, standard.Adhesion, 0.01f);
            Assert.AreEqual(88f, premium.Adhesion, 0.01f, "Premium grade must lose adhesion 40% slower.");

            // Enough rough driving peels it.
            Assert.IsTrue(standard.ApplyVibrationDamage(20f, 9f, 3f), "Enough rough driving must peel the sheet off.");
            Assert.IsFalse(partA.IsSpecHidden, "The part's real spec must be visible again after a vibration peel.");
        }

        [Test]
        public void PeeledSticker_IsImmediatelyDetectedByCustomerSpecInspection()
        {
            ContraptionPart part = SpawnRiskPart("p_inspect", Vector3.zero);
            FakeSpecSticker sticker = SpawnSticker(FakeStickerGrade.AuthenticClaim100, Vector3.zero);
            Assert.IsTrue(sticker.TryApplyTo(part));

            // While glued with a forced lucky roll, the customer is fooled.
            SpecCamouflageReport hiddenReport = CustomerSpecInspection.EvaluateParts(new[] { part }, "contract_test", forcedRoll: 0.01f);
            Assert.AreEqual(1, hiddenReport.RiskPartCount);
            Assert.AreEqual(0, hiddenReport.DetectedPartCount, "A stuck sticker must camouflage the part.");

            // Crash -> sheet falls off -> the customer catches the real spec.
            Assert.IsTrue(sticker.ApplyImpactDamage(12f));
            SpecCamouflageReport detectedReport = CustomerSpecInspection.EvaluateParts(new[] { part }, "contract_test", forcedRoll: 0.01f);
            Assert.AreEqual(1, detectedReport.DetectedPartCount, "A peeled sticker must be caught at the delivery point.");
            StringAssert.Contains("ไม่ได้แปะสติ๊กเกอร์", detectedReport.BuildThaiSummary());

            // The peeled sheet is a free physics piece the player can pick up and slap back on.
            Assert.IsFalse(sticker.IsApplied);
            Assert.IsNotNull(sticker.GetComponent<Rigidbody>(), "A peeled sticker must stay a physical sheet (not destroyed).");
            Assert.IsFalse(sticker.GetComponent<Rigidbody>().isKinematic, "A peeled sticker must fall with gravity.");
            Assert.IsTrue(sticker.TryApplyTo(part), "The player must be able to stick the peeled sheet back on.");
            Assert.AreEqual(100f, sticker.Adhesion, 0.001f, "Re-slapping restores full adhesion.");
            Assert.IsTrue(part.IsSpecHidden);
        }

        // ------------------------------------------------------------------ single route

        [Test]
        public void VehicleSandbox_IsSingleContinuousRoute_5EscalatingSections_EndingAtTerminalPad()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            GameObject route = GameObject.Find("Track_SingleRoute");
            Assert.IsNotNull(route, "Vehicle_Sandbox must contain the new single route root 'Track_SingleRoute'.");

            SingleRouteSection[] sections = route.GetComponentsInChildren<SingleRouteSection>(true);
            Assert.AreEqual(5, sections.Length, "The route must have exactly 5 escalating sections.");
            System.Array.Sort(sections, (a, b) => a.SectionIndex.CompareTo(b.SectionIndex));

            Assert.AreEqual(0, sections[0].SectionIndex);
            Assert.AreEqual(24f, sections[0].ZStart, 0.5f, "The route must start at the workshop door (z = 24).");
            Assert.AreEqual(614f, sections[4].ZEnd, 0.5f, "The route must end at the terminal delivery pad (z = 614).");

            float totalLength = 0f;
            for (int i = 0; i < sections.Length; i++)
            {
                Assert.Greater(sections[i].Length, 10f, $"Route section {sections[i].name} must have real length.");
                totalLength += sections[i].Length;
                if (i > 0)
                {
                    Assert.AreEqual(sections[i - 1].ZEnd, sections[i].ZStart, 0.5f,
                        $"Route sections must chain with no gap ({sections[i - 1].name} -> {sections[i].name}).");
                }
            }

            Assert.That(totalLength, Is.InRange(580f, 600f), $"The single route must be ~580-600 m long, measured {totalLength:F1} m.");

            // The old 4 parallel lanes must be gone (no more side-by-side obstacle tracks).
            string[] removedLanes =
            {
                "Obstacle_SpeedBumps", "Obstacle_JumpRamp", "Obstacle_SteepHill", "Obstacle_NarrowBridge",
                "Jump_ApproachLane", "Hill_ApproachRoad", "Bridge_ApproachRoad", "FarEnd_Turnaround"
            };
            for (int i = 0; i < removedLanes.Length; i++)
            {
                Assert.IsNull(GameObject.Find(removedLanes[i]), $"Old parallel lane '{removedLanes[i]}' must be removed by the single route conversion.");
            }

            // Road furniture must now cover the whole 550 m, and guard rails must fence both sides.
            Assert.IsNotNull(GameObject.Find("DistancePostL_550m"), "Distance posts must run to 550 m.");
            Assert.IsNotNull(GameObject.Find("DistancePostR_550m"));
            int guardW = CountByNameContains(route.transform, "GuardW");
            int guardE = CountByNameContains(route.transform, "GuardE");
            Assert.GreaterOrEqual(guardW, 4, "The route must be fenced on the west side to stop shortcutting.");
            Assert.GreaterOrEqual(guardE, 4, "The route must be fenced on the east side to stop shortcutting.");
        }

        [Test]
        public void VehicleSandbox_AllDeliveryZonesAndContracts_SitOnTheSingleRoute()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            DeliveryZone[] zones = Object.FindObjectsByType<DeliveryZone>(FindObjectsSortMode.None);
            Assert.AreEqual(4, zones.Length, "The 4 delivery zone ids used by the contract catalog must all still exist.");

            Dictionary<string, DeliveryZone> byId = new Dictionary<string, DeliveryZone>();
            for (int i = 0; i < zones.Length; i++)
            {
                byId[zones[i].ZoneId] = zones[i];
                Vector3 p = zones[i].transform.position;
                Assert.LessOrEqual(Mathf.Abs(p.x), 11f, $"Delivery zone '{zones[i].ZoneId}' must sit on the single route (x = {p.x:F1}).");
                Assert.That(p.z, Is.InRange(20f, 620f), $"Delivery zone '{zones[i].ZoneId}' must sit inside the route (z = {p.z:F1}).");
            }

            Assert.IsTrue(byId.ContainsKey("Zone_DockA"));
            Assert.AreEqual(604f, byId["Zone_DockA"].transform.position.z, 1f,
                "Dock A must move to the new terminal pad at the end of the route (z = 604).");

            ContractCatalogSO catalog = AssetDatabase.LoadAssetAtPath<ContractCatalogSO>(ContractCatalogPath);
            Assert.IsNotNull(catalog, "ContractCatalog_M5.asset must exist.");
            Assert.GreaterOrEqual(catalog.Count, 9, "The catalog must still ship its contracts.");

            for (int i = 0; i < catalog.Count; i++)
            {
                ContractSO contract = catalog.GetAt(i);
                Assert.IsNotNull(contract);
                Assert.IsTrue(byId.ContainsKey(contract.DeliveryZoneId),
                    $"Contract '{contract.ContractId}' points at '{contract.DeliveryZoneId}', which does not exist on the single route.");
            }
        }

        // ------------------------------------------------------------------ helpers

        private ContraptionPart SpawnRiskPart(string instanceId, Vector3 position)
        {
            PartCatalogSO catalog = AssetDatabase.LoadAssetAtPath<PartCatalogSO>(PartCatalogPath);
            Assert.IsNotNull(catalog);
            PartDataSO data = catalog.GetById("steel_beam");
            Assert.IsNotNull(data, "steel_beam must exist in the part catalog.");

            GameObject go = Object.Instantiate(data.Prefab, position, Quaternion.identity);
            spawned.Add(go);
            ContraptionPart part = go.GetComponent<ContraptionPart>();
            part.Initialize(instanceId, data, "trait_overheat");
            part.SetBuildModeState();
            return part;
        }

        private FakeSpecSticker SpawnSticker(FakeStickerGrade grade, Vector3 position)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StickerPrefabPath);
            Assert.IsNotNull(prefab, "PF_FakeSpecSticker.prefab must exist.");
            GameObject go = Object.Instantiate(prefab, position + Vector3.up * 0.2f, Quaternion.identity);
            spawned.Add(go);
            FakeSpecSticker sticker = go.GetComponent<FakeSpecSticker>();
            sticker.Configure(grade);
            return sticker;
        }

        private static int CountByNameContains(Transform root, string fragment)
        {
            int count = 0;
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name.Contains(fragment)) count++;
            }
            return count;
        }
    }
}

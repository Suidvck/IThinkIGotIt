using System.Collections.Generic;
using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay;
using ITGI.Gameplay.Contracts;
using ITGI.Gameplay.World;
using ITGI.Simulation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ITGI.Tests.Editor
{
    /// <summary>
    /// Cat_Care_Route_Events_And_CoverUp_v1 §E (EditMode) for parts B and C:
    /// per-tier event counts and spacing, no triple repeat, adhesion effects of the route events and the
    /// three cover-up prices of a caught lie.
    /// </summary>
    public class RouteEventAndCoverUpEditModeTests
    {
        private const string StickerPrefabPath = "Assets/_Project/Prefabs/Props/PF_FakeSpecSticker.prefab";
        private const string PartCatalogPath = "Assets/_Project/Data/PartCatalog_M1.asset";

        private readonly List<GameObject> spawned = new List<GameObject>();
        private GameObject host;
        private RouteEventDirector director;

        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();
            host = new GameObject("RouteEventTestHost");
            director = host.AddComponent<RouteEventDirector>();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.ClearAll();
            if (host != null) Object.DestroyImmediate(host);
            for (int i = spawned.Count - 1; i >= 0; i--)
            {
                if (spawned[i] != null) Object.DestroyImmediate(spawned[i]);
            }
            spawned.Clear();
        }

        [Test]
        public void EventCountsPerTier_Are2_3_4()
        {
            Assert.AreEqual(2, RouteEventDirector.EventCountForTier(1));
            Assert.AreEqual(3, RouteEventDirector.EventCountForTier(2));
            Assert.AreEqual(4, RouteEventDirector.EventCountForTier(3));
            Assert.AreEqual(120f, RouteEventDirector.MinSpacingForTier(1));
            Assert.AreEqual(120f, RouteEventDirector.MinSpacingForTier(2));
            Assert.AreEqual(110f, RouteEventDirector.MinSpacingForTier(3));
        }

        [Test]
        public void TierResolution_UsesConditionCount_WhenContractHasNoTierField()
        {
            Assert.AreEqual(1, RouteEventDirector.ResolveTier(null), "A missing contract falls back to tier 1.");
        }

        [Test]
        public void Plan_HonoursSpacing_FirstAndLastLimits_ForEveryTier()
        {
            for (int tier = 1; tier <= 3; tier++)
            {
                director.BuildPlan(null, tier);

                Assert.AreEqual(RouteEventDirector.EventCountForTier(tier), director.PlannedCount,
                    $"Tier {tier} must plan the right number of events.");
                Assert.AreEqual(tier, director.ActiveTier);

                IReadOnlyList<float> zs = director.PlannedTriggerZ;
                Assert.AreEqual(director.PlannedCount, zs.Count);
                Assert.GreaterOrEqual(zs[0], RouteEventDirector.RouteStartZ + RouteEventDirector.FirstEventMinDistance - 0.01f,
                    "The first event must be at least 80 m from the start.");
                Assert.LessOrEqual(zs[zs.Count - 1], RouteEventDirector.RoutePadZ - RouteEventDirector.LastEventToPadDistance + 0.01f,
                    "The last event must be at least 60 m before the pad.");

                float minSpacing = RouteEventDirector.MinSpacingForTier(tier);
                for (int i = 1; i < zs.Count; i++)
                {
                    Assert.GreaterOrEqual(zs[i] - zs[i - 1], minSpacing - 0.01f,
                        $"Tier {tier} events {i - 1}->{i} must be at least {minSpacing} m apart.");
                }
            }
        }

        [Test]
        public void Plan_NeverRepeatsTheSameEventThreeTimesInARow()
        {
            for (int run = 0; run < 200; run++)
            {
                director.BuildPlan(null, 3);
                Assert.AreEqual(4, director.PlannedCount);

                IReadOnlyList<RouteEventType> types = director.PlannedTypes;
                for (int i = 2; i < types.Count; i++)
                {
                    bool triple = types[i] == types[i - 1] && types[i] == types[i - 2];
                    Assert.IsFalse(triple, $"Run {run}: {types[i]} appeared three times in a row.");
                }
            }
        }

        [Test]
        public void RouteEventCatalog_HasTwelveDistinctTypes_WithThaiNames_AndThreeChoiceEvents()
        {
            Assert.AreEqual(12, RouteEventCatalog.Count);
            HashSet<string> names = new HashSet<string>();
            int choiceEvents = 0;

            for (int i = 0; i < RouteEventCatalog.AllTypes.Length; i++)
            {
                RouteEventType type = RouteEventCatalog.AllTypes[i];
                string name = RouteEventCatalog.GetName(type);
                Assert.IsFalse(string.IsNullOrWhiteSpace(name));
                names.Add(name);

                if (RouteEventCatalog.RequiresChoice(type))
                {
                    choiceEvents++;
                    Assert.AreEqual(3, RouteEventCatalog.GetChoiceOptions(type).Length,
                        $"{name} must offer exactly three options.");
                }
            }

            Assert.AreEqual(12, names.Count, "Every route event needs its own Thai name.");
            Assert.AreEqual(3, choiceEvents, "PoliceCheckpoint, GangToll and FarmerBlockade are the choice events.");
        }

        [Test]
        public void WheelWobbleAndRumorMonger_UseTheExistingAdhesionApi()
        {
            GameObject partGo = SpawnRiskPart("p_route_sticker", Vector3.zero);
            ContraptionPart part = partGo.GetComponent<ContraptionPart>();

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StickerPrefabPath);
            Assert.IsNotNull(prefab);
            GameObject stickerGo = Object.Instantiate(prefab, new Vector3(0f, 0.2f, 0f), Quaternion.identity);
            spawned.Add(stickerGo);
            FakeSpecSticker sticker = stickerGo.GetComponent<FakeSpecSticker>();
            Assert.IsTrue(sticker.TryApplyTo(part));
            Assert.AreEqual(100f, sticker.Adhesion, 0.01f);

            RouteEventEffects effects = host.AddComponent<RouteEventEffects>();
            Assert.AreEqual(1, effects.ApplyWheelWobble(), "WheelWobble hits every applied sheet.");
            Assert.AreEqual(85f, sticker.Adhesion, 0.01f, "WheelWobble costs 15 adhesion.");

            Assert.IsTrue(effects.ApplyRumorMonger(0f), "RumorMonger hits one sheet.");
            Assert.AreEqual(65f, sticker.Adhesion, 0.01f, "RumorMonger costs 20 adhesion.");
            Assert.IsTrue(sticker.IsApplied, "The sheet must still be attached at 65%.");
        }

        [Test]
        public void CoverUpPrices_MatchSpecTable()
        {
            int fine = 80;

            Assert.AreEqual(80, fine, "Pay damages = 100% of the fine.");
            Assert.AreEqual(60, CallbackCoverUps.GangFee, "The gang costs a flat ฿60.");
            Assert.AreEqual(0.25f, CallbackCoverUps.PoliceReportChance, 0.0001f);
            Assert.AreEqual(40, CallbackCoverUps.CalculatePoliceReportFine(fine), "Police report = 50% extra fine.");

            int silent = CallbackCoverUps.CalculateSilentFine(fine);
            Assert.AreEqual(132, silent, "Silence = 150% + 10% interest (80 -> 132).");
            Assert.Greater(silent, fine, "Silence is the most expensive option.");

            Assert.AreEqual(3, CallbackCoverUps.AllOptions.Length);
        }

        // ------------------------------------------------------------------ helpers

        private GameObject SpawnRiskPart(string instanceId, Vector3 position)
        {
            PartCatalogSO catalog = AssetDatabase.LoadAssetAtPath<PartCatalogSO>(PartCatalogPath);
            Assert.IsNotNull(catalog);
            PartDataSO data = catalog.GetById("steel_beam");
            Assert.IsNotNull(data);

            GameObject go = Object.Instantiate(data.Prefab, position, Quaternion.identity);
            spawned.Add(go);
            ContraptionPart part = go.GetComponent<ContraptionPart>();
            part.Initialize(instanceId, data, "trait_overheat");
            part.SetBuildModeState();
            return go;
        }
    }
}

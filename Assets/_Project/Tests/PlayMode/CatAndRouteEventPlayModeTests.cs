using System.Collections;
using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay;
using ITGI.Gameplay.Cat;
using ITGI.Gameplay.Contracts;
using ITGI.Gameplay.Economy;
using ITGI.Gameplay.World;
using ITGI.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ITGI.Tests.PlayMode
{
    /// <summary>
    /// Cat_Care_Route_Events_And_CoverUp_v1 §E (PlayMode): the cat really sits on its cushion and grows,
    /// the route events really touch the stickers with the existing adhesion API, and a caught lie really
    /// opens the three cover-up options with the spec prices.
    /// </summary>
    public class CatAndRouteEventPlayModeTests
    {
        private const string StickerPrefabPath = "Assets/_Project/Prefabs/Props/PF_FakeSpecSticker.prefab";
        private const string PartCatalogPath = "Assets/_Project/Data/PartCatalog_M1.asset";

        private CatCareManager cat;
        private CatCompanion companion;
        private RouteEventDirector director;
        private RouteEventEffects effects;
        private CallbackComplaintManager callbacks;
        private EconomyManager economy;
        private HeatManager heat;

        private IEnumerator LoadScene()
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync("Vehicle_Sandbox", LoadSceneMode.Single);
            Assert.IsNotNull(loadOp);
            while (!loadOp.isDone) yield return null;
            yield return null;

            cat = Object.FindFirstObjectByType<CatCareManager>();
            companion = Object.FindFirstObjectByType<CatCompanion>();
            director = Object.FindFirstObjectByType<RouteEventDirector>();
            effects = Object.FindFirstObjectByType<RouteEventEffects>();
            callbacks = Object.FindFirstObjectByType<CallbackComplaintManager>();

            WorkshopController workshop = Object.FindFirstObjectByType<WorkshopController>();
            economy = workshop != null ? workshop.Economy : Object.FindFirstObjectByType<EconomyManager>();
            heat = workshop != null ? workshop.Heat : Object.FindFirstObjectByType<HeatManager>();

            Assert.IsNotNull(cat, "Vehicle_Sandbox must carry the CatCareManager.");
            Assert.IsNotNull(companion, "Vehicle_Sandbox must carry the CatCompanion.");
            Assert.IsNotNull(director, "Vehicle_Sandbox must carry the RouteEventDirector.");
            Assert.IsNotNull(effects, "Vehicle_Sandbox must carry the RouteEventEffects.");
            Assert.IsNotNull(callbacks, "Vehicle_Sandbox must carry the CallbackComplaintManager.");

            cat.SuppressSaving = true;
            yield return null;
        }

        [UnityTest]
        public IEnumerator CatSitsOnItsCushion_AndGrowsFatter()
        {
            yield return LoadScene();

            Transform cushion = companion.transform.Find("CatCushion");
            Transform visual = companion.transform.Find("CatModel");
            Assert.IsNotNull(cushion, "The cat must have a cushion.");
            Assert.IsNotNull(visual, "The cat must have a visible model.");

            Assert.Less(Mathf.Abs(cushion.position.y), 0.35f, "The cushion must sit on the workshop floor, not float.");
            Assert.GreaterOrEqual(visual.position.y, cushion.position.y - 0.02f, "The cat must sit on top of its cushion.");

            float baseScale = visual.localScale.x;
            cat.ApplyStatDelta(0, 25, 0);
            yield return null;

            Assert.Greater(visual.localScale.x, baseScale + 0.01f,
                $"A fatter cat must be visibly bigger (was {baseScale:F2}, now {visual.localScale.x:F2}).");
        }

        [UnityTest]
        public IEnumerator RouteEventDirector_PlansPerTier_AndFiresForcedWheelWobble()
        {
            yield return LoadScene();

            director.BuildPlan(null, 1);
            Assert.AreEqual(2, director.PlannedCount, "Tier 1 runs two events.");
            director.BuildPlan(null, 2);
            Assert.AreEqual(3, director.PlannedCount, "Tier 2 runs three events.");
            director.BuildPlan(null, 3);
            Assert.AreEqual(4, director.PlannedCount, "Tier 3 runs four events.");

            director.ForceFireEvent(RouteEventType.WheelWobble);
            yield return null;

            Assert.AreEqual(1, director.FiredCount, "The forced event must fire immediately.");
            Assert.GreaterOrEqual(director.ResolvedCount, 1, "WheelWobble resolves in the same frame.");
        }

        [UnityTest]
        public IEnumerator RouteEventEffects_UseTheExistingStickerAdhesion()
        {
            yield return LoadScene();

            PartCatalogSO catalog = Object.FindFirstObjectByType<WorkshopController>().PartCatalog;
            PartDataSO beam = catalog != null ? catalog.GetById("steel_beam") : null;
            Assert.IsNotNull(beam);

            GameObject partGo = Object.Instantiate(beam.Prefab, new Vector3(0f, 0.6f, 0f), Quaternion.identity);
            ContraptionPart part = partGo.GetComponent<ContraptionPart>();
            part.Initialize("p_route_play", beam, "trait_overheat");
            part.SetBuildModeState();

            GameObject prefab = Resources.Load<GameObject>("PF_FakeSpecSticker");
            GameObject stickerGo = prefab != null
                ? Object.Instantiate(prefab, new Vector3(0f, 0.9f, 0f), Quaternion.identity)
                : null;
            if (stickerGo == null)
            {
                stickerGo = new GameObject("PF_FakeSpecSticker_Test");
                stickerGo.transform.position = new Vector3(0f, 0.9f, 0f);
                stickerGo.AddComponent<BoxCollider>().size = new Vector3(0.26f, 0.16f, 0.02f);
                Rigidbody body = stickerGo.AddComponent<Rigidbody>();
                body.mass = 0.4f;
                stickerGo.AddComponent<FakeSpecSticker>();
            }

            FakeSpecSticker sticker = stickerGo.GetComponent<FakeSpecSticker>();
            sticker.Configure(FakeStickerGrade.AuthenticClaim100);
            Assert.IsTrue(sticker.TryApplyTo(part));
            Assert.AreEqual(100f, sticker.Adhesion, 0.01f);

            effects.ApplyWheelWobble();
            Assert.AreEqual(85f, sticker.Adhesion, 0.01f, "WheelWobble uses FakeSpecSticker.ApplyAdhesionLoss(-15).");

            effects.ApplyRumorMonger(0f);
            Assert.AreEqual(65f, sticker.Adhesion, 0.01f, "RumorMonger is another -20.");

            Object.Destroy(partGo);
            Object.Destroy(stickerGo);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CaughtLie_OffersThreeCoverUps_AndTheGangOptionChargesTheGangFee()
        {
            yield return LoadScene();

            int moneyBefore = economy.CurrentMoney;
            int heatBefore = heat.CurrentHeat;
            int repBefore = economy.CurrentReputation;

            callbacks.DelaySeconds = 0.1f;
            callbacks.EnqueueCallback("contract_01_dock_run", "ส่งด่วนท่าเรือ A", "บริษัทขนส่งท่าเรือ", 80, "coverup-a");
            Assert.IsTrue(callbacks.ForceOpenPendingCall());
            Assert.IsTrue(callbacks.AcceptCall());

            callbacks.ForcedRollForTest = 0f; // the customer catches the lie
            int worst = CallbackComplaints.GetWorstAnswerIndex(callbacks.ActiveCall.Kind);
            CallbackOutcome caught = callbacks.SubmitAnswer(worst);

            Assert.IsTrue(caught.IsCaught);
            Assert.AreEqual(CallbackCallState.AwaitingCoverUpChoice, callbacks.State,
                "A caught lie must open the cover-up card instead of fining automatically.");
            Assert.AreEqual(moneyBefore, economy.CurrentMoney, "Nothing is charged before the player picks an option.");

            CallbackOutcome gang = callbacks.ResolveCoverUp(CallbackCoverUpOption.SendGang, forcedRoll: 0.9f);

            Assert.AreEqual(-CallbackCoverUps.GangFee, gang.MoneyDelta, "The gang costs the flat fee, not the fine.");
            Assert.AreEqual(moneyBefore - CallbackCoverUps.GangFee, economy.CurrentMoney);
            Assert.AreEqual(heatBefore + 2, heat.CurrentHeat, "Sending the gang adds 2 heat.");
            Assert.AreEqual(repBefore - 10, economy.CurrentReputation, "Sending the gang costs 10 reputation.");
            Assert.AreEqual(0, callbacks.PendingPoliceReportFine, "No police report at roll 0.9.");
        }

        [UnityTest]
        public IEnumerator GangOption_PoliceReportRoll_LandsOnTheNextDay()
        {
            yield return LoadScene();

            int moneyBefore = economy.CurrentMoney;

            callbacks.DelaySeconds = 0.1f;
            callbacks.EnqueueCallback("contract_02_four_wheeler", "ตรวจสภาพรถ 4 ล้อ", "กรมการขนส่ง", 110, "coverup-b");
            Assert.IsTrue(callbacks.ForceOpenPendingCall());
            Assert.IsTrue(callbacks.AcceptCall());

            callbacks.ForcedRollForTest = 0f;
            int worst = CallbackComplaints.GetWorstAnswerIndex(callbacks.ActiveCall.Kind);
            callbacks.SubmitAnswer(worst);

            callbacks.ResolveCoverUp(CallbackCoverUpOption.SendGang, forcedRoll: 0.1f);

            Assert.AreEqual(55, callbacks.PendingPoliceReportFine, "A report banks 50% of a 110 fine for tomorrow.");
            Assert.AreEqual(moneyBefore - CallbackCoverUps.GangFee, economy.CurrentMoney, "Only the gang fee is paid today.");

            // The next day tick applies the banked police report.
            int moneyBeforeTick = economy.CurrentMoney;
            economy.AdvanceDay();
            yield return null;

            Assert.AreEqual(moneyBeforeTick - 55, economy.CurrentMoney,
                "The banked police-report fine is charged on the next day.");
            Assert.AreEqual(0, callbacks.PendingPoliceReportFine, "The banked fine is cleared after it is charged.");
        }
    }
}

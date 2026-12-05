using ITGI.Gameplay.Contracts;
using NUnit.Framework;
using UnityEngine;

namespace ITGI.Tests.Editor
{
    /// <summary>
    /// Post_Delivery_Callback_Lie_v1 §4 — the pure lie math: base catch chance, evidence/reputation/heat
    /// modifiers, clamping, forcedRoll determinism and complaint-kind weighting (§3).
    /// </summary>
    public class CallbackLieEvaluatorTests
    {
        private static CallbackEvidence Evidence(
            int intact = 0, int loose = 0, int detected = 0, int brokenJoints = 0, int overheat = 0,
            int reputation = 50, int heat = 0, int fine = 100)
        {
            return new CallbackEvidence
            {
                StickerIntactRiskParts = intact,
                LooseOrPeeledStickers = loose,
                DetectedPartCount = detected,
                BrokenJointCount = brokenJoints,
                OverheatPartCount = overheat,
                Reputation = reputation,
                Heat = heat,
                FineAmount = fine
            };
        }

        [Test]
        public void BaseCatchChance_FollowsLerpFormula_ForSmoothness90_55_20()
        {
            // baseCatch = Lerp(0.85, 0.10, smoothness / 100)
            Assert.AreEqual(0.175f, CallbackLieEvaluator.BaseCatchChance(90), 0.001f);
            Assert.AreEqual(0.4375f, CallbackLieEvaluator.BaseCatchChance(55), 0.001f);
            Assert.AreEqual(0.70f, CallbackLieEvaluator.BaseCatchChance(20), 0.001f);
            Assert.AreEqual(0.85f, CallbackLieEvaluator.BaseCatchChance(0), 0.001f);
            Assert.AreEqual(0.10f, CallbackLieEvaluator.BaseCatchChance(100), 0.001f);
        }

        [Test]
        public void EvidenceReputationAndHeatModifiers_AddAndSubtractCorrectly_AndClamp()
        {
            // Stickers still glued help the lie: -0.10 each, capped at -0.25.
            Assert.AreEqual(-0.10f, CallbackLieEvaluator.EvidenceModifier(CallbackComplaintKind.BurningSmell, Evidence(intact: 1)), 0.001f);
            Assert.AreEqual(-0.25f, CallbackLieEvaluator.EvidenceModifier(CallbackComplaintKind.BurningSmell, Evidence(intact: 6)), 0.001f);

            // Loose/peeled stickers hurt: +0.15.
            Assert.AreEqual(0.15f, CallbackLieEvaluator.EvidenceModifier(CallbackComplaintKind.BurningSmell, Evidence(loose: 2)), 0.001f);

            // A spec the customer already spotted only matters on a SpecMismatch complaint.
            Assert.AreEqual(0.10f, CallbackLieEvaluator.EvidenceModifier(CallbackComplaintKind.SpecMismatch, Evidence(detected: 1)), 0.001f);
            Assert.AreEqual(0f, CallbackLieEvaluator.EvidenceModifier(CallbackComplaintKind.RattleNoise, Evidence(detected: 1)), 0.001f);

            // Good reputation protects, bad reputation exposes, Heat 2+ adds pressure.
            Assert.AreEqual(-0.10f, CallbackLieEvaluator.ReputationModifier(60), 0.001f);
            Assert.AreEqual(0.10f, CallbackLieEvaluator.ReputationModifier(20), 0.001f);
            Assert.AreEqual(0f, CallbackLieEvaluator.ReputationModifier(45), 0.001f);
            Assert.AreEqual(0.10f, CallbackLieEvaluator.HeatModifier(2), 0.001f);
            Assert.AreEqual(0f, CallbackLieEvaluator.HeatModifier(1), 0.001f);

            // Clamp at 0.05 and 0.95.
            Assert.AreEqual(0.05f, CallbackLieEvaluator.ComputeCatchChance(
                CallbackComplaintKind.BurningSmell, 95, Evidence(intact: 5, reputation: 90)), 0.001f);
            Assert.AreEqual(0.95f, CallbackLieEvaluator.ComputeCatchChance(
                CallbackComplaintKind.SpecMismatch, 10, Evidence(loose: 3, detected: 2, reputation: 10, heat: 4)), 0.001f);
        }

        [Test]
        public void SmoothAnswer_WithCleanEvidence_AndHighReputation_DropsBelow15Percent()
        {
            CallbackEvidence evidence = Evidence(intact: 5, reputation: 75, heat: 0);
            float chance = CallbackLieEvaluator.ComputeCatchChance(CallbackComplaintKind.MissingPart, 89, evidence);

            Assert.Less(chance, 0.15f, $"A smooth lie with unbroken evidence should rarely be caught (got {chance:F3}).");
            Assert.AreEqual(0.05f, chance, 0.001f, "The clamp floor applies here.");
        }

        [Test]
        public void ObviousLie_WithExposedEvidence_AndHeat_GoesAbove85Percent()
        {
            CallbackEvidence evidence = Evidence(loose: 1, detected: 1, reputation: 15, heat: 2);
            float chance = CallbackLieEvaluator.ComputeCatchChance(CallbackComplaintKind.SpecMismatch, 18, evidence);

            Assert.Greater(chance, 0.85f, $"An obvious lie with evidence everywhere must almost always be caught (got {chance:F3}).");
        }

        [Test]
        public void ForcedRoll_MakesTheOutcomeDeterministic_AndAppliesSpecDeltas()
        {
            CallbackEvidence evidence = Evidence(fine: 200);

            // roll below catchChance -> caught
            CallbackOutcome caughtSmooth = CallbackLieEvaluator.Evaluate(
                CallbackComplaintKind.BurningSmell, 0, evidence, forcedRoll: 0f);
            Assert.IsTrue(caughtSmooth.IsCaught);
            Assert.IsFalse(caughtSmooth.Accepted);
            Assert.AreEqual(90, caughtSmooth.Smoothness);
            Assert.AreEqual(-80, caughtSmooth.MoneyDelta, "Smoothness >= 50 caught pays 40% of the fine.");
            Assert.AreEqual(1, caughtSmooth.HeatDelta);
            Assert.AreEqual(-8, caughtSmooth.ReputationDelta);

            CallbackOutcome caughtObvious = CallbackLieEvaluator.Evaluate(
                CallbackComplaintKind.BurningSmell, 2, evidence, forcedRoll: 0f);
            Assert.AreEqual(-200, caughtObvious.MoneyDelta, "Smoothness < 50 caught pays the full fine.");
            Assert.AreEqual(2, caughtObvious.HeatDelta);
            Assert.AreEqual(-14, caughtObvious.ReputationDelta);

            // roll above catchChance -> accepted
            CallbackOutcome accepted = CallbackLieEvaluator.Evaluate(
                CallbackComplaintKind.BurningSmell, 2, evidence, forcedRoll: 0.999f);
            Assert.IsTrue(accepted.Accepted);
            Assert.AreEqual(0, accepted.MoneyDelta);
            Assert.AreEqual(0, accepted.HeatDelta);
            Assert.AreEqual(2, accepted.ReputationDelta);

            // Missed call helper never touches money or heat.
            CallbackOutcome missed = CallbackOutcome.MissedCall();
            Assert.IsTrue(missed.WasMissed);
            Assert.AreEqual(0, missed.MoneyDelta);
            Assert.AreEqual(0, missed.HeatDelta);
            Assert.AreEqual(-3, missed.ReputationDelta);
        }

        [Test]
        public void PickKind_FollowsEvidenceWeights_AndNeverRepeatsThreeTimesInARow()
        {
            System.Random rng = new System.Random(12345);
            CallbackEvidence detectedEvidence = Evidence(detected: 2);
            int[] counts = new int[5];
            for (int i = 0; i < 4000; i++)
            {
                counts[(int)CallbackLieEvaluator.PickKind(detectedEvidence, -1, -1, rng)]++;
            }

            int specMismatch = counts[(int)CallbackComplaintKind.SpecMismatch];
            for (int i = 0; i < counts.Length; i++)
            {
                if (i == (int)CallbackComplaintKind.SpecMismatch) continue;
                Assert.Greater(specMismatch, counts[i],
                    $"DetectedPartCount > 0 must make SpecMismatch the most likely complaint (index {i} got {counts[i]}).");
            }

            // No three identical kinds in a row, walking the chain like the manager does.
            int last = -1;
            int secondLast = -1;
            for (int i = 0; i < 600; i++)
            {
                CallbackComplaintKind kind = CallbackLieEvaluator.PickKind(detectedEvidence, last, secondLast, rng);
                Assert.IsFalse((int)kind == last && (int)kind == secondLast,
                    "The same complaint must never be picked three times in a row.");
                secondLast = last;
                last = (int)kind;
            }
        }

        [Test]
        public void ComplaintCatalog_HasFiveKinds_ThreeAnswersEach_WithSpecSmoothness()
        {
            Assert.AreEqual(5, CallbackComplaints.AllKinds.Length);
            for (int k = 0; k < CallbackComplaints.AllKinds.Length; k++)
            {
                CallbackComplaintKind kind = CallbackComplaints.AllKinds[k];
                CallbackAnswer[] answers = CallbackComplaints.GetAnswers(kind);

                Assert.AreEqual(CallbackComplaints.AnswerCount, answers.Length, $"{kind} must offer 3 lies.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(CallbackComplaints.GetComplaintText(kind)));
                Assert.IsFalse(string.IsNullOrWhiteSpace(CallbackComplaints.GetDisplayName(kind)));

                int smooth = Mathf.Max(answers[0].Smoothness, Mathf.Max(answers[1].Smoothness, answers[2].Smoothness));
                int obvious = Mathf.Min(answers[0].Smoothness, Mathf.Min(answers[1].Smoothness, answers[2].Smoothness));
                Assert.That(smooth, Is.InRange(85, 90), $"{kind} must have one smooth lie (85-90).");
                Assert.That(obvious, Is.InRange(15, 25), $"{kind} must have one obvious lie (15-25).");
            }

            Assert.AreEqual(90, CallbackComplaints.GetSmoothness(CallbackComplaintKind.BurningSmell, 0));
            Assert.AreEqual(18, CallbackComplaints.GetSmoothness(CallbackComplaintKind.SpecMismatch, 2));
            Assert.AreEqual(0, CallbackComplaints.GetSmoothestAnswerIndex(CallbackComplaintKind.SpecMismatch));
            Assert.AreEqual(2, CallbackComplaints.GetWorstAnswerIndex(CallbackComplaintKind.SpecMismatch));
        }
    }
}

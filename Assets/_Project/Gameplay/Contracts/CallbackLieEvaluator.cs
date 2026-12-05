using System;
using UnityEngine;

namespace ITGI.Gameplay.Contracts
{
    /// <summary>
    /// What the delivery run left behind, captured the moment the contract was evaluated. It feeds both
    /// the complaint weighting (which lie the customer opens with) and the lie evaluation (how much
    /// evidence the player still has on their side).
    /// </summary>
    public struct CallbackEvidence
    {
        /// <summary>Black-market parts still covered by a sticker with adhesion >= 50%.</summary>
        public int StickerIntactRiskParts;

        /// <summary>Stickers that were lifting (adhesion &lt; 50%) or already peeled off.</summary>
        public int LooseOrPeeledStickers;

        /// <summary>Parts the customer could already see through at the delivery point.</summary>
        public int DetectedPartCount;

        /// <summary>Joints that broke during the delivery run.</summary>
        public int BrokenJointCount;

        /// <summary>Parts carrying an overheat trait / smoke cue.</summary>
        public int OverheatPartCount;

        public int Reputation;
        public int Heat;
        public int FineAmount;

        public static CallbackEvidence Empty => new CallbackEvidence
        {
            StickerIntactRiskParts = 0,
            LooseOrPeeledStickers = 0,
            DetectedPartCount = 0,
            BrokenJointCount = 0,
            OverheatPartCount = 0,
            Reputation = 50,
            Heat = 0,
            FineAmount = 80
        };
    }

    /// <summary>Resolved result of one callback lie, ready to apply to the economy/heat/reputation.</summary>
    public struct CallbackOutcome
    {
        public bool Accepted;
        public bool IsCaught;
        public bool WasMissed;
        public int Smoothness;
        public int MoneyDelta;
        public int HeatDelta;
        public int ReputationDelta;
        public float CatchChance;
        public float Roll;

        public static CallbackOutcome MissedCall(int reputationDelta = -3) => new CallbackOutcome
        {
            Accepted = false,
            IsCaught = false,
            WasMissed = true,
            Smoothness = 0,
            MoneyDelta = 0,
            HeatDelta = 0,
            ReputationDelta = reputationDelta,
            CatchChance = 0f,
            Roll = 0f
        };
    }

    /// <summary>
    /// Pure math behind the callback lie system (Post_Delivery_Callback_Lie_v1 §4). No Unity state, no
    /// side effects, optional forcedRoll so tests (and designers) can pin the outcome.
    /// </summary>
    public static class CallbackLieEvaluator
    {
        public const float MinCatchChance = 0.05f;
        public const float MaxCatchChance = 0.95f;

        /// <summary>Perfect sticky evidence can help at most this much.</summary>
        public const float MaxEvidenceBenefit = -0.25f;

        /// <summary>baseCatch = Lerp(0.85, 0.10, smoothness / 100).</summary>
        public static float BaseCatchChance(int smoothness)
        {
            return Mathf.Lerp(0.85f, 0.10f, Mathf.Clamp(smoothness, 0, 100) / 100f);
        }

        /// <summary>
        /// Stickers that are still stuck help the lie (-0.10 each, at most -0.25); loose/peeled stickers
        /// (+0.15) and a spec that was already spotted during a SpecMismatch complaint (+0.10) hurt it.
        /// </summary>
        public static float EvidenceModifier(CallbackComplaintKind kind, CallbackEvidence evidence)
        {
            float intactBenefit = Mathf.Max(MaxEvidenceBenefit, -0.10f * Mathf.Max(0, evidence.StickerIntactRiskParts));
            float loosePenalty = evidence.LooseOrPeeledStickers > 0 ? 0.15f : 0f;
            float detectedPenalty = (evidence.DetectedPartCount > 0 && kind == CallbackComplaintKind.SpecMismatch) ? 0.10f : 0f;
            return intactBenefit + loosePenalty + detectedPenalty;
        }

        public static float ReputationModifier(int reputation)
        {
            if (reputation >= 60) return -0.10f;
            if (reputation <= 20) return 0.10f;
            return 0f;
        }

        public static float HeatModifier(int heat)
        {
            return heat >= 2 ? 0.10f : 0f;
        }

        public static float ComputeCatchChance(CallbackComplaintKind kind, int smoothness, CallbackEvidence evidence)
        {
            float chance = BaseCatchChance(smoothness)
                           + EvidenceModifier(kind, evidence)
                           + ReputationModifier(evidence.Reputation)
                           + HeatModifier(evidence.Heat);
            return Mathf.Clamp(chance, MinCatchChance, MaxCatchChance);
        }

        /// <summary>
        /// Resolves one answer. roll &lt; catchChance means the customer catches the lie.
        /// Money is returned as a negative delta (fine) relative to the player's wallet.
        /// </summary>
        public static CallbackOutcome Evaluate(
            CallbackComplaintKind kind,
            int answerIndex,
            CallbackEvidence evidence,
            float? forcedRoll = null)
        {
            int smoothness = CallbackComplaints.GetSmoothness(kind, answerIndex);
            float catchChance = ComputeCatchChance(kind, smoothness, evidence);
            float roll = forcedRoll ?? UnityEngine.Random.value;

            CallbackOutcome outcome = new CallbackOutcome
            {
                Smoothness = smoothness,
                CatchChance = catchChance,
                Roll = roll
            };

            if (roll < catchChance)
            {
                outcome.Accepted = false;
                outcome.IsCaught = true;
                if (smoothness >= 50)
                {
                    outcome.MoneyDelta = -Mathf.RoundToInt(evidence.FineAmount * 0.40f);
                    outcome.HeatDelta = 1;
                    outcome.ReputationDelta = -8;
                }
                else
                {
                    outcome.MoneyDelta = -evidence.FineAmount;
                    outcome.HeatDelta = 2;
                    outcome.ReputationDelta = -14;
                }
            }
            else
            {
                outcome.Accepted = true;
                outcome.IsCaught = false;
                outcome.MoneyDelta = 0;
                outcome.HeatDelta = 0;
                outcome.ReputationDelta = 2;
            }

            return outcome;
        }

        /// <summary>
        /// Picks which complaint the customer opens with, weighted by what actually happened on the run
        /// (§3 rule). The same kind can never be picked three times in a row.
        /// </summary>
        public static CallbackComplaintKind PickKind(
            CallbackEvidence evidence,
            int lastKind = -1,
            int secondLastKind = -1,
            System.Random rng = null)
        {
            CallbackComplaintKind[] kinds = CallbackComplaints.AllKinds;
            float[] weights = new float[kinds.Length];
            for (int i = 0; i < weights.Length; i++) weights[i] = 1f;

            if (evidence.DetectedPartCount > 0)
            {
                weights[(int)CallbackComplaintKind.SpecMismatch] += 2.0f;
            }
            if (evidence.LooseOrPeeledStickers > 0)
            {
                weights[(int)CallbackComplaintKind.MissingPart] += 1.25f;
            }
            if (evidence.BrokenJointCount > 0)
            {
                weights[(int)CallbackComplaintKind.RattleNoise] += 1.25f;
                weights[(int)CallbackComplaintKind.BrokeAfterDelivery] += 1.0f;
            }
            if (evidence.OverheatPartCount > 0)
            {
                weights[(int)CallbackComplaintKind.BurningSmell] += 1.5f;
            }

            // Never the same complaint three times running.
            if (lastKind >= 0 && lastKind == secondLastKind && lastKind < weights.Length)
            {
                weights[lastKind] = 0f;
            }

            float total = 0f;
            for (int i = 0; i < weights.Length; i++) total += weights[i];
            if (total <= 0f)
            {
                return kinds[rng != null ? rng.Next(kinds.Length) : UnityEngine.Random.Range(0, kinds.Length)];
            }

            float pick = (rng != null ? (float)rng.NextDouble() : UnityEngine.Random.value) * total;
            float running = 0f;
            for (int i = 0; i < weights.Length; i++)
            {
                running += weights[i];
                if (pick < running)
                {
                    return kinds[i];
                }
            }

            return kinds[kinds.Length - 1];
        }
    }
}

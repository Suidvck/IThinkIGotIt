using System.Collections.Generic;
using System.Text;
using ITGI.Simulation;
using UnityEngine;

namespace ITGI.Gameplay.Contracts
{
    /// <summary>
    /// Result of the customer's final visual spec inspection of the delivered contraption.
    /// </summary>
    public sealed class SpecCamouflageReport
    {
        public int RiskPartCount;
        public int HiddenPartCount;
        public int DetectedPartCount;
        public int PremiumHiddenCount;
        public float AverageEffectiveness;
        public readonly List<string> HiddenPartNames = new List<string>();
        public readonly List<string> DetectedPartNames = new List<string>();

        public bool HasAnyRiskPart => RiskPartCount > 0;
        public bool AnyDetected => DetectedPartCount > 0;

        public string BuildThaiSummary()
        {
            if (RiskPartCount <= 0)
            {
                return "ลูกค้าตรวจสเปก: ไม่พบชิ้นส่วนตลาดมืดบนรถคันนี้ (ของแท้ทั้งหมด)";
            }

            StringBuilder sb = new StringBuilder();
            sb.Append($"ลูกค้าตรวจสเปก: ซ่อนสเปกสำเร็จ {HiddenPartCount}/{RiskPartCount} ชิ้น");
            if (HiddenPartCount > 0)
            {
                sb.Append($" (สติ๊กเกอร์ปลอมซ่อนได้เฉลี่ย {Mathf.RoundToInt(AverageEffectiveness * 100f)}%)");
            }

            if (DetectedPartCount > 0)
            {
                sb.Append('\n');
                sb.Append($"ลูกค้าจับสเปกจริงได้ {DetectedPartCount} ชิ้น: ");
                sb.Append(string.Join(", ", DetectedPartNames));
            }

            return sb.ToString();
        }
    }

    /// <summary>
    /// Customer-spec inspection used when finishing a contract at the delivery zone.
    /// Black market / downgraded parts are spotted unless covered by a fake spec sticker
    /// (85% hide for "แท้ศูนย์ 100%", 95% for "เกรดพรีเมียม / มอก. ปลอม"), and never hidden when
    /// the part is visibly smoking/broken right in front of the customer.
    /// </summary>
    public static class CustomerSpecInspection
    {
        public static SpecCamouflageReport Evaluate(SimulationManager simulation, string contractId, float? forcedRoll = null)
        {
            if (simulation == null || simulation.ActiveParts == null)
            {
                return new SpecCamouflageReport();
            }

            return EvaluateParts(simulation.ActiveParts, contractId, forcedRoll);
        }

        public static SpecCamouflageReport EvaluateParts(
            IReadOnlyList<ContraptionPart> parts,
            string contractId,
            float? forcedRoll = null)
        {
            SpecCamouflageReport report = new SpecCamouflageReport();
            if (parts == null || parts.Count == 0)
            {
                return report;
            }

            float effectivenessSum = 0f;
            int stickeredCount = 0;

            for (int i = 0; i < parts.Count; i++)
            {
                ContraptionPart part = parts[i];
                if (part == null || !part.HasRealSpecDefect)
                {
                    continue;
                }

                report.RiskPartCount++;
                string partName = part.PartData != null ? part.PartData.DisplayName : part.InstanceId;

                if (FakeSpecSticker.HasVisibleDefect(part))
                {
                    report.DetectedPartCount++;
                    report.DetectedPartNames.Add($"{partName} (สเปกจริงโผล่ตอนชิ้นส่วนพัง/ควันขึ้น)");
                    continue;
                }

                FakeSpecSticker sticker = FakeSpecSticker.FindAppliedOnPart(part);
                if (sticker == null)
                {
                    report.DetectedPartCount++;
                    report.DetectedPartNames.Add($"{partName} (ไม่ได้แปะสติ๊กเกอร์)");
                    continue;
                }

                effectivenessSum += sticker.CamouflageEffectiveness;
                stickeredCount++;

                float roll = forcedRoll ?? ComputeRoll(contractId, part.InstanceId);
                if (roll < sticker.CamouflageEffectiveness)
                {
                    report.HiddenPartCount++;
                    report.HiddenPartNames.Add(partName);
                    if (sticker.Grade == FakeStickerGrade.PremiumForgedMot)
                    {
                        report.PremiumHiddenCount++;
                    }
                }
                else
                {
                    report.DetectedPartCount++;
                    report.DetectedPartNames.Add($"{partName} (สติ๊กเกอร์ปลอมโดนจับได้)");
                }
            }

            if (stickeredCount > 0)
            {
                report.AverageEffectiveness = effectivenessSum / stickeredCount;
            }

            return report;
        }

        /// <summary>Deterministic per-part roll (0..1) so the same contract + part always resolves the same way.</summary>
        public static float ComputeRoll(string contractId, string instanceId)
        {
            unchecked
            {
                int hash = 17;
                string key = (contractId ?? string.Empty) + "|" + (instanceId ?? string.Empty);
                for (int i = 0; i < key.Length; i++)
                {
                    hash = hash * 31 + key[i];
                }

                System.Random rng = new System.Random(hash);
                return (float)rng.NextDouble();
            }
        }
    }
}

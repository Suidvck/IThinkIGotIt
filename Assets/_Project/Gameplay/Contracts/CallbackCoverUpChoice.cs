namespace ITGI.Gameplay.Contracts
{
    /// <summary>The three ways a player can handle a lie that just fell apart (§C).</summary>
    public enum CallbackCoverUpOption
    {
        PayDamages = 0,
        SendGang = 1,
        StaySilent = 2
    }

    /// <summary>
    /// Numbers and Thai copy for the "the lie broke — now what?" card
    /// (Cat_Care_Route_Events_And_CoverUp_v1 §C).
    /// </summary>
    public static class CallbackCoverUps
    {
        /// <summary>The thugs cost a flat fee instead of the customer fine.</summary>
        public const int GangFee = 60;

        /// <summary>Chance the customer goes to the police after a visit from the gang.</summary>
        public const float PoliceReportChance = 0.25f;

        /// <summary>"เงียบ" costs the fine at 150% plus interest.</summary>
        public const float SilentFineMultiplier = 1.5f;

        /// <summary>Extra 10% on top of the 150% for the interest the customer piles on.</summary>
        public const float SilentInterestRate = 0.10f;

        public static readonly CallbackCoverUpOption[] AllOptions =
        {
            CallbackCoverUpOption.PayDamages,
            CallbackCoverUpOption.SendGang,
            CallbackCoverUpOption.StaySilent
        };

        public static string GetLabel(CallbackCoverUpOption option)
        {
            switch (option)
            {
                case CallbackCoverUpOption.PayDamages: return "จ่ายค่าเสียหาย";
                case CallbackCoverUpOption.SendGang: return "ส่งแก๊งอันธพาลไปคุย";
                default: return "เงียบ ไม่สนใจ";
            }
        }

        public static string GetDetail(CallbackCoverUpOption option, int fineAmount)
        {
            switch (option)
            {
                case CallbackCoverUpOption.PayDamages:
                    return $"ค่าปรับ 100% = ฿{fineAmount} · ไม่มี Heat · ชื่อเสียง -5 (ปลอดภัยที่สุด)";
                case CallbackCoverUpOption.SendGang:
                    return $"ค่าแก๊ง ฿{GangFee} · ไม่จ่ายค่าปรับ · Heat +2 · ชื่อเสียง -10 · เสี่ยง 25% โดนแจ้งความ (Heat +1 และค่าปรับอีก 50% วันรุ่งขึ้น)";
                default:
                    return $"ค่าปรับ 150% + ดอกเบี้ย = ฿{CalculateSilentFine(fineAmount)} · Heat +2 · ชื่อเสียง -15";
            }
        }

        /// <summary>150% of the fine + 10% interest (rounded to the nearest baht).</summary>
        public static int CalculateSilentFine(int fineAmount)
        {
            float withInterest = fineAmount * SilentFineMultiplier * (1f + SilentInterestRate);
            return UnityEngine.Mathf.RoundToInt(withInterest);
        }

        /// <summary>Half of the fine the customer charges again after a police report.</summary>
        public static int CalculatePoliceReportFine(int fineAmount)
        {
            return UnityEngine.Mathf.RoundToInt(fineAmount * 0.5f);
        }
    }
}

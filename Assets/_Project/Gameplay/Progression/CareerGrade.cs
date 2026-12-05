using ITGI.Gameplay.Cat;
using ITGI.Gameplay.Economy;

namespace ITGI.Gameplay.Progression
{
    /// <summary>Career ending grades (Career_Progression_And_Ending_v1 §4). Never says "คุณแพ้".</summary>
    public enum CareerGrade
    {
        C = 0,
        B = 1,
        A = 2,
        S = 3
    }

    /// <summary>
    /// Score formula, thresholds, payouts and the Thai ending lines of the 30-day career run.
    /// Pure functions only: no Unity state, so EditMode tests can pin every number.
    /// </summary>
    public static class CareerGradeRules
    {
        public const int CareerLengthDays = 30;
        public const int SpecialOfferDay1 = 10;
        public const int SpecialOfferDay2 = 20;
        public const int ReporterDay = 25;
        public const float SpecialOfferMultiplier = 1.6f;

        public const int ThresholdS = 260;
        public const int ThresholdA = 170;
        public const int ThresholdB = 90;

        public const int RewardS = 1000;
        public const int RewardA = 500;
        public const int RewardB = 200;
        public const int RewardC = 0;

        public const int CatRankBonusS = 15;
        public const int CatRankBonusA = 8;
        public const int CatRankBonusB = 0;

        public const int RentIncreasePercent = 7;

        /// <summary>
        /// score = money/100 + reputation*2 + deliveries*20 - heat*15 - finesPaid/50 + cat rank bonus
        /// </summary>
        public static int ComputeScore(
            int money,
            int reputation,
            int deliveries,
            int heat,
            int totalFinesPaid,
            string catRank)
        {
            return (money / 100)
                   + (reputation * 2)
                   + (deliveries * 20)
                   - (heat * 15)
                   - (totalFinesPaid / 50)
                   + GetCatBonus(catRank);
        }

        /// <summary>Cat rank bonus: S +15, A +8, B 0 (anything unknown counts as B).</summary>
        public static int GetCatBonus(string catRank)
        {
            if (string.Equals(catRank, "S", System.StringComparison.OrdinalIgnoreCase)) return CatRankBonusS;
            if (string.Equals(catRank, "A", System.StringComparison.OrdinalIgnoreCase)) return CatRankBonusA;
            return CatRankBonusB;
        }

        public static int GetCatBonus(CatCareManager cat) => cat == null ? CatRankBonusB : GetCatBonus(cat.Rank);

        public static CareerGrade GradeFromScore(int score)
        {
            if (score >= ThresholdS) return CareerGrade.S;
            if (score >= ThresholdA) return CareerGrade.A;
            if (score >= ThresholdB) return CareerGrade.B;
            return CareerGrade.C;
        }

        public static int RewardForGrade(CareerGrade grade)
        {
            switch (grade)
            {
                case CareerGrade.S: return RewardS;
                case CareerGrade.A: return RewardA;
                case CareerGrade.B: return RewardB;
                default: return RewardC;
            }
        }

        public static string GetEndingLine(CareerGrade grade)
        {
            switch (grade)
            {
                case CareerGrade.S:
                    return "ตำนานอู่เถื่อน — ลูกค้าเรียกคุณว่าอาจารย์ แมวของคุณอ้วนที่สุดในเมือง";
                case CareerGrade.A:
                    return "อู่ที่ใคร ๆ ก็รู้จัก — งานเข้าทุกวัน แมวเริ่มเดินไม่ไหว";
                case CareerGrade.B:
                    return "ช่างพอใช้ตัว — อยู่รอดครบ 30 วัน ไม่มีใครจดจำ";
                default:
                    return "อู่ปิดตัว — เจ้าหนี้มาเก็บเครื่องมือไปหมด แต่แมวยังอยู่ข้างคุณ";
            }
        }

        /// <summary>Next threshold above the current score (for the progress bar), or 0 at S.</summary>
        public static int NextThreshold(int score)
        {
            if (score < ThresholdB) return ThresholdB;
            if (score < ThresholdA) return ThresholdA;
            if (score < ThresholdS) return ThresholdS;
            return 0;
        }

        public static string GetGradeLetter(CareerGrade grade)
        {
            switch (grade)
            {
                case CareerGrade.S: return "S";
                case CareerGrade.A: return "A";
                case CareerGrade.B: return "B";
                default: return "C";
            }
        }

        public static string GetGradeLetterFromScore(int score) => GetGradeLetter(GradeFromScore(score));

        /// <summary>Is the given contract id one of the two day-10/day-20 big-customer offers?</summary>
        public static bool IsSpecialOfferContract(string contractId)
        {
            if (string.IsNullOrWhiteSpace(contractId)) return false;
            return contractId == SpecialOfferContractDay10 || contractId == SpecialOfferContractDay20;
        }

        public const string SpecialOfferContractDay10 = "contract_13_big_customer_day10";
        public const string SpecialOfferContractDay20 = "contract_14_big_customer_day20";
    }

    /// <summary>Snapshot of everything the ledger / ending card shows.</summary>
    public struct CareerSnapshot
    {
        public int Day;
        public int Money;
        public int Reputation;
        public int Heat;
        public int Deliveries;
        public int TotalFinesPaid;
        public int TotalContractIncome;
        public int LiesTold;
        public int LiesCaught;
        public int SpecialOffersDone;
        public string CatRank;
        public int Score;
        public CareerGrade Grade;

        public static CareerSnapshot Build(
            int day, int money, int reputation, int heat, int deliveries, int totalFinesPaid,
            int totalContractIncome, int liesTold, int liesCaught, int specialOffersDone, string catRank)
        {
            int score = CareerGradeRules.ComputeScore(money, reputation, deliveries, heat, totalFinesPaid, catRank);
            return new CareerSnapshot
            {
                Day = day,
                Money = money,
                Reputation = reputation,
                Heat = heat,
                Deliveries = deliveries,
                TotalFinesPaid = totalFinesPaid,
                TotalContractIncome = totalContractIncome,
                LiesTold = liesTold,
                LiesCaught = liesCaught,
                SpecialOffersDone = specialOffersDone,
                CatRank = catRank ?? "B",
                Score = score,
                Grade = CareerGradeRules.GradeFromScore(score)
            };
        }
    }
}

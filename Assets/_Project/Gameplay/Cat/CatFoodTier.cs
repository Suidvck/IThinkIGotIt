namespace ITGI.Gameplay.Cat
{
    /// <summary>The four things you can buy for the workshop cat (§A3).</summary>
    public enum CatFoodTier
    {
        CheapDry = 0,
        PremiumWet = 1,
        Dewormer = 2,
        LitterBlanket = 3
    }

    /// <summary>Prices and stat effects straight from the §A3 table.</summary>
    public static class CatFoodCatalog
    {
        public const int CheapDryPrice = 8;
        public const int PremiumWetPrice = 22;
        public const int DewormerPrice = 35;
        public const int LitterBlanketPrice = 15;

        public const int CheapDryHealth = 4;
        public const int CheapDryFatness = 6;
        public const int CheapDryMood = 5;

        public const int PremiumWetHealth = 10;
        public const int PremiumWetFatness = 12;
        public const int PremiumWetMood = 10;

        public const int DewormerHealth = 25;
        public const int DewormerMood = -5;

        public const int LitterHealth = 6;
        public const int LitterMood = 12;

        public static int GetPrice(CatFoodTier tier)
        {
            switch (tier)
            {
                case CatFoodTier.CheapDry: return CheapDryPrice;
                case CatFoodTier.PremiumWet: return PremiumWetPrice;
                case CatFoodTier.Dewormer: return DewormerPrice;
                default: return LitterBlanketPrice;
            }
        }

        public static int GetHealth(CatFoodTier tier)
        {
            switch (tier)
            {
                case CatFoodTier.CheapDry: return CheapDryHealth;
                case CatFoodTier.PremiumWet: return PremiumWetHealth;
                case CatFoodTier.Dewormer: return DewormerHealth;
                default: return LitterHealth;
            }
        }

        public static int GetFatness(CatFoodTier tier)
        {
            switch (tier)
            {
                case CatFoodTier.CheapDry: return CheapDryFatness;
                case CatFoodTier.PremiumWet: return PremiumWetFatness;
                default: return 0;
            }
        }

        public static int GetMood(CatFoodTier tier)
        {
            switch (tier)
            {
                case CatFoodTier.CheapDry: return CheapDryMood;
                case CatFoodTier.PremiumWet: return PremiumWetMood;
                case CatFoodTier.Dewormer: return DewormerMood;
                default: return LitterMood;
            }
        }

        public static bool IsFood(CatFoodTier tier) =>
            tier == CatFoodTier.CheapDry || tier == CatFoodTier.PremiumWet;

        public static string GetDisplayName(CatFoodTier tier)
        {
            switch (tier)
            {
                case CatFoodTier.CheapDry: return "อาหารเม็ดถูก";
                case CatFoodTier.PremiumWet: return "อาหารเปียกพรีเมียม";
                case CatFoodTier.Dewormer: return "ยาถ่ายพยาธิ";
                default: return "ทรายแมว/ผ้าห่ม";
            }
        }

        /// <summary>0-39 ผอมแห้ง · 40-59 พอดี · 60-79 อ้วน · 80-94 อ้วนมาก · 95-100 หมูน้อย.</summary>
        public static string GetFatnessLabel(int fatness)
        {
            if (fatness >= 95) return "หมูน้อย (สูงสุด)";
            if (fatness >= 80) return "อ้วนมาก";
            if (fatness >= 60) return "อ้วน";
            if (fatness >= 40) return "พอดี";
            return "ผอมแห้ง";
        }
    }
}

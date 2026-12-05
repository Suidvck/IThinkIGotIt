namespace ITGI.Gameplay.World
{
    /// <summary>12 route events (Cat_Care_Route_Events_And_CoverUp_v1 §B2).</summary>
    public enum RouteEventType
    {
        OilSlick = 0,
        CrosswindGust = 1,
        PotholePatch = 2,
        FallenBales = 3,
        PoliceCheckpoint = 4,
        GangToll = 5,
        FarmerBlockade = 6,
        WheelWobble = 7,
        SuddenRain = 8,
        CatOnLap = 9,
        CatEscapes = 10,
        RumorMonger = 11
    }

    public enum RouteEventCategory
    {
        Driving = 0,
        Social = 1,
        Mechanical = 2,
        Cat = 3
    }

    /// <summary>Thai copy, category, duration and choice options for each route event.</summary>
    public static class RouteEventCatalog
    {
        public const int Count = 12;

        public static readonly RouteEventType[] AllTypes =
        {
            RouteEventType.OilSlick,
            RouteEventType.CrosswindGust,
            RouteEventType.PotholePatch,
            RouteEventType.FallenBales,
            RouteEventType.PoliceCheckpoint,
            RouteEventType.GangToll,
            RouteEventType.FarmerBlockade,
            RouteEventType.WheelWobble,
            RouteEventType.SuddenRain,
            RouteEventType.CatOnLap,
            RouteEventType.CatEscapes,
            RouteEventType.RumorMonger
        };

        public static string GetName(RouteEventType type)
        {
            switch (type)
            {
                case RouteEventType.OilSlick: return "น้ำมันรั่ว";
                case RouteEventType.CrosswindGust: return "ลมกระโชก";
                case RouteEventType.PotholePatch: return "หลุมบ่อ";
                case RouteEventType.FallenBales: return "ฟางม้วนตกถนน";
                case RouteEventType.PoliceCheckpoint: return "ด่านตรวจ";
                case RouteEventType.GangToll: return "แก๊งเก็บส่วย";
                case RouteEventType.FarmerBlockade: return "รถไถขวางทาง";
                case RouteEventType.WheelWobble: return "ล้อสั่น";
                case RouteEventType.SuddenRain: return "ฝนตกหนัก";
                case RouteEventType.CatOnLap: return "แมวกระโดดขึ้นตัก";
                case RouteEventType.CatEscapes: return "แมวกระโดดลงจากรถ";
                default: return "คนสืบเรื่องถ่ายรูป";
            }
        }

        public static RouteEventCategory GetCategory(RouteEventType type)
        {
            switch (type)
            {
                case RouteEventType.PoliceCheckpoint:
                case RouteEventType.GangToll:
                case RouteEventType.FarmerBlockade:
                    return RouteEventCategory.Social;
                case RouteEventType.WheelWobble:
                case RouteEventType.SuddenRain:
                case RouteEventType.RumorMonger:
                    return RouteEventCategory.Mechanical;
                case RouteEventType.CatOnLap:
                case RouteEventType.CatEscapes:
                    return RouteEventCategory.Cat;
                default:
                    return RouteEventCategory.Driving;
            }
        }

        /// <summary>How long the observable effect lasts (seconds). 0 = instant / handled elsewhere.</summary>
        public static float GetDuration(RouteEventType type)
        {
            switch (type)
            {
                case RouteEventType.OilSlick: return 4f;
                case RouteEventType.CrosswindGust: return 3f;
                case RouteEventType.PotholePatch: return 2f;
                case RouteEventType.SuddenRain: return 25f;
                case RouteEventType.CatOnLap: return 3f;
                case RouteEventType.CatEscapes: return 10f;
                default: return 0f;
            }
        }

        /// <summary>The three social events open the choice card (§B3).</summary>
        public static bool RequiresChoice(RouteEventType type) =>
            type == RouteEventType.PoliceCheckpoint ||
            type == RouteEventType.GangToll ||
            type == RouteEventType.FarmerBlockade;

        public static string GetPrompt(RouteEventType type)
        {
            switch (type)
            {
                case RouteEventType.PoliceCheckpoint: return "ด่านตรวจข้างหน้า — จะทำยังไงดี?";
                case RouteEventType.GangToll: return "แก๊งเก็บส่วยปิดทาง — จ่ายหรือไม่จ่าย?";
                default: return "รถไถขวางทางอยู่ — รอหรือชน?";
            }
        }

        public static string[] GetChoiceOptions(RouteEventType type)
        {
            switch (type)
            {
                case RouteEventType.PoliceCheckpoint:
                    return new[] { "ยอมให้ตรวจ 6 วิ", "อ้อมเลี่ยง", "จ่ายใต้โต๊ะ ฿40" };
                case RouteEventType.GangToll:
                    return new[] { "จ่าย ฿40", "ไม่จ่าย ให้มันไล่", "เรียกตำรวจ" };
                default:
                    return new[] { "รอ 8 วิ", "ชนเลย", "เดินไปขอทาง" };
            }
        }

        public static bool IsCatEvent(RouteEventType type) =>
            GetCategory(type) == RouteEventCategory.Cat;
    }
}

using System.Collections.Generic;

namespace ITGI.Gameplay.Contracts
{
    /// <summary>The five kinds of complaint a customer can call back about after a delivery.</summary>
    public enum CallbackComplaintKind
    {
        BurningSmell = 0,
        SpecMismatch = 1,
        RattleNoise = 2,
        BrokeAfterDelivery = 3,
        MissingPart = 4
    }

    /// <summary>One of the three lies the player can answer with. Smoothness is hidden until the call ends.</summary>
    public sealed class CallbackAnswer
    {
        public readonly string Text;
        public readonly int Smoothness;

        public CallbackAnswer(string text, int smoothness)
        {
            Text = text;
            Smoothness = smoothness;
        }
    }

    /// <summary>
    /// Static data for the post-delivery callback system (Post_Delivery_Callback_Lie_v1 §3):
    /// 5 complaint kinds x 3 answers, one smooth (85-90), one mid (50-60) and one obvious (15-25).
    /// </summary>
    public static class CallbackComplaints
    {
        public const int AnswerCount = 3;

        private static readonly Dictionary<CallbackComplaintKind, string> DisplayNames = new Dictionary<CallbackComplaintKind, string>
        {
            { CallbackComplaintKind.BurningSmell, "กลิ่นไหม้ / ควันลอย" },
            { CallbackComplaintKind.SpecMismatch, "อะไหล่ไม่ตรงสเปก" },
            { CallbackComplaintKind.RattleNoise, "ขับแล้วสั่น / ดังผิดปกติ" },
            { CallbackComplaintKind.BrokeAfterDelivery, "เอาไปใช้แล้วพัง" },
            { CallbackComplaintKind.MissingPart, "ชิ้นส่วนไม่ครบ" }
        };

        private static readonly Dictionary<CallbackComplaintKind, string> ComplaintTexts = new Dictionary<CallbackComplaintKind, string>
        {
            {
                CallbackComplaintKind.BurningSmell,
                "\"พอลองขับกลับบ้านได้แป๊บเดียว มีกลิ่นไหม้ลอยเข้ามาในห้องโดยสาร\nแถมมีควันจาง ๆ ขึ้นจากห้องเครื่องด้วย\nนี่มันรถหรือเตาปิ้งย่างกันแน่\""
            },
            {
                CallbackComplaintKind.SpecMismatch,
                "\"ผมเอารถไปให้ช่างข้างบ้านดู เขาบอกว่าอะไหล่หลายจุดไม่ใช่ของแท้\nไม่ตรงกับสเปกที่คุยกันไว้ตอนแรกเลย\nนี่มันของตลาดมืดหรือเปล่า\""
            },
            {
                CallbackComplaintKind.RattleNoise,
                "\"ขับเกินสี่สิบแล้วรถสั่นทั้งคัน มีเสียงกุกกักจากช่วงล่างตลอด\nตอนออกรถจากอู่ก็ไม่ได้เป็นขนาดนี้นะ\nมันดังผิดปกติจริง ๆ\""
            },
            {
                CallbackComplaintKind.BrokeAfterDelivery,
                "\"ใช้ไปได้วันเดียว ชิ้นส่วนมันหลุดออกมาตอนเลี้ยว\nโชคดีที่ยังไม่ชนใคร แต่นี่มันพังหลังส่งของเลยนะ\nรับผิดชอบด้วย\""
            },
            {
                CallbackComplaintKind.MissingPart,
                "\"ของที่ตกลงกันไว้มันไม่ครบ ชิ้นที่ผมจ่ายเงินไปเพิ่มหายไป\nผมตรวจลังแล้วก็ไม่มี ใบรับประกันก็ไม่เห็นมี\nของหายไปไหน\""
            }
        };

        private static readonly Dictionary<CallbackComplaintKind, CallbackAnswer[]> Answers = new Dictionary<CallbackComplaintKind, CallbackAnswer[]>
        {
            {
                CallbackComplaintKind.BurningSmell,
                new[]
                {
                    new CallbackAnswer("กลิ่นมาจากน้ำยาพ่นกันสนิมชุดใหม่ครับ อู่เราเพิ่งพ่นให้ทุกคัน 3 วันหายเอง", 90),
                    new CallbackAnswer("น่าจะกลิ่นจากท่อไอเสียรถคันข้างหน้าครับ", 55),
                    new CallbackAnswer("กลิ่นอะไรครับ ผมไม่ได้ขายรถให้คุณ", 20)
                }
            },
            {
                CallbackComplaintKind.SpecMismatch,
                new[]
                {
                    new CallbackAnswer("อะไหล่ล็อตนี้ผลิตจากโรงงานเดียวกับของแท้ครับ ต่างกันแค่เลขล็อตกับกล่อง", 88),
                    new CallbackAnswer("สติ๊กเกอร์พิมพ์ผิดครับ ตัวเครื่องจริงเป็นของแท้", 52),
                    new CallbackAnswer("พนักงานใหม่สลับของกันน่ะครับ ผมไม่รู้เรื่อง", 18)
                }
            },
            {
                CallbackComplaintKind.RattleNoise,
                new[]
                {
                    new CallbackAnswer("ช่วงล่างยังไม่เข้าเบรกอินครับ ขับอีก 3 วันเสียงจะหายไปเอง", 87),
                    new CallbackAnswer("ถนนช่วงนั้นมันขรุขระครับ ทุกคันก็สั่น", 55),
                    new CallbackAnswer("เสียงสั่นน่ะปกติของรถมือสองครับ", 22)
                }
            },
            {
                CallbackComplaintKind.BrokeAfterDelivery,
                new[]
                {
                    new CallbackAnswer("ตอนส่งมอบเราถ่ายวิดีโอตรวจรับไว้ครบครับ ตอนออกรถยังสมบูรณ์ทุกจุด น่าจะเกิดหลังรับไปแล้ว", 86),
                    new CallbackAnswer("อาจารย์ช่างบอกว่าเกิดจากคนขับลากเกียร์ครับ", 50),
                    new CallbackAnswer("พังเองไม่เกี่ยวกับเรา ส่งของแล้วจบ", 16)
                }
            },
            {
                CallbackComplaintKind.MissingPart,
                new[]
                {
                    new CallbackAnswer("ชิ้นนั้นถอดแยกใส่กล่องแนบใบรับประกันไปให้ต่างหากครับ อยู่ในลังเดียวกับคู่มือ", 89),
                    new CallbackAnswer("น่าจะหลุดระหว่างทางครับ ผมส่งอะไหล่ให้ใหม่ครึ่งราคา", 58),
                    new CallbackAnswer("ไม่เคยมีชิ้นนั้นตั้งแต่แรกครับ คุณจำผิด", 25)
                }
            }
        };

        public static readonly CallbackComplaintKind[] AllKinds =
        {
            CallbackComplaintKind.BurningSmell,
            CallbackComplaintKind.SpecMismatch,
            CallbackComplaintKind.RattleNoise,
            CallbackComplaintKind.BrokeAfterDelivery,
            CallbackComplaintKind.MissingPart
        };

        public static string GetDisplayName(CallbackComplaintKind kind) =>
            DisplayNames.TryGetValue(kind, out string name) ? name : kind.ToString();

        public static string GetComplaintText(CallbackComplaintKind kind) =>
            ComplaintTexts.TryGetValue(kind, out string text) ? text : string.Empty;

        public static CallbackAnswer[] GetAnswers(CallbackComplaintKind kind) =>
            Answers.TryGetValue(kind, out CallbackAnswer[] list) ? list : new CallbackAnswer[0];

        public static int GetSmoothness(CallbackComplaintKind kind, int answerIndex)
        {
            CallbackAnswer[] list = GetAnswers(kind);
            if (answerIndex < 0 || answerIndex >= list.Length)
            {
                return 0;
            }
            return list[answerIndex].Smoothness;
        }

        /// <summary>Index of the smoothest answer (the "good lie") for a complaint kind.</summary>
        public static int GetSmoothestAnswerIndex(CallbackComplaintKind kind)
        {
            CallbackAnswer[] list = GetAnswers(kind);
            int best = 0;
            for (int i = 1; i < list.Length; i++)
            {
                if (list[i].Smoothness > list[best].Smoothness) best = i;
            }
            return best;
        }

        /// <summary>Index of the most obvious lie for a complaint kind.</summary>
        public static int GetWorstAnswerIndex(CallbackComplaintKind kind)
        {
            CallbackAnswer[] list = GetAnswers(kind);
            int worst = 0;
            for (int i = 1; i < list.Length; i++)
            {
                if (list[i].Smoothness < list[worst].Smoothness) worst = i;
            }
            return worst;
        }
    }
}

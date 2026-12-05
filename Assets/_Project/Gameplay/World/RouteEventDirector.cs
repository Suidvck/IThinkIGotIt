using System.Collections.Generic;
using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay.Cat;
using ITGI.Gameplay.Contracts;
using ITGI.Gameplay.Economy;
using ITGI.Simulation;
using UnityEngine;

namespace ITGI.Gameplay.World
{
    /// <summary>
    /// Plans and fires the 2-4 route events of a delivery run
    /// (Cat_Care_Route_Events_And_CoverUp_v1 §B1): spacing 120/120/110 m, first event >= 80 m out,
    /// last event >= 60 m before the delivery pad, a 3 s warning banner, and a 5 s choice window for the
    /// three social events. Tests can force an event with <see cref="ForcedNextEventType"/>.
    /// </summary>
    public class RouteEventDirector : MonoBehaviour
    {
        public const float MinSpacingTier1 = 120f;
        public const float MinSpacingTier2 = 120f;
        public const float MinSpacingTier3 = 110f;
        public const float FirstEventMinDistance = 80f;
        public const float LastEventToPadDistance = 60f;
        public const float WarningDistanceMeters = 30f;
        /// <summary>Warning fires 3 s before the trigger, never closer than this many metres.</summary>
        public const float WarningLeadSeconds = 3f;
        public const float WarningMinLeadMeters = 10f;
        public const float ChoiceWindowSeconds = 5f;
        public const float RouteStartZ = 24f;
        public const float RoutePadZ = 604f;

        private sealed class PlannedEvent
        {
            public RouteEventType Type;
            public float TriggerZ;
            public bool Warned;
            public bool Fired;
            public bool Resolved;
        }

        [Header("Wiring")]
        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private ContractManager contractManager;
        [SerializeField] private RouteEventEffects effects;
        [SerializeField] private CatCareManager catCareManager;
        [SerializeField] private EconomyManager economyManager;
        [SerializeField] private HeatManager heatManager;
        [SerializeField] private AudioSource eventAudioSource;
        [SerializeField] private AudioClip alarmClip;

        [Header("Tuning")]
        [SerializeField] private bool eventsEnabled = true;

        private readonly List<PlannedEvent> plan = new List<PlannedEvent>();
        private readonly List<RouteEventType> recentTypes = new List<RouteEventType>();
        private PlannedEvent activeEvent;
        private float choiceDeadline;
        private bool choiceResolved;
        private int forcedTier = -1;

        public int PlannedCount => plan.Count;
        /// <summary>Trigger Z of each planned event, in order (tests assert spacing/limits).</summary>
        public IReadOnlyList<float> PlannedTriggerZ
        {
            get
            {
                List<float> result = new List<float>(plan.Count);
                for (int i = 0; i < plan.Count; i++) result.Add(plan[i].TriggerZ);
                return result;
            }
        }

        /// <summary>Type of each planned event, in order (tests assert the triple-repeat rule).</summary>
        public IReadOnlyList<RouteEventType> PlannedTypes
        {
            get
            {
                List<RouteEventType> result = new List<RouteEventType>(plan.Count);
                for (int i = 0; i < plan.Count; i++) result.Add(plan[i].Type);
                return result;
            }
        }
        public int FiredCount { get; private set; }
        public int ResolvedCount { get; private set; }
        public int ActiveTier { get; private set; }
        public RouteEventType? ForcedNextEventType { get; set; }
        public float? ForcedRoll { get; set; }
        public int ForcedTierForTest { get => forcedTier; set => forcedTier = value; }
        public bool HasActiveChoice => activeEvent != null && !choiceResolved &&
                                       RouteEventCatalog.RequiresChoice(activeEvent.Type);
        public float RemainingChoiceSeconds => Mathf.Max(0f, choiceDeadline - Time.time);

        public void ConfigureReferences(
            SimulationManager simulation,
            ContractManager contracts,
            RouteEventEffects eventEffects,
            CatCareManager cat,
            EconomyManager economy,
            HeatManager heat,
            AudioSource audioSource,
            AudioClip alarm)
        {
            simulationManager = simulation;
            contractManager = contracts;
            effects = eventEffects;
            catCareManager = cat;
            economyManager = economy;
            heatManager = heat;
            eventAudioSource = audioSource;
            alarmClip = alarm;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<ContractAcceptedEvent>(OnContractAccepted);
            EventBus.Subscribe<ContractEvaluatedEvent>(OnContractEvaluated);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ContractAcceptedEvent>(OnContractAccepted);
            EventBus.Unsubscribe<ContractEvaluatedEvent>(OnContractEvaluated);
        }

        private void OnContractAccepted(ContractAcceptedEvent evt)
        {
            if (!eventsEnabled)
            {
                return;
            }

            ContractSO contract = contractManager != null && contractManager.ContractCatalog != null
                ? contractManager.ContractCatalog.GetById(evt.ContractId)
                : null;

            BuildPlan(contract, forcedTier > 0 ? forcedTier : ResolveTier(contract));
        }

        private void OnContractEvaluated(ContractEvaluatedEvent evt)
        {
            ClearRun();
        }

        /// <summary>Contract tier 1..3. Derived from the number of conditions when the asset has no tier field.</summary>
        public static int ResolveTier(ContractSO contract)
        {
            if (contract == null)
            {
                return 1;
            }

            int conditions = contract.Conditions != null ? contract.Conditions.Count : 0;
            if (conditions >= 4) return 3;
            if (conditions >= 2) return 2;
            return 1;
        }

        public static int EventCountForTier(int tier)
        {
            if (tier >= 3) return 4;
            if (tier == 2) return 3;
            return 2;
        }

        public static float MinSpacingForTier(int tier) =>
            tier >= 3 ? MinSpacingTier3 : (tier == 2 ? MinSpacingTier2 : MinSpacingTier1);

        /// <summary>Builds the per-run plan (public so tests can inspect spacing without driving).</summary>
        public void BuildPlan(ContractSO contract, int tier)
        {
            plan.Clear();
            recentTypes.Clear();
            activeEvent = null;
            choiceResolved = false;
            FiredCount = 0;
            ResolvedCount = 0;
            ActiveTier = Mathf.Clamp(tier, 1, 3);

            int count = EventCountForTier(ActiveTier);
            float minSpacing = MinSpacingForTier(ActiveTier);
            float firstZ = RouteStartZ + FirstEventMinDistance;
            float lastZ = RoutePadZ - LastEventToPadDistance;
            float usable = Mathf.Max(minSpacing, lastZ - firstZ);

            float spacing = count > 1 ? Mathf.Max(minSpacing, usable / (count - 1)) : 0f;

            System.Random rng = new System.Random(System.Environment.TickCount);
            for (int i = 0; i < count; i++)
            {
                float z = firstZ + spacing * i;
                if (z > lastZ) z = lastZ;

                RouteEventType type = ForcedNextEventType.HasValue && i == 0
                    ? ForcedNextEventType.Value
                    : PickType(rng);

                plan.Add(new PlannedEvent { Type = type, TriggerZ = z });
                Remember(type);
            }

            ForcedNextEventType = null;

            if (plan.Count > 0)
            {
                plan[0].TriggerZ = Mathf.Max(plan[0].TriggerZ, firstZ);
            }
        }

        /// <summary>Fires a specific event immediately (test/dev hook) without waiting for the vehicle.</summary>
        public void ForceFireEvent(RouteEventType type)
        {
            plan.Clear();
            activeEvent = null;
            choiceResolved = false;
            ForcedNextEventType = null;

            PlannedEvent forced = new PlannedEvent { Type = type, TriggerZ = CurrentVehicleZ };
            plan.Add(forced);
            Fire(forced);
        }

        public void ClearRun()
        {
            // A contract can be evaluated while a choice card is still open: publish its resolution
            // first, otherwise the card stays on screen with no way to close it.
            if (activeEvent != null && !choiceResolved)
            {
                Resolve(activeEvent.Type, -1, $"{RouteEventCatalog.GetName(activeEvent.Type)} จบไปพร้อมสัญญา");
            }

            plan.Clear();
            activeEvent = null;
            choiceResolved = false;
            effects?.ClearAll();
            recentTypes.Clear();
        }

        // ------------------------------------------------------------------ ticking

        private void Update()
        {
            if (!eventsEnabled)
            {
                return;
            }

            if (simulationManager == null || simulationManager.CurrentMode != WorkshopMode.Simulate)
            {
                return;
            }

            if (effects == null || plan.Count == 0)
            {
                return;
            }

            float z = CurrentVehicleZ;
            if (z <= 0.5f)
            {
                return;
            }

            // §B1 warns 3 s ahead; derive the lead distance from the current speed so the banner
            // really shows ~3 s at any pace (never under WarningMinLeadMeters).
            float warningLead = Mathf.Max(WarningMinLeadMeters, CurrentVehicleSpeed * WarningLeadSeconds);

            for (int i = 0; i < plan.Count; i++)
            {
                PlannedEvent planned = plan[i];
                if (planned.Resolved) continue;

                if (!planned.Warned && z >= planned.TriggerZ - warningLead)
                {
                    planned.Warned = true;
                    PublishWarning(planned);
                }

                if (!planned.Fired && z >= planned.TriggerZ)
                {
                    Fire(planned);
                    break;
                }
            }

            TickActiveEvent();
        }

        private float CurrentVehicleZ
        {
            get
            {
                if (simulationManager == null || simulationManager.ActiveParts == null ||
                    simulationManager.ActiveParts.Count == 0)
                {
                    return 0f;
                }

                return simulationManager.CombinedCenterOfMass.z;
            }
        }

        private void TickActiveEvent()
        {
            if (activeEvent == null || choiceResolved)
            {
                return;
            }

            if (RouteEventCatalog.RequiresChoice(activeEvent.Type))
            {
                if (Time.time >= choiceDeadline)
                {
                    // §B3: no answer inside 5 s counts as picking the first option.
                    ResolveChoice(0, "หมดเวลา — ถือว่าเลือกตัวแรก");
                }
                return;
            }

            if (activeEvent.Type == RouteEventType.CatEscapes)
            {
                float speed = CurrentVehicleSpeed;
                if (speed < 1f)
                {
                    ResolveCatEscapes(true);
                }
                else if (Time.time >= choiceDeadline)
                {
                    ResolveCatEscapes(false);
                }
                return;
            }

            float duration = RouteEventCatalog.GetDuration(activeEvent.Type);
            if (duration <= 0f)
            {
                Resolve(activeEvent.Type, -1, $"{RouteEventCatalog.GetName(activeEvent.Type)} ผ่านไปแล้ว");
                return;
            }

            if (Time.time >= choiceDeadline)
            {
                Resolve(activeEvent.Type, -1, $"{RouteEventCatalog.GetName(activeEvent.Type)} สงบลงแล้ว");
            }
        }

        private float CurrentVehicleSpeed
        {
            get
            {
                if (simulationManager == null || simulationManager.ActiveParts == null) return 0f;
                for (int i = 0; i < simulationManager.ActiveParts.Count; i++)
                {
                    ContraptionPart part = simulationManager.ActiveParts[i];
                    if (part == null) continue;
                    Rigidbody body = part.Rigidbody;
                    if (body != null && !body.isKinematic) return body.linearVelocity.magnitude;
                }
                return 0f;
            }
        }

        // ------------------------------------------------------------------ firing

        private void PublishWarning(PlannedEvent planned)
        {
            EventBus.Publish(new RouteEventStartedEvent(
                (int)planned.Type,
                RouteEventCatalog.GetName(planned.Type),
                (int)RouteEventCatalog.GetCategory(planned.Type),
                planned.TriggerZ,
                true));

            if (eventAudioSource != null && alarmClip != null)
            {
                eventAudioSource.PlayOneShot(alarmClip, 0.7f);
            }
        }

        private void Fire(PlannedEvent planned)
        {
            planned.Fired = true;
            activeEvent = planned;
            choiceResolved = false;
            FiredCount++;

            RouteEventType type = planned.Type;
            // Choice events get the 5 s card window; everything else runs for its own duration
            // (CatEscapes gets the full 10 s to stop the car and grab the cat back).
            choiceDeadline = Time.time + (RouteEventCatalog.RequiresChoice(type)
                ? ChoiceWindowSeconds
                : Mathf.Max(0.5f, RouteEventCatalog.GetDuration(type)));

            EventBus.Publish(new RouteEventStartedEvent(
                (int)type,
                RouteEventCatalog.GetName(type),
                (int)RouteEventCatalog.GetCategory(type),
                planned.TriggerZ,
                false));

            // --- instant / physical effects
            switch (type)
            {
                case RouteEventType.OilSlick:
                case RouteEventType.CrosswindGust:
                case RouteEventType.PotholePatch:
                case RouteEventType.SuddenRain:
                case RouteEventType.CatOnLap:
                    effects?.BeginEffect(type);
                    if (type == RouteEventType.CatOnLap) catCareManager?.ApplyStatDelta(0, 0, 10);
                    break;

                case RouteEventType.FallenBales:
                    effects?.SpawnBalesOnRoad(CurrentVehicleZ + 25f);
                    Resolve(type, -1, "ฟางม้วนกลิ้งขวางถนน 3 ก้อน");
                    break;

                case RouteEventType.WheelWobble:
                {
                    int touched = effects != null ? effects.ApplyWheelWobble() : 0;
                    Resolve(type, -1, $"ล้อสั่นสะเทือน สติ๊กเกอร์ {touched} แผ่น adhesion -15");
                    break;
                }

                case RouteEventType.RumorMonger:
                {
                    bool hit = effects != null && effects.ApplyRumorMonger(ForcedRoll);
                    Resolve(type, -1, hit ? "ช่างภาพแอบถ่ายรูป สติ๊กเกอร์แผ่นหนึ่ง adhesion -20" : "ช่างภาพถ่ายรูปไป แต่ไม่มีสติ๊กเกอร์ให้เสีย");
                    break;
                }

                case RouteEventType.PoliceCheckpoint:
                case RouteEventType.GangToll:
                case RouteEventType.FarmerBlockade:
                {
                    string[] options = RouteEventCatalog.GetChoiceOptions(type);
                    EventBus.Publish(new RouteEventChoiceRequestedEvent(
                        (int)type,
                        RouteEventCatalog.GetName(type),
                        RouteEventCatalog.GetPrompt(type),
                        options[0], options[1], options[2]));
                    break;
                }

                case RouteEventType.CatEscapes:
                    EventBus.Publish(new WorkshopNotificationEvent("แมวกระโดดลงจากรถ! จอดให้ทันใน 10 วิ", isWarning: true));
                    break;
            }
        }

        // ------------------------------------------------------------------ resolution

        /// <summary>Player picked an option on the event choice card (0..2).</summary>
        public void ResolveChoice(int choiceIndex, string overrideSummary = null)
        {
            if (activeEvent == null || choiceResolved)
            {
                return;
            }

            choiceResolved = true;
            choiceIndex = Mathf.Clamp(choiceIndex, 0, 2);
            RouteEventType type = activeEvent.Type;
            string summary;

            switch (type)
            {
                case RouteEventType.PoliceCheckpoint:
                    summary = ResolveCheckpoint(choiceIndex);
                    break;

                case RouteEventType.GangToll:
                    summary = ResolveGangToll(choiceIndex);
                    break;

                case RouteEventType.FarmerBlockade:
                    summary = ResolveBlockade(choiceIndex);
                    break;

                default:
                    summary = $"เลือกตัวเลือกที่ {choiceIndex + 1}";
                    break;
            }

            Resolve(type, choiceIndex, overrideSummary ?? summary);
        }

        private string ResolveCheckpoint(int choice)
        {
            switch (choice)
            {
                case 0:
                {
                    // Search the sheets: a lifting sticker (or a lie already caught) means trouble.
                    bool suspicious = HasStickerBelowAdhesion(60f);
                    if (suspicious)
                    {
                        heatManager?.AddHeat(1, "Police checkpoint");
                        economyManager?.ChargeOrAddDebt(40, "Police checkpoint fine");
                        return "ตำรวจเจอสติ๊กเกอร์เผยอ — ค่าปรับ ฿40 และ Heat +1";
                    }
                    return "ตำรวจตรวจแล้วผ่านฉลุย";
                }
                case 1:
                    return "อ้อมเลี่ยงด่านตรวจ — ช้ากว่าเดิมแต่ไม่มีค่าปรับ";
                default:
                    economyManager?.ChargeOrAddDebt(40, "Police tea money");
                    return "จ่ายใต้โต๊ะ ฿40 ผ่านด่านไปเงียบ ๆ";
            }
        }

        private string ResolveGangToll(int choice)
        {
            switch (choice)
            {
                case 0:
                    economyManager?.ChargeOrAddDebt(40, "Gang toll");
                    return "จ่ายส่วยให้แก๊ง ฿40 ผ่านไปได้";
                case 1:
                {
                    bool hit = effects != null && effects.ApplyGangChaseHit(0.5f, ForcedRoll);
                    return hit
                        ? "ไม่จ่ายส่วย! แก๊งไล่ตามจนสติ๊กเกอร์แผ่นหนึ่งหลุด"
                        : "ไม่จ่ายส่วย หนีรอดไปได้แบบหวุดหวิด";
                }
                default:
                    heatManager?.AddHeat(1, "Called police on the gang");
                    return "เรียกตำรวจมาจัดการแก๊ง — Heat +1 แต่ปลอดภัย";
            }
        }

        private string ResolveBlockade(int choice)
        {
            switch (choice)
            {
                case 0:
                    return "จอดรอ 8 วิ รถไถค่อย ๆ หลบไป";
                case 1:
                {
                    bool broke = effects != null && effects.TryBreakRandomJoint(0.35f, ForcedRoll);
                    return broke ? "ชนรถไถ! ข้อต่อฉีกขาด" : "ชนรถไถแล้วดันผ่านไปได้ โชคดีที่รถไม่พัง";
                }
                default:
                    catCareManager?.ApplyStatDelta(0, 0, 5);
                    return "เดินไปขอทาง เจ้าของใจดีช่วยเข็นให้";
            }
        }

        private void ResolveCatEscapes(bool recovered)
        {
            if (activeEvent == null) return;

            if (recovered)
            {
                Resolve(RouteEventType.CatEscapes, 0, "จอดทันแล้ว รับแมวกลับขึ้นรถได้");
            }
            else
            {
                catCareManager?.ApplyStatDelta(0, -5, -20);
                Resolve(RouteEventType.CatEscapes, 1, "แมวหนีหายไปพักหนึ่ง — ความอ้วน -5 อารมณ์ -20");
            }
        }

        private void Resolve(RouteEventType type, int choiceIndex, string summary)
        {
            if (activeEvent != null && activeEvent.Type == type)
            {
                activeEvent.Resolved = true;
                plan.Remove(activeEvent);
                activeEvent = null;
            }

            ResolvedCount++;
            EventBus.Publish(new RouteEventResolvedEvent((int)type, choiceIndex, summary));
            EventBus.Publish(new WorkshopNotificationEvent(summary));
        }

        // ------------------------------------------------------------------ picking

        private RouteEventType PickType(System.Random rng)
        {
            List<RouteEventType> pool = new List<RouteEventType>();
            bool catRides = catCareManager == null || catCareManager.RidesAlong;

            for (int i = 0; i < RouteEventCatalog.AllTypes.Length; i++)
            {
                RouteEventType type = RouteEventCatalog.AllTypes[i];
                if (RouteEventCatalog.IsCatEvent(type) && !catRides) continue;
                if (IsTripleRepeat(type)) continue;
                pool.Add(type);
            }

            if (pool.Count == 0) pool.Add(RouteEventType.OilSlick);

            return pool[rng.Next(pool.Count)];
        }

        private bool IsTripleRepeat(RouteEventType type)
        {
            if (recentTypes.Count < 2) return false;
            return recentTypes[recentTypes.Count - 1] == type && recentTypes[recentTypes.Count - 2] == type;
        }

        private void Remember(RouteEventType type)
        {
            recentTypes.Add(type);
            if (recentTypes.Count > 4)
            {
                recentTypes.RemoveAt(0);
            }
        }

        private bool HasStickerBelowAdhesion(float threshold)
        {
            ITGI.Gameplay.FakeSpecSticker[] stickers =
                FindObjectsByType<ITGI.Gameplay.FakeSpecSticker>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < stickers.Length; i++)
            {
                if (stickers[i] != null && stickers[i].IsApplied && stickers[i].Adhesion < threshold)
                {
                    return true;
                }
            }
            return false;
        }
    }
}

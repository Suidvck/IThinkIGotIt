using System.Collections.Generic;
using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay.Economy;
using ITGI.Simulation;
using UnityEngine;

namespace ITGI.Gameplay.Contracts
{
    public enum CallbackCallState
    {
        None = 0,
        Ringing = 1,
        Answering = 2,
        Resolved = 3,
        /// <summary>The lie was caught: the player must pick a cover-up option before anything is applied.</summary>
        AwaitingCoverUpChoice = 4
    }

    /// <summary>
    /// Drives the post-delivery "customer calls back to complain" loop
    /// (Post_Delivery_Callback_Lie_v1 §2): listens for a passed contract (or a resolved dispute),
    /// queues one call per delivery run, waits 20 real seconds after the result modal closes, opens a
    /// ringing call, evaluates the lie the player picks, and applies the existing economy / heat /
    /// reputation systems (never AdvanceDay).
    /// </summary>
    public class CallbackComplaintManager : MonoBehaviour
    {
        public const float DefaultDelaySeconds = 20f;
        public const float DefaultRingSeconds = 12f;
        public const float DefaultAnswerSeconds = 20f;
        public const float DefaultCoverUpSeconds = 20f;
        public const int MaxQueuedCallbacks = 3;

        /// <summary>One queued callback. Evidence is captured the moment the delivery is evaluated.</summary>
        public sealed class PendingCallback
        {
            public string ContractId;
            public string ContractTitle;
            public string ClientName;
            public string QueueKey;
            public int FineAmount;
            public CallbackComplaintKind Kind;
            public CallbackEvidence Evidence;
            public float ReadyAtTime;
            public bool Opened;
            public bool Resolved;
        }

        [Header("Wiring")]
        [SerializeField] private WorkshopController workshopController;
        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private ContractManager contractManager;
        [SerializeField] private EconomyManager economyManager;
        [SerializeField] private HeatManager heatManager;
        [SerializeField] private AudioSource phoneAudioSource;
        [SerializeField] private AudioClip ringClip;
        [SerializeField] private AudioClip hangupClip;
        [SerializeField] private AudioClip sighClip;

        [Header("Tuning")]
        [SerializeField] private float delaySeconds = DefaultDelaySeconds;
        [SerializeField] private float ringSeconds = DefaultRingSeconds;
        [SerializeField] private float answerSeconds = DefaultAnswerSeconds;
        [SerializeField] private float coverUpSeconds = DefaultCoverUpSeconds;

        private readonly List<PendingCallback> queue = new List<PendingCallback>();
        private readonly HashSet<string> deliveredCallKeys = new HashSet<string>();
        private PendingCallback activeCall;
        private CallbackCallState state = CallbackCallState.None;
        private CallbackOutcome lastOutcome;
        private int answerIndexChosen = -1;
        private float ringDeadline;
        private float answerDeadline;
        private float coverUpDeadline;
        private int lastKindIndex = -1;
        private CallbackOutcome pendingCoverUpOutcome;
        private int pendingCoverUpAnswerIndex = -1;
        private int pendingPoliceReportFine;
        private int pendingPoliceReportHeat;
        private int lastSeenDay = -1;
        private int secondLastKindIndex = -1;
        private System.Random rng;

        /// <summary>Set by tests to pin the lie roll (roll &lt; catchChance == customer catches it).</summary>
        public float? ForcedRollForTest { get; set; }

        /// <summary>Extra scope for the built-in tests: force the ring/answer windows shorter or longer.</summary>
        public bool LogDebug { get; set; }

        public CallbackCallState State => state;
        public PendingCallback ActiveCall => activeCall;
        public PendingCallback PendingCall => activeCall;
        public int QueuedCount => queue.Count;
        public bool IsCallOpen => state == CallbackCallState.Ringing || state == CallbackCallState.Answering;
        public bool IsAwaitingCoverUp => state == CallbackCallState.AwaitingCoverUpChoice;
        public CallbackOutcome PendingCoverUpOutcome => pendingCoverUpOutcome;
        public int PendingPoliceReportFine => pendingPoliceReportFine;

        /// <summary>Set by tests so the "customer goes to the police" roll is deterministic.</summary>
        public float? ForcedCoverUpRollForTest { get; set; }
        public CallbackOutcome LastOutcome => lastOutcome;
        public int AnswerIndexChosen => answerIndexChosen;
        public float DelaySeconds
        {
            get => delaySeconds;
            set => delaySeconds = Mathf.Max(0f, value);
        }

        public float RingSeconds => ringSeconds;
        public float AnswerSeconds => answerSeconds;
        public float CoverUpSeconds
        {
            get => coverUpSeconds;
            set => coverUpSeconds = Mathf.Max(1f, value);
        }
        public float RemainingRingSeconds => Mathf.Max(0f, ringDeadline - Time.time);
        public float RemainingAnswerSeconds => Mathf.Max(0f, answerDeadline - Time.time);
        public float RemainingCoverUpSeconds => Mathf.Max(0f, coverUpDeadline - Time.time);

        public void ConfigureReferences(
            WorkshopController workshop,
            SimulationManager simulation,
            ContractManager contracts,
            EconomyManager economy,
            HeatManager heat,
            AudioSource phoneSource,
            AudioClip ring,
            AudioClip hangup,
            AudioClip sigh)
        {
            workshopController = workshop;
            simulationManager = simulation;
            contractManager = contracts;
            economyManager = economy;
            heatManager = heat;
            phoneAudioSource = phoneSource;
            ringClip = ring;
            hangupClip = hangup;
            sighClip = sigh;
        }

        private void Awake()
        {
            if (workshopController == null) workshopController = FindFirstObjectByType<WorkshopController>();
            if (simulationManager == null) simulationManager = FindFirstObjectByType<SimulationManager>();
            if (contractManager == null) contractManager = FindFirstObjectByType<ContractManager>();
            if (economyManager == null) economyManager = FindFirstObjectByType<EconomyManager>();
            if (heatManager == null) heatManager = FindFirstObjectByType<HeatManager>();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<ContractEvaluatedEvent>(OnContractEvaluated);
            EventBus.Subscribe<DisputeResolvedEvent>(OnDisputeResolved);
            EventBus.Subscribe<EconomyStateChangedEvent>(OnEconomyStateChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ContractEvaluatedEvent>(OnContractEvaluated);
            EventBus.Unsubscribe<DisputeResolvedEvent>(OnDisputeResolved);
            EventBus.Unsubscribe<EconomyStateChangedEvent>(OnEconomyStateChanged);
        }

        private void Update()
        {
            if (state == CallbackCallState.Ringing)
            {
                if (Time.time >= ringDeadline)
                {
                    // Nobody picked up within 12 s: missed call, reputation takes the hit.
                    ResolveMissedCall("ลูกค้าโทรมาหลายครั้งแล้วไม่ได้คุย — รีวิวแย่ลง");
                }
                return;
            }

            if (state == CallbackCallState.Answering)
            {
                if (Time.time >= answerDeadline)
                {
                    // Ran out of time on the answer phase: also counts as a missed call.
                    ResolveMissedCall("ปล่อยสายเงียบจนลูกค้าวางไปเอง — รีวิวแย่ลง");
                }
                return;
            }

            if (state == CallbackCallState.AwaitingCoverUpChoice)
            {
                // Soft-lock guard: never leave the run stuck on the cover-up card. After the window,
                // the safest (first) option, paying the damages, is picked automatically.
                if (Time.time >= coverUpDeadline)
                {
                    ResolveCoverUp(CallbackCoverUpOption.PayDamages);
                }
                return;
            }

            TryOpenNextQueuedCall();
        }

        // ------------------------------------------------------------------ event intake

        private void OnContractEvaluated(ContractEvaluatedEvent evt)
        {
            if (!evt.Passed)
            {
                return;
            }

            ContractSO contract = contractManager != null ? contractManager.ContractCatalog?.GetById(evt.ContractId) : null;
            int fine = contract != null ? contract.FineAmount : Mathf.Max(10, evt.FineAmount);
            string title = contract != null ? contract.Title : evt.Title;
            string client = contract != null ? contract.ClientName : "ลูกค้า";
            EnqueueCallback(evt.ContractId, title, client, fine, $"{(contractManager != null ? contractManager.CompletedCount : 0)}");
        }

        private void OnDisputeResolved(DisputeResolvedEvent evt)
        {
            ContractSO contract = contractManager != null ? contractManager.ContractCatalog?.GetById(evt.ContractId) : null;
            int fine = contract != null ? contract.FineAmount : 80;
            string title = contract != null ? contract.Title : evt.ContractId;
            string client = contract != null ? contract.ClientName : "ลูกค้า";
            EnqueueCallback(evt.ContractId, title, client, fine, $"dispute{Time.frameCount}");
        }

        /// <summary>Queues one callback. One call per (contractId + delivery run).</summary>
        public bool EnqueueCallback(string contractId, string contractTitle, string clientName, int fineAmount, string runToken)
        {
            if (string.IsNullOrWhiteSpace(contractId))
            {
                return false;
            }

            string key = $"{contractId}#{runToken}";
            if (deliveredCallKeys.Contains(key))
            {
                return false;
            }
            if (queue.Count >= MaxQueuedCallbacks)
            {
                return false;
            }

            deliveredCallKeys.Add(key);

            CallbackEvidence evidence = CaptureEvidence(contractId, fineAmount);
            CallbackComplaintKind kind = CallbackLieEvaluator.PickKind(evidence, lastKindIndex, secondLastKindIndex, Rng);
            secondLastKindIndex = lastKindIndex;
            lastKindIndex = (int)kind;

            queue.Add(new PendingCallback
            {
                ContractId = contractId,
                ContractTitle = contractTitle,
                ClientName = clientName,
                QueueKey = key,
                FineAmount = fineAmount,
                Kind = kind,
                Evidence = evidence,
                ReadyAtTime = -1f, // starts counting only after the result/dispute modal closes
                Opened = false,
                Resolved = false
            });

            if (LogDebug)
            {
                Debug.Log($"[ITGI Callback] queued for {contractId} kind={kind} fine={fineAmount} evidence={evidence.StickerIntactRiskParts}/{evidence.LooseOrPeeledStickers}/{evidence.DetectedPartCount}");
            }

            return true;
        }

        private System.Random Rng
        {
            get
            {
                if (rng == null) rng = new System.Random(System.Environment.TickCount);
                return rng;
            }
        }

        // ------------------------------------------------------------------ call lifecycle

        /// <summary>Opens the next queued call as soon as its 20 s delay has elapsed and no modal is up.</summary>
        public bool TryOpenNextQueuedCall()
        {
            if (activeCall != null || queue.Count == 0)
            {
                return false;
            }

            PendingCallback next = queue[0];
            if (!next.Opened)
            {
                // The 20 s wait starts only once the contract-result / dispute modal is closed.
                if (workshopController != null && workshopController.IsAnyModalOpen)
                {
                    return false;
                }

                if (next.ReadyAtTime < 0f)
                {
                    next.ReadyAtTime = Time.time + delaySeconds;
                    return false;
                }

                if (Time.time < next.ReadyAtTime)
                {
                    return false;
                }
            }

            OpenCall(next);
            return true;
        }

        /// <summary>Test/dev hook: open the queued call immediately, skipping the delay.</summary>
        public bool ForceOpenPendingCall()
        {
            if (activeCall != null || queue.Count == 0)
            {
                return false;
            }

            OpenCall(queue[0]);
            return true;
        }

        private void OpenCall(PendingCallback pending)
        {
            queue.Remove(pending);
            activeCall = pending;
            pending.Opened = true;
            state = CallbackCallState.Ringing;
            ringDeadline = Time.time + ringSeconds;
            PlayPhoneClip(ringClip, loop: true);

            EventBus.Publish(new CallbackCallOpenedEvent(
                pending.ContractId,
                pending.ContractTitle,
                pending.ClientName,
                (int)pending.Kind,
                CallbackComplaints.GetDisplayName(pending.Kind),
                CallbackComplaints.GetComplaintText(pending.Kind),
                ringSeconds,
                answerSeconds));

            EventBus.Publish(new WorkshopNotificationEvent($"สายเข้าจาก {pending.ClientName} — กดรับสายด่วน!", isWarning: true));
        }

        /// <summary>Player picked the phone up: ring stops, the 20 s answer window starts.</summary>
        public bool AcceptCall()
        {
            if (state != CallbackCallState.Ringing)
            {
                return false;
            }

            StopPhoneClip();
            state = CallbackCallState.Answering;
            answerDeadline = Time.time + answerSeconds;
            return true;
        }

        /// <summary>Player answers with one of the three lies. Returns the resolved outcome.</summary>
        public CallbackOutcome SubmitAnswer(int answerIndex)
        {
            if (activeCall == null || state != CallbackCallState.Answering)
            {
                return default;
            }

            answerIndex = Mathf.Clamp(answerIndex, 0, CallbackComplaints.AnswerCount - 1);
            answerIndexChosen = answerIndex;

            CallbackOutcome outcome = CallbackLieEvaluator.Evaluate(
                activeCall.Kind, answerIndex, activeCall.Evidence, ForcedRollForTest);

            StopPhoneClip();
            if (outcome.IsCaught)
            {
                // §C: a caught lie no longer fines automatically — the player chooses how to cover it up.
                if (sighClip != null) PlayPhoneClip(sighClip);

                pendingCoverUpOutcome = outcome;
                pendingCoverUpAnswerIndex = answerIndex;
                state = CallbackCallState.AwaitingCoverUpChoice;
                coverUpDeadline = Time.time + coverUpSeconds;

                EventBus.Publish(new CallbackCoverUpRequestedEvent(
                    activeCall.ContractId,
                    (int)activeCall.Kind,
                    activeCall.FineAmount,
                    outcome.Smoothness,
                    IsCatSofteningCustomer()));

                EventBus.Publish(new WorkshopNotificationEvent("ลูกค้าจับได้! เลือกวิธีปิดเรื่องด่วน", isWarning: true));
                return outcome;
            }

            ApplyOutcome(outcome);
            PlayPhoneClip(hangupClip);
            PublishResolved(outcome, answerIndex, false);
            return outcome;
        }

        /// <summary>
        /// Resolves the caught-lie card with one of the three cover-up options (§C).
        /// forcedRoll drives the 25% police-report roll of the gang option.
        /// </summary>
        public CallbackOutcome ResolveCoverUp(CallbackCoverUpOption option, float? forcedRoll = null)
        {
            if (state != CallbackCallState.AwaitingCoverUpChoice || activeCall == null)
            {
                return default;
            }

            int fine = activeCall.FineAmount;
            CallbackOutcome outcome = pendingCoverUpOutcome;
            outcome.MoneyDelta = 0;
            outcome.HeatDelta = 0;
            outcome.ReputationDelta = 0;

            bool policeReported = false;
            string summary;

            switch (option)
            {
                case CallbackCoverUpOption.PayDamages:
                    outcome.MoneyDelta = -fine;
                    outcome.ReputationDelta = -5;
                    summary = $"จ่ายค่าเสียหาย ฿{fine} จบเรื่องเงียบ ๆ";
                    break;

                case CallbackCoverUpOption.SendGang:
                {
                    outcome.MoneyDelta = -CallbackCoverUps.GangFee;
                    outcome.HeatDelta = 2;
                    outcome.ReputationDelta = -10;

                    int bankedFine = 0;
                    int bankedHeat = 0;
                    float roll = forcedRoll ?? ForcedCoverUpRollForTest ?? UnityEngine.Random.value;
                    outcome.Roll = roll;
                    if (roll < CallbackCoverUps.PoliceReportChance)
                    {
                        policeReported = true;
                        bankedFine = CallbackCoverUps.CalculatePoliceReportFine(fine);
                        bankedHeat = 1;
                        pendingPoliceReportFine += bankedFine;
                        pendingPoliceReportHeat += bankedHeat;
                    }

                    summary = policeReported
                        ? $"ส่งแก๊งไปคุย ค่าแก๊ง ฿{CallbackCoverUps.GangFee} — แต่ลูกค้าแจ้งความ! วันรุ่งขึ้น Heat +{bankedHeat} และโดนค่าปรับเพิ่ม ฿{bankedFine}"
                        : $"ส่งแก๊งไปคุย ค่าแก๊ง ฿{CallbackCoverUps.GangFee} ลูกค้าเงียบไปเลย";
                    break;
                }

                default:
                {
                    int silentFine = CallbackCoverUps.CalculateSilentFine(fine);
                    outcome.MoneyDelta = -silentFine;
                    outcome.HeatDelta = 2;
                    outcome.ReputationDelta = -15;
                    summary = $"เงียบไม่สนใจ ลูกค้าฟ้องเต็มจำนวน + ดอกเบี้ย ฿{silentFine}";
                    break;
                }
            }

            outcome.IsCaught = true;
            outcome.Accepted = false;
            ApplyOutcome(outcome);
            PlayPhoneClip(hangupClip);
            PublishResolved(outcome, pendingCoverUpAnswerIndex, false, summary);

            pendingCoverUpOutcome = default;
            pendingCoverUpAnswerIndex = -1;
            return outcome;
        }

        private void OnEconomyStateChanged(EconomyStateChangedEvent evt)
        {
            if (lastSeenDay < 0)
            {
                lastSeenDay = evt.Day;
                return;
            }

            if (evt.Day == lastSeenDay)
            {
                return;
            }

            lastSeenDay = evt.Day;

            // A police report filed the day before lands on the next day tick.
            if (pendingPoliceReportFine <= 0 && pendingPoliceReportHeat <= 0)
            {
                return;
            }

            if (pendingPoliceReportFine > 0)
            {
                economyManager?.ChargeOrAddDebt(pendingPoliceReportFine, "Police report fine");
            }
            if (pendingPoliceReportHeat > 0)
            {
                heatManager?.AddHeat(pendingPoliceReportHeat, "Police report");
            }

            EventBus.Publish(new WorkshopNotificationEvent(
                $"ลูกค้าแจ้งความเรื่องเมื่อวาน — ค่าปรับ ฿{pendingPoliceReportFine} Heat +{pendingPoliceReportHeat}",
                isWarning: true));

            pendingPoliceReportFine = 0;
            pendingPoliceReportHeat = 0;
        }

        /// <summary>True when the cat is fat enough (>= 70) to soften the customer — shown on the cover-up card.</summary>
        public bool IsCatSofteningCustomer()
        {
            ITGI.Gameplay.Cat.CatCareManager cat = FindFirstObjectByType<ITGI.Gameplay.Cat.CatCareManager>();
            return cat != null && cat.Fatness >= 70;
        }

        /// <summary>Player declines (or the ring times out): missed call.</summary>
        public CallbackOutcome DeclineCall()
        {
            return ResolveMissedCall("ลูกค้าโทรมาหลายครั้งแล้วไม่ได้คุย — รีวิวแย่ลง");
        }

        private CallbackOutcome ResolveMissedCall(string summary)
        {
            if (activeCall == null || state == CallbackCallState.Resolved)
            {
                return default;
            }

            CallbackOutcome outcome = CallbackOutcome.MissedCall();
            ApplyOutcome(outcome);
            StopPhoneClip();
            PlayPhoneClip(hangupClip);

            PublishResolved(outcome, -1, true, summary);
            return outcome;
        }

        private void PublishResolved(CallbackOutcome outcome, int answerIndex, bool wasMissed, string overrideSummary = null)
        {
            PendingCallback call = activeCall;
            state = CallbackCallState.Resolved;
            lastOutcome = outcome;
            if (call != null) call.Resolved = true;

            string summary = overrideSummary ?? BuildSummary(outcome, call);
            EventBus.Publish(new CallbackCallResolvedEvent(
                call != null ? call.ContractId : string.Empty,
                call != null ? (int)call.Kind : -1,
                answerIndex,
                outcome.Smoothness,
                outcome.Accepted,
                outcome.IsCaught,
                wasMissed,
                outcome.MoneyDelta,
                outcome.HeatDelta,
                outcome.ReputationDelta,
                summary,
                outcome.CatchChance));

            EventBus.Publish(new WorkshopNotificationEvent(summary, isWarning: !outcome.Accepted));
        }

        private static string BuildSummary(CallbackOutcome outcome, PendingCallback call)
        {
            if (outcome.WasMissed)
            {
                return "ลูกค้าโทรมาหลายครั้งแล้วไม่ได้คุย — รีวิวแย่ลง";
            }

            if (outcome.Accepted)
            {
                return "ลูกค้าเชื่อ วางสายไปแล้ว";
            }

            return outcome.Smoothness >= 50
                ? "ลูกค้าจับได้ ขู่ว่าจะฟ้อง"
                : "ลูกค้าจับได้ทันที แถมโพสต์รีวิว";
        }

        private void ApplyOutcome(CallbackOutcome outcome)
        {
            bool missed = outcome.WasMissed;
            if (!missed && outcome.MoneyDelta < 0)
            {
                economyManager?.ChargeOrAddDebt(-outcome.MoneyDelta, "Customer callback fine");
            }
            if (!missed && outcome.HeatDelta != 0)
            {
                heatManager?.AddHeat(outcome.HeatDelta, "Customer callback complaint");
            }
            if (outcome.ReputationDelta != 0)
            {
                economyManager?.ModifyReputation(outcome.ReputationDelta);
            }
            // Deliberately no AdvanceDay here: the callback is an "another day" flavour event, never a
            // day tick that could skew the contract schedule.
        }

        /// <summary>Closes the call card. Called by the UI once the player acknowledges the result.</summary>
        public void CloseResolvedCall()
        {
            if (state == CallbackCallState.Resolved)
            {
                activeCall = null;
                state = CallbackCallState.None;
                answerIndexChosen = -1;
            }
        }

        // ------------------------------------------------------------------ evidence

        private CallbackEvidence CaptureEvidence(string contractId, int fineAmount)
        {
            CallbackEvidence evidence = CallbackEvidence.Empty;
            evidence.FineAmount = fineAmount;
            evidence.Reputation = economyManager != null ? economyManager.CurrentReputation : 50;
            evidence.Heat = heatManager != null ? heatManager.CurrentHeat : 0;

            if (contractManager != null && contractManager.Telemetry != null)
            {
                evidence.BrokenJointCount = contractManager.Telemetry.BrokenJointCount;
            }

            IReadOnlyList<ContraptionPart> parts = simulationManager != null ? simulationManager.ActiveParts : null;
            if (parts != null)
            {
                for (int i = 0; i < parts.Count; i++)
                {
                    ContraptionPart part = parts[i];
                    if (part == null) continue;

                    HiddenTraitSO trait = part.ResolvedTrait;
                    if (trait != null && trait.TraitType == HiddenTraitType.Overheat)
                    {
                        evidence.OverheatPartCount++;
                    }
                    else if (trait == null && !string.IsNullOrEmpty(part.HiddenTraitId) &&
                             part.HiddenTraitId.ToLowerInvariant().Contains("overheat"))
                    {
                        evidence.OverheatPartCount++;
                    }

                    if (!part.HasRealSpecDefect)
                    {
                        continue;
                    }

                    FakeSpecSticker sticker = FakeSpecSticker.FindAppliedOnPart(part);
                    if (sticker == null)
                    {
                        continue;
                    }

                    if (sticker.Adhesion >= 50f)
                    {
                        evidence.StickerIntactRiskParts++;
                    }
                    else
                    {
                        evidence.LooseOrPeeledStickers++;
                    }
                }

                evidence.DetectedPartCount = CustomerSpecInspection.EvaluateParts(parts, contractId).DetectedPartCount;
            }

            FakeSpecSticker[] allStickers = FindObjectsByType<FakeSpecSticker>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int peeledInWorld = 0;
            for (int i = 0; i < allStickers.Length; i++)
            {
                if (allStickers[i] != null && !allStickers[i].IsApplied && allStickers[i].PeeledWhileDriving)
                {
                    peeledInWorld++;
                }
            }
            evidence.LooseOrPeeledStickers += peeledInWorld;

            return evidence;
        }

        // ------------------------------------------------------------------ audio

        private void PlayPhoneClip(AudioClip clip, bool loop = false)
        {
            if (phoneAudioSource == null || clip == null)
            {
                return;
            }

            phoneAudioSource.Stop();
            phoneAudioSource.clip = clip;
            phoneAudioSource.loop = loop;
            phoneAudioSource.volume = loop ? 0.55f : 0.85f;
            phoneAudioSource.Play();
        }

        private void StopPhoneClip()
        {
            if (phoneAudioSource == null)
            {
                return;
            }

            phoneAudioSource.loop = false;
            phoneAudioSource.Stop();
        }
    }
}

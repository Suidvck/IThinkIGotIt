using System;
using System.Collections.Generic;
using UnityEngine;

namespace ITGI.Core
{
    /// <summary>
    /// Lightweight typed publish/subscribe event bus for decoupled communication across assemblies.
    /// </summary>
    public static class EventBus
    {
        private static readonly Dictionary<Type, List<Delegate>> Subscribers = new Dictionary<Type, List<Delegate>>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSubsystemRegistration()
        {
            ClearAll();
        }

        public static void Subscribe<TEvent>(Action<TEvent> handler)
        {
            if (handler == null)
            {
                return;
            }

            Type eventType = typeof(TEvent);
            if (!Subscribers.TryGetValue(eventType, out List<Delegate> list))
            {
                list = new List<Delegate>();
                Subscribers[eventType] = list;
            }

            if (!list.Contains(handler))
            {
                list.Add(handler);
            }
        }

        public static void Unsubscribe<TEvent>(Action<TEvent> handler)
        {
            if (handler == null)
            {
                return;
            }

            Type eventType = typeof(TEvent);
            if (!Subscribers.TryGetValue(eventType, out List<Delegate> list))
            {
                return;
            }

            list.Remove(handler);
            if (list.Count == 0)
            {
                Subscribers.Remove(eventType);
            }
        }

        public static void Publish<TEvent>(TEvent eventData)
        {
            Type eventType = typeof(TEvent);
            if (!Subscribers.TryGetValue(eventType, out List<Delegate> list) || list.Count == 0)
            {
                return;
            }

            // Copy snapshot so subscribers can safely subscribe/unsubscribe during dispatch.
            Delegate[] snapshot = list.ToArray();
            for (int i = 0; i < snapshot.Length; i++)
            {
                if (snapshot[i] is Action<TEvent> callback)
                {
                    try
                    {
                        callback.Invoke(eventData);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogException(ex);
                    }
                }
            }
        }

        public static int GetSubscriberCount<TEvent>()
        {
            return Subscribers.TryGetValue(typeof(TEvent), out List<Delegate> list) ? list.Count : 0;
        }

        public static void ClearAll()
        {
            Subscribers.Clear();
        }
    }

    public readonly struct ModeChangedEvent
    {
        public readonly WorkshopMode PreviousMode;
        public readonly WorkshopMode CurrentMode;

        public ModeChangedEvent(WorkshopMode previousMode, WorkshopMode currentMode)
        {
            PreviousMode = previousMode;
            CurrentMode = currentMode;
        }
    }

    public readonly struct PartPlacedEvent
    {
        public readonly string InstanceId;
        public readonly string PartDataId;
        public readonly Vector3 Position;

        public PartPlacedEvent(string instanceId, string partDataId, Vector3 position)
        {
            InstanceId = instanceId;
            PartDataId = partDataId;
            Position = position;
        }
    }

    public readonly struct PartRemovedEvent
    {
        public readonly string InstanceId;
        public readonly string PartDataId;

        public PartRemovedEvent(string instanceId, string partDataId)
        {
            InstanceId = instanceId;
            PartDataId = partDataId;
        }
    }

    public readonly struct PartsWeldedEvent
    {
        public readonly string ConnectionId;
        public readonly string PartAId;
        public readonly string PartBId;
        public readonly Vector3 WeldWorldPoint;

        public PartsWeldedEvent(string connectionId, string partAId, string partBId, Vector3 weldWorldPoint)
        {
            ConnectionId = connectionId;
            PartAId = partAId;
            PartBId = partBId;
            WeldWorldPoint = weldWorldPoint;
        }
    }

    public readonly struct JointBrokenEvent
    {
        public readonly string ConnectionId;
        public readonly string PartAId;
        public readonly string PartBId;
        public readonly float BreakForce;

        public JointBrokenEvent(string connectionId, string partAId, string partBId, float breakForce)
        {
            ConnectionId = connectionId;
            PartAId = partAId;
            PartBId = partBId;
            BreakForce = breakForce;
        }
    }

    public readonly struct SelectedPartChangedEvent
    {
        public readonly string PartDataId;
        public readonly int SlotIndex;

        public SelectedPartChangedEvent(string partDataId, int slotIndex)
        {
            PartDataId = partDataId;
            SlotIndex = slotIndex;
        }
    }

    public readonly struct UndoRedoStateChangedEvent
    {
        public readonly bool CanUndo;
        public readonly bool CanRedo;
        public readonly int UndoCount;
        public readonly int RedoCount;

        public UndoRedoStateChangedEvent(bool canUndo, bool canRedo, int undoCount, int redoCount)
        {
            CanUndo = canUndo;
            CanRedo = canRedo;
            UndoCount = undoCount;
            RedoCount = redoCount;
        }
    }

    public readonly struct PlacementStatusChangedEvent
    {
        public readonly bool HasTargetSurface;
        public readonly bool IsValid;
        public readonly string StatusMessage;
        public readonly bool IsSnapAngleEnabled;
        public readonly float RotationAngle;

        public PlacementStatusChangedEvent(
            bool hasTargetSurface,
            bool isValid,
            string statusMessage,
            bool isSnapAngleEnabled,
            float rotationAngle)
        {
            HasTargetSurface = hasTargetSurface;
            IsValid = isValid;
            StatusMessage = statusMessage;
            IsSnapAngleEnabled = isSnapAngleEnabled;
            RotationAngle = rotationAngle;
        }
    }

    public readonly struct BlueprintSavedEvent
    {
        public readonly string BlueprintName;
        public readonly string FilePath;

        public BlueprintSavedEvent(string blueprintName, string filePath)
        {
            BlueprintName = blueprintName;
            FilePath = filePath;
        }
    }

    public readonly struct BlueprintLoadedEvent
    {
        public readonly string BlueprintName;
        public readonly int PartCount;
        public readonly int ConnectionCount;

        public BlueprintLoadedEvent(string blueprintName, int partCount, int connectionCount)
        {
            BlueprintName = blueprintName;
            PartCount = partCount;
            ConnectionCount = connectionCount;
        }
    }

    public readonly struct WorkshopNotificationEvent
    {
        public readonly string Message;
        public readonly bool IsWarning;

        public WorkshopNotificationEvent(string message, bool isWarning = false)
        {
            Message = message;
            IsWarning = isWarning;
        }
    }

    public readonly struct WiringModeChangedEvent
    {
        public readonly bool IsWiringMode;

        public WiringModeChangedEvent(bool isWiringMode)
        {
            IsWiringMode = isWiringMode;
        }
    }

    public readonly struct WireSelectionChangedEvent
    {
        public readonly string SourcePartId;
        public readonly string SourceDisplayName;
        public readonly string ActiveBinding;

        public WireSelectionChangedEvent(string sourcePartId, string sourceDisplayName, string activeBinding)
        {
            SourcePartId = sourcePartId;
            SourceDisplayName = sourceDisplayName;
            ActiveBinding = activeBinding;
        }
    }

    public readonly struct WireAddedEvent
    {
        public readonly string SourcePartId;
        public readonly string TargetPartId;
        public readonly string BindingName;

        public WireAddedEvent(string sourcePartId, string targetPartId, string bindingName)
        {
            SourcePartId = sourcePartId;
            TargetPartId = targetPartId;
            BindingName = bindingName;
        }
    }

    public readonly struct WireRemovedEvent
    {
        public readonly string SourcePartId;
        public readonly string TargetPartId;
        public readonly string BindingName;

        public WireRemovedEvent(string sourcePartId, string targetPartId, string bindingName)
        {
            SourcePartId = sourcePartId;
            TargetPartId = targetPartId;
            BindingName = bindingName;
        }
    }

    public readonly struct SeatOccupancyChangedEvent
    {
        public readonly bool IsSeated;
        public readonly string SeatPartId;
        public readonly Transform SeatTransform;

        public SeatOccupancyChangedEvent(bool isSeated, string seatPartId, Transform seatTransform)
        {
            IsSeated = isSeated;
            SeatPartId = seatPartId;
            SeatTransform = seatTransform;
        }
    }

    public readonly struct CameraModeChangedEvent
    {
        public readonly CameraViewMode ViewMode;

        public CameraModeChangedEvent(CameraViewMode viewMode)
        {
            ViewMode = viewMode;
        }
    }

    public readonly struct PartPurchasedEvent
    {
        public readonly string InstanceId;
        public readonly string PartDataId;
        public readonly int PricePaid;
        public readonly bool IsBlackMarket;
        public readonly int RemainingMoney;

        public PartPurchasedEvent(string instanceId, string partDataId, int pricePaid, bool isBlackMarket, int remainingMoney)
        {
            InstanceId = instanceId;
            PartDataId = partDataId;
            PricePaid = pricePaid;
            IsBlackMarket = isBlackMarket;
            RemainingMoney = remainingMoney;
        }
    }

    public readonly struct InventoryChangedEvent
    {
        public readonly int TotalOwnedCount;
        public readonly int AvailableCount;

        public InventoryChangedEvent(int totalOwnedCount, int availableCount)
        {
            TotalOwnedCount = totalOwnedCount;
            AvailableCount = availableCount;
        }
    }

    public readonly struct MoneyChangedEvent
    {
        public readonly int PreviousMoney;
        public readonly int CurrentMoney;

        public MoneyChangedEvent(int previousMoney, int currentMoney)
        {
            PreviousMoney = previousMoney;
            CurrentMoney = currentMoney;
        }
    }

    public readonly struct DefectCueTriggeredEvent
    {
        public readonly string InstanceId;
        public readonly string PartDisplayName;
        public readonly string TraitId;
        public readonly string TraitDisplayName;
        public readonly bool IsPositive;
        public readonly float Severity;
        public readonly string Message;

        public DefectCueTriggeredEvent(
            string instanceId,
            string partDisplayName,
            string traitId,
            string traitDisplayName,
            bool isPositive,
            float severity,
            string message)
        {
            InstanceId = instanceId;
            PartDisplayName = partDisplayName;
            TraitId = traitId;
            TraitDisplayName = traitDisplayName;
            IsPositive = isPositive;
            Severity = severity;
            Message = message;
        }
    }

    public readonly struct SelectedInventoryInstanceChangedEvent
    {
        public readonly string InstanceId;
        public readonly string PartDataId;

        public SelectedInventoryInstanceChangedEvent(string instanceId, string partDataId)
        {
            InstanceId = instanceId;
            PartDataId = partDataId;
        }
    }

    public readonly struct EconomyStateChangedEvent
    {
        public readonly int Money;
        public readonly int Reputation;
        public readonly int Day;
        public readonly int DaysUntilRent;
        public readonly int WeeklyRent;
        public readonly int Debt;

        public EconomyStateChangedEvent(int money, int reputation, int day, int daysUntilRent, int weeklyRent, int debt)
        {
            Money = money;
            Reputation = reputation;
            Day = day;
            DaysUntilRent = daysUntilRent;
            WeeklyRent = weeklyRent;
            Debt = debt;
        }
    }

    public readonly struct HeatChangedEvent
    {
        public readonly int PreviousHeat;
        public readonly int CurrentHeat;
        public readonly string Reason;

        public HeatChangedEvent(int previousHeat, int currentHeat, string reason)
        {
            PreviousHeat = previousHeat;
            CurrentHeat = currentHeat;
            Reason = reason;
        }
    }

    public readonly struct ContractAcceptedEvent
    {
        public readonly string ContractId;
        public readonly string Title;
        public readonly string TargetZoneId;
        public readonly int RewardMoney;

        public ContractAcceptedEvent(string contractId, string title, string targetZoneId, int rewardMoney)
        {
            ContractId = contractId;
            Title = title;
            TargetZoneId = targetZoneId;
            RewardMoney = rewardMoney;
        }
    }

    public readonly struct ContractEvaluatedEvent
    {
        public readonly string ContractId;
        public readonly string Title;
        public readonly bool Passed;
        public readonly bool PartialPass;
        public readonly int Payout;
        public readonly int ReputationDelta;
        public readonly int FineAmount;
        public readonly string Summary;

        public ContractEvaluatedEvent(
            string contractId,
            string title,
            bool passed,
            bool partialPass,
            int payout,
            int reputationDelta,
            int fineAmount,
            string summary)
        {
            ContractId = contractId;
            Title = title;
            Passed = passed;
            PartialPass = partialPass;
            Payout = payout;
            ReputationDelta = reputationDelta;
            FineAmount = fineAmount;
            Summary = summary;
        }
    }

    public readonly struct DisputeOpenedEvent
    {
        public readonly string ContractId;
        public readonly string ContractTitle;
        public readonly int FineAmount;
        public readonly int PartialRewardAmount;
        public readonly int GangCutAmount;
        public readonly string FailureSummary;

        public DisputeOpenedEvent(
            string contractId,
            string contractTitle,
            int fineAmount,
            int partialRewardAmount,
            int gangCutAmount,
            string failureSummary)
        {
            ContractId = contractId;
            ContractTitle = contractTitle;
            FineAmount = fineAmount;
            PartialRewardAmount = partialRewardAmount;
            GangCutAmount = gangCutAmount;
            FailureSummary = failureSummary;
        }
    }

    public readonly struct DisputeResolvedEvent
    {
        public readonly string ContractId;
        public readonly string ChoiceLabel;
        public readonly int MoneyDelta;
        public readonly int HeatDelta;
        public readonly int ReputationDelta;

        public DisputeResolvedEvent(string contractId, string choiceLabel, int moneyDelta, int heatDelta, int reputationDelta)
        {
            ContractId = contractId;
            ChoiceLabel = choiceLabel;
            MoneyDelta = moneyDelta;
            HeatDelta = heatDelta;
            ReputationDelta = reputationDelta;
        }
    }

    /// <summary>Published 3 s before a route event is reached (banner warning) and again when it starts.</summary>
    public readonly struct RouteEventStartedEvent
    {
        public readonly int TypeIndex;
        public readonly string EventName;
        public readonly int CategoryIndex;
        public readonly float TriggerZ;
        public readonly bool IsWarningOnly;

        public RouteEventStartedEvent(int typeIndex, string eventName, int categoryIndex, float triggerZ, bool isWarningOnly)
        {
            TypeIndex = typeIndex;
            EventName = eventName;
            CategoryIndex = categoryIndex;
            TriggerZ = triggerZ;
            IsWarningOnly = isWarningOnly;
        }
    }

    /// <summary>Published when a route event is over (resolved or timed out).</summary>
    public readonly struct RouteEventResolvedEvent
    {
        public readonly int TypeIndex;
        public readonly int ChoiceIndex;
        public readonly string Summary;

        public RouteEventResolvedEvent(int typeIndex, int choiceIndex, string summary)
        {
            TypeIndex = typeIndex;
            ChoiceIndex = choiceIndex;
            Summary = summary;
        }
    }

    /// <summary>The 3 social route events ask the player to pick one of three options (no modal, time keeps running).</summary>
    public readonly struct RouteEventChoiceRequestedEvent
    {
        public readonly int TypeIndex;
        public readonly string EventName;
        public readonly string Prompt;
        public readonly string Option0;
        public readonly string Option1;
        public readonly string Option2;

        public RouteEventChoiceRequestedEvent(int typeIndex, string eventName, string prompt, string option0, string option1, string option2)
        {
            TypeIndex = typeIndex;
            EventName = eventName;
            Prompt = prompt;
            Option0 = option0;
            Option1 = option1;
            Option2 = option2;
        }
    }

    /// <summary>Published whenever the workshop cat's stats change (Cat_Care_Route_Events_And_CoverUp_v1 §A).</summary>
    public readonly struct CatStateChangedEvent
    {
        public readonly string CatName;
        public readonly int Health;
        public readonly int Fatness;
        public readonly int Mood;
        public readonly bool IsSick;
        public readonly bool RidesAlong;
        public readonly string Rank;

        public CatStateChangedEvent(string catName, int health, int fatness, int mood, bool isSick, bool ridesAlong, string rank)
        {
            CatName = catName;
            Health = health;
            Fatness = fatness;
            Mood = mood;
            IsSick = isSick;
            RidesAlong = ridesAlong;
            Rank = rank;
        }
    }

    /// <summary>Published when the player interacts with the cat and the cat panel should open.</summary>
    public readonly struct CatPanelRequestedEvent
    {
        public readonly string CatName;

        public CatPanelRequestedEvent(string catName)
        {
            CatName = catName;
        }
    }

    /// <summary>Short cat-related toast/notification (fed, played, sick, vet trip, rank).</summary>
    public readonly struct CatNotificationEvent
    {
        public readonly string Message;
        public readonly bool IsWarning;

        public CatNotificationEvent(string message, bool isWarning = false)
        {
            Message = message;
            IsWarning = isWarning;
        }
    }

    /// <summary>Raised every time a fine/damage payment goes through (career TotalFinesPaid counter).</summary>
    public readonly struct FineChargedEvent
    {
        public readonly int Amount;
        public readonly string Reason;

        public FineChargedEvent(int amount, string reason)
        {
            Amount = amount;
            Reason = reason;
        }
    }

    /// <summary>Career milestone: special offer day (10/20), reporter day (25), rent day, etc.</summary>
    public readonly struct CareerMilestoneEvent
    {
        public readonly int Day;
        public readonly string Kind;
        public readonly string Message;

        public CareerMilestoneEvent(int day, string kind, string message)
        {
            Day = day;
            Kind = kind;
            Message = message;
        }
    }

    /// <summary>Published exactly once when day 30 resolves the career run.</summary>
    public readonly struct CareerEndedEvent
    {
        public readonly int Day;
        public readonly int Score;
        public readonly int GradeIndex;
        public readonly string GradeLetter;
        public readonly int Reward;
        public readonly string EndingLine;

        public CareerEndedEvent(int day, int score, int gradeIndex, string gradeLetter, int reward, string endingLine)
        {
            Day = day;
            Score = score;
            GradeIndex = gradeIndex;
            GradeLetter = gradeLetter;
            Reward = reward;
            EndingLine = endingLine;
        }
    }

    /// <summary>Fired whenever the ledger numbers change so the UI can refresh itself.</summary>
    public readonly struct CareerProgressChangedEvent
    {
        public readonly int Day;
        public readonly int Score;

        public CareerProgressChangedEvent(int day, int score)
        {
            Day = day;
            Score = score;
        }
    }

    /// <summary>
    /// Published when a lie was caught and the player must pick one of the three cover-up options
    /// (Cat_Care_Route_Events_And_CoverUp_v1 §C).
    /// </summary>
    public readonly struct CallbackCoverUpRequestedEvent
    {
        public readonly string ContractId;
        public readonly int KindIndex;
        public readonly int FineAmount;
        public readonly int Smoothness;
        public readonly bool CatSoftensCustomer;

        public CallbackCoverUpRequestedEvent(
            string contractId, int kindIndex, int fineAmount, int smoothness, bool catSoftensCustomer)
        {
            ContractId = contractId;
            KindIndex = kindIndex;
            FineAmount = fineAmount;
            Smoothness = smoothness;
            CatSoftensCustomer = catSoftensCustomer;
        }
    }

    /// <summary>Published when a customer calls back after a delivery (Post_Delivery_Callback_Lie_v1).</summary>
    public readonly struct CallbackCallOpenedEvent
    {
        public readonly string ContractId;
        public readonly string ContractTitle;
        public readonly string ClientName;
        public readonly int KindIndex;
        public readonly string KindName;
        public readonly string ComplaintText;
        public readonly float RingSeconds;
        public readonly float AnswerSeconds;

        public CallbackCallOpenedEvent(
            string contractId,
            string contractTitle,
            string clientName,
            int kindIndex,
            string kindName,
            string complaintText,
            float ringSeconds,
            float answerSeconds)
        {
            ContractId = contractId;
            ContractTitle = contractTitle;
            ClientName = clientName;
            KindIndex = kindIndex;
            KindName = kindName;
            ComplaintText = complaintText;
            RingSeconds = ringSeconds;
            AnswerSeconds = answerSeconds;
        }
    }

    /// <summary>
    /// Published when the callback call ends: the lie was accepted, the customer caught it, or nobody
    /// picked the phone up (missed call).
    /// </summary>
    public readonly struct CallbackCallResolvedEvent
    {
        public readonly string ContractId;
        public readonly int KindIndex;
        public readonly int AnswerIndex;
        public readonly int Smoothness;
        public readonly bool Accepted;
        public readonly bool IsCaught;
        public readonly bool WasMissed;
        public readonly int MoneyDelta;
        public readonly int HeatDelta;
        public readonly int ReputationDelta;
        public readonly string Summary;
        public readonly float CatchChance;

        public CallbackCallResolvedEvent(
            string contractId,
            int kindIndex,
            int answerIndex,
            int smoothness,
            bool accepted,
            bool isCaught,
            bool wasMissed,
            int moneyDelta,
            int heatDelta,
            int reputationDelta,
            string summary,
            float catchChance = 0f)
        {
            ContractId = contractId;
            KindIndex = kindIndex;
            AnswerIndex = answerIndex;
            Smoothness = smoothness;
            Accepted = accepted;
            IsCaught = isCaught;
            WasMissed = wasMissed;
            MoneyDelta = moneyDelta;
            HeatDelta = heatDelta;
            ReputationDelta = reputationDelta;
            Summary = summary;
            CatchChance = catchChance;
        }
    }

    public readonly struct DeliveryZoneEnteredEvent
    {
        public readonly string ZoneId;
        public readonly string ZoneDisplayName;

        public DeliveryZoneEnteredEvent(string zoneId, string zoneDisplayName)
        {
            ZoneId = zoneId;
            ZoneDisplayName = zoneDisplayName;
        }
    }

    public readonly struct InteractPromptChangedEvent
    {
        public readonly bool HasPrompt;
        public readonly string PromptText;
        public readonly bool IsWarning;

        public InteractPromptChangedEvent(bool hasPrompt, string promptText, bool isWarning = false)
        {
            HasPrompt = hasPrompt;
            PromptText = promptText ?? string.Empty;
            IsWarning = isWarning;
        }
    }

    public readonly struct ComputerTerminalRequestedEvent
    {
        public readonly string InitialTab;

        public ComputerTerminalRequestedEvent(string initialTab = "shop")
        {
            InitialTab = string.IsNullOrEmpty(initialTab) ? "shop" : initialTab;
        }
    }

    public readonly struct CarriedPartChangedEvent
    {
        public readonly bool IsCarrying;
        public readonly string PartDataId;
        public readonly string DisplayName;

        public CarriedPartChangedEvent(bool isCarrying, string partDataId, string displayName)
        {
            IsCarrying = isCarrying;
            PartDataId = partDataId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
        }
    }

    public readonly struct MusicSettingsChangedEvent
    {
        public readonly float Volume;
        public readonly bool IsMuted;

        public MusicSettingsChangedEvent(float volume, bool isMuted)
        {
            Volume = volume;
            IsMuted = isMuted;
        }
    }

    public readonly struct MobileControlsModeChangedEvent
    {
        public readonly MobileControlsDisplayMode DisplayMode;
        public readonly bool IsMobileControlsActive;

        public MobileControlsModeChangedEvent(MobileControlsDisplayMode displayMode, bool isMobileControlsActive)
        {
            DisplayMode = displayMode;
            IsMobileControlsActive = isMobileControlsActive;
        }
    }

    public readonly struct JobCallRingingEvent
    {
        public readonly string ContractId;
        public readonly string ContractTitle;
        public readonly string ClientName;
        public readonly int Archetype;
        public readonly string Description;
        public readonly string DeliveryZoneName;
        public readonly int RewardMoney;
        public readonly int RewardReputation;
        public readonly int FineAmount;
        public readonly float RingSeconds;

        public JobCallRingingEvent(
            string contractId,
            string contractTitle,
            string clientName,
            int archetype,
            string description,
            string deliveryZoneName,
            int rewardMoney,
            int rewardReputation,
            int fineAmount,
            float ringSeconds)
        {
            ContractId = contractId ?? string.Empty;
            ContractTitle = contractTitle ?? string.Empty;
            ClientName = clientName ?? string.Empty;
            Archetype = archetype;
            Description = description ?? string.Empty;
            DeliveryZoneName = deliveryZoneName ?? string.Empty;
            RewardMoney = rewardMoney;
            RewardReputation = rewardReputation;
            FineAmount = fineAmount;
            RingSeconds = ringSeconds;
        }
    }

    public readonly struct JobCallAnsweredEvent
    {
        public readonly string ContractId;

        public JobCallAnsweredEvent(string contractId)
        {
            ContractId = contractId ?? string.Empty;
        }
    }

    public readonly struct JobCallEndedEvent
    {
        public readonly string ContractId;
        public readonly bool Accepted;
        public readonly bool Missed;

        public JobCallEndedEvent(string contractId, bool accepted, bool missed)
        {
            ContractId = contractId ?? string.Empty;
            Accepted = accepted;
            Missed = missed;
        }
    }
}

using System.Collections.Generic;
using System.Text;
using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay;
using ITGI.Gameplay.Contracts;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ITGI.UI
{
    /// <summary>
    /// HUD + Modal UI for incoming Customer Job Phone Calls:
    /// 1) CustomerJobCall_StatusPill (top-left below ModeStatusBadge)
    /// 2) CustomerJobCall_RingBanner (top-center below TopUtilityBar, non-modal)
    /// 3) CustomerJobCall_OfferModal (1120x840 large scrollable offer & accept/decline card)
    /// </summary>
    public class CustomerJobCallUI : MonoBehaviour
    {
        [Header("Managers")]
        [SerializeField] private CustomerJobCallManager jobCallManager;
        [SerializeField] private WorkshopController workshopController;
        [SerializeField] private Sprite phoneSprite;

        [Header("Status Pill")]
        [SerializeField] private GameObject statusPillRoot;
        [SerializeField] private Button statusPillButton;
        [SerializeField] private CleanRoundedSurface statusPillSurface;
        [SerializeField] private Image statusPillIcon;
        [SerializeField] private Text statusPillText;

        [Header("Ring Banner")]
        [SerializeField] private GameObject ringBannerRoot;
        [SerializeField] private Image ringPhoneIcon;
        [SerializeField] private Text ringCallerText;
        [SerializeField] private Text ringJobText;
        [SerializeField] private Image ringTimerFill;
        [SerializeField] private Text ringTimerText;
        [SerializeField] private Button ringAnswerButton;
        [SerializeField] private Text ringAnswerLabel;
        [SerializeField] private Button ringDeclineButton;
        [SerializeField] private Text ringDeclineLabel;

        [Header("Offer Modal")]
        [SerializeField] private GameObject offerModalRoot;
        [SerializeField] private ScrollRect offerScrollRect;
        [SerializeField] private Image offerPhoneIcon;
        [SerializeField] private Text offerClientText;
        [SerializeField] private Text offerArchetypeText;
        [SerializeField] private Text offerRewardText;
        [SerializeField] private Text offerTitleText;
        [SerializeField] private Text offerSpeechText;
        [SerializeField] private Text offerZoneText;
        [SerializeField] private Text offerConditionsText;
        [SerializeField] private Text offerPayoutSummaryText;
        [SerializeField] private Button acceptJobButton;
        [SerializeField] private Text acceptJobLabel;
        [SerializeField] private CleanRoundedSurface acceptJobSurface;
        [SerializeField] private Button declineJobButton;
        [SerializeField] private Text declineJobLabel;
        [SerializeField] private CleanRoundedSurface declineJobSurface;

        private bool isOfferModalOpen;
        private bool viewingActiveJob;
        private int lastClosedFrame = -1;

        private int cachedStatusVisible = -1;
        private string cachedStatusContractId = null;
        private int cachedStatusMode = -1;

        public bool IsModalOpen => isOfferModalOpen;
        public bool IsRingBannerVisible => ringBannerRoot != null && ringBannerRoot.activeSelf;
        public bool IsStatusPillVisible => statusPillRoot != null && statusPillRoot.activeSelf;
        public bool ClosedThisFrame => lastClosedFrame == Time.frameCount;

        public RectTransform StatusPillRect => statusPillRoot != null ? statusPillRoot.transform as RectTransform : null;
        public RectTransform RingBannerRect => ringBannerRoot != null ? ringBannerRoot.transform as RectTransform : null;
        public ScrollRect OfferScrollRect => offerScrollRect;
        public Button StatusPillButton => statusPillButton;
        public Button RingAnswerButton => ringAnswerButton;
        public Button RingDeclineButton => ringDeclineButton;
        public Button AcceptJobButton => acceptJobButton;
        public Button DeclineJobButton => declineJobButton;

        private void Awake()
        {
            if (jobCallManager == null) jobCallManager = FindFirstObjectByType<CustomerJobCallManager>();
            if (workshopController == null) workshopController = FindFirstObjectByType<WorkshopController>();
        }

        private void OnEnable()
        {
            BindButtons();
            EventBus.Subscribe<JobCallRingingEvent>(OnJobCallRinging);
            EventBus.Subscribe<JobCallAnsweredEvent>(OnJobCallAnswered);
            EventBus.Subscribe<JobCallEndedEvent>(OnJobCallEnded);
            EventBus.Subscribe<ContractAcceptedEvent>(OnContractStateChanged);
            EventBus.Subscribe<ContractEvaluatedEvent>(OnContractEvaluated);
            EventBus.Subscribe<ModeChangedEvent>(OnModeChanged);
            EventBus.Subscribe<MobileControlsModeChangedEvent>(OnMobileModeChanged);
        }

        private void Start()
        {
            if (ringBannerRoot != null) ringBannerRoot.SetActive(false);
            if (offerModalRoot != null) offerModalRoot.SetActive(false);
            isOfferModalOpen = false;
            viewingActiveJob = false;
            RefreshStatusPill(force: true);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<JobCallRingingEvent>(OnJobCallRinging);
            EventBus.Unsubscribe<JobCallAnsweredEvent>(OnJobCallAnswered);
            EventBus.Unsubscribe<JobCallEndedEvent>(OnJobCallEnded);
            EventBus.Unsubscribe<ContractAcceptedEvent>(OnContractStateChanged);
            EventBus.Unsubscribe<ContractEvaluatedEvent>(OnContractEvaluated);
            EventBus.Unsubscribe<ModeChangedEvent>(OnModeChanged);
            EventBus.Unsubscribe<MobileControlsModeChangedEvent>(OnMobileModeChanged);
        }

        public void ConfigureReferences(
            CustomerJobCallManager manager,
            WorkshopController controller,
            Sprite phoneIconSprite,
            GameObject pillRoot,
            Button pillBtn,
            CleanRoundedSurface pillSurface,
            Image pillIcon,
            Text pillText,
            GameObject bannerRoot,
            Image bannerIcon,
            Text bannerCaller,
            Text bannerJob,
            Image bannerTimerFill,
            Text bannerTimerText,
            Button bannerAnswerBtn,
            Text bannerAnswerLbl,
            Button bannerDeclineBtn,
            Text bannerDeclineLbl,
            GameObject modalRoot,
            ScrollRect modalScroll,
            Image modalIcon,
            Text modalClient,
            Text modalArchetype,
            Text modalReward,
            Text modalTitle,
            Text modalSpeech,
            Text modalZone,
            Text modalConditions,
            Text modalPayoutSummary,
            Button modalAcceptBtn,
            Text modalAcceptLbl,
            CleanRoundedSurface modalAcceptSurface,
            Button modalDeclineBtn,
            Text modalDeclineLbl,
            CleanRoundedSurface modalDeclineSurface)
        {
            jobCallManager = manager;
            workshopController = controller;
            phoneSprite = phoneIconSprite;

            statusPillRoot = pillRoot;
            statusPillButton = pillBtn;
            statusPillSurface = pillSurface;
            statusPillIcon = pillIcon;
            statusPillText = pillText;

            ringBannerRoot = bannerRoot;
            ringPhoneIcon = bannerIcon;
            ringCallerText = bannerCaller;
            ringJobText = bannerJob;
            ringTimerFill = bannerTimerFill;
            ringTimerText = bannerTimerText;
            ringAnswerButton = bannerAnswerBtn;
            ringAnswerLabel = bannerAnswerLbl;
            ringDeclineButton = bannerDeclineBtn;
            ringDeclineLabel = bannerDeclineLbl;

            offerModalRoot = modalRoot;
            offerScrollRect = modalScroll;
            offerPhoneIcon = modalIcon;
            offerClientText = modalClient;
            offerArchetypeText = modalArchetype;
            offerRewardText = modalReward;
            offerTitleText = modalTitle;
            offerSpeechText = modalSpeech;
            offerZoneText = modalZone;
            offerConditionsText = modalConditions;
            offerPayoutSummaryText = modalPayoutSummary;
            acceptJobButton = modalAcceptBtn;
            acceptJobLabel = modalAcceptLbl;
            acceptJobSurface = modalAcceptSurface;
            declineJobButton = modalDeclineBtn;
            declineJobLabel = modalDeclineLbl;
            declineJobSurface = modalDeclineSurface;

            BindButtons();
        }

        private void BindButtons()
        {
            if (statusPillButton != null)
            {
                statusPillButton.onClick.RemoveAllListeners();
                statusPillButton.onClick.AddListener(OnStatusPillClicked);
            }

            if (ringAnswerButton != null)
            {
                ringAnswerButton.onClick.RemoveAllListeners();
                ringAnswerButton.onClick.AddListener(() => jobCallManager?.AnswerRing());
            }

            if (ringDeclineButton != null)
            {
                ringDeclineButton.onClick.RemoveAllListeners();
                ringDeclineButton.onClick.AddListener(() => jobCallManager?.DeclineCall());
            }

            if (acceptJobButton != null)
            {
                acceptJobButton.onClick.RemoveAllListeners();
                acceptJobButton.onClick.AddListener(OnModalPrimaryClicked);
            }

            if (declineJobButton != null)
            {
                declineJobButton.onClick.RemoveAllListeners();
                declineJobButton.onClick.AddListener(OnModalSecondaryClicked);
            }
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;

            if (isOfferModalOpen)
            {
                if (kb != null && kb.escapeKey.wasPressedThisFrame)
                {
                    lastClosedFrame = Time.frameCount;
                    if (viewingActiveJob)
                    {
                        CloseOfferModal();
                    }
                    else
                    {
                        jobCallManager?.DeclineCall();
                    }
                }
                return;
            }

            if (jobCallManager != null && jobCallManager.IsRinging)
            {
                float total = Mathf.Max(0.01f, jobCallManager.RingDurationSeconds);
                float remaining = jobCallManager.RemainingRingSeconds;
                if (ringTimerFill != null)
                {
                    ringTimerFill.fillAmount = Mathf.Clamp01(remaining / total);
                    ringTimerFill.color = remaining <= 4f ? CleanUITheme.DangerRed : CleanUITheme.AmberPrimary;
                }

                if (ringTimerText != null)
                {
                    ringTimerText.text = $"{Mathf.CeilToInt(remaining)} วิ";
                }

                if (ringPhoneIcon != null)
                {
                    float angle = Mathf.Sin(Time.unscaledTime * 28f) * 14f;
                    ringPhoneIcon.rectTransform.localEulerAngles = new Vector3(0f, 0f, angle);
                }

                bool canUseShortcuts = kb != null && (workshopController == null || !workshopController.IsAnyModalOpen);
                if (canUseShortcuts)
                {
                    if (kb.yKey.wasPressedThisFrame)
                    {
                        jobCallManager.AnswerRing();
                    }
                    else if (kb.nKey.wasPressedThisFrame)
                    {
                        jobCallManager.DeclineCall();
                    }
                }
            }

            RefreshStatusPill(force: false);
        }

        private void OnStatusPillClicked()
        {
            if (workshopController == null || workshopController.CurrentMode != WorkshopMode.Build || workshopController.IsAnyModalOpen)
            {
                return;
            }

            ContractSO active = workshopController.ActiveContract;
            if (active != null)
            {
                OpenModalForContract(active, activeJobMode: true);
                return;
            }

            jobCallManager?.TriggerIncomingCallNow();
        }

        private void OnModalPrimaryClicked()
        {
            if (viewingActiveJob)
            {
                workshopController?.AbandonActiveContract();
                CloseOfferModal();
                return;
            }

            jobCallManager?.AcceptOfferedJob();
        }

        private void OnModalSecondaryClicked()
        {
            if (viewingActiveJob)
            {
                CloseOfferModal();
                return;
            }

            jobCallManager?.DeclineCall();
        }

        private void OnJobCallRinging(JobCallRingingEvent evt)
        {
            if (ringBannerRoot != null)
            {
                ringBannerRoot.SetActive(true);
            }

            if (ringPhoneIcon != null && phoneSprite != null)
            {
                ringPhoneIcon.sprite = phoneSprite;
            }

            if (ringCallerText != null)
            {
                ringCallerText.text = $"สายเข้าจาก {evt.ClientName}";
            }

            if (ringJobText != null)
            {
                ringJobText.text = $"{evt.ContractTitle}  •  รางวัล ฿{evt.RewardMoney}";
            }

            if (ringTimerFill != null)
            {
                ringTimerFill.fillAmount = 1f;
                ringTimerFill.color = CleanUITheme.AmberPrimary;
            }

            if (ringTimerText != null)
            {
                ringTimerText.text = $"{Mathf.CeilToInt(evt.RingSeconds)} วิ";
            }

            RefreshRingButtonLabels();
            RefreshStatusPill(force: true);
        }

        private void OnJobCallAnswered(JobCallAnsweredEvent evt)
        {
            if (ringBannerRoot != null)
            {
                ringBannerRoot.SetActive(false);
            }

            ContractSO offer = jobCallManager != null ? jobCallManager.CurrentOffer : null;
            if (offer == null && workshopController != null && workshopController.ContractCatalog != null)
            {
                offer = workshopController.ContractCatalog.GetById(evt.ContractId);
            }

            if (offer != null)
            {
                OpenModalForContract(offer, activeJobMode: false);
            }

            RefreshStatusPill(force: true);
        }

        private void OnJobCallEnded(JobCallEndedEvent evt)
        {
            if (ringBannerRoot != null)
            {
                ringBannerRoot.SetActive(false);
            }

            if (isOfferModalOpen && !viewingActiveJob)
            {
                CloseOfferModal();
            }

            RefreshStatusPill(force: true);
        }

        private void OnContractStateChanged(ContractAcceptedEvent evt) => RefreshStatusPill(force: true);
        private void OnContractEvaluated(ContractEvaluatedEvent evt) => RefreshStatusPill(force: true);
        private void OnModeChanged(ModeChangedEvent evt) => RefreshStatusPill(force: true);
        private void OnMobileModeChanged(MobileControlsModeChangedEvent evt) => RefreshRingButtonLabels();

        private void RefreshRingButtonLabels()
        {
            bool showShortcuts = !MobileInputBridge.IsMobileControlsActive;
            if (ringAnswerLabel != null)
            {
                ringAnswerLabel.text = showShortcuts ? "รับสาย [Y]" : "รับสาย";
            }

            if (ringDeclineLabel != null)
            {
                ringDeclineLabel.text = showShortcuts ? "ไม่รับ [N]" : "ไม่รับ";
            }
        }

        private void OpenModalForContract(ContractSO contract, bool activeJobMode)
        {
            if (contract == null)
            {
                return;
            }

            viewingActiveJob = activeJobMode;
            PopulateOfferCard(contract, activeJobMode);

            bool wasOpen = isOfferModalOpen;
            isOfferModalOpen = true;
            if (offerModalRoot != null)
            {
                offerModalRoot.SetActive(true);
            }

            if (!wasOpen)
            {
                workshopController?.SetModalOpenState(true);
            }

            Canvas.ForceUpdateCanvases();
            if (offerScrollRect != null)
            {
                offerScrollRect.verticalNormalizedPosition = 1f;
            }

            RefreshStatusPill(force: true);
        }

        public void CloseOfferModal()
        {
            bool wasOpen = isOfferModalOpen;
            isOfferModalOpen = false;
            viewingActiveJob = false;
            lastClosedFrame = Time.frameCount;

            if (offerModalRoot != null)
            {
                offerModalRoot.SetActive(false);
            }

            if (wasOpen)
            {
                workshopController?.SetModalOpenState(false);
            }

            RefreshStatusPill(force: true);
        }

        private void PopulateOfferCard(ContractSO c, bool activeJobMode)
        {
            if (offerPhoneIcon != null && phoneSprite != null)
            {
                offerPhoneIcon.sprite = phoneSprite;
            }

            if (offerClientText != null)
            {
                offerClientText.text = activeJobMode
                    ? $"งานที่รับอยู่: {c.ClientName}"
                    : $"สายจาก: {c.ClientName}";
            }

            if (offerArchetypeText != null)
            {
                offerArchetypeText.text = CleanUITheme.LocalizeContractArchetype(c.Archetype);
            }

            if (offerRewardText != null)
            {
                offerRewardText.text = $"+฿{c.RewardMoney}  |  ชื่อเสียง +{c.RewardReputation}";
            }

            if (offerTitleText != null)
            {
                offerTitleText.text = c.Title;
            }

            if (offerSpeechText != null)
            {
                offerSpeechText.text = activeJobMode ? c.Description : $"\"สวัสดีช่าง! {c.Description}\"";
            }

            if (offerZoneText != null)
            {
                offerZoneText.text = $"จุดส่งมอบ: {c.DeliveryZoneDisplayName}";
            }

            if (offerConditionsText != null)
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("เงื่อนไขงาน:");
                IReadOnlyList<ConditionSpec> conds = c.Conditions;
                if (conds != null && conds.Count > 0)
                {
                    for (int i = 0; i < conds.Count; i++)
                    {
                        if (conds[i] == null) continue;
                        sb.Append("• ").AppendLine(conds[i].Label);
                    }
                }
                else
                {
                    sb.AppendLine("• ประกอบรถให้พร้อมและขับไปส่งที่จุดหมายอย่างปลอดภัย");
                }
                offerConditionsText.text = sb.ToString().TrimEnd();
            }

            if (offerPayoutSummaryText != null)
            {
                offerPayoutSummaryText.text =
                    $"ค่าจ้างเมื่อส่งสำเร็จ: ฿{c.RewardMoney}   •   ชื่อเสียง: +{c.RewardReputation}   •   ค่าปรับหากส่งพัง/ไม่ครบ: ฿{c.FineAmount}";
            }

            if (activeJobMode)
            {
                if (acceptJobSurface != null) acceptJobSurface.SetStyle(CleanSurfaceKind.ButtonDanger);
                if (acceptJobLabel != null)
                {
                    acceptJobLabel.text = "ยกเลิกงาน";
                    acceptJobLabel.color = CleanUITheme.TextPrimary;
                }

                if (declineJobSurface != null) declineJobSurface.SetStyle(CleanSurfaceKind.ButtonSecondary);
                if (declineJobLabel != null)
                {
                    declineJobLabel.text = "ปิด";
                    declineJobLabel.color = CleanUITheme.TextPrimary;
                }
            }
            else
            {
                if (acceptJobSurface != null) acceptJobSurface.SetStyle(CleanSurfaceKind.ButtonPrimary);
                if (acceptJobLabel != null)
                {
                    acceptJobLabel.text = "รับงานนี้";
                    acceptJobLabel.color = CleanUITheme.TextOnAmber;
                }

                if (declineJobSurface != null) declineJobSurface.SetStyle(CleanSurfaceKind.ButtonDanger);
                if (declineJobLabel != null)
                {
                    declineJobLabel.text = "ไม่รับงาน";
                    declineJobLabel.color = CleanUITheme.TextPrimary;
                }
            }
        }

        public void RefreshStatusPill(bool force = false)
        {
            if (statusPillRoot == null)
            {
                return;
            }

            bool modalOpen = isOfferModalOpen || (workshopController != null && workshopController.IsAnyModalOpen);
            bool ringing = jobCallManager != null && jobCallManager.IsRinging;
            WorkshopMode mode = workshopController != null ? workshopController.CurrentMode : WorkshopMode.Build;
            ContractSO active = workshopController != null ? workshopController.ActiveContract : null;

            bool shouldShow = !modalOpen && !ringing && (mode == WorkshopMode.Build || active != null);
            int visibleInt = shouldShow ? 1 : 0;
            int modeInt = (int)mode;
            string activeId = active != null ? active.ContractId : string.Empty;

            if (!force &&
                cachedStatusVisible == visibleInt &&
                cachedStatusMode == modeInt &&
                string.Equals(cachedStatusContractId, activeId, System.StringComparison.Ordinal))
            {
                return;
            }

            cachedStatusVisible = visibleInt;
            cachedStatusMode = modeInt;
            cachedStatusContractId = activeId;

            if (statusPillRoot.activeSelf != shouldShow)
            {
                statusPillRoot.SetActive(shouldShow);
            }

            if (!shouldShow)
            {
                return;
            }

            bool hasJob = active != null;
            if (statusPillButton != null)
            {
                statusPillButton.interactable = mode == WorkshopMode.Build;
            }

            if (statusPillSurface != null)
            {
                statusPillSurface.SetStyle(hasJob ? CleanSurfaceKind.AmberPill : CleanSurfaceKind.GlassPill);
            }

            if (statusPillIcon != null)
            {
                if (phoneSprite != null) statusPillIcon.sprite = phoneSprite;
                statusPillIcon.color = hasJob ? CleanUITheme.TextOnAmber : CleanUITheme.AmberPrimary;
            }

            if (statusPillText != null)
            {
                statusPillText.text = hasJob
                    ? $"งาน: {active.Title} (฿{active.RewardMoney})"
                    : "รอสายลูกค้า (แตะรับสาย)";
                statusPillText.color = hasJob ? CleanUITheme.TextOnAmber : CleanUITheme.TextPrimary;
            }
        }
    }
}

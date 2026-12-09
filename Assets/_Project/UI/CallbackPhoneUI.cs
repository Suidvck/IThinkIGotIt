using ITGI.Core;
using ITGI.Gameplay;
using ITGI.Gameplay.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace ITGI.UI
{
    /// <summary>
    /// Phone-call card for the post-delivery callback loop (Post_Delivery_Callback_Lie_v1 §6).
    /// Three phases: ringing (12 s) -> answering 3 lies (20 s) -> result.
    /// The smoothness of each lie stays hidden until the call has ended, then it is revealed so the
    /// player learns which lie actually worked.
    /// </summary>
    public class CallbackPhoneUI : MonoBehaviour
    {
        [Header("Wiring")]
        [SerializeField] private CallbackComplaintManager callbackManager;
        [SerializeField] private WorkshopController workshopController;

        [Header("Roots")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private GameObject ringRoot;
        [SerializeField] private GameObject answerRoot;
        [SerializeField] private GameObject resultRoot;
        [SerializeField] private GameObject coverUpRoot;

        [Header("Ring phase")]
        [SerializeField] private Image phoneIcon;
        [SerializeField] private Text ringHeaderText;
        [SerializeField] private Text ringSubText;
        [SerializeField] private Image ringTimerFill;
        [SerializeField] private Text ringTimerText;
        [SerializeField] private Button acceptButton;
        [SerializeField] private Button declineButton;

        [Header("Answer phase")]
        [SerializeField] private Text complaintText;
        [SerializeField] private Text contractText;
        [SerializeField] private Text answerHintText;
        [SerializeField] private Image answerTimerFill;
        [SerializeField] private Text answerTimerText;
        [SerializeField] private Button[] answerButtons = new Button[CallbackComplaints.AnswerCount];
        [SerializeField] private Text[] answerLabels = new Text[CallbackComplaints.AnswerCount];

        [Header("Result phase")]
        [SerializeField] private Text resultTitleText;
        [SerializeField] private Text resultSmoothnessText;
        [SerializeField] private Text resultStatsText;
        [SerializeField] private Text resultSummaryText;
        [SerializeField] private Image resultIcon;
        [SerializeField] private Sprite phoneSprite;
        [SerializeField] private Sprite phoneMissedSprite;
        [SerializeField] private Text coverUpHeaderText;
        [SerializeField] private Text coverUpHintText;
        [SerializeField] private Button[] coverUpButtons = new Button[3];
        [SerializeField] private Text[] coverUpLabels = new Text[3];
        [SerializeField] private Button hangupButton;

        [Header("Scroll Views")]
        [SerializeField] private ScrollRect answerScrollRect;
        [SerializeField] private ScrollRect coverUpScrollRect;
        [SerializeField] private ScrollRect resultScrollRect;

        private int openedKindIndex = -1;
        private bool isOpen;
        private float basePhoneIconY = 74f;
        private bool cachedPhoneIconY;

        public bool IsOpen => isOpen;
        public int OpenedKindIndex => openedKindIndex;

        private void Awake()
        {
            if (callbackManager == null) callbackManager = FindFirstObjectByType<CallbackComplaintManager>();
            if (workshopController == null) workshopController = FindFirstObjectByType<WorkshopController>();
            CachePhoneIconBaseY();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<CallbackCallOpenedEvent>(OnCallOpened);
            EventBus.Subscribe<CallbackCallResolvedEvent>(OnCallResolved);
            EventBus.Subscribe<CallbackCoverUpRequestedEvent>(OnCoverUpRequested);

            if (acceptButton != null) { acceptButton.onClick.RemoveAllListeners(); acceptButton.onClick.AddListener(HandleAccept); }
            if (declineButton != null) { declineButton.onClick.RemoveAllListeners(); declineButton.onClick.AddListener(HandleDecline); }
            if (hangupButton != null) { hangupButton.onClick.RemoveAllListeners(); hangupButton.onClick.AddListener(HandleHangup); }
            for (int i = 0; i < answerButtons.Length; i++)
            {
                if (answerButtons[i] == null) continue;
                int index = i;
                answerButtons[i].onClick.RemoveAllListeners();
                answerButtons[i].onClick.AddListener(() => HandleAnswer(index));
            }

            for (int i = 0; i < coverUpButtons.Length; i++)
            {
                if (coverUpButtons[i] == null) continue;
                int index = i;
                coverUpButtons[i].onClick.RemoveAllListeners();
                coverUpButtons[i].onClick.AddListener(() => HandleCoverUp(index));
            }
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<CallbackCallOpenedEvent>(OnCallOpened);
            EventBus.Unsubscribe<CallbackCallResolvedEvent>(OnCallResolved);
            EventBus.Unsubscribe<CallbackCoverUpRequestedEvent>(OnCoverUpRequested);
        }

        private void Start()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            isOpen = false;
        }

        public void ConfigureReferences(
            CallbackComplaintManager manager,
            WorkshopController controller,
            GameObject root,
            GameObject ringing,
            GameObject answering,
            GameObject result,
            Image icon,
            Text ringHeader,
            Text ringSub,
            Image ringFill,
            Text ringTimer,
            Button accept,
            Button decline,
            Text complaint,
            Text contract,
            Text hint,
            Image answerFill,
            Text answerTimer,
            Button[] buttons,
            Text[] labels,
            Text resultTitle,
            Text smoothness,
            Text stats,
            Text summary,
            Button hangup,
            GameObject coverUp,
            Text coverUpHeader,
            Text coverUpHint,
            Button[] coverUpBtns,
            Text[] coverUpLabelTexts,
            Image resultStatusIcon,
            Sprite normalPhoneSprite,
            Sprite missedPhoneSprite)
        {
            callbackManager = manager;
            workshopController = controller;
            panelRoot = root;
            ringRoot = ringing;
            answerRoot = answering;
            resultRoot = result;
            phoneIcon = icon;
            ringHeaderText = ringHeader;
            ringSubText = ringSub;
            ringTimerFill = ringFill;
            ringTimerText = ringTimer;
            acceptButton = accept;
            declineButton = decline;
            complaintText = complaint;
            contractText = contract;
            answerHintText = hint;
            answerTimerFill = answerFill;
            answerTimerText = answerTimer;
            answerButtons = buttons;
            answerLabels = labels;
            resultTitleText = resultTitle;
            resultSmoothnessText = smoothness;
            resultStatsText = stats;
            resultSummaryText = summary;
            hangupButton = hangup;
            coverUpRoot = coverUp;
            coverUpHeaderText = coverUpHeader;
            coverUpHintText = coverUpHint;
            coverUpButtons = coverUpBtns;
            coverUpLabels = coverUpLabelTexts;
            resultIcon = resultStatusIcon;
            phoneSprite = normalPhoneSprite;
            phoneMissedSprite = missedPhoneSprite;
            cachedPhoneIconY = false;
            CachePhoneIconBaseY();
        }

        public void ConfigureScrollViews(ScrollRect answerScroll, ScrollRect coverUpScroll, ScrollRect resultScroll)
        {
            answerScrollRect = answerScroll;
            coverUpScrollRect = coverUpScroll;
            resultScrollRect = resultScroll;
        }

        private void CachePhoneIconBaseY()
        {
            if (!cachedPhoneIconY && phoneIcon != null)
            {
                basePhoneIconY = phoneIcon.rectTransform.anchoredPosition.y;
                cachedPhoneIconY = true;
            }
        }

        // ------------------------------------------------------------------ events

        private void OnCallOpened(CallbackCallOpenedEvent evt)
        {
            openedKindIndex = evt.KindIndex;
            isOpen = true;

            if (panelRoot != null) panelRoot.SetActive(true);
            workshopController?.SetModalOpenState(true);

            ShowPhase(ring: true, answer: false, result: false);

            if (ringHeaderText != null) ringHeaderText.text = $"สายเข้าจาก {evt.ClientName}";
            if (ringSubText != null) ringSubText.text = "ลูกค้าโทรกลับมาหลังส่งงาน — รับสายก่อนสายตัด";
            if (ringTimerFill != null) ringTimerFill.fillAmount = 1f;
            if (ringTimerText != null) ringTimerText.text = Mathf.CeilToInt(evt.RingSeconds).ToString();

            if (complaintText != null) complaintText.text = evt.ComplaintText;
            if (contractText != null) contractText.text = $"งาน: {evt.ContractTitle}";
            if (answerHintText != null) answerHintText.text = "เลือกข้อที่ลูกค้าจะเชื่อที่สุด (ความเนียนถูกซ่อนไว้จนวางสาย)";

            CallbackAnswer[] answers = CallbackComplaints.GetAnswers((CallbackComplaintKind)evt.KindIndex);
            for (int i = 0; i < answerButtons.Length; i++)
            {
                if (answerLabels[i] != null)
                {
                    answerLabels[i].text = i < answers.Length ? $"{(char)('A' + i)}. {answers[i].Text}" : string.Empty;
                    // Smoothness stays hidden before the player answers.
                    answerLabels[i].color = CleanUITheme.TextPrimary;
                }
            }
        }

        private void OnCallResolved(CallbackCallResolvedEvent evt)
        {
            if (panelRoot != null && !panelRoot.activeSelf) panelRoot.SetActive(true);
            ShowPhase(ring: false, answer: false, result: true);

            if (resultIcon != null)
            {
                Sprite icon = evt.WasMissed && phoneMissedSprite != null ? phoneMissedSprite : phoneSprite;
                if (icon != null) resultIcon.sprite = icon;
                resultIcon.color = evt.WasMissed ? CleanUITheme.TextDanger : Color.white;
            }

            if (resultTitleText != null)
            {
                if (evt.WasMissed)
                {
                    resultTitleText.text = "ไม่ได้คุยสาย";
                    resultTitleText.color = CleanUITheme.TextDanger;
                }
                else if (evt.Accepted)
                {
                    resultTitleText.text = "ลูกค้าเชื่อ";
                    resultTitleText.color = CleanUITheme.SuccessEmerald;
                }
                else
                {
                    resultTitleText.text = "ลูกค้าจับได้";
                    resultTitleText.color = CleanUITheme.TextDanger;
                }
            }

            if (resultSmoothnessText != null)
            {
                if (evt.WasMissed || evt.AnswerIndex < 0)
                {
                    resultSmoothnessText.text = string.Empty;
                }
                else
                {
                    string kindName = evt.KindIndex >= 0
                        ? CallbackComplaints.GetDisplayName((CallbackComplaintKind)evt.KindIndex)
                        : string.Empty;
                    resultSmoothnessText.text =
                        $"เรื่องที่ฟ้อง: {kindName}\nความเนียนของคำตอบที่เลือก: {evt.Smoothness}%   •   ลูกค้ามีโอกาสจับได้ {Mathf.RoundToInt(evt.CatchChance * 100f)}%";
                    resultSmoothnessText.color = evt.Smoothness >= 85 ? CleanUITheme.TextAmber : CleanUITheme.TextSecondary;
                }
            }

            if (resultStatsText != null)
            {
                string money = evt.MoneyDelta == 0 ? "ไม่เปลี่ยน" : (evt.MoneyDelta > 0 ? $"+฿{evt.MoneyDelta}" : $"-฿{Mathf.Abs(evt.MoneyDelta)}");
                string heat = evt.HeatDelta == 0 ? "ไม่เปลี่ยน" : (evt.HeatDelta > 0 ? $"+{evt.HeatDelta}" : evt.HeatDelta.ToString());
                string rep = evt.ReputationDelta == 0 ? "ไม่เปลี่ยน" : (evt.ReputationDelta > 0 ? $"+{evt.ReputationDelta}" : evt.ReputationDelta.ToString());
                resultStatsText.text = $"เงิน: {money}   •   Heat: {heat}   •   ชื่อเสียง: {rep}";
                resultStatsText.color = evt.Accepted ? CleanUITheme.TextAmber : CleanUITheme.TextDanger;
            }

            if (resultSummaryText != null)
            {
                resultSummaryText.text = evt.Summary;
                resultSummaryText.color = evt.Accepted ? CleanUITheme.SuccessEmerald : CleanUITheme.TextPrimary;
            }
        }

        // ------------------------------------------------------------------ ticking

        private void Update()
        {
            if (!isOpen || callbackManager == null)
            {
                return;
            }

            switch (callbackManager.State)
            {
                case CallbackCallState.Ringing:
                    ShowPhase(ring: true, answer: false, result: false);
                    UpdateTimer(ringTimerFill, ringTimerText, callbackManager.RemainingRingSeconds, callbackManager.RingSeconds);
                    AnimatePhoneIcon();
                    break;

                case CallbackCallState.Answering:
                    ShowPhase(ring: false, answer: true, result: false);
                    UpdateTimer(answerTimerFill, answerTimerText, callbackManager.RemainingAnswerSeconds, callbackManager.AnswerSeconds);
                    break;

                case CallbackCallState.AwaitingCoverUpChoice:
                    ShowPhase(ring: false, answer: false, result: false, coverUp: true);
                    if (coverUpHintText != null && callbackManager.ActiveCall != null)
                    {
                        coverUpHintText.text = $"{Mathf.RoundToInt(callbackManager.PendingCoverUpOutcome.CatchChance * 100f)}% ที่ลูกค้าจะจับได้ — เลือกวิธีปิดเรื่อง";
                    }
                    break;

                case CallbackCallState.Resolved:
                    ShowPhase(ring: false, answer: false, result: true);
                    break;
            }
        }

        private void UpdateTimer(Image fill, Text label, float remaining, float total)
        {
            if (fill != null)
            {
                fill.fillAmount = total > 0.01f ? Mathf.Clamp01(remaining / total) : 0f;
                fill.color = remaining <= 4f ? CleanUITheme.DangerRed : CleanUITheme.AmberPrimary;
            }
            if (label != null)
            {
                label.text = $"{Mathf.CeilToInt(remaining)} วิ";
            }
        }

        private void AnimatePhoneIcon()
        {
            if (phoneIcon == null) return;
            CachePhoneIconBaseY();
            float bob = Mathf.Sin(Time.unscaledTime * 9f) * 4f;
            phoneIcon.rectTransform.anchoredPosition = new Vector2(phoneIcon.rectTransform.anchoredPosition.x, basePhoneIconY + bob);
        }

        private void ShowPhase(bool ring, bool answer, bool result, bool coverUp = false)
        {
            bool changed =
                (answerRoot != null && answerRoot.activeSelf != answer && answer) ||
                (coverUpRoot != null && coverUpRoot.activeSelf != coverUp && coverUp) ||
                (resultRoot != null && resultRoot.activeSelf != result && result);

            if (ringRoot != null && ringRoot.activeSelf != ring) ringRoot.SetActive(ring);
            if (answerRoot != null && answerRoot.activeSelf != answer) answerRoot.SetActive(answer);
            if (resultRoot != null && resultRoot.activeSelf != result) resultRoot.SetActive(result);
            if (coverUpRoot != null && coverUpRoot.activeSelf != coverUp) coverUpRoot.SetActive(coverUp);

            if (changed)
            {
                Canvas.ForceUpdateCanvases();
                if (answer && answerScrollRect != null) answerScrollRect.verticalNormalizedPosition = 1f;
                if (coverUp && coverUpScrollRect != null) coverUpScrollRect.verticalNormalizedPosition = 1f;
                if (result && resultScrollRect != null) resultScrollRect.verticalNormalizedPosition = 1f;
            }
        }

        // ------------------------------------------------------------------ buttons

        private void OnCoverUpRequested(CallbackCoverUpRequestedEvent evt)
        {
            if (panelRoot != null && !panelRoot.activeSelf) panelRoot.SetActive(true);
            ShowPhase(ring: false, answer: false, result: false, coverUp: true);

            if (coverUpHeaderText != null)
            {
                coverUpHeaderText.text = "ลูกค้าจับได้! จะปิดเรื่องยังไง?";
            }

            if (coverUpHintText != null)
            {
                coverUpHintText.text = evt.CatSoftensCustomer
                    ? "ลูกค้าอุ้มแมวของคุณอยู่ — เขาอาจใจอ่อน"
                    : string.Empty;
            }

            for (int i = 0; i < coverUpButtons.Length && i < coverUpLabels.Length; i++)
            {
                CallbackCoverUpOption option = (CallbackCoverUpOption)i;
                if (coverUpLabels[i] != null)
                {
                    coverUpLabels[i].text = $"{CallbackCoverUps.GetLabel(option)}\n<size=20>{CallbackCoverUps.GetDetail(option, evt.FineAmount)}</size>";
                }
            }
        }

        private void HandleCoverUp(int index)
        {
            if (callbackManager == null) return;
            CallbackCoverUpOption option = (CallbackCoverUpOption)Mathf.Clamp(index, 0, 2);
            callbackManager.ResolveCoverUp(option);
            ShowPhase(ring: false, answer: false, result: true);
        }

        private void HandleAccept()
        {
            if (callbackManager == null) return;
            if (callbackManager.AcceptCall())
            {
                ShowPhase(ring: false, answer: true, result: false);
            }
        }

        private void HandleDecline()
        {
            callbackManager?.DeclineCall();
        }

        private void HandleAnswer(int index)
        {
            callbackManager?.SubmitAnswer(index);
        }

        private void HandleHangup()
        {
            callbackManager?.CloseResolvedCall();
            isOpen = false;
            if (panelRoot != null) panelRoot.SetActive(false);
            workshopController?.SetModalOpenState(false);
        }
    }
}

using ITGI.Core;
using ITGI.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace ITGI.UI
{
    /// <summary>
    /// Clean Contract Completion summary modal (shown when a contract Passes).
    /// Failed/Partial contracts route to DisputeModalUI.
    /// </summary>
    public class ContractResultUI : MonoBehaviour
    {
        [SerializeField] private WorkshopController workshopController;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Image statusIconImage;
        [SerializeField] private Sprite passSprite;
        [SerializeField] private Sprite failSprite;
        [SerializeField] private Text titleText;
        [SerializeField] private Text payoutText;
        [SerializeField] private Text detailsText;
        [SerializeField] private Button continueButton;
        [SerializeField] private ScrollRect contentScrollRect;

        private bool isOpen;
        public bool IsOpen => isOpen;
        public ScrollRect ContentScrollRect => contentScrollRect;

        private void Awake()
        {
            if (workshopController == null) workshopController = FindFirstObjectByType<WorkshopController>();
        }

        private void OnEnable()
        {
            if (continueButton != null)
            {
                continueButton.onClick.RemoveAllListeners();
                continueButton.onClick.AddListener(CloseResult);
            }
            EventBus.Subscribe<ContractEvaluatedEvent>(OnContractEvaluated);
        }

        private void Start()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            isOpen = false;
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ContractEvaluatedEvent>(OnContractEvaluated);
        }

        public void ConfigureReferences(
            WorkshopController controller,
            GameObject root,
            Image icon,
            Sprite pass,
            Sprite fail,
            Text title,
            Text payout,
            Text details,
            Button continueBtn)
        {
            workshopController = controller;
            panelRoot = root;
            statusIconImage = icon;
            passSprite = pass;
            failSprite = fail;
            titleText = title;
            payoutText = payout;
            detailsText = details;
            continueButton = continueBtn;
        }

        public void ConfigureScrollView(ScrollRect scroll)
        {
            contentScrollRect = scroll;
        }

        private void OnContractEvaluated(ContractEvaluatedEvent evt)
        {
            // Only show ContractResultUI for clean PASS; Fail/PartialPass open DisputeModalUI instead.
            if (!evt.Passed)
            {
                return;
            }

            isOpen = true;
            if (panelRoot != null) panelRoot.SetActive(true);
            workshopController?.SetModalOpenState(true);

            if (statusIconImage != null)
            {
                statusIconImage.sprite = passSprite;
            }

            if (titleText != null)
            {
                titleText.text = $"ส่งงานสำเร็จ — {evt.Title}";
                titleText.color = CleanUITheme.SuccessEmerald;
            }

            if (payoutText != null)
            {
                payoutText.text = $"ค่าจ้าง: +฿{evt.Payout}   •   ชื่อเสียง: +{evt.ReputationDelta}";
                payoutText.color = CleanUITheme.TextAmber;
            }

            if (detailsText != null)
            {
                detailsText.text = evt.Summary;
                detailsText.color = CleanUITheme.TextPrimary;
            }

            Canvas.ForceUpdateCanvases();
            if (contentScrollRect != null) contentScrollRect.verticalNormalizedPosition = 1f;
        }

        public void CloseResult()
        {
            isOpen = false;
            if (panelRoot != null) panelRoot.SetActive(false);
            workshopController?.SetModalOpenState(false);
        }
    }
}

using ITGI.Core;
using ITGI.Gameplay;
using ITGI.Gameplay.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace ITGI.UI
{
    /// <summary>
    /// Industrial Comedy 3-Choice Dispute Modal shown when a contract fails or partially fails:
    /// 1) Pay Fine (Heat +0, Rep -5)
    /// 2) Refuse & Flee ($0, Heat +1, Rep -12)
    /// 3) Hire Gang (+50% payout minus fixer cut, Heat +2, Rep -18)
    /// </summary>
    public class DisputeModalUI : MonoBehaviour
    {
        [SerializeField] private WorkshopController workshopController;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text headerText;
        [SerializeField] private Text summaryText;
        [SerializeField] private Button payFineButton;
        [SerializeField] private Text payFineLabel;
        [SerializeField] private Button refuseFleeButton;
        [SerializeField] private Text refuseFleeLabel;
        [SerializeField] private Button hireGangButton;
        [SerializeField] private Text hireGangLabel;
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
            BindButtons();
            EventBus.Subscribe<DisputeOpenedEvent>(OnDisputeOpened);
            EventBus.Subscribe<DisputeResolvedEvent>(OnDisputeResolved);
        }

        private void Start()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            isOpen = false;
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<DisputeOpenedEvent>(OnDisputeOpened);
            EventBus.Unsubscribe<DisputeResolvedEvent>(OnDisputeResolved);
        }

        public void ConfigureReferences(
            WorkshopController controller,
            GameObject root,
            Text header,
            Text summary,
            Button payBtn,
            Text payTxt,
            Button fleeBtn,
            Text fleeTxt,
            Button gangBtn,
            Text gangTxt)
        {
            workshopController = controller;
            panelRoot = root;
            headerText = header;
            summaryText = summary;
            payFineButton = payBtn;
            payFineLabel = payTxt;
            refuseFleeButton = fleeBtn;
            refuseFleeLabel = fleeTxt;
            hireGangButton = gangBtn;
            hireGangLabel = gangTxt;
        }

        public void ConfigureScrollView(ScrollRect scroll)
        {
            contentScrollRect = scroll;
        }

        private void BindButtons()
        {
            if (payFineButton != null)
            {
                payFineButton.onClick.RemoveAllListeners();
                payFineButton.onClick.AddListener(() => Choose(DisputeChoice.PayFine));
            }

            if (refuseFleeButton != null)
            {
                refuseFleeButton.onClick.RemoveAllListeners();
                refuseFleeButton.onClick.AddListener(() => Choose(DisputeChoice.RefuseAndFlee));
            }

            if (hireGangButton != null)
            {
                hireGangButton.onClick.RemoveAllListeners();
                hireGangButton.onClick.AddListener(() => Choose(DisputeChoice.HireGang));
            }
        }

        private void OnDisputeOpened(DisputeOpenedEvent evt)
        {
            isOpen = true;
            if (panelRoot != null) panelRoot.SetActive(true);
            workshopController?.SetModalOpenState(true);

            if (headerText != null)
            {
                headerText.text = $"ข้อพิพาทกับลูกค้า — {evt.ContractTitle}";
            }

            if (summaryText != null)
            {
                summaryText.text = evt.FailureSummary;
            }

            if (payFineLabel != null)
            {
                payFineLabel.text = $"จ่ายค่าปรับ (-฿{evt.FineAmount})\nจบเรื่องถูกกฎหมาย  •  ความเสี่ยง +0  •  ชื่อเสียง -5";
            }

            if (refuseFleeLabel != null)
            {
                refuseFleeLabel.text = "ปฏิเสธแล้วหนี (฿0)\nชิ่งหนีทันที  •  ความเสี่ยง +1  •  ชื่อเสียง -12";
            }

            if (hireGangLabel != null)
            {
                int net = evt.PartialRewardAmount - evt.GangCutAmount;
                string sign = net >= 0 ? "+" : "-";
                hireGangLabel.text = $"จ้างแก๊งทวงเงิน ({sign}฿{Mathf.Abs(net)} สุทธิ)\nบังคับจ่าย 50%  •  ความเสี่ยง +2  •  ชื่อเสียง -18";
            }

            Canvas.ForceUpdateCanvases();
            if (contentScrollRect != null) contentScrollRect.verticalNormalizedPosition = 1f;
        }

        private void Choose(DisputeChoice choice)
        {
            workshopController?.ResolveDispute(choice);
            CloseModal();
        }

        private void OnDisputeResolved(DisputeResolvedEvent evt)
        {
            if (isOpen)
            {
                CloseModal();
            }
        }

        public void CloseModal()
        {
            isOpen = false;
            if (panelRoot != null) panelRoot.SetActive(false);
            workshopController?.SetModalOpenState(false);
        }
    }
}

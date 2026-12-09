using System.Collections.Generic;
using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ITGI.UI
{
    /// <summary>
    /// Modern Clean Dark Frosted Glass Workshop Computer App (100% Thai + Prompt Font):
    /// - Header: System Title + Wallet Balance + Reputation + Close [Esc]
    /// - 2 Main Tabs: สั่งซื้ออะไหล่ (ร้านมาตรฐาน / ตลาดมืด) and รับงานลูกค้า (6 Contracts)
    /// - Spacious aligned cards with smooth Hover/Pressed transitions and auto cursor unlock/lock.
    /// </summary>
    public class WorkshopComputerTerminalUI : MonoBehaviour
    {
        public enum TerminalTab
        {
            OrderHardware = 0,
            OrderBlackMarket = 1,
            ClientJobs = 2,
            FakeStickers = 3,
            CareerLedger = 4
        }

        [SerializeField] private WorkshopController workshopController;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text moneyStatusText;
        [SerializeField] private Text repStatusText;
        [SerializeField] private Text activeJobBarText;
        [SerializeField] private Button orderPartsMainTabButton;
        [SerializeField] private Text orderPartsMainTabLabel;
        [SerializeField] private Button jobsMainTabButton;
        [SerializeField] private Text jobsMainTabLabel;
        [SerializeField] private GameObject shopSubBarRoot;
        [SerializeField] private Button hardwareSubTabButton;
        [SerializeField] private Text hardwareSubTabLabel;
        [SerializeField] private Button blackMarketSubTabButton;
        [SerializeField] private Text blackMarketSubTabLabel;
        [SerializeField] private Button refreshDealsButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private GameObject partsGridRoot;
        [SerializeField] private GameObject jobsListRoot;

        [Header("Parts Order Rows (18 Fixed Grid Slots)")]
        [SerializeField] private List<GameObject> partRows = new List<GameObject>();
        [SerializeField] private List<Image> partIcons = new List<Image>();
        [SerializeField] private List<Text> partNameTexts = new List<Text>();
        [SerializeField] private List<Text> partMetaTexts = new List<Text>();
        [SerializeField] private List<Button> partOrderButtons = new List<Button>();
        [SerializeField] private List<Text> partOrderButtonLabels = new List<Text>();

        [Header("Client Job Rows (6 Contract Cards)")]
        [SerializeField] private List<GameObject> jobRows = new List<GameObject>();
        [SerializeField] private List<Text> jobTitleTexts = new List<Text>();
        [SerializeField] private List<Text> jobDetailTexts = new List<Text>();
        [SerializeField] private List<Button> jobActionButtons = new List<Button>();
        [SerializeField] private List<Text> jobActionLabels = new List<Text>();

        [Header("Fake Spec Sticker Printing Tab")]
        [SerializeField] private StickerPrinter stickerPrinter;
        [SerializeField] private Button stickerMainTabButton;
        [SerializeField] private Text stickerMainTabLabel;
        [SerializeField] private GameObject stickerPanelRoot;
        [SerializeField] private List<GameObject> stickerRows = new List<GameObject>();
        [SerializeField] private List<Text> stickerNameTexts = new List<Text>();
        [SerializeField] private List<Text> stickerMetaTexts = new List<Text>();
        [SerializeField] private List<Button> stickerPrintButtons = new List<Button>();
        [SerializeField] private List<Text> stickerPrintButtonLabels = new List<Text>();

        [Header("Career Ledger Tab")]
        [SerializeField] private Button ledgerMainTabButton;
        [SerializeField] private Text ledgerMainTabLabel;
        [SerializeField] private GameObject ledgerPanelRoot;
        [SerializeField] private CareerLedgerUI ledgerUi;

        [Header("Scroll Views & Job Cancel")]
        [SerializeField] private Button abandonJobButton;
        [SerializeField] private ScrollRect partsScrollRect;
        [SerializeField] private ScrollRect stickerScrollRect;
        [SerializeField] private ScrollRect ledgerScrollRect;

        private TerminalTab activeTab = TerminalTab.OrderHardware;
        private bool isOpen;
        private bool lastPrinterBusy;
        private int lastClosedFrame = -1;

        public bool IsOpen => isOpen;
        public TerminalTab ActiveTab => activeTab;
        public bool ClosedThisFrame => lastClosedFrame == Time.frameCount;
        public Button AbandonJobButton => abandonJobButton;
        public ScrollRect PartsScrollRect => partsScrollRect;
        public ScrollRect StickerScrollRect => stickerScrollRect;
        public ScrollRect LedgerScrollRect => ledgerScrollRect;

        private void Awake()
        {
            if (workshopController == null) workshopController = FindFirstObjectByType<WorkshopController>();
        }

        private void OnEnable()
        {
            BindStaticButtons();
            EventBus.Subscribe<ComputerTerminalRequestedEvent>(OnTerminalRequested);
            EventBus.Subscribe<MoneyChangedEvent>(OnStateChanged);
            EventBus.Subscribe<EconomyStateChangedEvent>(OnEconomyChanged);
            EventBus.Subscribe<InventoryChangedEvent>(OnInventoryChanged);
            EventBus.Subscribe<ContractAcceptedEvent>(OnContractAccepted);
            EventBus.Subscribe<ContractEvaluatedEvent>(OnContractEvaluated);
        }

        private void Start()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            isOpen = false;
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ComputerTerminalRequestedEvent>(OnTerminalRequested);
            EventBus.Unsubscribe<MoneyChangedEvent>(OnStateChanged);
            EventBus.Unsubscribe<EconomyStateChangedEvent>(OnEconomyChanged);
            EventBus.Unsubscribe<InventoryChangedEvent>(OnInventoryChanged);
            EventBus.Unsubscribe<ContractAcceptedEvent>(OnContractAccepted);
            EventBus.Unsubscribe<ContractEvaluatedEvent>(OnContractEvaluated);
        }

        private void Update()
        {
            if (!isOpen)
            {
                return;
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                CloseTerminal();
            }

            if (isOpen && activeTab == TerminalTab.FakeStickers)
            {
                bool printerBusy = stickerPrinter != null
                    && (stickerPrinter.IsPrinting || stickerPrinter.CooldownRemaining > 0f);
                if (printerBusy != lastPrinterBusy)
                {
                    lastPrinterBusy = printerBusy;
                    RefreshFakeStickers();
                }
            }
        }

        public void ConfigureReferences(
            WorkshopController controller,
            GameObject root,
            Text moneyTxt,
            Text repTxt,
            Text activeJobBar,
            Button orderMainBtn,
            Text orderMainLbl,
            Button jobsMainBtn,
            Text jobsMainLbl,
            GameObject subBarRoot,
            Button hwSubBtn,
            Text hwSubLbl,
            Button bmSubBtn,
            Text bmSubLbl,
            Button refreshBtn,
            Button closeBtn,
            GameObject partsGrid,
            GameObject jobsList,
            List<GameObject> pRows,
            List<Image> pIcons,
            List<Text> pNames,
            List<Text> pMetas,
            List<Button> pBtns,
            List<Text> pBtnLabels,
            List<GameObject> jRows,
            List<Text> jTitles,
            List<Text> jDetails,
            List<Button> jBtns,
            List<Text> jBtnLabels,
            StickerPrinter printer = null,
            Button stickerTabBtn = null,
            Text stickerTabLbl = null,
            GameObject stickerPanel = null,
            List<GameObject> sRows = null,
            List<Text> sNames = null,
            List<Text> sMetas = null,
            List<Button> sBtns = null,
            List<Text> sBtnLabels = null)
        {
            workshopController = controller;
            panelRoot = root;
            moneyStatusText = moneyTxt;
            repStatusText = repTxt;
            activeJobBarText = activeJobBar;
            orderPartsMainTabButton = orderMainBtn;
            orderPartsMainTabLabel = orderMainLbl;
            jobsMainTabButton = jobsMainBtn;
            jobsMainTabLabel = jobsMainLbl;
            shopSubBarRoot = subBarRoot;
            hardwareSubTabButton = hwSubBtn;
            hardwareSubTabLabel = hwSubLbl;
            blackMarketSubTabButton = bmSubBtn;
            blackMarketSubTabLabel = bmSubLbl;
            refreshDealsButton = refreshBtn;
            closeButton = closeBtn;
            partsGridRoot = partsGrid;
            jobsListRoot = jobsList;
            partRows = pRows ?? new List<GameObject>();
            partIcons = pIcons ?? new List<Image>();
            partNameTexts = pNames ?? new List<Text>();
            partMetaTexts = pMetas ?? new List<Text>();
            partOrderButtons = pBtns ?? new List<Button>();
            partOrderButtonLabels = pBtnLabels ?? new List<Text>();
            jobRows = jRows ?? new List<GameObject>();
            jobTitleTexts = jTitles ?? new List<Text>();
            jobDetailTexts = jDetails ?? new List<Text>();
            jobActionButtons = jBtns ?? new List<Button>();
            jobActionLabels = jBtnLabels ?? new List<Text>();

            stickerPrinter = printer;
            stickerMainTabButton = stickerTabBtn;
            stickerMainTabLabel = stickerTabLbl;
            stickerPanelRoot = stickerPanel;
            stickerRows = sRows ?? new List<GameObject>();
            stickerNameTexts = sNames ?? new List<Text>();
            stickerMetaTexts = sMetas ?? new List<Text>();
            stickerPrintButtons = sBtns ?? new List<Button>();
            stickerPrintButtonLabels = sBtnLabels ?? new List<Text>();
        }

        public void ConfigureScrollAndAbandon(
            Button abandonBtn,
            ScrollRect partsScroll,
            ScrollRect stickerScroll,
            ScrollRect ledgerScroll)
        {
            abandonJobButton = abandonBtn;
            partsScrollRect = partsScroll;
            stickerScrollRect = stickerScroll;
            ledgerScrollRect = ledgerScroll;
            BindStaticButtons();
        }

        public void OpenTerminal(string initialTab = "shop")
        {
            // ClientJobs tab has been replaced by incoming customer phone calls; redirect "jobs" to OrderHardware.
            if (initialTab == "blackmarket") activeTab = TerminalTab.OrderBlackMarket;
            else if (initialTab == "stickers") activeTab = TerminalTab.FakeStickers;
            else if (initialTab == "ledger") activeTab = TerminalTab.CareerLedger;
            else activeTab = TerminalTab.OrderHardware;

            isOpen = true;
            if (panelRoot != null) panelRoot.SetActive(true);
            workshopController?.SetModalOpenState(true);
            RefreshTerminal();
            ResetActiveScrollToTop();
        }

        /// <summary>
        /// Registers the 5th tab "สมุดบัญชีอู่" (career ledger). The terminal owns the tab row so the setup
        /// builder only has to pass the button, its label, the panel and the ledger view.
        /// </summary>
        public void RegisterLedgerTab(Button tabButton, Text tabLabel, GameObject panel, CareerLedgerUI ledger)
        {
            ledgerMainTabButton = tabButton;
            ledgerMainTabLabel = tabLabel;
            ledgerPanelRoot = panel;
            ledgerUi = ledger;

            if (ledgerMainTabButton != null)
            {
                ledgerMainTabButton.onClick.RemoveAllListeners();
                ledgerMainTabButton.onClick.AddListener(() => SelectTab(TerminalTab.CareerLedger));
            }
        }

        public void SelectTab(TerminalTab tab)
        {
            if (tab == TerminalTab.ClientJobs)
            {
                tab = TerminalTab.OrderHardware;
            }

            activeTab = tab;
            RefreshTerminal();
            ResetActiveScrollToTop();
        }

        public void CloseTerminal()
        {
            if (!isOpen)
            {
                return;
            }

            isOpen = false;
            lastClosedFrame = Time.frameCount;
            if (panelRoot != null) panelRoot.SetActive(false);
            workshopController?.SetModalOpenState(false);
        }

        private void BindStaticButtons()
        {
            if (orderPartsMainTabButton != null)
            {
                orderPartsMainTabButton.onClick.RemoveAllListeners();
                orderPartsMainTabButton.onClick.AddListener(() =>
                {
                    if (activeTab == TerminalTab.OrderHardware || activeTab == TerminalTab.OrderBlackMarket) RefreshTerminal();
                    else SelectTab(TerminalTab.OrderHardware);
                });
            }

            if (jobsMainTabButton != null)
            {
                jobsMainTabButton.onClick.RemoveAllListeners();
                jobsMainTabButton.onClick.AddListener(() => SelectTab(TerminalTab.ClientJobs));
            }

            if (stickerMainTabButton != null)
            {
                stickerMainTabButton.onClick.RemoveAllListeners();
                stickerMainTabButton.onClick.AddListener(() => SelectTab(TerminalTab.FakeStickers));
            }

            if (hardwareSubTabButton != null)
            {
                hardwareSubTabButton.onClick.RemoveAllListeners();
                hardwareSubTabButton.onClick.AddListener(() => SelectTab(TerminalTab.OrderHardware));
            }

            if (blackMarketSubTabButton != null)
            {
                blackMarketSubTabButton.onClick.RemoveAllListeners();
                blackMarketSubTabButton.onClick.AddListener(() => SelectTab(TerminalTab.OrderBlackMarket));
            }

            if (refreshDealsButton != null)
            {
                refreshDealsButton.onClick.RemoveAllListeners();
                refreshDealsButton.onClick.AddListener(() =>
                {
                    workshopController?.RefreshBlackMarketDeals();
                    RefreshTerminal();
                });
            }

            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(CloseTerminal);
            }

            if (abandonJobButton != null)
            {
                abandonJobButton.onClick.RemoveAllListeners();
                abandonJobButton.onClick.AddListener(() =>
                {
                    workshopController?.AbandonActiveContract();
                    RefreshTerminal();
                });
            }
        }

        public void RefreshTerminal()
        {
            if (workshopController == null)
            {
                return;
            }

            if (activeTab == TerminalTab.ClientJobs)
            {
                activeTab = TerminalTab.OrderHardware;
            }

            if (moneyStatusText != null)
            {
                moneyStatusText.text = $"เงินคงเหลือ ฿{workshopController.CurrentMoney}";
                moneyStatusText.color = CleanUITheme.TextAmber;
            }

            if (repStatusText != null)
            {
                repStatusText.text = $"ชื่อเสียง {workshopController.CurrentReputation}";
                repStatusText.color = CleanUITheme.TextSecondary;
            }

            ContractSO active = workshopController.ActiveContract;
            if (activeJobBarText != null)
            {
                activeJobBarText.text = active != null
                    ? $"งานปัจจุบัน: {active.Title} (รางวัล ฿{active.RewardMoney})  •  {workshopController.GetCompactObjectiveText()}"
                    : "งานปัจจุบัน: ยังไม่มีงาน — รอรับสายลูกค้าที่โทรเข้ามา";
                activeJobBarText.color = active != null ? CleanUITheme.TextAmber : CleanUITheme.TextSecondary;
            }

            if (abandonJobButton != null)
            {
                abandonJobButton.gameObject.SetActive(active != null);
            }

            if (jobsMainTabButton != null)
            {
                jobsMainTabButton.gameObject.SetActive(false);
            }

            if (jobsListRoot != null)
            {
                jobsListRoot.SetActive(false);
            }

            bool isOrderSection = activeTab == TerminalTab.OrderHardware || activeTab == TerminalTab.OrderBlackMarket;
            bool isStickerSection = activeTab == TerminalTab.FakeStickers;
            bool isLedgerSection = activeTab == TerminalTab.CareerLedger;

            StyleTabButton(orderPartsMainTabButton, orderPartsMainTabLabel, isOrderSection, CleanSurfaceKind.ButtonPrimary);
            StyleTabButton(stickerMainTabButton, stickerMainTabLabel, isStickerSection, CleanSurfaceKind.ButtonPrimary);
            StyleTabButton(ledgerMainTabButton, ledgerMainTabLabel, isLedgerSection, CleanSurfaceKind.ButtonPrimary);

            if (shopSubBarRoot != null) shopSubBarRoot.SetActive(isOrderSection);
            StyleTabButton(hardwareSubTabButton, hardwareSubTabLabel, activeTab == TerminalTab.OrderHardware, CleanSurfaceKind.ButtonPrimary);
            StyleTabButton(blackMarketSubTabButton, blackMarketSubTabLabel, activeTab == TerminalTab.OrderBlackMarket, CleanSurfaceKind.ButtonDanger);

            if (refreshDealsButton != null)
            {
                refreshDealsButton.gameObject.SetActive(activeTab == TerminalTab.OrderBlackMarket);
            }

            if (partsGridRoot != null) partsGridRoot.SetActive(isOrderSection);
            if (stickerPanelRoot != null) stickerPanelRoot.SetActive(isStickerSection);
            if (ledgerPanelRoot != null) ledgerPanelRoot.SetActive(isLedgerSection);

            if (activeTab == TerminalTab.OrderHardware) RefreshHardwareParts();
            else if (activeTab == TerminalTab.OrderBlackMarket) RefreshBlackMarketDeals();
            else if (activeTab == TerminalTab.FakeStickers) RefreshFakeStickers();
            else if (ledgerUi != null) ledgerUi.Refresh();
        }

        private void ResetActiveScrollToTop()
        {
            Canvas.ForceUpdateCanvases();
            if (activeTab == TerminalTab.OrderHardware || activeTab == TerminalTab.OrderBlackMarket)
            {
                if (partsScrollRect != null) partsScrollRect.verticalNormalizedPosition = 1f;
            }
            else if (activeTab == TerminalTab.FakeStickers)
            {
                if (stickerScrollRect != null) stickerScrollRect.verticalNormalizedPosition = 1f;
            }
            else if (activeTab == TerminalTab.CareerLedger)
            {
                if (ledgerScrollRect != null) ledgerScrollRect.verticalNormalizedPosition = 1f;
            }
        }

        private void RefreshFakeStickers()
        {
            FakeStickerGrade[] grades = { FakeStickerGrade.AuthenticClaim100, FakeStickerGrade.PremiumForgedMot };

            for (int i = 0; i < stickerRows.Count; i++)
            {
                bool active = i < grades.Length;
                if (stickerRows[i] != null) stickerRows[i].SetActive(active);
                if (!active) continue;

                FakeStickerGrade grade = grades[i];
                int price = stickerPrinter != null
                    ? stickerPrinter.GetPriceFor(grade)
                    : Mathf.RoundToInt(FakeSpecSticker.GetPriceFor(grade));
                int hidePercent = Mathf.RoundToInt(FakeSpecSticker.GetHideChanceFor(grade) * 100f);
                bool canAfford = workshopController != null && workshopController.CurrentMoney >= price;
                bool ready = stickerPrinter != null
                    && !stickerPrinter.IsPrinting
                    && stickerPrinter.CooldownRemaining <= 0f;

                if (i < stickerNameTexts.Count && stickerNameTexts[i] != null)
                {
                    stickerNameTexts[i].text = FakeSpecSticker.GetGradeDisplayName(grade);
                    stickerNameTexts[i].color = grade == FakeStickerGrade.PremiumForgedMot
                        ? CleanUITheme.TextAmber
                        : CleanUITheme.TextPrimary;
                }

                if (i < stickerMetaTexts.Count && stickerMetaTexts[i] != null)
                {
                    stickerMetaTexts[i].text = grade == FakeStickerGrade.PremiumForgedMot
                        ? $"ซ่อนสเปกตลาดมืด {hidePercent}% + ช่วยลด Heat 1 ระดับ  •  ราคา ฿{price}"
                        : $"ซ่อนสเปกตลาดมืดจากการตรวจสายตาลูกค้า {hidePercent}%  •  ราคา ฿{price}";
                    stickerMetaTexts[i].color = CleanUITheme.TextSecondary;
                }

                if (i < stickerPrintButtonLabels.Count && stickerPrintButtonLabels[i] != null)
                {
                    stickerPrintButtonLabels[i].text = ready ? $"สั่งปริ้น ฿{price}" : "กำลังปริ้น...";
                    stickerPrintButtonLabels[i].color = canAfford && ready ? CleanUITheme.TextOnAmber : CleanUITheme.TextSecondary;
                }

                if (i < stickerPrintButtons.Count && stickerPrintButtons[i] != null)
                {
                    Button printButton = stickerPrintButtons[i];
                    printButton.interactable = canAfford && ready;
                    ApplyButtonStyle(printButton, CleanSurfaceKind.ButtonPrimary);
                    printButton.onClick.RemoveAllListeners();
                    FakeStickerGrade capturedGrade = grade;
                    printButton.onClick.AddListener(() =>
                    {
                        bool printed = stickerPrinter != null && stickerPrinter.TryPrint(capturedGrade);
                        if (!printed && stickerPrinter == null)
                        {
                            EventBus.Publish(new WorkshopNotificationEvent("เครื่องปริ้นสติกเกอร์ยังไม่ได้ติดตั้ง", isWarning: true));
                        }
                        RefreshTerminal();
                    });
                }
            }
        }

        private void RefreshHardwareParts()
        {
            PartCatalogSO catalog = workshopController.PartCatalog;
            int count = catalog != null ? catalog.Count : 0;

            for (int i = 0; i < partRows.Count; i++)
            {
                bool active = i < count;
                if (partRows[i] != null) partRows[i].SetActive(active);
                if (!active) continue;

                PartDataSO part = catalog.GetAt(i);
                int price = workshopController.GetHardwarePrice(part);
                int stock = workshopController.GetAvailablePartCount(part.PartId);
                bool canAfford = workshopController.CurrentMoney >= price;

                if (i < partIcons.Count && partIcons[i] != null)
                {
                    partIcons[i].sprite = part.Icon;
                    partIcons[i].enabled = part.Icon != null;
                }

                if (i < partNameTexts.Count && partNameTexts[i] != null)
                {
                    partNameTexts[i].text = part.DisplayName;
                    partNameTexts[i].color = CleanUITheme.TextPrimary;
                }

                if (i < partMetaTexts.Count && partMetaTexts[i] != null)
                {
                    partMetaTexts[i].text = $"บนชั้นวาง: {stock} ชิ้น  •  ของแท้มาตรฐาน";
                    partMetaTexts[i].color = stock > 0 ? CleanUITheme.TextSecondary : CleanUITheme.TextDanger;
                }

                if (i < partOrderButtonLabels.Count && partOrderButtonLabels[i] != null)
                {
                    partOrderButtonLabels[i].text = $"สั่งซื้อ ฿{price}";
                    partOrderButtonLabels[i].color = canAfford ? CleanUITheme.TextOnAmber : CleanUITheme.TextSecondary;
                }

                if (i < partOrderButtons.Count && partOrderButtons[i] != null)
                {
                    partOrderButtons[i].interactable = canAfford;
                    ApplyButtonStyle(partOrderButtons[i], CleanSurfaceKind.ButtonPrimary);
                    partOrderButtons[i].onClick.RemoveAllListeners();
                    PartDataSO captured = part;
                    partOrderButtons[i].onClick.AddListener(() =>
                    {
                        workshopController.BuyFromHardwareStore(captured);
                        RefreshTerminal();
                    });
                }
            }
        }

        private void RefreshBlackMarketDeals()
        {
            IReadOnlyList<BlackMarketOffer> offers = workshopController.BlackMarketOffers;
            int count = offers != null ? offers.Count : 0;

            for (int i = 0; i < partRows.Count; i++)
            {
                bool active = i < count;
                if (partRows[i] != null) partRows[i].SetActive(active);
                if (!active) continue;

                BlackMarketOffer offer = offers[i];
                PartDataSO part = offer.partData;
                int stock = part != null ? workshopController.GetAvailablePartCount(part.PartId) : 0;
                bool canBuy = !offer.isSold && workshopController.CurrentMoney >= offer.discountedPrice;

                if (i < partIcons.Count && partIcons[i] != null)
                {
                    partIcons[i].sprite = part != null ? part.Icon : null;
                    partIcons[i].enabled = part != null && part.Icon != null;
                }

                if (i < partNameTexts.Count && partNameTexts[i] != null)
                {
                    partNameTexts[i].text = part != null
                        ? $"{part.DisplayName} (ลด {Mathf.RoundToInt(offer.discountPercent * 100f)}%)"
                        : "อะไหล่ปริศนา";
                    partNameTexts[i].color = CleanUITheme.TextDanger;
                }

                if (i < partMetaTexts.Count && partMetaTexts[i] != null)
                {
                    partMetaTexts[i].text = offer.isSold ? "ขายหมดแล้ว" : $"บนชั้นวาง: {stock} ชิ้น  •  ไม่มีประกัน";
                    partMetaTexts[i].color = CleanUITheme.TextSecondary;
                }

                if (i < partOrderButtonLabels.Count && partOrderButtonLabels[i] != null)
                {
                    partOrderButtonLabels[i].text = offer.isSold ? "หมดแล้ว" : $"ซื้อ ฿{offer.discountedPrice}";
                    partOrderButtonLabels[i].color = canBuy ? CleanUITheme.TextPrimary : CleanUITheme.TextSecondary;
                }

                if (i < partOrderButtons.Count && partOrderButtons[i] != null)
                {
                    partOrderButtons[i].interactable = canBuy;
                    ApplyButtonStyle(partOrderButtons[i], offer.isSold ? CleanSurfaceKind.ButtonSecondary : CleanSurfaceKind.ButtonDanger);
                    partOrderButtons[i].onClick.RemoveAllListeners();
                    string offerId = offer.offerId;
                    partOrderButtons[i].onClick.AddListener(() =>
                    {
                        workshopController.BuyFromBlackMarketOffer(offerId);
                        RefreshTerminal();
                    });
                }
            }
        }

        private void RefreshClientJobs()
        {
            ContractCatalogSO catalog = workshopController.ContractCatalog;
            ContractSO activeJob = workshopController.ActiveContract;
            int count = catalog != null ? catalog.Count : 0;

            for (int i = 0; i < jobRows.Count; i++)
            {
                bool active = i < count;
                if (jobRows[i] != null) jobRows[i].SetActive(active);
                if (!active) continue;

                ContractSO c = catalog.GetAt(i);
                bool isCurrent = activeJob != null && activeJob.ContractId == c.ContractId;
                bool isDone = workshopController.IsContractCompleted(c.ContractId);

                if (i < jobTitleTexts.Count && jobTitleTexts[i] != null)
                {
                    string statusTag = isCurrent ? "  [กำลังทำ]" : (isDone ? "  [สำเร็จแล้ว]" : string.Empty);
                    jobTitleTexts[i].text = $"{c.Title}{statusTag}   •   รางวัล ฿{c.RewardMoney}";
                    jobTitleTexts[i].color = isCurrent ? CleanUITheme.TextAmber : CleanUITheme.TextPrimary;
                }

                if (i < jobDetailTexts.Count && jobDetailTexts[i] != null)
                {
                    string archetypeTh = CleanUITheme.LocalizeContractArchetype(c.Archetype);
                    jobDetailTexts[i].text = $"{c.ClientName} ({archetypeTh})  •  {c.Description}";
                    jobDetailTexts[i].color = CleanUITheme.TextSecondary;
                }

                if (i < jobActionLabels.Count && jobActionLabels[i] != null)
                {
                    jobActionLabels[i].text = isCurrent ? "ยกเลิกงาน" : "รับงาน";
                    jobActionLabels[i].color = isCurrent ? CleanUITheme.TextPrimary : CleanUITheme.TextOnAmber;
                }

                if (i < jobActionButtons.Count && jobActionButtons[i] != null)
                {
                    ApplyButtonStyle(jobActionButtons[i], isCurrent ? CleanSurfaceKind.ButtonDanger : CleanSurfaceKind.ButtonPrimary);
                    jobActionButtons[i].onClick.RemoveAllListeners();
                    ContractSO captured = c;
                    bool capturedCurrent = isCurrent;
                    jobActionButtons[i].onClick.AddListener(() =>
                    {
                        if (capturedCurrent) workshopController.AbandonActiveContract();
                        else workshopController.AcceptContract(captured);
                        RefreshTerminal();
                    });
                }
            }
        }

        private static void StyleTabButton(Button btn, Text label, bool active, CleanSurfaceKind activeKind)
        {
            if (btn == null) return;
            CleanSurfaceKind kind = active ? activeKind : CleanSurfaceKind.ButtonSecondary;
            ApplyButtonStyle(btn, kind);
            if (label != null)
            {
                label.color = active && activeKind == CleanSurfaceKind.ButtonPrimary
                    ? CleanUITheme.TextOnAmber
                    : CleanUITheme.TextPrimary;
            }
        }

        private static void ApplyButtonStyle(Button btn, CleanSurfaceKind kind)
        {
            if (btn == null) return;
            CleanRoundedSurface surface = btn.GetComponent<CleanRoundedSurface>();
            if (surface != null) surface.SetStyle(kind);
            else CleanUITheme.ApplyButtonColors(btn, kind);
        }

        private void OnTerminalRequested(ComputerTerminalRequestedEvent evt) => OpenTerminal(evt.InitialTab);
        private void OnStateChanged(MoneyChangedEvent evt) { if (isOpen) RefreshTerminal(); }
        private void OnEconomyChanged(EconomyStateChangedEvent evt) { if (isOpen) RefreshTerminal(); }
        private void OnInventoryChanged(InventoryChangedEvent evt) { if (isOpen) RefreshTerminal(); }
        private void OnContractAccepted(ContractAcceptedEvent evt) { if (isOpen) RefreshTerminal(); }
        private void OnContractEvaluated(ContractEvaluatedEvent evt) { if (isOpen) RefreshTerminal(); }
    }
}

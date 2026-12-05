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
    /// Storybook Ink & Watercolor Phase 1 MVP HUD:
    /// - Cream watercolor paper cards (UI_PanelRounded) with hand-inked borders & #1E1B18 ink typography
    /// - Top-Left: Compact Status Pill (Money, Reputation, Heat 0-3, Day/Rent)
    /// - Top-Right: Compact Active Contract Card (1-2 lines) + tiny '?' Help toggle (Help hidden by default)
    /// - Bottom: 4 Essential Primary Buttons + Clean Hotbar (hidden during Simulate) + 1-line Context Hint
    /// </summary>
    public class WorkshopHUD : MonoBehaviour
    {
        // Storybook Ink & Watercolor Palette
        public static readonly Color ParchmentPaper = new Color(1.000f, 0.992f, 0.975f, 0.98f);
        public static readonly Color CardSurface = new Color(0.965f, 0.935f, 0.870f, 0.98f);
        public static readonly Color PaperWarmYellow = new Color(1.000f, 0.925f, 0.640f, 1f);
        public static readonly Color PaperWarmApricot = new Color(1.000f, 0.820f, 0.610f, 1f);
        public static readonly Color PaperSoftCoral = new Color(0.975f, 0.770f, 0.730f, 1f);
        public static readonly Color PaperMutedWash = new Color(0.895f, 0.865f, 0.805f, 1f);

        public static readonly Color InkBlack = new Color(0.118f, 0.106f, 0.094f, 1f);     // #1E1B18
        public static readonly Color InkSepia = new Color(0.320f, 0.270f, 0.220f, 1f);
        public static readonly Color InkGold = new Color(0.580f, 0.350f, 0.030f, 1f);
        public static readonly Color InkCrimson = new Color(0.680f, 0.150f, 0.130f, 1f);
        public static readonly Color InkTeal = new Color(0.110f, 0.370f, 0.420f, 1f);

        // Aliases kept for compatibility across modals (tuned for Storybook high contrast on cream paper)
        public static readonly Color IndustrialYellow = PaperWarmYellow;
        public static readonly Color Charcoal = ParchmentPaper;
        public static readonly Color SteelGray = PaperMutedWash;
        public static readonly Color OffWhite = InkBlack;
        public static readonly Color WarningOrange = PaperWarmApricot;
        public static readonly Color RustRed = PaperSoftCoral;

        private static readonly PartCategory[] CategoryOrder =
        {
            PartCategory.Structural,
            PartCategory.Joint,
            PartCategory.Wheel,
            PartCategory.Power,
            PartCategory.Control,
            PartCategory.Utility
        };

        [Header("Vehicle Sandbox Mode")]
        [SerializeField] private bool vehicleSandboxMode;
        [SerializeField] private Image sandboxModeBadgeBg;
        [SerializeField] private Text sandboxModeBadgeText;
        [SerializeField] private Button starterCarButton;
        [SerializeField] private Button clearWorkshopButton;
        [SerializeField] private RectTransform contextHintContainer;

        [Header("Controllers & Modals")]
        [SerializeField] private WorkshopController workshopController;
        [SerializeField] private ShopUI shopUI;
        [SerializeField] private InventoryUI inventoryUI;
        [SerializeField] private ContractBoardUI contractBoardUI;

        [Header("Top-Left Compact Status Pill")]
        [SerializeField] private Text moneyText;
        [SerializeField] private Text reputationText;
        [SerializeField] private Text heatText;
        [SerializeField] private Image heatIconImage;
        [SerializeField] private Text dayRentText;

        [Header("Top-Right Compact Contract Card & Help Toggle")]
        [SerializeField] private Text contractTitleText;
        [SerializeField] private Text contractObjectiveText;
        [SerializeField] private Button helpToggleButton;
        [SerializeField] private GameObject controlsHelpPanel;
        [SerializeField] private Button helpCloseButton;

        [Header("Bottom Essential Primary Buttons")]
        [SerializeField] private Button modeToggleButton;
        [SerializeField] private Image modeButtonBg;
        [SerializeField] private Image modeIconImage;
        [SerializeField] private Text modeLabelText;
        [SerializeField] private Sprite buildModeSprite;
        [SerializeField] private Sprite simulateModeSprite;

        [SerializeField] private Button wiringOrDriveButton;
        [SerializeField] private Image wiringOrDriveBg;
        [SerializeField] private Image wiringOrDriveIcon;
        [SerializeField] private Text wiringOrDriveLabel;
        [SerializeField] private Sprite wiringModeSprite;

        [SerializeField] private Button shopOrTowButton;
        [SerializeField] private Image shopOrTowBg;
        [SerializeField] private Image shopOrTowIcon;
        [SerializeField] private Text shopOrTowLabel;
        [SerializeField] private Sprite hardwareStoreSprite;

        [SerializeField] private Button contractsButton;
        [SerializeField] private Button inventoryButton;

        [Header("Bottom Build Hotbar (Hidden in Simulate Mode)")]
        [SerializeField] private GameObject buildHotbarContainer;
        [SerializeField] private Text selectedPartTitleText;
        [SerializeField] private List<Button> categoryButtons = new List<Button>();
        [SerializeField] private List<Image> categoryBackgrounds = new List<Image>();
        [SerializeField] private List<Button> slotButtons = new List<Button>();
        [SerializeField] private List<Image> slotFrames = new List<Image>();
        [SerializeField] private List<Image> slotIcons = new List<Image>();
        [SerializeField] private List<Text> slotHotkeyTexts = new List<Text>();
        [SerializeField] private List<Text> slotStockTexts = new List<Text>();

        [Header("Minimal Center Reticle, 1-Line Context Hint & Alerts")]
        [SerializeField] private Image crosshairImage;
        [SerializeField] private Text contextHintText;
        [SerializeField] private Text toastText;
        [SerializeField] private GameObject defectAlertBanner;
        [SerializeField] private Text defectAlertText;
        [SerializeField] private Image defectAlertIcon;

        private float toastTimer;
        private float defectBannerTimer;
        private bool lastPlacementOverlap;

        public bool IsVehicleSandboxMode => vehicleSandboxMode || (workshopController != null && workshopController.IsVehicleSandboxMode);

        private void Awake()
        {
            if (workshopController == null) workshopController = FindFirstObjectByType<WorkshopController>();
            if (shopUI == null) shopUI = FindFirstObjectByType<ShopUI>();
            if (inventoryUI == null) inventoryUI = FindFirstObjectByType<InventoryUI>();
            if (contractBoardUI == null) contractBoardUI = FindFirstObjectByType<ContractBoardUI>();
        }

        private void OnEnable()
        {
            BindButtons();
            EventBus.Subscribe<ModeChangedEvent>(OnModeChanged);
            EventBus.Subscribe<WiringModeChangedEvent>(OnWiringModeChanged);
            EventBus.Subscribe<WireSelectionChangedEvent>(OnWireSelectionChanged);
            EventBus.Subscribe<SelectedPartChangedEvent>(OnSelectedPartChanged);
            EventBus.Subscribe<PlacementStatusChangedEvent>(OnPlacementStatusChanged);
            EventBus.Subscribe<SeatOccupancyChangedEvent>(OnSeatChanged);
            EventBus.Subscribe<CameraModeChangedEvent>(OnCameraModeChanged);
            EventBus.Subscribe<MoneyChangedEvent>(OnMoneyChanged);
            EventBus.Subscribe<EconomyStateChangedEvent>(OnEconomyChanged);
            EventBus.Subscribe<HeatChangedEvent>(OnHeatChanged);
            EventBus.Subscribe<InventoryChangedEvent>(OnInventoryChanged);
            EventBus.Subscribe<ContractAcceptedEvent>(OnContractAccepted);
            EventBus.Subscribe<ContractEvaluatedEvent>(OnContractEvaluated);
            EventBus.Subscribe<DisputeResolvedEvent>(OnDisputeResolved);
            EventBus.Subscribe<DefectCueTriggeredEvent>(OnDefectCueTriggered);
            EventBus.Subscribe<WorkshopNotificationEvent>(OnNotification);
        }

        private void Start()
        {
            if (controlsHelpPanel != null) controlsHelpPanel.SetActive(false);
            if (defectAlertBanner != null) defectAlertBanner.SetActive(false);
            PopulateHotbarSlots();
            RefreshAll();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ModeChangedEvent>(OnModeChanged);
            EventBus.Unsubscribe<WiringModeChangedEvent>(OnWiringModeChanged);
            EventBus.Unsubscribe<WireSelectionChangedEvent>(OnWireSelectionChanged);
            EventBus.Unsubscribe<SelectedPartChangedEvent>(OnSelectedPartChanged);
            EventBus.Unsubscribe<PlacementStatusChangedEvent>(OnPlacementStatusChanged);
            EventBus.Unsubscribe<SeatOccupancyChangedEvent>(OnSeatChanged);
            EventBus.Unsubscribe<CameraModeChangedEvent>(OnCameraModeChanged);
            EventBus.Unsubscribe<MoneyChangedEvent>(OnMoneyChanged);
            EventBus.Unsubscribe<EconomyStateChangedEvent>(OnEconomyChanged);
            EventBus.Unsubscribe<HeatChangedEvent>(OnHeatChanged);
            EventBus.Unsubscribe<InventoryChangedEvent>(OnInventoryChanged);
            EventBus.Unsubscribe<ContractAcceptedEvent>(OnContractAccepted);
            EventBus.Unsubscribe<ContractEvaluatedEvent>(OnContractEvaluated);
            EventBus.Unsubscribe<DisputeResolvedEvent>(OnDisputeResolved);
            EventBus.Unsubscribe<DefectCueTriggeredEvent>(OnDefectCueTriggered);
            EventBus.Unsubscribe<WorkshopNotificationEvent>(OnNotification);
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.hKey.wasPressedThisFrame &&
                (workshopController == null || !workshopController.IsSeated))
            {
                ToggleHelpPanel();
            }
            else if (kb != null && IsHelpPanelOpen && kb.escapeKey.wasPressedThisFrame)
            {
                ToggleHelpPanel();
            }

            if (toastTimer > 0f)
            {
                toastTimer -= Time.unscaledDeltaTime;
                if (toastTimer <= 0f && toastText != null)
                {
                    toastText.text = string.Empty;
                }
            }

            if (defectBannerTimer > 0f)
            {
                defectBannerTimer -= Time.unscaledDeltaTime;
                if (defectBannerTimer <= 0f && defectAlertBanner != null)
                {
                    defectAlertBanner.SetActive(false);
                }
            }

            if (workshopController != null &&
                workshopController.CurrentMode == WorkshopMode.Simulate &&
                workshopController.ActiveContract != null)
            {
                RefreshContractCard();
            }
        }

        public void ConfigureCleanHudReferences(
            WorkshopController controller,
            ShopUI shopPanel,
            InventoryUI invPanel,
            ContractBoardUI boardPanel,
            Text moneyTxt,
            Text repTxt,
            Text heatTxt,
            Image heatIcon,
            Text dayRentTxt,
            Text contractTitleTxt,
            Text contractObjTxt,
            Button helpBtn,
            GameObject helpPanel,
            Button helpClose,
            Button modeBtn,
            Image modeBg,
            Image modeIcon,
            Text modeLabel,
            Sprite buildSprite,
            Sprite simSprite,
            Button wireDriveBtn,
            Image wireDriveBg,
            Image wireDriveIcon,
            Text wireDriveLbl,
            Sprite wireSprite,
            Button shopTowBtn,
            Image shopTowBg,
            Image shopTowIcon,
            Text shopTowLbl,
            Sprite hwSprite,
            Button jobsBtn,
            Button invBtn,
            GameObject hotbarContainer,
            Text selectedPartTxt,
            List<Button> catBtns,
            List<Image> catBgs,
            List<Button> hotbarBtns,
            List<Image> hotbarFrames,
            List<Image> hotbarIcons,
            List<Text> hotbarHotkeys,
            List<Text> hotbarStocks,
            Image crosshair,
            Text hintTxt,
            Text toastTxt,
            GameObject alertBanner,
            Text alertTxt,
            Image alertIcon)
        {
            workshopController = controller;
            shopUI = shopPanel;
            inventoryUI = invPanel;
            contractBoardUI = boardPanel;
            moneyText = moneyTxt;
            reputationText = repTxt;
            heatText = heatTxt;
            heatIconImage = heatIcon;
            dayRentText = dayRentTxt;
            contractTitleText = contractTitleTxt;
            contractObjectiveText = contractObjTxt;
            helpToggleButton = helpBtn;
            controlsHelpPanel = helpPanel;
            helpCloseButton = helpClose;
            modeToggleButton = modeBtn;
            modeButtonBg = modeBg;
            modeIconImage = modeIcon;
            modeLabelText = modeLabel;
            buildModeSprite = buildSprite;
            simulateModeSprite = simSprite;
            wiringOrDriveButton = wireDriveBtn;
            wiringOrDriveBg = wireDriveBg;
            wiringOrDriveIcon = wireDriveIcon;
            wiringOrDriveLabel = wireDriveLbl;
            wiringModeSprite = wireSprite;
            shopOrTowButton = shopTowBtn;
            shopOrTowBg = shopTowBg;
            shopOrTowIcon = shopTowIcon;
            shopOrTowLabel = shopTowLbl;
            hardwareStoreSprite = hwSprite;
            contractsButton = jobsBtn;
            inventoryButton = invBtn;
            buildHotbarContainer = hotbarContainer;
            selectedPartTitleText = selectedPartTxt;
            categoryButtons = catBtns ?? new List<Button>();
            categoryBackgrounds = catBgs ?? new List<Image>();
            slotButtons = hotbarBtns ?? new List<Button>();
            slotFrames = hotbarFrames ?? new List<Image>();
            slotIcons = hotbarIcons ?? new List<Image>();
            slotHotkeyTexts = hotbarHotkeys ?? new List<Text>();
            slotStockTexts = hotbarStocks ?? new List<Text>();
            crosshairImage = crosshair;
            contextHintText = hintTxt;
            toastText = toastTxt;
            defectAlertBanner = alertBanner;
            defectAlertText = alertTxt;
            defectAlertIcon = alertIcon;
        }

        public void ConfigureVehicleSandboxHudReferences(
            WorkshopController controller,
            Image modeBadgeBg,
            Text modeBadgeTxt,
            Button helpBtn,
            GameObject helpPanel,
            Button helpClose,
            Button modeBtn,
            Image modeBg,
            Image modeIcon,
            Text modeLabel,
            Sprite buildSprite,
            Sprite simSprite,
            Button wireDriveBtn,
            Image wireDriveBg,
            Image wireDriveIcon,
            Text wireDriveLbl,
            Sprite wireSprite,
            Button starterCarBtn,
            Button clearBtn,
            GameObject hotbarContainer,
            Text selectedPartTxt,
            List<Button> catBtns,
            List<Image> catBgs,
            List<Button> hotbarBtns,
            List<Image> hotbarFrames,
            List<Image> hotbarIcons,
            List<Text> hotbarHotkeys,
            Image crosshair,
            RectTransform hintContainer,
            Text hintTxt,
            Text toastTxt)
        {
            vehicleSandboxMode = true;
            workshopController = controller;
            shopUI = null;
            inventoryUI = null;
            contractBoardUI = null;
            sandboxModeBadgeBg = modeBadgeBg;
            sandboxModeBadgeText = modeBadgeTxt;
            helpToggleButton = helpBtn;
            controlsHelpPanel = helpPanel;
            helpCloseButton = helpClose;
            modeToggleButton = modeBtn;
            modeButtonBg = modeBg;
            modeIconImage = modeIcon;
            modeLabelText = modeLabel;
            buildModeSprite = buildSprite;
            simulateModeSprite = simSprite;
            wiringOrDriveButton = wireDriveBtn;
            wiringOrDriveBg = wireDriveBg;
            wiringOrDriveIcon = wireDriveIcon;
            wiringOrDriveLabel = wireDriveLbl;
            wiringModeSprite = wireSprite;
            starterCarButton = starterCarBtn;
            clearWorkshopButton = clearBtn;
            buildHotbarContainer = hotbarContainer;
            selectedPartTitleText = selectedPartTxt;
            categoryButtons = catBtns ?? new List<Button>();
            categoryBackgrounds = catBgs ?? new List<Image>();
            slotButtons = hotbarBtns ?? new List<Button>();
            slotFrames = hotbarFrames ?? new List<Image>();
            slotIcons = hotbarIcons ?? new List<Image>();
            slotHotkeyTexts = hotbarHotkeys ?? new List<Text>();
            slotStockTexts = new List<Text>();
            crosshairImage = crosshair;
            contextHintContainer = hintContainer;
            contextHintText = hintTxt;
            toastText = toastTxt;
        }

        public void ToggleHelpPanel()
        {
            if (controlsHelpPanel == null) return;
            bool next = !controlsHelpPanel.activeSelf;
            controlsHelpPanel.SetActive(next);
            workshopController?.SetModalOpenState(next);
        }

        public bool IsHelpPanelOpen => controlsHelpPanel != null && controlsHelpPanel.activeSelf;

        private void BindButtons()
        {
            if (modeToggleButton != null)
            {
                modeToggleButton.onClick.RemoveAllListeners();
                modeToggleButton.onClick.AddListener(() => workshopController?.ToggleBuildSimulate());
            }

            if (wiringOrDriveButton != null)
            {
                wiringOrDriveButton.onClick.RemoveAllListeners();
                wiringOrDriveButton.onClick.AddListener(() =>
                {
                    if (workshopController == null) return;
                    if (workshopController.CurrentMode == WorkshopMode.Build)
                        workshopController.ToggleWiringMode();
                    else
                        workshopController.TryInteractOrToggleSeat();
                });
            }

            if (shopOrTowButton != null)
            {
                shopOrTowButton.onClick.RemoveAllListeners();
                shopOrTowButton.onClick.AddListener(() =>
                {
                    if (workshopController == null) return;
                    if (workshopController.CurrentMode == WorkshopMode.Build)
                        shopUI?.ToggleVendor(ShopVendorType.HardwareStore);
                    else
                        workshopController.TowBackToWorkshop();
                });
            }

            if (contractsButton != null)
            {
                contractsButton.onClick.RemoveAllListeners();
                contractsButton.onClick.AddListener(() => contractBoardUI?.ToggleBoard());
            }

            if (inventoryButton != null)
            {
                inventoryButton.onClick.RemoveAllListeners();
                inventoryButton.onClick.AddListener(() => inventoryUI?.ToggleInventory());
            }

            if (starterCarButton != null)
            {
                starterCarButton.onClick.RemoveAllListeners();
                starterCarButton.onClick.AddListener(() => workshopController?.SpawnStarterCar());
            }

            if (clearWorkshopButton != null)
            {
                clearWorkshopButton.onClick.RemoveAllListeners();
                clearWorkshopButton.onClick.AddListener(() => workshopController?.ClearWorkshop());
            }

            if (helpToggleButton != null)
            {
                helpToggleButton.onClick.RemoveAllListeners();
                helpToggleButton.onClick.AddListener(ToggleHelpPanel);
            }

            if (helpCloseButton != null)
            {
                helpCloseButton.onClick.RemoveAllListeners();
                helpCloseButton.onClick.AddListener(() =>
                {
                    if (controlsHelpPanel != null) controlsHelpPanel.SetActive(false);
                    workshopController?.SetModalOpenState(false);
                });
            }

            for (int i = 0; i < categoryButtons.Count && i < CategoryOrder.Length; i++)
            {
                PartCategory cat = CategoryOrder[i];
                Button btn = categoryButtons[i];
                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(() =>
                    {
                        workshopController?.SetActiveCategory(cat);
                        PopulateHotbarSlots();
                        RefreshCategoryTabs();
                        RefreshSelectedSlotByPart();
                    });
                }
            }

            for (int i = 0; i < slotButtons.Count; i++)
            {
                int slotIdx = i;
                Button btn = slotButtons[i];
                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(() => workshopController?.SelectPartSlotInActiveCategory(slotIdx));
                }
            }
        }

        private void PopulateHotbarSlots()
        {
            List<PartDataSO> visibleParts = workshopController != null
                ? workshopController.GetPartsInActiveCategory()
                : new List<PartDataSO>();

            for (int i = 0; i < slotButtons.Count; i++)
            {
                PartDataSO part = i < visibleParts.Count ? visibleParts[i] : null;
                bool hasPart = part != null;
                if (slotButtons[i] != null) slotButtons[i].interactable = hasPart;

                if (i < slotIcons.Count && slotIcons[i] != null)
                {
                    slotIcons[i].enabled = hasPart;
                    slotIcons[i].sprite = hasPart ? part.Icon : null;
                    slotIcons[i].color = Color.white;
                }

                if (i < slotHotkeyTexts.Count && slotHotkeyTexts[i] != null)
                {
                    slotHotkeyTexts[i].text = (i + 1).ToString();
                    slotHotkeyTexts[i].color = InkSepia;
                }

                if (i < slotStockTexts.Count && slotStockTexts[i] != null)
                {
                    if (IsVehicleSandboxMode)
                    {
                        slotStockTexts[i].text = string.Empty;
                        slotStockTexts[i].gameObject.SetActive(false);
                    }
                    else
                    {
                        int stock = hasPart && workshopController != null ? workshopController.GetAvailablePartCount(part.PartId) : 0;
                        slotStockTexts[i].text = hasPart ? $"x{stock}" : string.Empty;
                        slotStockTexts[i].color = stock > 0 ? InkBlack : InkCrimson;
                    }
                }
            }
        }

        private void RefreshAll()
        {
            RefreshStatusPill();
            RefreshContractCard();
            RefreshModeButtons();
            RefreshCategoryTabs();
            RefreshSelectedSlotByPart();
            RefreshContextHint();
        }

        private void RefreshStatusPill()
        {
            if (workshopController == null) return;

            if (IsVehicleSandboxMode)
            {
                bool isBuild = workshopController.CurrentMode == WorkshopMode.Build;
                if (sandboxModeBadgeText != null)
                {
                    sandboxModeBadgeText.text = isBuild ? "BUILD MODE" : "DRIVE MODE";
                    sandboxModeBadgeText.color = InkBlack;
                }

                if (sandboxModeBadgeBg != null)
                {
                    sandboxModeBadgeBg.color = isBuild ? PaperWarmYellow : PaperWarmApricot;
                }

                return;
            }

            if (moneyText != null)
            {
                moneyText.text = $"${workshopController.CurrentMoney}";
                moneyText.color = InkGold;
            }

            if (reputationText != null)
            {
                reputationText.text = $"Rep {workshopController.CurrentReputation}";
                reputationText.color = InkBlack;
            }

            int heat = workshopController.CurrentHeat;
            Color heatColor = heat == 0 ? InkBlack : (heat == 1 ? InkGold : InkCrimson);
            if (heatText != null)
            {
                heatText.text = $"Heat {heat}/3";
                heatText.color = heatColor;
            }
            if (heatIconImage != null)
            {
                heatIconImage.color = heat == 0 ? Color.white : heatColor;
            }

            if (dayRentText != null)
            {
                string debtPart = workshopController.CurrentDebt > 0 ? $" • Debt ${workshopController.CurrentDebt}" : string.Empty;
                dayRentText.text = $"Day {workshopController.CurrentDay} • Rent ${workshopController.WeeklyRentAmount} ({workshopController.DaysUntilRent}d){debtPart}";
                dayRentText.color = workshopController.CurrentDebt > 0 ? InkCrimson : InkSepia;
            }
        }

        private void RefreshContractCard()
        {
            if (workshopController == null) return;

            ContractSO active = workshopController.ActiveContract;
            if (contractTitleText != null)
            {
                contractTitleText.text = active != null ? active.Title : "No Active Job";
                contractTitleText.color = active != null ? InkTeal : InkBlack;
            }

            if (contractObjectiveText != null)
            {
                contractObjectiveText.text = workshopController.GetCompactObjectiveText();
                contractObjectiveText.color = InkSepia;
            }
        }

        private void RefreshModeButtons()
        {
            bool isBuild = workshopController == null || workshopController.CurrentMode == WorkshopMode.Build;
            bool isWiring = isBuild && workshopController != null && workshopController.IsWiringMode;

            // High-contrast Ink Black text on bright warm yellow / apricot watercolor paper
            if (modeLabelText != null)
            {
                modeLabelText.text = IsVehicleSandboxMode
                    ? (isBuild ? "DRIVE [Tab]" : "BUILD [Tab]")
                    : (isBuild ? "TEST [Tab]" : "BUILD [Tab]");
                modeLabelText.color = InkBlack;
            }

            if (modeButtonBg != null)
            {
                modeButtonBg.color = isBuild ? PaperWarmYellow : PaperWarmApricot;
            }

            if (modeIconImage != null)
            {
                modeIconImage.sprite = isBuild ? simulateModeSprite : buildModeSprite;
            }

            if (wiringOrDriveLabel != null)
            {
                wiringOrDriveLabel.text = isBuild
                    ? (isWiring ? "Done [T]" : "Wire [T]")
                    : (workshopController != null && workshopController.IsSeated ? "Exit [F]" : (IsVehicleSandboxMode ? "Seat [F]" : "Drive [F]"));
                wiringOrDriveLabel.color = InkBlack;
            }

            if (wiringOrDriveBg != null)
            {
                wiringOrDriveBg.color = isWiring ? PaperWarmApricot : ParchmentPaper;
            }

            if (wiringOrDriveIcon != null && wiringModeSprite != null)
            {
                wiringOrDriveIcon.sprite = wiringModeSprite;
            }

            if (shopOrTowLabel != null)
            {
                shopOrTowLabel.text = isBuild
                    ? "Shop [K]"
                    : $"Tow (${workshopController?.CurrentTowFee ?? 50})";
                shopOrTowLabel.color = InkBlack;
            }

            if (shopOrTowBg != null)
            {
                shopOrTowBg.color = isBuild ? ParchmentPaper : PaperSoftCoral;
            }

            if (shopOrTowIcon != null && hardwareStoreSprite != null)
            {
                shopOrTowIcon.sprite = hardwareStoreSprite;
            }

            if (buildHotbarContainer != null)
            {
                buildHotbarContainer.SetActive(isBuild && !isWiring);
            }

            if (IsVehicleSandboxMode && contextHintContainer != null)
            {
                float targetY = (isBuild && !isWiring) ? 240f : 96f;
                contextHintContainer.anchoredPosition = new Vector2(0f, targetY);
            }

            if (inventoryButton != null)
            {
                inventoryButton.gameObject.SetActive(isBuild);
            }

            if (crosshairImage != null)
            {
                crosshairImage.enabled = isBuild || (workshopController != null && !workshopController.IsSeated);
            }

            if (isBuild && defectAlertBanner != null)
            {
                defectAlertBanner.SetActive(false);
            }
        }

        private void RefreshCategoryTabs()
        {
            PartCategory activeCat = workshopController != null ? workshopController.ActiveCategory : PartCategory.Structural;
            for (int i = 0; i < categoryBackgrounds.Count && i < CategoryOrder.Length; i++)
            {
                if (categoryBackgrounds[i] != null)
                {
                    categoryBackgrounds[i].color = CategoryOrder[i] == activeCat ? PaperWarmYellow : ParchmentPaper;
                }
            }
        }

        private void RefreshSelectedSlotByPart()
        {
            List<PartDataSO> visibleParts = workshopController != null
                ? workshopController.GetPartsInActiveCategory()
                : new List<PartDataSO>();
            PartDataSO activePart = workshopController != null ? workshopController.SelectedPart : null;

            for (int i = 0; i < slotFrames.Count; i++)
            {
                if (slotFrames[i] != null)
                {
                    bool selected = activePart != null && i < visibleParts.Count && visibleParts[i] == activePart;
                    slotFrames[i].color = selected ? PaperWarmYellow : ParchmentPaper;
                }
            }

            if (selectedPartTitleText != null)
            {
                selectedPartTitleText.text = activePart != null ? activePart.DisplayName : string.Empty;
                selectedPartTitleText.color = InkBlack;
            }
        }

        private void RefreshContextHint()
        {
            if (contextHintText == null || workshopController == null) return;

            if (workshopController.CurrentMode == WorkshopMode.Build)
            {
                if (workshopController.IsWiringMode)
                {
                    contextHintText.text = string.IsNullOrEmpty(workshopController.SelectedWireSourceId)
                        ? $"Click Driver Seat / Switch  •  Q/E: {workshopController.ActiveWireBinding}"
                        : $"Click Actuator to wire [{workshopController.ActiveWireBinding}]  •  RMB Cancel";
                    contextHintText.color = InkTeal;
                }
                else if (lastPlacementOverlap)
                {
                    contextHintText.text = "Cannot place here (Overlapping)";
                    contextHintText.color = InkCrimson;
                }
                else
                {
                    contextHintText.text = IsVehicleSandboxMode
                        ? "LMB Place  •  Q/E Rotate  •  R Snap  •  B Weld  •  RMB Remove  •  Alt Cursor"
                        : "LMB Place  •  Q/E Rotate  •  RMB Remove  •  Alt Cursor";
                    contextHintText.color = InkBlack;
                }
            }
            else
            {
                if (workshopController.IsSeated)
                {
                    contextHintText.text = IsVehicleSandboxMode
                        ? "WASD Drive  •  Space Brake  •  V Camera  •  L Lights  •  H Horn  •  Tab Build"
                        : "WASD Drive  •  Space Brake  •  V Camera  •  F Exit";
                    contextHintText.color = InkBlack;
                }
                else
                {
                    contextHintText.text = IsVehicleSandboxMode
                        ? "F Enter Seat  •  G Return to Workshop  •  Tab Build"
                        : "F Enter Seat / Flip Switch  •  G Tow  •  Tab Build";
                    contextHintText.color = InkSepia;
                }
            }
        }

        private void OnModeChanged(ModeChangedEvent evt) { RefreshStatusPill(); RefreshModeButtons(); RefreshContextHint(); RefreshContractCard(); }
        private void OnWiringModeChanged(WiringModeChangedEvent evt) { RefreshModeButtons(); RefreshContextHint(); }
        private void OnWireSelectionChanged(WireSelectionChangedEvent evt) { RefreshContextHint(); }
        private void OnSelectedPartChanged(SelectedPartChangedEvent evt)
        {
            PopulateHotbarSlots();
            RefreshSelectedSlotByPart();
        }
        private void OnPlacementStatusChanged(PlacementStatusChangedEvent evt)
        {
            lastPlacementOverlap = evt.HasTargetSurface && !evt.IsValid;
            if (crosshairImage != null)
            {
                crosshairImage.color = !evt.HasTargetSurface ? InkBlack : (evt.IsValid ? InkBlack : InkCrimson);
            }
            RefreshContextHint();
        }
        private void OnSeatChanged(SeatOccupancyChangedEvent evt) { RefreshModeButtons(); RefreshContextHint(); }
        private void OnCameraModeChanged(CameraModeChangedEvent evt) { RefreshContextHint(); }
        private void OnMoneyChanged(MoneyChangedEvent evt) { RefreshStatusPill(); }
        private void OnEconomyChanged(EconomyStateChangedEvent evt) { RefreshStatusPill(); }
        private void OnHeatChanged(HeatChangedEvent evt) { RefreshStatusPill(); RefreshModeButtons(); }
        private void OnInventoryChanged(InventoryChangedEvent evt) { PopulateHotbarSlots(); RefreshSelectedSlotByPart(); }
        private void OnContractAccepted(ContractAcceptedEvent evt) { RefreshContractCard(); }
        private void OnContractEvaluated(ContractEvaluatedEvent evt) { RefreshContractCard(); RefreshStatusPill(); }
        private void OnDisputeResolved(DisputeResolvedEvent evt) { RefreshStatusPill(); RefreshContractCard(); }

        private void OnDefectCueTriggered(DefectCueTriggeredEvent evt)
        {
            if (defectAlertBanner != null && defectAlertText != null)
            {
                defectAlertBanner.SetActive(true);
                defectAlertText.text = evt.Message;
                defectAlertText.color = evt.IsPositive ? InkTeal : InkCrimson;
                if (defectAlertIcon != null) defectAlertIcon.color = evt.IsPositive ? InkGold : InkCrimson;
                defectBannerTimer = 3.5f;
            }
        }

        private void OnNotification(WorkshopNotificationEvent evt)
        {
            if (toastText == null) return;
            toastText.text = evt.Message;
            toastText.color = evt.IsWarning ? InkCrimson : InkBlack;
            toastTimer = 3.0f;
        }
    }
}

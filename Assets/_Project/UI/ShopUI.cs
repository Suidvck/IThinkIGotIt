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
    /// Hardware Store vs Black Market Shop modal UI.
    /// Allows players to buy guaranteed-clean parts at 100% price or risky Black Market deals at 40%–60% OFF.
    /// </summary>
    public class ShopUI : MonoBehaviour
    {
        [Header("Controller")]
        [SerializeField] private WorkshopController workshopController;

        [Header("Modal Root & Header")]
        [SerializeField] private GameObject shopPanelRoot;
        [SerializeField] private Text vendorTitleText;
        [SerializeField] private Text vendorSubtitleText;
        [SerializeField] private Text cashText;
        [SerializeField] private Text pageText;

        [Header("Vendor Controls")]
        [SerializeField] private Button hardwareTabButton;
        [SerializeField] private Image hardwareTabBg;
        [SerializeField] private Button blackMarketTabButton;
        [SerializeField] private Image blackMarketTabBg;
        [SerializeField] private Button refreshDealsButton;
        [SerializeField] private Button prevPageButton;
        [SerializeField] private Button nextPageButton;
        [SerializeField] private Button closeButton;

        [Header("Row Pool (6 visible items per page)")]
        [SerializeField] private List<GameObject> rowRoots = new List<GameObject>();
        [SerializeField] private List<Image> rowIcons = new List<Image>();
        [SerializeField] private List<Text> rowTitleTexts = new List<Text>();
        [SerializeField] private List<Text> rowPriceTexts = new List<Text>();
        [SerializeField] private List<Button> rowBuyButtons = new List<Button>();
        [SerializeField] private List<Text> rowBuyButtonTexts = new List<Text>();

        private ShopVendorType activeVendor = ShopVendorType.HardwareStore;
        private int currentPage;
        private bool isOpen;

        public bool IsOpen => isOpen;
        public ShopVendorType ActiveVendor => activeVendor;

        private void Awake()
        {
            if (workshopController == null)
            {
                workshopController = FindFirstObjectByType<WorkshopController>();
            }
        }

        private void OnEnable()
        {
            BindStaticButtons();
            EventBus.Subscribe<PartPurchasedEvent>(OnPurchaseOrMoneyChanged);
            EventBus.Subscribe<MoneyChangedEvent>(OnMoneyChanged);
            EventBus.Subscribe<InventoryChangedEvent>(OnInventoryChanged);
            EventBus.Subscribe<ModeChangedEvent>(OnModeChanged);
        }

        private void Start()
        {
            if (shopPanelRoot != null)
            {
                shopPanelRoot.SetActive(false);
            }
            isOpen = false;
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PartPurchasedEvent>(OnPurchaseOrMoneyChanged);
            EventBus.Unsubscribe<MoneyChangedEvent>(OnMoneyChanged);
            EventBus.Unsubscribe<InventoryChangedEvent>(OnInventoryChanged);
            EventBus.Unsubscribe<ModeChangedEvent>(OnModeChanged);
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null || workshopController == null)
            {
                return;
            }

            if (workshopController.CurrentMode == WorkshopMode.Build && kb.kKey.wasPressedThisFrame)
            {
                if (isOpen) CloseShop();
                else OpenShop(activeVendor);
            }
            else if (isOpen && kb.escapeKey.wasPressedThisFrame)
            {
                CloseShop();
            }
        }

        public void ConfigureReferences(
            WorkshopController controller,
            GameObject root,
            Text titleTxt,
            Text subtitleTxt,
            Text moneyTxt,
            Text pageTxt,
            Button hwTab,
            Image hwBg,
            Button bmTab,
            Image bmBg,
            Button refreshBtn,
            Button prevBtn,
            Button nextBtn,
            Button closeBtn,
            List<GameObject> rows,
            List<Image> icons,
            List<Text> titles,
            List<Text> prices,
            List<Button> buyBtns,
            List<Text> buyTexts)
        {
            workshopController = controller;
            shopPanelRoot = root;
            vendorTitleText = titleTxt;
            vendorSubtitleText = subtitleTxt;
            cashText = moneyTxt;
            pageText = pageTxt;
            hardwareTabButton = hwTab;
            hardwareTabBg = hwBg;
            blackMarketTabButton = bmTab;
            blackMarketTabBg = bmBg;
            refreshDealsButton = refreshBtn;
            prevPageButton = prevBtn;
            nextPageButton = nextBtn;
            closeButton = closeBtn;
            rowRoots = rows ?? new List<GameObject>();
            rowIcons = icons ?? new List<Image>();
            rowTitleTexts = titles ?? new List<Text>();
            rowPriceTexts = prices ?? new List<Text>();
            rowBuyButtons = buyBtns ?? new List<Button>();
            rowBuyButtonTexts = buyTexts ?? new List<Text>();
        }

        public void OpenShop(ShopVendorType vendor)
        {
            if (workshopController != null && workshopController.CurrentMode != WorkshopMode.Build)
            {
                return;
            }

            activeVendor = vendor;
            currentPage = 0;
            isOpen = true;

            InventoryUI invUi = FindFirstObjectByType<InventoryUI>();
            if (invUi != null && invUi.IsOpen)
            {
                invUi.CloseInventory(restoreCursor: false);
            }

            ContractBoardUI boardUi = FindFirstObjectByType<ContractBoardUI>();
            if (boardUi != null && boardUi.IsOpen)
            {
                boardUi.CloseBoard(restoreCursor: false);
            }

            if (shopPanelRoot != null)
            {
                shopPanelRoot.SetActive(true);
            }

            workshopController?.SetModalOpenState(true);
            RefreshView();
        }

        public void CloseShop(bool restoreCursor = true)
        {
            isOpen = false;
            if (shopPanelRoot != null)
            {
                shopPanelRoot.SetActive(false);
            }

            if (restoreCursor)
            {
                workshopController?.SetModalOpenState(false);
            }
        }

        public void ToggleVendor(ShopVendorType vendor)
        {
            if (isOpen && activeVendor == vendor)
            {
                CloseShop();
            }
            else
            {
                OpenShop(vendor);
            }
        }

        public void SwitchVendor(ShopVendorType vendor)
        {
            activeVendor = vendor;
            currentPage = 0;
            RefreshView();
        }

        public void RefreshView()
        {
            if (workshopController == null)
            {
                return;
            }

            bool isHardware = activeVendor == ShopVendorType.HardwareStore;

            if (vendorTitleText != null)
            {
                vendorTitleText.text = isHardware ? "HARDWARE STORE" : "BLACK MARKET ALLEY";
                vendorTitleText.color = isHardware ? WorkshopHUD.InkBlack : WorkshopHUD.InkCrimson;
            }

            if (vendorSubtitleText != null)
            {
                vendorSubtitleText.text = isHardware
                    ? "100% Retail Price  •  Guaranteed Certified — Zero Hidden Defects"
                    : "40%–60% OFF!  •  As-Is, No Warranty — Unknown Hidden Trait Rolled on Purchase!";
                vendorSubtitleText.color = WorkshopHUD.InkSepia;
            }

            if (cashText != null)
            {
                cashText.text = $"Cash: ${workshopController.CurrentMoney}";
                cashText.color = WorkshopHUD.InkGold;
            }

            if (hardwareTabBg != null)
            {
                hardwareTabBg.color = isHardware ? WorkshopHUD.PaperWarmYellow : WorkshopHUD.ParchmentPaper;
            }

            if (blackMarketTabBg != null)
            {
                blackMarketTabBg.color = !isHardware ? WorkshopHUD.PaperWarmApricot : WorkshopHUD.ParchmentPaper;
            }

            if (refreshDealsButton != null)
            {
                refreshDealsButton.gameObject.SetActive(!isHardware);
            }

            int pageSize = Mathf.Max(1, rowRoots.Count);
            if (isHardware)
            {
                RenderHardwareStorePage(pageSize);
            }
            else
            {
                RenderBlackMarketPage(pageSize);
            }
        }

        private void RenderHardwareStorePage(int pageSize)
        {
            PartCatalogSO catalog = workshopController.PartCatalog;
            int totalItems = catalog != null ? catalog.Count : 0;
            int totalPages = Mathf.Max(1, Mathf.CeilToInt(totalItems / (float)pageSize));
            currentPage = Mathf.Clamp(currentPage, 0, totalPages - 1);

            UpdatePaginationUI(totalPages);

            int startIdx = currentPage * pageSize;
            for (int i = 0; i < rowRoots.Count; i++)
            {
                int itemIdx = startIdx + i;
                bool active = catalog != null && itemIdx < totalItems;
                rowRoots[i].SetActive(active);
                if (!active)
                {
                    continue;
                }

                PartDataSO part = catalog.GetAt(itemIdx);
                int hwPrice = workshopController.GetHardwarePrice(part);
                int owned = workshopController.GetAvailablePartCount(part.PartId);
                bool canAfford = workshopController.CurrentMoney >= hwPrice;

                if (i < rowIcons.Count && rowIcons[i] != null)
                {
                    rowIcons[i].sprite = part.Icon;
                    rowIcons[i].color = part.Icon != null ? Color.white : WorkshopHUD.SteelGray;
                }

                if (i < rowTitleTexts.Count && rowTitleTexts[i] != null)
                {
                    rowTitleTexts[i].text = $"{part.DisplayName} ({part.Category})  •  Stock: {owned}";
                }

                if (i < rowPriceTexts.Count && rowPriceTexts[i] != null)
                {
                    string surchargeTag = hwPrice > part.BasePrice ? $" (Heat +{hwPrice - part.BasePrice})" : string.Empty;
                    rowPriceTexts[i].text = $"${hwPrice}{surchargeTag}  •  Certified Clean";
                    rowPriceTexts[i].color = WorkshopHUD.InkGold;
                }

                if (i < rowBuyButtons.Count && rowBuyButtons[i] != null)
                {
                    PartDataSO capturedPart = part;
                    rowBuyButtons[i].interactable = canAfford;
                    rowBuyButtons[i].onClick.RemoveAllListeners();
                    rowBuyButtons[i].onClick.AddListener(() =>
                    {
                        workshopController.BuyFromHardwareStore(capturedPart);
                        RefreshView();
                    });
                }

                if (i < rowBuyButtonTexts.Count && rowBuyButtonTexts[i] != null)
                {
                    rowBuyButtonTexts[i].text = canAfford ? $"Buy ${hwPrice}" : "No Cash";
                }
            }
        }

        private void RenderBlackMarketPage(int pageSize)
        {
            IReadOnlyList<BlackMarketOffer> offers = workshopController.BlackMarketOffers;
            int totalItems = offers != null ? offers.Count : 0;
            int totalPages = Mathf.Max(1, Mathf.CeilToInt(totalItems / (float)pageSize));
            currentPage = Mathf.Clamp(currentPage, 0, totalPages - 1);

            UpdatePaginationUI(totalPages);

            int startIdx = currentPage * pageSize;
            for (int i = 0; i < rowRoots.Count; i++)
            {
                int itemIdx = startIdx + i;
                bool active = offers != null && itemIdx < totalItems;
                rowRoots[i].SetActive(active);
                if (!active)
                {
                    continue;
                }

                BlackMarketOffer offer = offers[itemIdx];
                PartDataSO part = offer.partData;
                int owned = part != null ? workshopController.GetAvailablePartCount(part.PartId) : 0;
                int pct = Mathf.RoundToInt(offer.discountPercent * 100f);
                bool canBuy = !offer.isSold && workshopController.CurrentMoney >= offer.discountedPrice;

                if (i < rowIcons.Count && rowIcons[i] != null)
                {
                    rowIcons[i].sprite = part != null ? part.Icon : null;
                    rowIcons[i].color = part != null && part.Icon != null ? Color.white : WorkshopHUD.SteelGray;
                }

                if (i < rowTitleTexts.Count && rowTitleTexts[i] != null)
                {
                    string name = part != null ? part.DisplayName : "Mystery Part";
                    rowTitleTexts[i].text = $"{name}  —  In Stock: {owned}";
                }

                if (i < rowPriceTexts.Count && rowPriceTexts[i] != null)
                {
                    rowPriceTexts[i].text = offer.isSold
                        ? "SOLD OUT"
                        : $"${offer.discountedPrice}  (Was ${offer.originalPrice}, -{pct}%)  [? Trait]";
                    rowPriceTexts[i].color = offer.isSold ? WorkshopHUD.InkSepia : WorkshopHUD.InkCrimson;
                }

                if (i < rowBuyButtons.Count && rowBuyButtons[i] != null)
                {
                    string capturedOfferId = offer.offerId;
                    rowBuyButtons[i].interactable = canBuy;
                    rowBuyButtons[i].onClick.RemoveAllListeners();
                    rowBuyButtons[i].onClick.AddListener(() =>
                    {
                        workshopController.BuyFromBlackMarketOffer(capturedOfferId);
                        RefreshView();
                    });
                }

                if (i < rowBuyButtonTexts.Count && rowBuyButtonTexts[i] != null)
                {
                    rowBuyButtonTexts[i].text = offer.isSold ? "Sold" : (canBuy ? $"Deal ${offer.discountedPrice}" : "No Cash");
                }
            }
        }

        private void UpdatePaginationUI(int totalPages)
        {
            if (pageText != null)
            {
                pageText.text = $"Page {currentPage + 1} / {totalPages}";
            }

            if (prevPageButton != null) prevPageButton.interactable = currentPage > 0;
            if (nextPageButton != null) nextPageButton.interactable = currentPage < totalPages - 1;
        }

        private void BindStaticButtons()
        {
            if (hardwareTabButton != null)
            {
                hardwareTabButton.onClick.RemoveAllListeners();
                hardwareTabButton.onClick.AddListener(() => SwitchVendor(ShopVendorType.HardwareStore));
            }

            if (blackMarketTabButton != null)
            {
                blackMarketTabButton.onClick.RemoveAllListeners();
                blackMarketTabButton.onClick.AddListener(() => SwitchVendor(ShopVendorType.BlackMarket));
            }

            if (refreshDealsButton != null)
            {
                refreshDealsButton.onClick.RemoveAllListeners();
                refreshDealsButton.onClick.AddListener(() =>
                {
                    workshopController?.RefreshBlackMarketDeals();
                    currentPage = 0;
                    RefreshView();
                });
            }

            if (prevPageButton != null)
            {
                prevPageButton.onClick.RemoveAllListeners();
                prevPageButton.onClick.AddListener(() =>
                {
                    currentPage = Mathf.Max(0, currentPage - 1);
                    RefreshView();
                });
            }

            if (nextPageButton != null)
            {
                nextPageButton.onClick.RemoveAllListeners();
                nextPageButton.onClick.AddListener(() =>
                {
                    currentPage++;
                    RefreshView();
                });
            }

            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(() => CloseShop());
            }
        }

        private void OnPurchaseOrMoneyChanged(PartPurchasedEvent evt) { if (isOpen) RefreshView(); }
        private void OnMoneyChanged(MoneyChangedEvent evt) { if (isOpen) RefreshView(); }
        private void OnInventoryChanged(InventoryChangedEvent evt) { if (isOpen) RefreshView(); }
        private void OnModeChanged(ModeChangedEvent evt) { if (evt.CurrentMode != WorkshopMode.Build && isOpen) CloseShop(restoreCursor: false); }
    }
}

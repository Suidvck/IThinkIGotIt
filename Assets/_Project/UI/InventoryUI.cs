using System.Collections.Generic;
using ITGI.Core;
using ITGI.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ITGI.UI
{
    /// <summary>
    /// Workshop Inventory Drawer UI displaying owned PartInstances, Hardware vs Black Market origin,
    /// discovered hidden traits (with Icon_DefectWarning), and click-to-equip exact instances for placement.
    /// </summary>
    public class InventoryUI : MonoBehaviour
    {
        public enum InventoryFilter
        {
            Available = 0,
            BlackMarket = 1,
            All = 2
        }

        [Header("Controller")]
        [SerializeField] private WorkshopController workshopController;

        [Header("Panel & Header")]
        [SerializeField] private GameObject inventoryPanelRoot;
        [SerializeField] private Text summaryText;
        [SerializeField] private Text pageText;
        [SerializeField] private Sprite defectWarningSprite;

        [Header("Filter & Navigation Buttons")]
        [SerializeField] private Button filterAvailableButton;
        [SerializeField] private Image filterAvailableBg;
        [SerializeField] private Button filterBlackMarketButton;
        [SerializeField] private Image filterBlackMarketBg;
        [SerializeField] private Button filterAllButton;
        [SerializeField] private Image filterAllBg;
        [SerializeField] private Button prevPageButton;
        [SerializeField] private Button nextPageButton;
        [SerializeField] private Button closeButton;

        [Header("Row Pool (7 visible items per page)")]
        [SerializeField] private List<GameObject> rowRoots = new List<GameObject>();
        [SerializeField] private List<Image> rowPartIcons = new List<Image>();
        [SerializeField] private List<Image> rowWarningIcons = new List<Image>();
        [SerializeField] private List<Text> rowTitleTexts = new List<Text>();
        [SerializeField] private List<Text> rowStatusTexts = new List<Text>();
        [SerializeField] private List<Button> rowEquipButtons = new List<Button>();
        [SerializeField] private List<Text> rowEquipButtonTexts = new List<Text>();

        private InventoryFilter activeFilter = InventoryFilter.Available;
        private int currentPage;
        private bool isOpen;

        public bool IsOpen => isOpen;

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
            EventBus.Subscribe<InventoryChangedEvent>(OnInventoryChanged);
            EventBus.Subscribe<DefectCueTriggeredEvent>(OnDefectDiscovered);
            EventBus.Subscribe<ModeChangedEvent>(OnModeChanged);
        }

        private void Start()
        {
            if (inventoryPanelRoot != null)
            {
                inventoryPanelRoot.SetActive(false);
            }
            isOpen = false;
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<InventoryChangedEvent>(OnInventoryChanged);
            EventBus.Unsubscribe<DefectCueTriggeredEvent>(OnDefectDiscovered);
            EventBus.Unsubscribe<ModeChangedEvent>(OnModeChanged);
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null || workshopController == null)
            {
                return;
            }

            if (workshopController.CurrentMode == WorkshopMode.Build && kb.iKey.wasPressedThisFrame)
            {
                ToggleInventory();
            }
            else if (isOpen && kb.escapeKey.wasPressedThisFrame)
            {
                CloseInventory();
            }
        }

        public void ConfigureReferences(
            WorkshopController controller,
            GameObject root,
            Text summaryTxt,
            Text pageTxt,
            Sprite warningSprite,
            Button availBtn,
            Image availBg,
            Button bmBtn,
            Image bmBg,
            Button allBtn,
            Image allBg,
            Button prevBtn,
            Button nextBtn,
            Button closeBtn,
            List<GameObject> rows,
            List<Image> partIcons,
            List<Image> warningIcons,
            List<Text> titles,
            List<Text> statuses,
            List<Button> equipBtns,
            List<Text> equipTexts)
        {
            workshopController = controller;
            inventoryPanelRoot = root;
            summaryText = summaryTxt;
            pageText = pageTxt;
            defectWarningSprite = warningSprite;
            filterAvailableButton = availBtn;
            filterAvailableBg = availBg;
            filterBlackMarketButton = bmBtn;
            filterBlackMarketBg = bmBg;
            filterAllButton = allBtn;
            filterAllBg = allBg;
            prevPageButton = prevBtn;
            nextPageButton = nextBtn;
            closeButton = closeBtn;
            rowRoots = rows ?? new List<GameObject>();
            rowPartIcons = partIcons ?? new List<Image>();
            rowWarningIcons = warningIcons ?? new List<Image>();
            rowTitleTexts = titles ?? new List<Text>();
            rowStatusTexts = statuses ?? new List<Text>();
            rowEquipButtons = equipBtns ?? new List<Button>();
            rowEquipButtonTexts = equipTexts ?? new List<Text>();
        }

        public void OpenInventory()
        {
            if (workshopController != null && workshopController.CurrentMode != WorkshopMode.Build)
            {
                return;
            }

            ShopUI shopUi = FindFirstObjectByType<ShopUI>();
            if (shopUi != null && shopUi.IsOpen)
            {
                shopUi.CloseShop(restoreCursor: false);
            }

            ContractBoardUI boardUi = FindFirstObjectByType<ContractBoardUI>();
            if (boardUi != null && boardUi.IsOpen)
            {
                boardUi.CloseBoard(restoreCursor: false);
            }

            isOpen = true;
            currentPage = 0;
            if (inventoryPanelRoot != null)
            {
                inventoryPanelRoot.SetActive(true);
            }

            workshopController?.SetModalOpenState(true);
            RefreshView();
        }

        public void CloseInventory(bool restoreCursor = true)
        {
            isOpen = false;
            if (inventoryPanelRoot != null)
            {
                inventoryPanelRoot.SetActive(false);
            }

            if (restoreCursor)
            {
                workshopController?.SetModalOpenState(false);
            }
        }

        public void ToggleInventory()
        {
            if (isOpen) CloseInventory();
            else OpenInventory();
        }

        public void SetFilter(InventoryFilter filter)
        {
            activeFilter = filter;
            currentPage = 0;
            RefreshView();
        }

        public void RefreshView()
        {
            if (workshopController == null)
            {
                return;
            }

            if (summaryText != null)
            {
                summaryText.text = $"WORKSHOP INVENTORY  —  Available: {workshopController.AvailableOwnedParts} / {workshopController.TotalOwnedParts}";
            }

            if (filterAvailableBg != null) filterAvailableBg.color = activeFilter == InventoryFilter.Available ? WorkshopHUD.PaperWarmYellow : WorkshopHUD.ParchmentPaper;
            if (filterBlackMarketBg != null) filterBlackMarketBg.color = activeFilter == InventoryFilter.BlackMarket ? WorkshopHUD.PaperWarmApricot : WorkshopHUD.ParchmentPaper;
            if (filterAllBg != null) filterAllBg.color = activeFilter == InventoryFilter.All ? WorkshopHUD.PaperWarmYellow : WorkshopHUD.ParchmentPaper;

            List<PartInstance> filtered = BuildFilteredList();
            int pageSize = Mathf.Max(1, rowRoots.Count);
            int totalPages = Mathf.Max(1, Mathf.CeilToInt(filtered.Count / (float)pageSize));
            currentPage = Mathf.Clamp(currentPage, 0, totalPages - 1);

            if (pageText != null) pageText.text = $"Page {currentPage + 1} / {totalPages}";
            if (prevPageButton != null) prevPageButton.interactable = currentPage > 0;
            if (nextPageButton != null) nextPageButton.interactable = currentPage < totalPages - 1;

            int startIdx = currentPage * pageSize;
            string selectedId = workshopController.SelectedInventoryInstanceId;

            for (int i = 0; i < rowRoots.Count; i++)
            {
                int idx = startIdx + i;
                bool active = idx < filtered.Count;
                rowRoots[i].SetActive(active);
                if (!active)
                {
                    continue;
                }

                PartInstance inst = filtered[idx];
                if (i < rowPartIcons.Count && rowPartIcons[i] != null)
                {
                    rowPartIcons[i].sprite = inst.PartData != null ? inst.PartData.Icon : null;
                    rowPartIcons[i].color = inst.PartData != null && inst.PartData.Icon != null ? Color.white : WorkshopHUD.SteelGray;
                }

                bool showWarning = inst.IsFromBlackMarket && (inst.IsTraitDiscovered || !inst.IsPlacedInWorkshop);
                if (i < rowWarningIcons.Count && rowWarningIcons[i] != null)
                {
                    rowWarningIcons[i].enabled = showWarning && defectWarningSprite != null;
                    rowWarningIcons[i].sprite = defectWarningSprite;
                    rowWarningIcons[i].color = inst.IsTraitDiscovered && inst.HiddenTrait != null && inst.HiddenTrait.IsPositive
                        ? WorkshopHUD.InkTeal
                        : (inst.IsTraitDiscovered ? WorkshopHUD.InkCrimson : WorkshopHUD.InkGold);
                }

                if (i < rowTitleTexts.Count && rowTitleTexts[i] != null)
                {
                    rowTitleTexts[i].text = $"{inst.GetDisplayLabel()}  ({inst.InstanceId})";
                    rowTitleTexts[i].color = WorkshopHUD.InkBlack;
                }

                if (i < rowStatusTexts.Count && rowStatusTexts[i] != null)
                {
                    string traitLabel;
                    Color statusColor;
                    if (!inst.IsFromBlackMarket)
                    {
                        traitLabel = "Hardware Certified";
                        statusColor = WorkshopHUD.InkSepia;
                    }
                    else if (inst.IsTraitDiscovered && inst.HiddenTrait != null)
                    {
                        traitLabel = inst.HiddenTrait.IsPositive
                            ? $"DISCOVERED: {inst.HiddenTrait.DisplayName} (Bonus)"
                            : $"DEFECT: {inst.HiddenTrait.DisplayName}";
                        statusColor = inst.HiddenTrait.IsPositive ? WorkshopHUD.InkTeal : WorkshopHUD.InkCrimson;
                    }
                    else
                    {
                        traitLabel = "Black Market — ? Uninspected (Test in Simulate)";
                        statusColor = WorkshopHUD.InkGold;
                    }

                    string placeTag = inst.IsPlacedInWorkshop ? " [PLACED]" : " [READY]";
                    rowStatusTexts[i].text = traitLabel + placeTag;
                    rowStatusTexts[i].color = statusColor;
                }

                if (i < rowEquipButtons.Count && rowEquipButtons[i] != null)
                {
                    string capturedId = inst.InstanceId;
                    bool canEquip = !inst.IsPlacedInWorkshop;
                    rowEquipButtons[i].interactable = canEquip;
                    rowEquipButtons[i].onClick.RemoveAllListeners();
                    rowEquipButtons[i].onClick.AddListener(() =>
                    {
                        if (workshopController.SelectInventoryInstanceForPlacement(capturedId))
                        {
                            CloseInventory();
                        }
                    });
                }

                if (i < rowEquipButtonTexts.Count && rowEquipButtonTexts[i] != null)
                {
                    rowEquipButtonTexts[i].text = inst.IsPlacedInWorkshop
                        ? "Placed"
                        : (inst.InstanceId == selectedId ? "Selected" : "Equip");
                }
            }
        }

        private List<PartInstance> BuildFilteredList()
        {
            List<PartInstance> list = new List<PartInstance>();
            IReadOnlyList<PartInstance> all = workshopController.OwnedPartInstances;
            if (all == null)
            {
                return list;
            }

            // Show Black Market items first so newly bought bargain parts are immediately visible at the top!
            for (int pass = 0; pass < 2; pass++)
            {
                bool wantBlackMarket = pass == 0;
                for (int i = 0; i < all.Count; i++)
                {
                    PartInstance inst = all[i];
                    if (inst == null || inst.IsFromBlackMarket != wantBlackMarket)
                    {
                        continue;
                    }

                    if (activeFilter == InventoryFilter.Available && inst.IsPlacedInWorkshop) continue;
                    if (activeFilter == InventoryFilter.BlackMarket && !inst.IsFromBlackMarket) continue;

                    list.Add(inst);
                }
            }

            return list;
        }

        private void BindStaticButtons()
        {
            if (filterAvailableButton != null)
            {
                filterAvailableButton.onClick.RemoveAllListeners();
                filterAvailableButton.onClick.AddListener(() => SetFilter(InventoryFilter.Available));
            }

            if (filterBlackMarketButton != null)
            {
                filterBlackMarketButton.onClick.RemoveAllListeners();
                filterBlackMarketButton.onClick.AddListener(() => SetFilter(InventoryFilter.BlackMarket));
            }

            if (filterAllButton != null)
            {
                filterAllButton.onClick.RemoveAllListeners();
                filterAllButton.onClick.AddListener(() => SetFilter(InventoryFilter.All));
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
                closeButton.onClick.AddListener(() => CloseInventory());
            }
        }

        private void OnInventoryChanged(InventoryChangedEvent evt) { if (isOpen) RefreshView(); }
        private void OnDefectDiscovered(DefectCueTriggeredEvent evt) { if (isOpen) RefreshView(); }
        private void OnModeChanged(ModeChangedEvent evt) { if (evt.CurrentMode != WorkshopMode.Build && isOpen) CloseInventory(restoreCursor: false); }
    }
}

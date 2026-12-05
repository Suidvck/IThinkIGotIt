using System.Collections.Generic;
using System.Text;
using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ITGI.UI
{
    /// <summary>
    /// Clean Contract Board modal (J key or Jobs button) listing modular Goal / Specification / Situation
    /// contracts, active contract progress, and Accept / Submit / Cancel actions.
    /// </summary>
    public class ContractBoardUI : MonoBehaviour
    {
        [Header("Controller")]
        [SerializeField] private WorkshopController workshopController;

        [Header("Modal & Header")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text activeJobBannerText;
        [SerializeField] private Button submitActiveButton;
        [SerializeField] private Button cancelActiveButton;
        [SerializeField] private Button payBailButton;
        [SerializeField] private Text payBailText;
        [SerializeField] private Button closeButton;

        [Header("Contract Rows (6 cards)")]
        [SerializeField] private List<GameObject> rowRoots = new List<GameObject>();
        [SerializeField] private List<Text> rowTitleTexts = new List<Text>();
        [SerializeField] private List<Text> rowDetailTexts = new List<Text>();
        [SerializeField] private List<Text> rowRewardTexts = new List<Text>();
        [SerializeField] private List<Button> rowAcceptButtons = new List<Button>();
        [SerializeField] private List<Text> rowAcceptButtonTexts = new List<Text>();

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
            EventBus.Subscribe<ContractAcceptedEvent>(OnContractStateChanged);
            EventBus.Subscribe<ContractEvaluatedEvent>(OnContractEvaluated);
            EventBus.Subscribe<HeatChangedEvent>(OnHeatChanged);
        }

        private void Start()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            isOpen = false;
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ContractAcceptedEvent>(OnContractStateChanged);
            EventBus.Unsubscribe<ContractEvaluatedEvent>(OnContractEvaluated);
            EventBus.Unsubscribe<HeatChangedEvent>(OnHeatChanged);
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null || workshopController == null) return;

            if (kb.jKey.wasPressedThisFrame && !workshopController.HasPendingDispute)
            {
                ToggleBoard();
            }
            else if (isOpen && kb.escapeKey.wasPressedThisFrame)
            {
                CloseBoard();
            }
        }

        public void ConfigureReferences(
            WorkshopController controller,
            GameObject root,
            Text activeBanner,
            Button submitBtn,
            Button cancelBtn,
            Button bailBtn,
            Text bailTxt,
            Button closeBtn,
            List<GameObject> rows,
            List<Text> titles,
            List<Text> details,
            List<Text> rewards,
            List<Button> acceptBtns,
            List<Text> acceptTexts)
        {
            workshopController = controller;
            panelRoot = root;
            activeJobBannerText = activeBanner;
            submitActiveButton = submitBtn;
            cancelActiveButton = cancelBtn;
            payBailButton = bailBtn;
            payBailText = bailTxt;
            closeButton = closeBtn;
            rowRoots = rows ?? new List<GameObject>();
            rowTitleTexts = titles ?? new List<Text>();
            rowDetailTexts = details ?? new List<Text>();
            rowRewardTexts = rewards ?? new List<Text>();
            rowAcceptButtons = acceptBtns ?? new List<Button>();
            rowAcceptButtonTexts = acceptTexts ?? new List<Text>();
        }

        public void OpenBoard()
        {
            CloseOtherModals();
            isOpen = true;
            if (panelRoot != null) panelRoot.SetActive(true);
            workshopController?.SetModalOpenState(true);
            RefreshView();
        }

        public void CloseBoard(bool restoreCursor = true)
        {
            isOpen = false;
            if (panelRoot != null) panelRoot.SetActive(false);
            if (restoreCursor)
            {
                workshopController?.SetModalOpenState(false);
            }
        }

        public void ToggleBoard()
        {
            if (isOpen) CloseBoard();
            else OpenBoard();
        }

        public void RefreshView()
        {
            if (workshopController == null) return;

            ContractSO active = workshopController.ActiveContract;
            bool hasActive = active != null;

            if (activeJobBannerText != null)
            {
                activeJobBannerText.text = hasActive
                    ? $"ACTIVE: {active.Title}  ->  {active.DeliveryZoneDisplayName}"
                    : "No active contract — pick a job below to get started!";
                activeJobBannerText.color = hasActive ? WorkshopHUD.InkTeal : WorkshopHUD.InkSepia;
            }

            if (submitActiveButton != null) submitActiveButton.gameObject.SetActive(hasActive);
            if (cancelActiveButton != null) cancelActiveButton.gameObject.SetActive(hasActive);

            if (payBailButton != null)
            {
                bool hasHeat = workshopController.CurrentHeat > 0;
                payBailButton.gameObject.SetActive(hasHeat);
                if (payBailText != null)
                {
                    payBailText.text = $"Clear Heat ($150)";
                }
            }

            ContractCatalogSO catalog = workshopController.ContractCatalog;
            int count = catalog != null ? catalog.Count : 0;

            for (int i = 0; i < rowRoots.Count; i++)
            {
                bool valid = i < count && catalog.GetAt(i) != null;
                rowRoots[i].SetActive(valid);
                if (!valid) continue;

                ContractSO c = catalog.GetAt(i);
                bool isCurrent = active != null && active.ContractId == c.ContractId;
                bool isDone = workshopController.IsContractCompleted(c.ContractId);

                if (i < rowTitleTexts.Count && rowTitleTexts[i] != null)
                {
                    string typeTag = c.Archetype == ContractArchetype.GoalBased ? "GOAL"
                        : (c.Archetype == ContractArchetype.SpecificationBased ? "SPEC" : "SITUATION");
                    string doneTag = isDone ? " [DONE]" : string.Empty;
                    rowTitleTexts[i].text = $"[{typeTag}] {c.Title}{doneTag}";
                }

                if (i < rowDetailTexts.Count && rowDetailTexts[i] != null)
                {
                    StringBuilder sb = new StringBuilder();
                    sb.Append($"{c.ClientName}  •  Zone: {c.DeliveryZoneDisplayName}");
                    if (c.Conditions != null && c.Conditions.Count > 0)
                    {
                        sb.Append("  •  ");
                        for (int k = 0; k < c.Conditions.Count; k++)
                        {
                            if (k > 0) sb.Append(", ");
                            sb.Append(c.Conditions[k].Label);
                        }
                    }
                    rowDetailTexts[i].text = sb.ToString();
                }

                if (i < rowRewardTexts.Count && rowRewardTexts[i] != null)
                {
                    rowRewardTexts[i].text = $"+${c.RewardMoney}  |  Fine ${c.FineAmount}";
                }

                if (i < rowAcceptButtons.Count && rowAcceptButtons[i] != null)
                {
                    ContractSO captured = c;
                    rowAcceptButtons[i].interactable = !isCurrent;
                    rowAcceptButtons[i].onClick.RemoveAllListeners();
                    rowAcceptButtons[i].onClick.AddListener(() =>
                    {
                        workshopController.AcceptContract(captured);
                        CloseBoard();
                    });
                }

                if (i < rowAcceptButtonTexts.Count && rowAcceptButtonTexts[i] != null)
                {
                    rowAcceptButtonTexts[i].text = isCurrent ? "Active" : "Accept";
                }
            }
        }

        private void BindStaticButtons()
        {
            if (submitActiveButton != null)
            {
                submitActiveButton.onClick.RemoveAllListeners();
                submitActiveButton.onClick.AddListener(() =>
                {
                    CloseBoard(restoreCursor: false);
                    workshopController?.SubmitActiveContractNow();
                });
            }

            if (cancelActiveButton != null)
            {
                cancelActiveButton.onClick.RemoveAllListeners();
                cancelActiveButton.onClick.AddListener(() =>
                {
                    workshopController?.AbandonActiveContract();
                    RefreshView();
                });
            }

            if (payBailButton != null)
            {
                payBailButton.onClick.RemoveAllListeners();
                payBailButton.onClick.AddListener(() =>
                {
                    workshopController?.PayBailReduceHeat();
                    RefreshView();
                });
            }

            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(() => CloseBoard());
            }
        }

        private void CloseOtherModals()
        {
            ShopUI shop = FindFirstObjectByType<ShopUI>();
            if (shop != null && shop.IsOpen) shop.CloseShop(restoreCursor: false);
            InventoryUI inv = FindFirstObjectByType<InventoryUI>();
            if (inv != null && inv.IsOpen) inv.CloseInventory(restoreCursor: false);
        }

        private void OnContractStateChanged(ContractAcceptedEvent evt) { if (isOpen) RefreshView(); }
        private void OnContractEvaluated(ContractEvaluatedEvent evt) { if (isOpen) CloseBoard(restoreCursor: false); }
        private void OnHeatChanged(HeatChangedEvent evt) { if (isOpen) RefreshView(); }
    }
}

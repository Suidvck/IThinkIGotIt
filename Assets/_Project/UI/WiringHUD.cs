using System.Collections.Generic;
using System.Text;
using ITGI.Core;
using ITGI.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace ITGI.UI
{
    /// <summary>
    /// Dedicated Build Mode Wiring overlay showing active Control Source selection,
    /// binding channel buttons (Throttle, Steer, Brake, Action1/2, Winch, Horn, Lights, Toggle),
    /// and a live summary of current contraption wires.
    /// </summary>
    public class WiringHUD : MonoBehaviour
    {
        [Header("Controller")]
        [SerializeField] private WorkshopController workshopController;

        [Header("Panel & Controls")]
        [SerializeField] private GameObject wiringPanelRoot;
        [SerializeField] private Text statusHeaderText;
        [SerializeField] private Text activeBindingText;
        [SerializeField] private Text wireListText;
        [SerializeField] private Button clearSelectionButton;
        [SerializeField] private Button exitWiringButton;
        [SerializeField] private List<Button> bindingButtons = new List<Button>();
        [SerializeField] private List<Image> bindingButtonBackgrounds = new List<Image>();
        [SerializeField] private float mobileTopOffsetY = 116f;
        [SerializeField] private float mobileMaxHeight = 586f;
        [SerializeField] private ScrollRect wireListScrollRect;

        private Vector2 desktopPanelAnchoredPos;
        private Vector2 desktopPanelSize;
        private bool cachedDesktopPanelPos;

        public RectTransform WiringPanelRect => wiringPanelRoot != null ? wiringPanelRoot.transform as RectTransform : null;
        public ScrollRect WireListScrollRect => wireListScrollRect;

        private void Awake()
        {
            if (workshopController == null)
            {
                workshopController = FindFirstObjectByType<WorkshopController>();
            }
            CacheDesktopPanelPosition();
        }

        private void OnEnable()
        {
            BindButtons();
            EventBus.Subscribe<WiringModeChangedEvent>(OnWiringModeChanged);
            EventBus.Subscribe<WireSelectionChangedEvent>(OnWireSelectionChanged);
            EventBus.Subscribe<WireAddedEvent>(OnWireChanged);
            EventBus.Subscribe<WireRemovedEvent>(OnWireChanged);
            EventBus.Subscribe<BlueprintLoadedEvent>(OnBlueprintLoaded);
            EventBus.Subscribe<ModeChangedEvent>(OnModeChanged);
            EventBus.Subscribe<MobileControlsModeChangedEvent>(OnMobileControlsModeChanged);
        }

        private void Start()
        {
            CacheDesktopPanelPosition();
            RefreshPanelPositionForMobile();
            RefreshAll();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<WiringModeChangedEvent>(OnWiringModeChanged);
            EventBus.Unsubscribe<WireSelectionChangedEvent>(OnWireSelectionChanged);
            EventBus.Unsubscribe<WireAddedEvent>(OnWireChanged);
            EventBus.Unsubscribe<WireRemovedEvent>(OnWireChanged);
            EventBus.Unsubscribe<BlueprintLoadedEvent>(OnBlueprintLoaded);
            EventBus.Unsubscribe<ModeChangedEvent>(OnModeChanged);
            EventBus.Unsubscribe<MobileControlsModeChangedEvent>(OnMobileControlsModeChanged);
        }

        public void ConfigureReferences(
            WorkshopController controller,
            GameObject panelRoot,
            Text headerText,
            Text bindingText,
            Text listText,
            Button clearBtn,
            Button exitBtn,
            List<Button> bindButtons,
            List<Image> bindBgImages)
        {
            workshopController = controller;
            wiringPanelRoot = panelRoot;
            statusHeaderText = headerText;
            activeBindingText = bindingText;
            wireListText = listText;
            clearSelectionButton = clearBtn;
            exitWiringButton = exitBtn;
            bindingButtons = bindButtons ?? new List<Button>();
            bindingButtonBackgrounds = bindBgImages ?? new List<Image>();
        }

        public void ConfigureScrollView(ScrollRect scroll)
        {
            wireListScrollRect = scroll;
        }

        private void BindButtons()
        {
            if (clearSelectionButton != null)
            {
                clearSelectionButton.onClick.RemoveAllListeners();
                clearSelectionButton.onClick.AddListener(() => workshopController?.ClearWiringSelection());
            }

            if (exitWiringButton != null)
            {
                exitWiringButton.onClick.RemoveAllListeners();
                exitWiringButton.onClick.AddListener(() => workshopController?.ToggleWiringMode());
            }

            for (int i = 0; i < bindingButtons.Count && i < InputBindings.All.Length; i++)
            {
                string binding = InputBindings.All[i];
                Button btn = bindingButtons[i];
                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(() => workshopController?.SetWireBinding(binding));
                }
            }
        }

        public void RefreshAll()
        {
            RefreshPanelPositionForMobile();

            bool visible = workshopController != null
                && workshopController.CurrentMode == WorkshopMode.Build
                && workshopController.IsWiringMode;

            if (wiringPanelRoot != null)
            {
                wiringPanelRoot.SetActive(visible);
            }

            if (!visible)
            {
                return;
            }

            RefreshSelection();
            RefreshWireList();
        }

        private void RefreshSelection()
        {
            if (workshopController == null)
            {
                return;
            }

            string sourceId = workshopController.SelectedWireSourceId;
            string sourceName = workshopController.SelectedWireSourceName;
            string activeBinding = workshopController.ActiveWireBinding;

            if (statusHeaderText != null)
            {
                string bindingTh = CleanUITheme.LocalizeBindingName(activeBinding);
                statusHeaderText.text = string.IsNullOrEmpty(sourceId)
                    ? "ขั้นที่ 1: คลิกเบาะคนขับ หรือ สวิตช์ควบคุม"
                    : $"ขั้นที่ 2: {sourceName} → คลิก ล้อ/มอเตอร์ [{bindingTh}] (คลิกขวา ยกเลิก)";
                statusHeaderText.color = string.IsNullOrEmpty(sourceId)
                    ? CleanUITheme.TextPrimary
                    : CleanUITheme.TextAmber;
            }

            if (activeBindingText != null)
            {
                activeBindingText.text = $"สัญญาณ [Q/E/ลูกกลิ้ง]: {CleanUITheme.LocalizeBindingName(activeBinding)}";
                activeBindingText.color = CleanUITheme.TextSecondary;
            }

            for (int i = 0; i < bindingButtons.Count && i < InputBindings.All.Length; i++)
            {
                bool selected = InputBindings.All[i] == activeBinding;
                Button btn = bindingButtons[i];
                if (btn != null)
                {
                    CleanRoundedSurface surface = btn.GetComponent<CleanRoundedSurface>();
                    if (surface != null)
                    {
                        surface.SetStyle(selected ? CleanSurfaceKind.ButtonPrimary : CleanSurfaceKind.ButtonSecondary);
                        Text lbl = btn.GetComponentInChildren<Text>();
                        if (lbl != null) lbl.color = selected ? CleanUITheme.TextOnAmber : CleanUITheme.TextPrimary;
                    }
                    else if (i < bindingButtonBackgrounds.Count && bindingButtonBackgrounds[i] != null)
                    {
                        bindingButtonBackgrounds[i].color = selected ? WorkshopHUD.PaperWarmYellow : WorkshopHUD.ParchmentPaper;
                    }
                }
            }
        }

        private void RefreshWireList()
        {
            if (wireListText == null || workshopController == null)
            {
                return;
            }

            IReadOnlyList<BlueprintWireData> wires = workshopController.CurrentWires;
            if (wires == null || wires.Count == 0)
            {
                wireListText.text = "ยังไม่มีสายควบคุมที่เชื่อมต่อ";
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"สายที่เชื่อมต่อแล้ว ({wires.Count} เส้น):");
            int maxShown = Mathf.Min(wires.Count, 8);
            for (int i = 0; i < maxShown; i++)
            {
                BlueprintWireData w = wires[i];
                string src = workshopController.GetPartDisplayLabel(w.sourcePartId);
                string dst = workshopController.GetPartDisplayLabel(w.targetPartId);
                sb.AppendLine($"• {src} [{CleanUITheme.LocalizeBindingName(w.bindingName)}] → {dst}");
            }

            if (wires.Count > maxShown)
            {
                sb.AppendLine($"... และอีก {wires.Count - maxShown} เส้น");
            }

            wireListText.text = sb.ToString();
        }

        private void OnWiringModeChanged(WiringModeChangedEvent evt) => RefreshAll();
        private void OnWireSelectionChanged(WireSelectionChangedEvent evt) => RefreshSelection();
        private void OnWireChanged(WireAddedEvent evt) => RefreshWireList();
        private void OnWireChanged(WireRemovedEvent evt) => RefreshWireList();
        private void OnBlueprintLoaded(BlueprintLoadedEvent evt) => RefreshAll();
        private void OnModeChanged(ModeChangedEvent evt) => RefreshAll();
        private void OnMobileControlsModeChanged(MobileControlsModeChangedEvent evt) => RefreshPanelPositionForMobile();

        private void CacheDesktopPanelPosition()
        {
            if (cachedDesktopPanelPos)
            {
                return;
            }

            RectTransform rt = WiringPanelRect;
            if (rt != null)
            {
                desktopPanelAnchoredPos = rt.anchoredPosition;
                desktopPanelSize = rt.sizeDelta;
                cachedDesktopPanelPos = true;
            }
        }

        public void RefreshPanelPositionForMobile()
        {
            RectTransform rt = WiringPanelRect;
            if (rt == null)
            {
                return;
            }

            CacheDesktopPanelPosition();
            bool mobile = MobileInputBridge.IsMobileControlsActive;
            float targetY = mobile
                ? desktopPanelAnchoredPos.y - mobileTopOffsetY
                : desktopPanelAnchoredPos.y;
            Vector2 targetPos = new Vector2(desktopPanelAnchoredPos.x, targetY);
            if ((rt.anchoredPosition - targetPos).sqrMagnitude > 0.001f)
            {
                rt.anchoredPosition = targetPos;
            }

            Vector2 targetSize = mobile && mobileMaxHeight > 100f
                ? new Vector2(desktopPanelSize.x, Mathf.Min(desktopPanelSize.y, mobileMaxHeight))
                : desktopPanelSize;
            if (desktopPanelSize.sqrMagnitude > 1f && (rt.sizeDelta - targetSize).sqrMagnitude > 0.001f)
            {
                rt.sizeDelta = targetSize;
            }
        }
    }
}

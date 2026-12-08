using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace ITGI.UI
{
    /// <summary>
    /// Ultra-minimal Clean Dark Frosted Glass Diegetic Workshop HUD (100% Thai + Prompt Font):
    /// - Crisp small center crosshair dot
    /// - Clean 1-line frosted glass Interact Prompt pill below crosshair
    /// - Minimal top-left Mode pill (โหมดประกอบรถ / โหมดขับทดสอบ) + Holding pill (กำลังถือ: ...)
    /// - Clean floating Toast pill at top center
    /// </summary>
    public class DiegeticWorkshopHUD : MonoBehaviour
    {
        [SerializeField] private WorkshopController workshopController;
        [SerializeField] private CleanRoundedSurface modeBadgeSurface;
        [SerializeField] private Image modeStatusDot;
        [SerializeField] private Text modeBadgeText;
        [SerializeField] private GameObject holdingBadgeRoot;
        [SerializeField] private Text holdingBadgeText;
        [SerializeField] private Image crosshairImage;
        [SerializeField] private GameObject interactPromptRoot;
        [SerializeField] private Text interactPromptText;
        [SerializeField] private GameObject toastRoot;
        [SerializeField] private Text toastText;
        [SerializeField] private float mobileInteractPromptOffsetY = 136f;

        private float toastTimer;
        private float desktopInteractPromptOffsetY = 26f;
        private bool cachedDesktopPromptOffset;

        public string CurrentPromptText => interactPromptText != null ? interactPromptText.text : string.Empty;
        public bool IsHoldingBadgeVisible => holdingBadgeRoot != null && holdingBadgeRoot.activeSelf;
        public bool IsInteractPromptVisible => interactPromptRoot != null && interactPromptRoot.activeSelf;
        public RectTransform InteractPromptRect => interactPromptRoot != null ? interactPromptRoot.transform as RectTransform : null;

        private void Awake()
        {
            if (workshopController == null) workshopController = FindFirstObjectByType<WorkshopController>();
            CacheDesktopPromptOffset();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<ModeChangedEvent>(OnModeChanged);
            EventBus.Subscribe<SelectedPartChangedEvent>(OnSelectedPartChanged);
            EventBus.Subscribe<CarriedPartChangedEvent>(OnCarriedPartChanged);
            EventBus.Subscribe<InteractPromptChangedEvent>(OnInteractPromptChanged);
            EventBus.Subscribe<PlacementStatusChangedEvent>(OnPlacementStatusChanged);
            EventBus.Subscribe<SeatOccupancyChangedEvent>(OnSeatChanged);
            EventBus.Subscribe<InventoryChangedEvent>(OnInventoryChanged);
            EventBus.Subscribe<WorkshopNotificationEvent>(OnNotification);
            EventBus.Subscribe<MobileControlsModeChangedEvent>(OnMobileControlsModeChanged);
        }

        private void Start()
        {
            CacheDesktopPromptOffset();
            RefreshModeAndHolding();
            RefreshInteractPromptPosition();
            if (interactPromptRoot != null) interactPromptRoot.SetActive(false);
            if (toastRoot != null) toastRoot.SetActive(false);
            if (toastText != null) toastText.text = string.Empty;
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ModeChangedEvent>(OnModeChanged);
            EventBus.Unsubscribe<SelectedPartChangedEvent>(OnSelectedPartChanged);
            EventBus.Unsubscribe<CarriedPartChangedEvent>(OnCarriedPartChanged);
            EventBus.Unsubscribe<InteractPromptChangedEvent>(OnInteractPromptChanged);
            EventBus.Unsubscribe<PlacementStatusChangedEvent>(OnPlacementStatusChanged);
            EventBus.Unsubscribe<SeatOccupancyChangedEvent>(OnSeatChanged);
            EventBus.Unsubscribe<InventoryChangedEvent>(OnInventoryChanged);
            EventBus.Unsubscribe<WorkshopNotificationEvent>(OnNotification);
            EventBus.Unsubscribe<MobileControlsModeChangedEvent>(OnMobileControlsModeChanged);
        }

        private void Update()
        {
            if (toastTimer > 0f)
            {
                toastTimer -= Time.unscaledDeltaTime;
                if (toastTimer <= 0f)
                {
                    if (toastText != null) toastText.text = string.Empty;
                    if (toastRoot != null) toastRoot.SetActive(false);
                }
            }
        }

        public void ConfigureReferences(
            WorkshopController controller,
            CleanRoundedSurface modeSurface,
            Image statusDot,
            Text modeTxt,
            GameObject holdingRoot,
            Text holdingTxt,
            Image crosshair,
            GameObject promptRoot,
            Text promptTxt,
            GameObject toastContainer,
            Text toastTxt)
        {
            workshopController = controller;
            modeBadgeSurface = modeSurface;
            modeStatusDot = statusDot;
            modeBadgeText = modeTxt;
            holdingBadgeRoot = holdingRoot;
            holdingBadgeText = holdingTxt;
            crosshairImage = crosshair;
            interactPromptRoot = promptRoot;
            interactPromptText = promptTxt;
            toastRoot = toastContainer;
            toastText = toastTxt;
        }

        private void RefreshModeAndHolding()
        {
            bool isBuild = workshopController == null || workshopController.CurrentMode == WorkshopMode.Build;

            if (modeBadgeSurface != null)
            {
                modeBadgeSurface.SetStyle(isBuild ? CleanSurfaceKind.GlassPill : CleanSurfaceKind.AmberPill);
            }

            if (modeStatusDot != null)
            {
                modeStatusDot.color = isBuild ? CleanUITheme.AmberPrimary : CleanUITheme.TextOnAmber;
            }

            if (modeBadgeText != null)
            {
                modeBadgeText.text = isBuild ? "โหมดประกอบรถ" : "โหมดขับทดสอบ";
                modeBadgeText.color = isBuild ? CleanUITheme.TextPrimary : CleanUITheme.TextOnAmber;
            }

            PartDataSO held = isBuild && workshopController != null ? workshopController.HeldOrCarriedPart : null;
            if (holdingBadgeRoot != null)
            {
                holdingBadgeRoot.SetActive(held != null);
            }

            if (holdingBadgeText != null && held != null)
            {
                if (workshopController != null && workshopController.UsesInventoryStock)
                {
                    int stock = workshopController.GetAvailablePartCount(held.PartId);
                    holdingBadgeText.text = $"กำลังถือ: {held.DisplayName} (เหลือ {stock})";
                }
                else
                {
                    holdingBadgeText.text = $"กำลังถือ: {held.DisplayName}";
                }

                holdingBadgeText.color = CleanUITheme.TextPrimary;
            }

            if (crosshairImage != null)
            {
                crosshairImage.enabled = isBuild || (workshopController != null && !workshopController.IsSeated);
            }
        }

        private void OnModeChanged(ModeChangedEvent evt) => RefreshModeAndHolding();
        private void OnSelectedPartChanged(SelectedPartChangedEvent evt) => RefreshModeAndHolding();
        private void OnCarriedPartChanged(CarriedPartChangedEvent evt) => RefreshModeAndHolding();
        private void OnSeatChanged(SeatOccupancyChangedEvent evt) => RefreshModeAndHolding();
        private void OnInventoryChanged(InventoryChangedEvent evt) => RefreshModeAndHolding();

        private void OnInteractPromptChanged(InteractPromptChangedEvent evt)
        {
            RefreshInteractPromptPosition();
            bool visible = evt.HasPrompt && !string.IsNullOrEmpty(evt.PromptText);
            if (interactPromptRoot != null)
            {
                interactPromptRoot.SetActive(visible);
            }

            if (interactPromptText != null)
            {
                interactPromptText.text = evt.PromptText;
                interactPromptText.color = evt.IsWarning ? CleanUITheme.TextDanger : CleanUITheme.TextPrimary;
            }
        }

        private void OnMobileControlsModeChanged(MobileControlsModeChangedEvent evt)
        {
            RefreshInteractPromptPosition();
        }

        private void CacheDesktopPromptOffset()
        {
            if (cachedDesktopPromptOffset)
            {
                return;
            }

            RectTransform rt = InteractPromptRect;
            if (rt != null)
            {
                desktopInteractPromptOffsetY = rt.anchoredPosition.y;
                cachedDesktopPromptOffset = true;
            }
        }

        public void RefreshInteractPromptPosition()
        {
            RectTransform rt = InteractPromptRect;
            if (rt == null)
            {
                return;
            }

            CacheDesktopPromptOffset();
            float targetY = MobileInputBridge.IsMobileControlsActive
                ? Mathf.Max(desktopInteractPromptOffsetY, mobileInteractPromptOffsetY)
                : desktopInteractPromptOffsetY;
            Vector2 pos = rt.anchoredPosition;
            if (Mathf.Abs(pos.y - targetY) > 0.01f)
            {
                rt.anchoredPosition = new Vector2(pos.x, targetY);
            }
        }

        private void OnPlacementStatusChanged(PlacementStatusChangedEvent evt)
        {
            if (crosshairImage != null)
            {
                crosshairImage.color = !evt.HasTargetSurface || evt.IsValid
                    ? Color.white
                    : CleanUITheme.DangerRedHover;
            }
        }

        private void OnNotification(WorkshopNotificationEvent evt)
        {
            if (toastText == null) return;
            bool hasMsg = !string.IsNullOrEmpty(evt.Message);
            if (toastRoot != null) toastRoot.SetActive(hasMsg);
            toastText.text = evt.Message;
            toastText.color = evt.IsWarning ? CleanUITheme.TextDanger : CleanUITheme.TextAmber;
            toastTimer = hasMsg ? 2.8f : 0f;
        }
    }
}

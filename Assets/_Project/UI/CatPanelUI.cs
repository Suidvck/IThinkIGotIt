using ITGI.Core;
using ITGI.Gameplay;
using ITGI.Gameplay.Cat;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ITGI.UI
{
    /// <summary>
    /// Cat care card (Cat_Care_Route_Events_And_CoverUp_v1 §A7): three stat bars, the four shop items with
    /// prices, play button, ride-along toggle and the current/day-30 rank. Opened with [E] on the cat.
    /// </summary>
    public class CatPanelUI : MonoBehaviour
    {
        [Header("Wiring")]
        [SerializeField] private CatCareManager catCareManager;
        [SerializeField] private WorkshopController workshopController;

        [Header("Roots")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text titleText;
        [SerializeField] private Text sickBadgeText;
        [SerializeField] private Text fatnessLabelText;
        [SerializeField] private Text hintText;
        [SerializeField] private Text rankText;
        [SerializeField] private Text moneyText;

        [Header("Bars")]
        [SerializeField] private Image healthFill;
        [SerializeField] private Image fatnessFill;
        [SerializeField] private Image moodFill;
        [SerializeField] private Text healthValueText;
        [SerializeField] private Text fatnessValueText;
        [SerializeField] private Text moodValueText;

        [Header("Shop")]
        [SerializeField] private Button[] buyButtons = new Button[4];
        [SerializeField] private Text[] buyLabels = new Text[4];

        [Header("Actions")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button ridesToggleButton;
        [SerializeField] private Text ridesToggleLabel;
        [SerializeField] private Button closeButton;
        [SerializeField] private ScrollRect shopScrollRect;

        private bool isOpen;
        private int lastClosedFrame = -1;

        public bool IsOpen => isOpen;
        public bool ClosedThisFrame => lastClosedFrame == Time.frameCount;
        public ScrollRect ShopScrollRect => shopScrollRect;

        private void Awake()
        {
            if (catCareManager == null) catCareManager = FindFirstObjectByType<CatCareManager>();
            if (workshopController == null) workshopController = FindFirstObjectByType<WorkshopController>();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<CatPanelRequestedEvent>(OnPanelRequested);
            EventBus.Subscribe<CatStateChangedEvent>(OnCatStateChanged);

            if (playButton != null) { playButton.onClick.RemoveAllListeners(); playButton.onClick.AddListener(HandlePlay); }
            if (ridesToggleButton != null) { ridesToggleButton.onClick.RemoveAllListeners(); ridesToggleButton.onClick.AddListener(HandleRidesToggle); }
            if (closeButton != null) { closeButton.onClick.RemoveAllListeners(); closeButton.onClick.AddListener(ClosePanel); }

            for (int i = 0; i < buyButtons.Length; i++)
            {
                if (buyButtons[i] == null) continue;
                int index = i;
                buyButtons[i].onClick.RemoveAllListeners();
                buyButtons[i].onClick.AddListener(() => HandleBuy(index));
            }
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<CatPanelRequestedEvent>(OnPanelRequested);
            EventBus.Unsubscribe<CatStateChangedEvent>(OnCatStateChanged);
        }

        private void Start()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            isOpen = false;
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
                ClosePanel();
            }
        }

        public void ConfigureReferences(
            CatCareManager care,
            WorkshopController controller,
            GameObject root,
            Text title,
            Text sickBadge,
            Text fatnessLabel,
            Text hint,
            Text rank,
            Text money,
            Image healthBar,
            Image fatnessBar,
            Image moodBar,
            Text healthValue,
            Text fatnessValue,
            Text moodValue,
            Button[] buys,
            Text[] buyLabelTexts,
            Button play,
            Button ridesToggle,
            Text ridesLabel,
            Button close)
        {
            catCareManager = care;
            workshopController = controller;
            panelRoot = root;
            titleText = title;
            sickBadgeText = sickBadge;
            fatnessLabelText = fatnessLabel;
            hintText = hint;
            rankText = rank;
            moneyText = money;
            healthFill = healthBar;
            fatnessFill = fatnessBar;
            moodFill = moodBar;
            healthValueText = healthValue;
            fatnessValueText = fatnessValue;
            moodValueText = moodValue;
            buyButtons = buys;
            buyLabels = buyLabelTexts;
            playButton = play;
            ridesToggleButton = ridesToggle;
            ridesToggleLabel = ridesLabel;
            closeButton = close;
        }

        public void ConfigureScrollView(ScrollRect scroll)
        {
            shopScrollRect = scroll;
        }

        // ------------------------------------------------------------------ open / close

        private void OnPanelRequested(CatPanelRequestedEvent evt)
        {
            OpenPanel();
        }

        public void OpenPanel()
        {
            if (catCareManager == null)
            {
                return;
            }

            isOpen = true;
            if (panelRoot != null) panelRoot.SetActive(true);
            workshopController?.SetModalOpenState(true);
            Refresh();
            Canvas.ForceUpdateCanvases();
            if (shopScrollRect != null) shopScrollRect.verticalNormalizedPosition = 1f;
        }

        public void ClosePanel()
        {
            isOpen = false;
            lastClosedFrame = Time.frameCount;
            if (panelRoot != null) panelRoot.SetActive(false);
            workshopController?.SetModalOpenState(false);
        }

        // ------------------------------------------------------------------ buttons

        private void HandleBuy(int index)
        {
            if (catCareManager == null) return;
            CatFoodTier tier = index == 0 ? CatFoodTier.CheapDry
                : index == 1 ? CatFoodTier.PremiumWet
                : index == 2 ? CatFoodTier.Dewormer
                : CatFoodTier.LitterBlanket;
            catCareManager.Feed(tier);
            Refresh();
        }

        private void HandlePlay()
        {
            catCareManager?.Play();
            Refresh();
        }

        private void HandleRidesToggle()
        {
            if (catCareManager == null) return;
            catCareManager.SetRidesAlong(!catCareManager.RidesAlong);
            Refresh();
        }

        private void OnCatStateChanged(CatStateChangedEvent evt)
        {
            if (isOpen) Refresh();
        }

        // ------------------------------------------------------------------ render

        public void Refresh()
        {
            if (catCareManager == null) return;

            if (titleText != null) titleText.text = $"แมวอู่: {catCareManager.CatName}";
            if (sickBadgeText != null)
            {
                sickBadgeText.text = catCareManager.IsSick ? "ป่วย" : "สุขภาพปกติ";
                sickBadgeText.color = catCareManager.IsSick ? CleanUITheme.TextDanger : CleanUITheme.SuccessEmerald;
            }

            SetBar(healthFill, healthValueText, catCareManager.Health);
            SetBar(fatnessFill, fatnessValueText, catCareManager.Fatness);
            SetBar(moodFill, moodValueText, catCareManager.Mood);

            if (fatnessLabelText != null)
            {
                int next = catCareManager.Fatness >= 95 ? 100
                    : catCareManager.Fatness >= 80 ? 95
                    : catCareManager.Fatness >= 60 ? 80
                    : catCareManager.Fatness >= 40 ? 60 : 40;
                int remain = Mathf.Max(0, next - catCareManager.Fatness);
                fatnessLabelText.text = remain > 0
                    ? $"{catCareManager.FatnessLabel} — อีก {remain} ถึงระดับถัดไป"
                    : catCareManager.FatnessLabel;
            }

            if (hintText != null)
            {
                hintText.text = catCareManager.Health >= CatCareManager.FatnessGateHealth && !catCareManager.IsSick
                    ? $"โบนัสค่าจ้างตอนนี้ +{catCareManager.DeliveryBonusPercent}% · พาแมวไปส่งของ: {(catCareManager.RidesAlong ? "เปิด" : "ปิด")}"
                    : $"สุขภาพต้องถึง {CatCareManager.FatnessGateHealth} และหายป่วยก่อนแมวจึงจะอ้วนได้ · พาแมวไปส่งของ: {(catCareManager.RidesAlong ? "เปิด" : "ปิด")}";
            }

            if (rankText != null)
            {
                rankText.text = $"อันดับแมวตอนนี้: {catCareManager.Rank}  (S = อ้วน ≥95 + สุขภาพ ≥80 · A = อ้วน ≥80 + สุขภาพ ≥60)";
            }

            if (moneyText != null && catCareManager != null)
            {
                WorkshopController controller = workshopController != null ? workshopController : FindFirstObjectByType<WorkshopController>();
                if (controller != null && controller.Economy != null)
                {
                    moneyText.text = $"เงินในกระเป๋า: ฿{controller.Economy.CurrentMoney}";
                }
            }

            CatFoodTier[] tiers = { CatFoodTier.CheapDry, CatFoodTier.PremiumWet, CatFoodTier.Dewormer, CatFoodTier.LitterBlanket };
            for (int i = 0; i < buyLabels.Length && i < tiers.Length; i++)
            {
                if (buyLabels[i] == null) continue;
                buyLabels[i].text = $"{CatFoodCatalog.GetDisplayName(tiers[i])}  ฿{CatFoodCatalog.GetPrice(tiers[i])}";
            }

            if (ridesToggleLabel != null)
            {
                ridesToggleLabel.text = catCareManager.RidesAlong ? "พาแมวไปส่งของด้วย: เปิด" : "พาแมวไปส่งของด้วย: ปิด";
            }
        }

        private static void SetBar(Image fill, Text label, int value)
        {
            if (fill != null)
            {
                fill.fillAmount = Mathf.Clamp01(value / 100f);
            }
            if (label != null)
            {
                label.text = value.ToString();
            }
        }
    }
}

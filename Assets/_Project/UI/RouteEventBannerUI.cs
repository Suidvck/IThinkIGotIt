using ITGI.Core;
using ITGI.Gameplay.World;
using UnityEngine;
using UnityEngine.UI;

namespace ITGI.UI
{
    /// <summary>
    /// Route-event HUD (Cat_Care_Route_Events_And_CoverUp_v1 §B3): a 3 s warning banner at the top of the
    /// screen and a 3-button choice card for the social events. The choice card never pauses or blocks the
    /// game (no modal state) — the 5 s timer keeps running like the drive itself.
    /// </summary>
    public class RouteEventBannerUI : MonoBehaviour
    {
        private const float BannerSeconds = 3f;

        [Header("Wiring")]
        [SerializeField] private RouteEventDirector director;

        [Header("Banner")]
        [SerializeField] private GameObject bannerRoot;
        [SerializeField] private Text bannerText;
        [SerializeField] private Text bannerSubText;

        [Header("Choice card")]
        [SerializeField] private GameObject choiceRoot;
        [SerializeField] private Text choiceTitleText;
        [SerializeField] private Text choicePromptText;
        [SerializeField] private Button[] choiceButtons = new Button[3];
        [SerializeField] private Text[] choiceLabels = new Text[3];
        [SerializeField] private Image choiceTimerFill;

        private float bannerHideAt = -1f;
        private int activeChoiceType = -1;

        public bool IsChoiceOpen => choiceRoot != null && choiceRoot.activeSelf;

        private void Awake()
        {
            if (director == null) director = FindFirstObjectByType<RouteEventDirector>();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<RouteEventStartedEvent>(OnEventStarted);
            EventBus.Subscribe<RouteEventChoiceRequestedEvent>(OnChoiceRequested);
            EventBus.Subscribe<RouteEventResolvedEvent>(OnEventResolved);

            for (int i = 0; i < choiceButtons.Length; i++)
            {
                if (choiceButtons[i] == null) continue;
                int index = i;
                choiceButtons[i].onClick.RemoveAllListeners();
                choiceButtons[i].onClick.AddListener(() => HandleChoice(index));
            }
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<RouteEventStartedEvent>(OnEventStarted);
            EventBus.Unsubscribe<RouteEventChoiceRequestedEvent>(OnChoiceRequested);
            EventBus.Unsubscribe<RouteEventResolvedEvent>(OnEventResolved);
        }

        private void Start()
        {
            if (bannerRoot != null) bannerRoot.SetActive(false);
            if (choiceRoot != null) choiceRoot.SetActive(false);
        }

        public void ConfigureReferences(
            RouteEventDirector eventDirector,
            GameObject banner,
            Text bannerTitle,
            Text bannerSubtitle,
            GameObject choice,
            Text choiceTitle,
            Text choicePrompt,
            Button[] buttons,
            Text[] labels,
            Image timerFill)
        {
            director = eventDirector;
            bannerRoot = banner;
            bannerText = bannerTitle;
            bannerSubText = bannerSubtitle;
            choiceRoot = choice;
            choiceTitleText = choiceTitle;
            choicePromptText = choicePrompt;
            choiceButtons = buttons;
            choiceLabels = labels;
            choiceTimerFill = timerFill;
        }

        private void Update()
        {
            if (bannerHideAt > 0f && Time.time >= bannerHideAt)
            {
                bannerHideAt = -1f;
                if (bannerRoot != null) bannerRoot.SetActive(false);
            }

            if (IsChoiceOpen && director != null && choiceTimerFill != null)
            {
                choiceTimerFill.fillAmount = Mathf.Clamp01(director.RemainingChoiceSeconds / RouteEventDirector.ChoiceWindowSeconds);
            }
        }

        // ------------------------------------------------------------------ events

        private void OnEventStarted(RouteEventStartedEvent evt)
        {
            if (bannerRoot == null) return;

            bannerRoot.SetActive(true);
            bannerHideAt = Time.time + BannerSeconds;

            if (bannerText != null)
            {
                bannerText.text = $"⚠️ {evt.EventName}";
                bannerText.color = evt.IsWarningOnly ? CleanUITheme.TextAmber : CleanUITheme.TextDanger;
            }

            if (bannerSubText != null)
            {
                bannerSubText.text = evt.IsWarningOnly ? "อีก 3 วินาทีเจอแน่ — เตรียมตัว" : "เกิดเหตุการณ์ระหว่างทาง!";
            }
        }

        private void OnChoiceRequested(RouteEventChoiceRequestedEvent evt)
        {
            activeChoiceType = evt.TypeIndex;

            if (choiceRoot != null) choiceRoot.SetActive(true);

            if (choiceTitleText != null) choiceTitleText.text = evt.EventName;
            if (choicePromptText != null) choicePromptText.text = evt.Prompt;

            string[] options = { evt.Option0, evt.Option1, evt.Option2 };
            for (int i = 0; i < choiceLabels.Length && i < options.Length; i++)
            {
                if (choiceLabels[i] != null) choiceLabels[i].text = options[i];
            }
        }

        private void OnEventResolved(RouteEventResolvedEvent evt)
        {
            if (evt.TypeIndex != activeChoiceType) return;

            activeChoiceType = -1;
            if (choiceRoot != null) choiceRoot.SetActive(false);
        }

        private void HandleChoice(int index)
        {
            director?.ResolveChoice(index);
            activeChoiceType = -1;
            if (choiceRoot != null) choiceRoot.SetActive(false);
        }
    }
}

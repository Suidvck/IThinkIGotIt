using ITGI.Core;
using ITGI.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace ITGI.UI
{
    /// <summary>
    /// Minimal Storybook Pause Menu triggered via [Esc] in Vehicle_Sandbox.
    /// Allows returning to MainMenu (Scene 0), spawning Starter Car, clearing the pad, resuming, or quitting.
    /// </summary>
    public class PauseMenuUI : MonoBehaviour
    {
        [SerializeField] private WorkshopController workshopController;
        [SerializeField] private WorkshopComputerTerminalUI computerTerminal;
        [SerializeField] private CustomerJobCallUI customerJobCallUi;
        [SerializeField] private CatPanelUI catPanelUi;
        [SerializeField] private ScrollRect pauseScrollRect;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button starterCarButton;
        [SerializeField] private Button clearButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private Text musicVolumeLabel;
        [SerializeField] private Button musicMuteButton;
        [SerializeField] private Text musicMuteButtonLabel;
        [SerializeField] private Button mobileControlsModeButton;
        [SerializeField] private Text mobileControlsModeButtonLabel;
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        private bool isOpen;
        public bool IsOpen => isOpen;
        public Slider MusicVolumeSlider => musicVolumeSlider;
        public Text MusicVolumeLabel => musicVolumeLabel;
        public Button MusicMuteButton => musicMuteButton;
        public Text MusicMuteButtonLabel => musicMuteButtonLabel;
        public Button MobileControlsModeButton => mobileControlsModeButton;
        public Text MobileControlsModeButtonLabel => mobileControlsModeButtonLabel;
        public ScrollRect PauseScrollRect => pauseScrollRect;

        private void Awake()
        {
            if (workshopController == null) workshopController = FindFirstObjectByType<WorkshopController>();
            if (computerTerminal == null) computerTerminal = FindFirstObjectByType<WorkshopComputerTerminalUI>();
            if (customerJobCallUi == null) customerJobCallUi = FindFirstObjectByType<CustomerJobCallUI>();
            if (catPanelUi == null) catPanelUi = FindFirstObjectByType<CatPanelUI>();
        }

        private void OnEnable()
        {
            BindButtons();
            EventBus.Subscribe<MusicSettingsChangedEvent>(OnMusicSettingsChanged);
            EventBus.Subscribe<MobileControlsModeChangedEvent>(OnMobileControlsModeChanged);
            RefreshMusicControls();
            RefreshMobileControlsToggle();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<MusicSettingsChangedEvent>(OnMusicSettingsChanged);
            EventBus.Unsubscribe<MobileControlsModeChangedEvent>(OnMobileControlsModeChanged);
        }

        private void Start()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            isOpen = false;
            RefreshMusicControls();
            RefreshMobileControlsToggle();
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame)
            {
                return;
            }

            // Let active/just-closed modals consume Esc first so Pause never opens on top
            if (computerTerminal != null && (computerTerminal.IsOpen || computerTerminal.ClosedThisFrame))
            {
                return;
            }

            if (customerJobCallUi != null && (customerJobCallUi.IsModalOpen || customerJobCallUi.ClosedThisFrame))
            {
                return;
            }

            if (catPanelUi != null && (catPanelUi.IsOpen || catPanelUi.ClosedThisFrame))
            {
                return;
            }

            if (!isOpen && workshopController != null && workshopController.IsAnyModalOpen)
            {
                return;
            }

            if (!isOpen && workshopController != null && workshopController.IsWiringMode)
            {
                workshopController.ToggleWiringMode();
                return;
            }

            if (isOpen) ClosePause();
            else OpenPause();
        }

        public void ConfigureReferences(
            WorkshopController controller,
            WorkshopComputerTerminalUI terminal,
            GameObject root,
            Button resumeBtn,
            Button starterBtn,
            Button clearBtn,
            Button menuBtn,
            Button quitBtn,
            string menuScene = "MainMenu")
        {
            workshopController = controller;
            computerTerminal = terminal;
            panelRoot = root;
            resumeButton = resumeBtn;
            starterCarButton = starterBtn;
            clearButton = clearBtn;
            mainMenuButton = menuBtn;
            quitButton = quitBtn;
            mainMenuSceneName = string.IsNullOrEmpty(menuScene) ? "MainMenu" : menuScene;
        }

        public void ConfigureMusicControls(Slider volumeSlider, Text volumeLabel, Button muteBtn, Text muteLabel)
        {
            musicVolumeSlider = volumeSlider;
            musicVolumeLabel = volumeLabel;
            musicMuteButton = muteBtn;
            musicMuteButtonLabel = muteLabel;
            RefreshMusicControls();
        }

        public void ConfigureMobileControlsToggle(Button toggleBtn, Text toggleLabel)
        {
            mobileControlsModeButton = toggleBtn;
            mobileControlsModeButtonLabel = toggleLabel;
            BindButtons();
            RefreshMobileControlsToggle();
        }

        public void ConfigureScrollView(ScrollRect scroll)
        {
            pauseScrollRect = scroll;
        }

        public void ConfigureModalGuards(CustomerJobCallUI jobCallUi, CatPanelUI catUi)
        {
            customerJobCallUi = jobCallUi;
            catPanelUi = catUi;
        }

        private void BindButtons()
        {
            if (resumeButton != null)
            {
                resumeButton.onClick.RemoveAllListeners();
                resumeButton.onClick.AddListener(ClosePause);
            }

            if (starterCarButton != null)
            {
                starterCarButton.onClick.RemoveAllListeners();
                starterCarButton.onClick.AddListener(() =>
                {
                    workshopController?.SpawnStarterCar();
                    ClosePause();
                });
            }

            if (clearButton != null)
            {
                clearButton.onClick.RemoveAllListeners();
                clearButton.onClick.AddListener(() =>
                {
                    workshopController?.ClearWorkshop();
                    ClosePause();
                });
            }

            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.RemoveAllListeners();
                mainMenuButton.onClick.AddListener(ReturnToMainMenu);
            }

            if (quitButton != null)
            {
                quitButton.onClick.RemoveAllListeners();
                quitButton.onClick.AddListener(QuitGame);
            }

            if (musicVolumeSlider != null)
            {
                musicVolumeSlider.onValueChanged.RemoveAllListeners();
                musicVolumeSlider.onValueChanged.AddListener(OnMusicVolumeSliderChanged);
            }

            if (musicMuteButton != null)
            {
                musicMuteButton.onClick.RemoveAllListeners();
                musicMuteButton.onClick.AddListener(ToggleMusicMute);
            }

            if (mobileControlsModeButton != null)
            {
                mobileControlsModeButton.onClick.RemoveAllListeners();
                mobileControlsModeButton.onClick.AddListener(CycleMobileControlsMode);
            }
        }

        public void OpenPause()
        {
            isOpen = true;
            MobileInputBridge.ResetAllInputs();
            if (panelRoot != null) panelRoot.SetActive(true);
            Canvas.ForceUpdateCanvases();
            if (pauseScrollRect != null) pauseScrollRect.verticalNormalizedPosition = 1f;
            RefreshMusicControls();
            RefreshMobileControlsToggle();
            workshopController?.SetModalOpenState(true);
        }

        public void ClosePause()
        {
            isOpen = false;
            if (panelRoot != null) panelRoot.SetActive(false);
            workshopController?.SetModalOpenState(false);
        }

        public void SetMusicVolume(float volume01)
        {
            MusicManager manager = MusicManager.Instance ?? FindFirstObjectByType<MusicManager>();
            if (manager != null)
            {
                manager.SetVolume(volume01);
            }
            RefreshMusicControls();
        }

        public void ToggleMusicMute()
        {
            MusicManager manager = MusicManager.Instance ?? FindFirstObjectByType<MusicManager>();
            if (manager != null)
            {
                manager.ToggleMute();
            }
            RefreshMusicControls();
        }

        public void CycleMobileControlsMode()
        {
            MobileInputBridge.CycleDisplayMode();
            RefreshMobileControlsToggle();
        }

        private void OnMobileControlsModeChanged(MobileControlsModeChangedEvent evt)
        {
            RefreshMobileControlsToggle();
        }

        public void RefreshMobileControlsToggle()
        {
            if (mobileControlsModeButtonLabel != null)
            {
                string modeLabel = MobileInputBridge.GetDisplayModeLabelThai(MobileInputBridge.DisplayMode);
                mobileControlsModeButtonLabel.text = $"ปุ่มมือถือ: {modeLabel}";
            }
        }

        private void OnMusicVolumeSliderChanged(float value)
        {
            SetMusicVolume(value);
        }

        private void OnMusicSettingsChanged(MusicSettingsChangedEvent evt)
        {
            RefreshMusicControls();
        }

        private void RefreshMusicControls()
        {
            MusicManager manager = MusicManager.Instance ?? FindFirstObjectByType<MusicManager>();
            float vol = manager != null ? manager.Volume : MusicManager.GetSavedVolume();
            bool muted = manager != null ? manager.IsMuted : MusicManager.GetSavedMuted();

            if (musicVolumeSlider != null)
            {
                musicVolumeSlider.SetValueWithoutNotify(vol);
            }

            if (musicVolumeLabel != null)
            {
                musicVolumeLabel.text = $"ระดับเสียงเพลง  {Mathf.RoundToInt(vol * 100f)}%";
            }

            if (musicMuteButtonLabel != null)
            {
                musicMuteButtonLabel.text = muted ? "เปิดเสียงเพลง" : "ปิดเสียงเพลง";
            }
        }

        public void ReturnToMainMenu()
        {
            isOpen = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(mainMenuSceneName, LoadSceneMode.Single);
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

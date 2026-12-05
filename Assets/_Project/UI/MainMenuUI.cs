using ITGI.Core;
using ITGI.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace ITGI.UI
{
    /// <summary>
    /// Storybook Painterly Main Menu controller (Scene 0).
    /// Handles Start Game -> Vehicle_Sandbox, Quit, unlocked cursor, and gentle 3D diorama camera sway.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [SerializeField] private Button startGameButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Button musicMuteButton;
        [SerializeField] private Text musicMuteButtonLabel;
        [SerializeField] private string gameplaySceneName = "Vehicle_Sandbox";
        [SerializeField] private Transform dioramaCameraPivot;
        [SerializeField] private float swayAmplitudeDeg = 4.5f;
        [SerializeField] private float swaySpeed = 0.25f;

        private Quaternion basePivotRotation;
        private bool hasBaseRotation;

        public string GameplaySceneName => gameplaySceneName;
        public Button MusicMuteButton => musicMuteButton;
        public Text MusicMuteButtonLabel => musicMuteButtonLabel;

        private void Awake()
        {
            if (dioramaCameraPivot != null)
            {
                basePivotRotation = dioramaCameraPivot.localRotation;
                hasBaseRotation = true;
            }
        }

        private void OnEnable()
        {
            BindButtons();
            EventBus.Subscribe<MusicSettingsChangedEvent>(OnMusicSettingsChanged);
            RefreshMusicToggleLabel();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<MusicSettingsChangedEvent>(OnMusicSettingsChanged);
        }

        private void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            RefreshMusicToggleLabel();
        }

        private void Update()
        {
            if (dioramaCameraPivot != null && hasBaseRotation)
            {
                float yaw = Mathf.Sin(Time.time * swaySpeed) * swayAmplitudeDeg;
                dioramaCameraPivot.localRotation = basePivotRotation * Quaternion.Euler(0f, yaw, 0f);
            }
        }

        public void ConfigureReferences(Button startBtn, Button quitBtn, string targetScene = "Vehicle_Sandbox", Transform camPivot = null)
        {
            startGameButton = startBtn;
            quitButton = quitBtn;
            gameplaySceneName = string.IsNullOrEmpty(targetScene) ? "Vehicle_Sandbox" : targetScene;
            dioramaCameraPivot = camPivot;
            if (dioramaCameraPivot != null)
            {
                basePivotRotation = dioramaCameraPivot.localRotation;
                hasBaseRotation = true;
            }
        }

        public void ConfigureMusicToggle(Button muteBtn, Text muteLabel)
        {
            musicMuteButton = muteBtn;
            musicMuteButtonLabel = muteLabel;
            RefreshMusicToggleLabel();
        }

        private void BindButtons()
        {
            if (startGameButton != null)
            {
                startGameButton.onClick.RemoveAllListeners();
                startGameButton.onClick.AddListener(StartGame);
            }

            if (quitButton != null)
            {
                quitButton.onClick.RemoveAllListeners();
                quitButton.onClick.AddListener(QuitGame);
            }

            if (musicMuteButton != null)
            {
                musicMuteButton.onClick.RemoveAllListeners();
                musicMuteButton.onClick.AddListener(ToggleMusicMute);
            }
        }

        public void ToggleMusicMute()
        {
            MusicManager manager = MusicManager.Instance ?? FindFirstObjectByType<MusicManager>();
            if (manager != null)
            {
                manager.ToggleMute();
            }
            RefreshMusicToggleLabel();
        }

        private void OnMusicSettingsChanged(MusicSettingsChangedEvent evt)
        {
            RefreshMusicToggleLabel();
        }

        private void RefreshMusicToggleLabel()
        {
            if (musicMuteButtonLabel == null) return;
            MusicManager manager = MusicManager.Instance ?? FindFirstObjectByType<MusicManager>();
            bool muted = manager != null ? manager.IsMuted : MusicManager.GetSavedMuted();
            musicMuteButtonLabel.text = muted ? "เปิดเสียงเพลง" : "ปิดเสียงเพลง";
        }

        public void StartGame()
        {
            if (!string.IsNullOrEmpty(gameplaySceneName))
            {
                SceneManager.LoadScene(gameplaySceneName, LoadSceneMode.Single);
            }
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

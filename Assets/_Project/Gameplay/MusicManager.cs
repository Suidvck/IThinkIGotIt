using ITGI.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ITGI.Gameplay
{
    public enum MusicTrackKind
    {
        None = 0,
        MainMenu = 1,
        WorkshopBuild = 2,
        DriveTest = 3
    }

    /// <summary>
    /// Persistent cross-scene BGM manager using Dual AudioSources (loop = true, default volume 0.40)
    /// for smooth ~0.8s unscaled-time crossfades across MainMenu, Workshop Build, and Drive Test modes,
    /// with PlayerPrefs persistence for volume and mute state.
    /// </summary>
    public class MusicManager : MonoBehaviour
    {
        public const string VolumePrefKey = "ITGI_MusicVolume";
        public const string MutedPrefKey = "ITGI_MusicMuted";
        public const float DefaultVolume = 0.40f;
        public const float DefaultCrossfadeDuration = 0.8f;
        private const float MaxCrossfadeStepDelta = 0.10f;

        [Header("BGM Tracks")]
        [SerializeField] private AudioClip mainMenuClip;
        [SerializeField] private AudioClip workshopBuildClip;
        [SerializeField] private AudioClip driveTestClip;

        [Header("Dual AudioSources")]
        [SerializeField] private AudioSource sourceA;
        [SerializeField] private AudioSource sourceB;

        [Header("Playback Settings")]
        [SerializeField] [Range(0f, 1f)] private float defaultVolume = DefaultVolume;
        [SerializeField] [Min(0.05f)] private float crossfadeDuration = DefaultCrossfadeDuration;

        private static MusicManager instance;

        private float musicVolume = DefaultVolume;
        private bool isMuted;
        private int activeSourceIndex;
        private MusicTrackKind currentTrack = MusicTrackKind.None;
        private bool isCrossfading;
        private float fadeElapsed;
        private float fadeOutStartVolume;
        private int fadeStartFrame = -1;

        public static MusicManager Instance => instance;

        public AudioClip MainMenuClip => mainMenuClip;
        public AudioClip WorkshopBuildClip => workshopBuildClip;
        public AudioClip DriveTestClip => driveTestClip;
        public AudioSource SourceA => sourceA;
        public AudioSource SourceB => sourceB;
        public AudioSource ActiveSource => activeSourceIndex == 0 ? sourceA : sourceB;
        public AudioSource SecondarySource => activeSourceIndex == 0 ? sourceB : sourceA;
        public MusicTrackKind CurrentTrack => currentTrack;
        public AudioClip CurrentClip => ActiveSource != null ? ActiveSource.clip : null;
        public bool IsCrossfading => isCrossfading;
        public float CrossfadeDuration => crossfadeDuration;
        public float DefaultMusicVolume => defaultVolume;
        public float Volume => musicVolume;
        public bool IsMuted => isMuted;
        public float EffectiveTargetVolume => isMuted ? 0f : musicVolume;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                instance.FillMissingClipsFrom(this);
                if (Application.isPlaying)
                {
                    Destroy(gameObject);
                }
                else
                {
                    DestroyImmediate(gameObject);
                }
                return;
            }

            instance = this;
            if (Application.isPlaying)
            {
                transform.SetParent(null);
                DontDestroyOnLoad(gameObject);
            }

            EnsureAudioSources();
            LoadPreferences();
        }

        private void OnEnable()
        {
            if (instance != this && Application.isPlaying)
            {
                return;
            }

            SceneManager.sceneLoaded += OnSceneLoaded;
            EventBus.Subscribe<ModeChangedEvent>(OnModeChanged);
        }

        private void Start()
        {
            if (instance != this && Application.isPlaying)
            {
                return;
            }

            ApplyTrackForScene(SceneManager.GetActiveScene().name, instant: true);
            PublishSettingsChanged();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            EventBus.Unsubscribe<ModeChangedEvent>(OnModeChanged);
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        private void Update()
        {
            if (!isCrossfading)
            {
                return;
            }

            if (Time.frameCount == fadeStartFrame)
            {
                return;
            }

            fadeElapsed += Mathf.Min(Time.unscaledDeltaTime, MaxCrossfadeStepDelta);
            float duration = Mathf.Max(0.05f, crossfadeDuration);
            float t = Mathf.Clamp01(fadeElapsed / duration);

            AudioSource incoming = ActiveSource;
            AudioSource outgoing = SecondarySource;
            float targetVol = EffectiveTargetVolume;

            if (incoming != null)
            {
                incoming.volume = Mathf.Lerp(0f, targetVol, t);
            }

            if (outgoing != null)
            {
                outgoing.volume = isMuted ? 0f : Mathf.Lerp(fadeOutStartVolume, 0f, t);
            }

            if (t >= 1f)
            {
                isCrossfading = false;
                if (incoming != null)
                {
                    incoming.volume = targetVol;
                }

                if (outgoing != null)
                {
                    outgoing.volume = 0f;
                    outgoing.Stop();
                    outgoing.clip = null;
                }
            }
        }

        public void ConfigureClips(
            AudioClip menuClip,
            AudioClip buildClip,
            AudioClip driveClip,
            float initialDefaultVolume = DefaultVolume,
            float fadeDurationSeconds = DefaultCrossfadeDuration)
        {
            mainMenuClip = menuClip;
            workshopBuildClip = buildClip;
            driveTestClip = driveClip;
            defaultVolume = Mathf.Clamp01(initialDefaultVolume);
            crossfadeDuration = Mathf.Max(0.05f, fadeDurationSeconds);
            EnsureAudioSources();
        }

        public AudioClip GetClipForTrack(MusicTrackKind track)
        {
            switch (track)
            {
                case MusicTrackKind.MainMenu: return mainMenuClip;
                case MusicTrackKind.WorkshopBuild: return workshopBuildClip;
                case MusicTrackKind.DriveTest: return driveTestClip;
                default: return null;
            }
        }

        public void PlayTrack(MusicTrackKind track, bool instant = false)
        {
            EnsureAudioSources();
            AudioClip targetClip = GetClipForTrack(track);
            if (targetClip == null)
            {
                return;
            }

            AudioSource currentActive = ActiveSource;
            AudioSource currentSecondary = SecondarySource;

            if (currentTrack == track && currentActive != null && currentActive.clip == targetClip && currentActive.isPlaying)
            {
                if (!isCrossfading)
                {
                    currentActive.volume = EffectiveTargetVolume;
                }
                return;
            }

            currentTrack = track;

            bool hasActiveTrack = currentActive != null && (currentActive.isPlaying || currentActive.clip != null);
            bool canCrossfade = !instant &&
                                crossfadeDuration > 0.05f &&
                                hasActiveTrack &&
                                currentSecondary != null;

            if (!canCrossfade)
            {
                isCrossfading = false;
                fadeElapsed = crossfadeDuration;
                if (currentSecondary != null)
                {
                    currentSecondary.Stop();
                    currentSecondary.volume = 0f;
                    currentSecondary.clip = null;
                }

                if (currentActive != null)
                {
                    currentActive.Stop();
                    currentActive.clip = targetClip;
                    currentActive.loop = true;
                    currentActive.volume = EffectiveTargetVolume;
                    currentActive.Play();
                }
                return;
            }

            // Crossfade smoothly using Dual AudioSource
            fadeOutStartVolume = currentActive.volume;
            activeSourceIndex = activeSourceIndex == 0 ? 1 : 0;

            AudioSource incoming = ActiveSource;
            incoming.Stop();
            incoming.clip = targetClip;
            incoming.loop = true;
            incoming.volume = 0f;
            incoming.Play();

            fadeElapsed = 0f;
            fadeStartFrame = Time.frameCount;
            isCrossfading = true;
        }

        public void SetVolume(float volume01, bool savePrefs = true)
        {
            musicVolume = Mathf.Clamp01(volume01);
            if (savePrefs)
            {
                PlayerPrefs.SetFloat(VolumePrefKey, musicVolume);
                PlayerPrefs.Save();
            }

            ApplyCurrentVolumes();
            PublishSettingsChanged();
        }

        public void SetMuted(bool muted, bool savePrefs = true)
        {
            isMuted = muted;
            if (savePrefs)
            {
                PlayerPrefs.SetInt(MutedPrefKey, isMuted ? 1 : 0);
                PlayerPrefs.Save();
            }

            ApplyCurrentVolumes();
            PublishSettingsChanged();
        }

        public void ToggleMute()
        {
            SetMuted(!isMuted);
        }

        public void ResetPreferencesToDefault()
        {
            musicVolume = Mathf.Clamp01(defaultVolume);
            isMuted = false;
            PlayerPrefs.SetFloat(VolumePrefKey, musicVolume);
            PlayerPrefs.SetInt(MutedPrefKey, 0);
            PlayerPrefs.Save();

            ApplyCurrentVolumes();
            PublishSettingsChanged();
        }

        public static float GetSavedVolume()
        {
            return Mathf.Clamp01(PlayerPrefs.GetFloat(VolumePrefKey, DefaultVolume));
        }

        public static bool GetSavedMuted()
        {
            return PlayerPrefs.GetInt(MutedPrefKey, 0) != 0;
        }

        private void ApplyTrackForScene(string sceneName, bool instant)
        {
            if (string.Equals(sceneName, "MainMenu", System.StringComparison.OrdinalIgnoreCase))
            {
                PlayTrack(MusicTrackKind.MainMenu, instant);
            }
            else
            {
                PlayTrack(MusicTrackKind.WorkshopBuild, instant);
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ApplyTrackForScene(scene.name, instant: false);
        }

        private void OnModeChanged(ModeChangedEvent evt)
        {
            if (evt.CurrentMode == WorkshopMode.Simulate)
            {
                PlayTrack(MusicTrackKind.DriveTest, instant: false);
            }
            else
            {
                PlayTrack(MusicTrackKind.WorkshopBuild, instant: false);
            }
        }

        private void LoadPreferences()
        {
            musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumePrefKey, defaultVolume));
            isMuted = PlayerPrefs.GetInt(MutedPrefKey, 0) != 0;
            ApplyCurrentVolumes();
        }

        private void ApplyCurrentVolumes()
        {
            float targetVol = EffectiveTargetVolume;
            if (isCrossfading)
            {
                if (!isMuted)
                {
                    fadeOutStartVolume = Mathf.Min(fadeOutStartVolume, targetVol);
                }

                float t = Mathf.Clamp01(fadeElapsed / Mathf.Max(0.05f, crossfadeDuration));
                if (ActiveSource != null) ActiveSource.volume = Mathf.Lerp(0f, targetVol, t);
                if (SecondarySource != null) SecondarySource.volume = isMuted ? 0f : Mathf.Lerp(fadeOutStartVolume, 0f, t);
            }
            else
            {
                if (ActiveSource != null) ActiveSource.volume = targetVol;
                if (SecondarySource != null) SecondarySource.volume = 0f;
            }
        }

        private void FillMissingClipsFrom(MusicManager other)
        {
            if (other == null) return;
            if (mainMenuClip == null) mainMenuClip = other.mainMenuClip;
            if (workshopBuildClip == null) workshopBuildClip = other.workshopBuildClip;
            if (driveTestClip == null) driveTestClip = other.driveTestClip;
        }

        private void EnsureAudioSources()
        {
            if (sourceA == null || sourceB == null)
            {
                AudioSource[] existing = GetComponents<AudioSource>();
                if (sourceA == null && existing.Length > 0) sourceA = existing[0];
                if (sourceB == null && existing.Length > 1) sourceB = existing[1];
            }

            if (sourceA == null)
            {
                sourceA = gameObject.AddComponent<AudioSource>();
            }

            if (sourceB == null)
            {
                sourceB = gameObject.AddComponent<AudioSource>();
            }

            ConfigureAudioSource(sourceA);
            ConfigureAudioSource(sourceB);
        }

        private static void ConfigureAudioSource(AudioSource src)
        {
            if (src == null) return;
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.priority = 128;
            src.ignoreListenerPause = true;
        }

        private void PublishSettingsChanged()
        {
            EventBus.Publish(new MusicSettingsChangedEvent(musicVolume, isMuted));
        }
    }
}

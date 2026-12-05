using System;
using UnityEngine;

namespace ITGI.Gameplay.World
{
    /// <summary>
    /// Layered countryside ambience (4 looping beds <= -22 dB with zone-aware crossfade)
    /// plus 4 randomized 3D one-shot emitters (<= -14 dB, every 12-30 s) positioned at key
    /// set pieces so the proving ground feels alive without ever drowning out the BGM.
    /// Null-safe: missing clips log a warning and skip cleanly.
    /// </summary>
    public class AmbientWorldAudio : MonoBehaviour
    {
        public const float MaxLoopVolume = 0.075f;     // <= -22 dB (~0.079)
        public const float MaxOneShotVolume = 0.175f;  // <= -14 dB (~0.199)

        [Serializable]
        public struct OneShotSlot
        {
            public string label;
            public AudioClip clip;
            public Vector3 worldPosition;
            public float minIntervalSeconds;
            public float maxIntervalSeconds;
            public float volume;
            public float minDistance;
            public float maxDistance;
        }

        [Header("Looping Ambience Beds (spatialBlend = 0.3, <= -22 dB)")]
        [SerializeField] private AudioClip birdsLoopClip;
        [SerializeField] private AudioClip windLoopClip;
        [SerializeField] private AudioClip townFarLoopClip;
        [SerializeField] private AudioClip workshopHumLoopClip;

        [SerializeField] private AudioSource birdsSource;
        [SerializeField] private AudioSource windSource;
        [SerializeField] private AudioSource townFarSource;
        [SerializeField] private AudioSource workshopHumSource;

        [Header("3D Randomized One-Shots (12-30 s, <= -14 dB)")]
        [SerializeField] private OneShotSlot[] oneShots = Array.Empty<OneShotSlot>();

        private AudioSource[] oneShotSources;
        private float[] nextOneShotTimers;
        private Transform listenerTarget;

        public AudioSource BirdsSource => birdsSource;
        public AudioSource WindSource => windSource;
        public AudioSource TownFarSource => townFarSource;
        public AudioSource WorkshopHumSource => workshopHumSource;
        public OneShotSlot[] OneShots => oneShots;

        public void ConfigureLoops(
            AudioClip birds, AudioSource birdsSrc,
            AudioClip wind, AudioSource windSrc,
            AudioClip townFar, AudioSource townFarSrc,
            AudioClip workshopHum, AudioSource workshopHumSrc)
        {
            birdsLoopClip = birds;
            birdsSource = birdsSrc;
            windLoopClip = wind;
            windSource = windSrc;
            townFarLoopClip = townFar;
            townFarSource = townFarSrc;
            workshopHumLoopClip = workshopHum;
            workshopHumSource = workshopHumSrc;

            ConfigureLoopSource(birdsSource, birdsLoopClip, 0.055f, "Amb_Birds");
            ConfigureLoopSource(windSource, windLoopClip, 0.045f, "Amb_Wind");
            ConfigureLoopSource(townFarSource, townFarLoopClip, 0.030f, "Amb_TownFar");
            ConfigureLoopSource(workshopHumSource, workshopHumLoopClip, 0.065f, "Amb_WorkshopHum");
        }

        public void ConfigureOneShots(OneShotSlot[] slots)
        {
            oneShots = slots ?? Array.Empty<OneShotSlot>();
        }

        private void Start()
        {
            StartLoopIfReady(birdsSource, birdsLoopClip, "Amb_Birds");
            StartLoopIfReady(windSource, windLoopClip, "Amb_Wind");
            StartLoopIfReady(townFarSource, townFarLoopClip, "Amb_TownFar");
            StartLoopIfReady(workshopHumSource, workshopHumLoopClip, "Amb_WorkshopHum");

            BuildRuntimeOneShotEmitters();
        }

        private void Update()
        {
            if (listenerTarget == null)
            {
                Camera main = Camera.main;
                if (main != null) listenerTarget = main.transform;
            }

            UpdateZoneLoopBlend(Time.deltaTime);
            UpdateOneShots(Time.deltaTime);
        }

        private void UpdateZoneLoopBlend(float dt)
        {
            Vector3 p = listenerTarget != null ? listenerTarget.position : Vector3.zero;

            // Near workshop bay (|x| <= 16, z <= 16): workshop hum up, birds/wind softer.
            float workshopDist = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(0f, -1f));
            float workshopWeight = Mathf.Clamp01(1f - (workshopDist - 8f) / 22f);

            // Near village / market / farms: town ambience gently swells.
            float villageDist = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(-78f, 128f));
            float townWeight = Mathf.Clamp01(1f - (villageDist - 25f) / 110f);

            float outdoors = 1f - workshopWeight * 0.65f;
            float lerp = 1f - Mathf.Exp(-2.2f * Mathf.Max(0.001f, dt));

            BlendLoop(birdsSource, Mathf.Min(MaxLoopVolume, 0.060f * outdoors), lerp);
            BlendLoop(windSource, Mathf.Min(MaxLoopVolume, 0.048f * outdoors), lerp);
            BlendLoop(townFarSource, Mathf.Min(MaxLoopVolume, (0.022f + 0.042f * townWeight) * outdoors), lerp);
            BlendLoop(workshopHumSource, Mathf.Min(MaxLoopVolume, 0.012f + 0.058f * workshopWeight), lerp);
        }

        private void UpdateOneShots(float dt)
        {
            if (oneShots == null || oneShotSources == null || nextOneShotTimers == null) return;

            for (int i = 0; i < oneShots.Length && i < oneShotSources.Length; i++)
            {
                if (oneShots[i].clip == null || oneShotSources[i] == null) continue;
                nextOneShotTimers[i] -= dt;
                if (nextOneShotTimers[i] <= 0f)
                {
                    AudioSource src = oneShotSources[i];
                    src.pitch = UnityEngine.Random.Range(0.94f, 1.07f);
                    src.PlayOneShot(oneShots[i].clip, Mathf.Clamp(oneShots[i].volume, 0.02f, MaxOneShotVolume));

                    float minT = Mathf.Max(12f, oneShots[i].minIntervalSeconds);
                    float maxT = Mathf.Max(minT + 1f, oneShots[i].maxIntervalSeconds);
                    nextOneShotTimers[i] = UnityEngine.Random.Range(minT, maxT);
                }
            }
        }

        private void BuildRuntimeOneShotEmitters()
        {
            if (oneShots == null || oneShots.Length == 0) return;

            oneShotSources = new AudioSource[oneShots.Length];
            nextOneShotTimers = new float[oneShots.Length];

            for (int i = 0; i < oneShots.Length; i++)
            {
                OneShotSlot slot = oneShots[i];
                if (slot.clip == null)
                {
                    Debug.LogWarning($"[ITGI AmbientAudio] Missing one-shot AudioClip for '{slot.label}' — waiting for Art asset.");
                    continue;
                }

                GameObject emitterObj = new GameObject($"AmbientOneShot_{slot.label}");
                emitterObj.transform.SetParent(transform, false);
                emitterObj.transform.position = slot.worldPosition;

                AudioSource src = emitterObj.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 1.0f;
                src.rolloffMode = AudioRolloffMode.Linear;
                src.minDistance = Mathf.Max(5f, slot.minDistance);
                src.maxDistance = Mathf.Max(src.minDistance + 10f, slot.maxDistance);
                src.volume = Mathf.Clamp(slot.volume, 0.02f, MaxOneShotVolume);
                oneShotSources[i] = src;

                float minT = Mathf.Max(12f, slot.minIntervalSeconds);
                float maxT = Mathf.Max(minT + 1f, slot.maxIntervalSeconds);
                nextOneShotTimers[i] = UnityEngine.Random.Range(4f + i * 2.5f, maxT * 0.65f);
            }
        }

        private static void ConfigureLoopSource(AudioSource src, AudioClip clip, float initialVolume, string label)
        {
            if (src == null) return;
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0.3f;
            src.minDistance = 20f;
            src.maxDistance = 300f;
            src.volume = Mathf.Clamp(initialVolume, 0f, MaxLoopVolume);
            if (clip == null)
            {
                Debug.LogWarning($"[ITGI AmbientAudio] Missing loop AudioClip '{label}' — skipped safely.");
            }
        }

        private static void StartLoopIfReady(AudioSource src, AudioClip clip, string label)
        {
            if (src == null) return;
            if (clip == null)
            {
                Debug.LogWarning($"[ITGI AmbientAudio] Loop clip '{label}' not assigned; leaving silent.");
                return;
            }
            src.clip = clip;
            if (!src.isPlaying) src.Play();
        }

        private static void BlendLoop(AudioSource src, float targetVolume, float t)
        {
            if (src == null || src.clip == null) return;
            src.volume = Mathf.Lerp(src.volume, targetVolume, t);
        }
    }
}

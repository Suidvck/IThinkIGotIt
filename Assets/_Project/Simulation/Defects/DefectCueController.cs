using UnityEngine;

namespace ITGI.Simulation.Defects
{
    /// <summary>
    /// Attached to traited contraption parts during Simulate Mode to emit observable smoke,
    /// sparks, physics wobble impulses, and audio feedback cues (Overheat, LooseBolt, Brittle, Misalignment, OverSpec).
    /// </summary>
    public class DefectCueController : MonoBehaviour
    {
        private ParticleSystem smokeParticles;
        private ParticleSystem sparkParticles;
        private AudioSource cueAudioSource;

        private AudioClip overheatHissClip;
        private AudioClip rattleLooseClip;
        private AudioClip sparkSnapClip;

        private float hissCooldown;
        private float rattleCooldown;
        private float sparkAudioCooldown;

        public bool IsSmokeActive { get; private set; }
        public int SmokeActivationCount { get; private set; }
        public int SparkBurstCount { get; private set; }
        public int RattleCueCount { get; private set; }
        public int AudioCueCount { get; private set; }

        public void Initialize(
            Material smokeMaterial,
            Material sparkMaterial,
            AudioClip hissClip,
            AudioClip rattleClip,
            AudioClip snapClip)
        {
            overheatHissClip = hissClip;
            rattleLooseClip = rattleClip;
            sparkSnapClip = snapClip;

            cueAudioSource = GetComponent<AudioSource>();
            if (cueAudioSource == null)
            {
                cueAudioSource = gameObject.AddComponent<AudioSource>();
                cueAudioSource.playOnAwake = false;
                cueAudioSource.spatialBlend = 0.75f;
                cueAudioSource.maxDistance = 30f;
            }

            smokeParticles = CreateSmokeSystem(smokeMaterial);
            sparkParticles = CreateSparkSystem(sparkMaterial);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (hissCooldown > 0f) hissCooldown -= dt;
            if (rattleCooldown > 0f) rattleCooldown -= dt;
            if (sparkAudioCooldown > 0f) sparkAudioCooldown -= dt;
        }

        public void SetSmokeIntensity(float normalizedIntensity)
        {
            float clamped = Mathf.Clamp01(normalizedIntensity);
            bool shouldEmit = clamped > 0.05f;

            if (shouldEmit && !IsSmokeActive)
            {
                SmokeActivationCount++;
            }

            IsSmokeActive = shouldEmit;

            if (smokeParticles != null)
            {
                ParticleSystem.EmissionModule emission = smokeParticles.emission;
                emission.rateOverTime = shouldEmit ? Mathf.Lerp(6f, 28f, clamped) : 0f;
                if (shouldEmit && !smokeParticles.isPlaying)
                {
                    smokeParticles.Play();
                }
                else if (!shouldEmit && smokeParticles.isPlaying)
                {
                    smokeParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }

            if (shouldEmit && hissCooldown <= 0f)
            {
                PlayCueClip(overheatHissClip, Mathf.Lerp(0.35f, 0.85f, clamped));
                hissCooldown = Mathf.Lerp(1.6f, 0.65f, clamped);
            }
        }

        public void EmitSparkBurst(int particleCount = 12, bool playSnapSound = true, Color? tint = null)
        {
            SparkBurstCount++;

            if (sparkParticles != null)
            {
                if (tint.HasValue)
                {
                    ParticleSystem.MainModule main = sparkParticles.main;
                    main.startColor = tint.Value;
                }

                sparkParticles.Emit(Mathf.Clamp(particleCount, 4, 30));
            }

            if (playSnapSound && sparkAudioCooldown <= 0f)
            {
                PlayCueClip(sparkSnapClip, 0.8f);
                sparkAudioCooldown = 0.3f;
            }
        }

        public void TriggerRattleCue(Rigidbody rb, float intensity)
        {
            float clamped = Mathf.Clamp01(intensity);
            RattleCueCount++;

            if (rb != null && !rb.isKinematic)
            {
                Vector3 torque = new Vector3(
                    Random.Range(-1f, 1f),
                    Random.Range(-1f, 1f),
                    Random.Range(-1f, 1f)).normalized * (rb.mass * Mathf.Lerp(1.2f, 5.5f, clamped));
                rb.AddTorque(torque, ForceMode.Impulse);
            }

            if (rattleCooldown <= 0f)
            {
                PlayCueClip(rattleLooseClip, Mathf.Lerp(0.3f, 0.8f, clamped));
                rattleCooldown = Mathf.Lerp(1.2f, 0.4f, clamped);
            }
        }

        public void StopAndCleanup()
        {
            IsSmokeActive = false;
            DestroyObjectSafe(smokeParticles != null ? smokeParticles.gameObject : null);
            DestroyObjectSafe(sparkParticles != null ? sparkParticles.gameObject : null);
            smokeParticles = null;
            sparkParticles = null;
        }

        private void OnDestroy()
        {
            StopAndCleanup();
        }

        private void PlayCueClip(AudioClip clip, float volume)
        {
            AudioCueCount++;
            if (cueAudioSource != null && clip != null)
            {
                cueAudioSource.PlayOneShot(clip, Mathf.Clamp01(volume));
            }
        }

        private ParticleSystem CreateSmokeSystem(Material mat)
        {
            GameObject go = new GameObject("VFX_DefectSmoke");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.up * 0.25f;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.65f);
            main.startColor = new Color(0.28f, 0.29f, 0.31f, 0.78f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 22f;
            shape.radius = 0.15f;

            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            if (psr != null && mat != null)
            {
                psr.sharedMaterial = mat;
            }

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        private ParticleSystem CreateSparkSystem(Material mat)
        {
            GameObject go = new GameObject("VFX_DefectSparks");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.zero;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 6.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            main.startColor = new Color(1.0f, 0.78f, 0.2f, 1f);
            main.gravityModifier = 0.85f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.18f;

            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            if (psr != null && mat != null)
            {
                psr.sharedMaterial = mat;
            }

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        private static void DestroyObjectSafe(GameObject target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(target);
            }
            else
            {
                DestroyImmediate(target);
            }
        }
    }
}

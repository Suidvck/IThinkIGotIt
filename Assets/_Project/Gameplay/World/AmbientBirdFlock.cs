using UnityEngine;

namespace ITGI.Gameplay.World
{
    /// <summary>
    /// Lightweight circling flock of stylized birds flying high over the countryside (y = 30..45 m).
    /// Zero UI/Canvas overhead and zero per-frame allocations.
    /// </summary>
    public class AmbientBirdFlock : MonoBehaviour
    {
        [SerializeField] private Vector3 orbitCenter = new Vector3(0f, 36f, 120f);
        [SerializeField] private float orbitRadius = 42f;
        [SerializeField] private float angularSpeedDegrees = 14f;
        [SerializeField] private float bobAmplitude = 1.6f;
        [SerializeField] private float flapFrequency = 4.2f;
        [SerializeField] private Transform[] birds;

        private float orbitAngleDeg;
        private Vector3[] birdLocalOffsets;

        public int BirdCount => birds != null ? birds.Length : 0;
        public float OrbitRadius => orbitRadius;

        public void Configure(
            Vector3 center,
            float radius,
            float speedDegPerSec,
            float bobAmp,
            Transform[] birdTransforms,
            float startAngleDeg = 0f)
        {
            orbitCenter = center;
            orbitRadius = Mathf.Max(8f, radius);
            angularSpeedDegrees = speedDegPerSec;
            bobAmplitude = bobAmp;
            birds = birdTransforms;
            orbitAngleDeg = startAngleDeg;
            CacheOffsets();
            UpdatePose(0f);
        }

        private void Awake()
        {
            CacheOffsets();
        }

        private void CacheOffsets()
        {
            if (birds == null) return;
            birdLocalOffsets = new Vector3[birds.Length];
            for (int i = 0; i < birds.Length; i++)
            {
                birdLocalOffsets[i] = birds[i] != null ? birds[i].localPosition : Vector3.zero;
            }
        }

        private void Update()
        {
            UpdatePose(Time.deltaTime);
        }

        private void UpdatePose(float dt)
        {
            orbitAngleDeg = Mathf.Repeat(orbitAngleDeg + angularSpeedDegrees * dt, 360f);
            float rad = orbitAngleDeg * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);

            Vector3 nextPos = new Vector3(
                orbitCenter.x + cos * orbitRadius,
                orbitCenter.y + Mathf.Sin(Time.time * 0.65f + orbitCenter.x * 0.05f) * bobAmplitude,
                orbitCenter.z + sin * orbitRadius);

            Vector3 tangent = new Vector3(-sin, 0f, cos);
            if (angularSpeedDegrees < 0f) tangent = -tangent;

            transform.position = nextPos;
            if (tangent.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(tangent.normalized, Vector3.up);
            }

            if (birds == null || birdLocalOffsets == null) return;
            float t = Time.time * flapFrequency;
            for (int i = 0; i < birds.Length && i < birdLocalOffsets.Length; i++)
            {
                Transform b = birds[i];
                if (b == null) continue;
                Vector3 baseOff = birdLocalOffsets[i];
                float phase = i * 1.13f;
                b.localPosition = new Vector3(baseOff.x, baseOff.y + Mathf.Sin(t + phase) * 0.14f, baseOff.z);
                b.localRotation = Quaternion.Euler(Mathf.Sin(t + phase) * 14f, 0f, Mathf.Cos(t * 0.5f + phase) * 8f);
            }
        }
    }
}

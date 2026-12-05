using UnityEngine;

namespace ITGI.Gameplay.World
{
    /// <summary>
    /// Gently drifts and slowly rotates cross-plane cloud billboards high above the countryside.
    /// Zero-allocation Update loop; pure decorative scenery.
    /// </summary>
    public class AmbientCloudDrifter : MonoBehaviour
    {
        [SerializeField] private Vector3 windVelocity = new Vector3(1.1f, 0f, 0.35f);
        [SerializeField] private float yawDegreesPerSecond = 0.8f;
        [SerializeField] private float wrapRadius = 320f;
        [SerializeField] private Vector3 centerOrigin = new Vector3(0f, 0f, 110f);

        private float phaseOffset;
        private float baseY;

        public Vector3 WindVelocity => windVelocity;
        public float YawDegreesPerSecond => yawDegreesPerSecond;

        public void Configure(Vector3 velocity, float yawSpeed, float radius, Vector3 origin, float phase)
        {
            windVelocity = velocity;
            yawDegreesPerSecond = yawSpeed;
            wrapRadius = Mathf.Max(80f, radius);
            centerOrigin = origin;
            phaseOffset = phase;
            baseY = transform.position.y;
        }

        private void Awake()
        {
            baseY = transform.position.y;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            Vector3 pos = transform.position + windVelocity * dt;
            pos.y = baseY + Mathf.Sin(Time.time * 0.25f + phaseOffset) * 0.65f;

            float dx = pos.x - centerOrigin.x;
            float dz = pos.z - centerOrigin.z;
            if (dx > wrapRadius) pos.x -= wrapRadius * 2f;
            else if (dx < -wrapRadius) pos.x += wrapRadius * 2f;

            if (dz > wrapRadius) pos.z -= wrapRadius * 2f;
            else if (dz < -wrapRadius) pos.z += wrapRadius * 2f;

            transform.position = pos;
            if (Mathf.Abs(yawDegreesPerSecond) > 0.001f)
            {
                transform.Rotate(Vector3.up, yawDegreesPerSecond * dt, Space.World);
            }
        }
    }
}

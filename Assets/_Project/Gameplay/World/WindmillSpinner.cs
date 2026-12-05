using UnityEngine;

namespace ITGI.Gameplay.World
{
    /// <summary>
    /// Slowly spins a windmill rotor (Storybook barn windmill scenery prop).
    /// Purely decorative: runs in Idle/Play mode without touching gameplay physics.
    /// </summary>
    public class WindmillSpinner : MonoBehaviour
    {
        [SerializeField] private Transform rotor;
        [SerializeField] private float degreesPerSecond = 42f;
        [SerializeField] private Vector3 spinAxis = Vector3.forward;

        public Transform Rotor => rotor;
        public float DegreesPerSecond => degreesPerSecond;
        public float CurrentAngle => angle;

        private float angle;

        public void Configure(Transform rotorTransform, float speed)
        {
            rotor = rotorTransform;
            degreesPerSecond = speed;
        }

        private void Update()
        {
            if (rotor == null)
            {
                return;
            }

            float delta = degreesPerSecond * Time.deltaTime;
            angle = Mathf.Repeat(angle + delta, 360f);
            rotor.Rotate(spinAxis.normalized, delta, Space.Self);
        }
    }
}

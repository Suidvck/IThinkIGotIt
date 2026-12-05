using ITGI.Core;
using UnityEngine;

namespace ITGI.Gameplay
{
    /// <summary>
    /// Spins one child transform (fan blade, washer drum, mower blade, ferris wheel, carousel, sugar
    /// rollers) while the contraption is being test-driven. Used by the Stage Density v3 non-vehicle
    /// parts (Cat_Care/Stage specs) so their moving bits are visible without new actuator plumbing.
    /// </summary>
    public class PartSpinner : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 localAxis = Vector3.up;
        [SerializeField] private float degreesPerSecond = 180f;
        [SerializeField] private bool spinOnlyWhileDriving = true;

        private WorkshopController workshopController;

        public void Configure(Transform spinTarget, Vector3 axis, float speedDegPerSecond, bool onlyWhileDriving = true)
        {
            target = spinTarget;
            localAxis = axis.sqrMagnitude > 0.0001f ? axis.normalized : Vector3.up;
            degreesPerSecond = speedDegPerSecond;
            spinOnlyWhileDriving = onlyWhileDriving;
        }

        public Transform Target => target;

        private void Awake()
        {
            if (target == null) target = transform;
            if (workshopController == null) workshopController = FindFirstObjectByType<WorkshopController>();
        }

        private void Update()
        {
            if (target == null)
            {
                return;
            }

            if (spinOnlyWhileDriving)
            {
                if (workshopController == null) workshopController = FindFirstObjectByType<WorkshopController>();
                if (workshopController == null || workshopController.CurrentMode != WorkshopMode.Simulate)
                {
                    return;
                }
            }

            target.Rotate(localAxis, degreesPerSecond * Time.deltaTime, Space.Self);
        }
    }
}

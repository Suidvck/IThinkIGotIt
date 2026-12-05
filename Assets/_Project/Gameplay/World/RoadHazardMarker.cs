using ITGI.Core;
using ITGI.Simulation;
using UnityEngine;

namespace ITGI.Gameplay.World
{
    public enum RoadHazardType
    {
        SpeedBump = 0,
        NarrowBridge = 1,
        SteepHill = 2,
        HairpinTurn = 3
    }

    /// <summary>
    /// Marks town road hazards (Speed Bumps, Narrow Bridge, Steep Hill, Hairpin Turn) and notifies
    /// the player with a concise warning when a contraption enters the hazard approach.
    /// </summary>
    public class RoadHazardMarker : MonoBehaviour
    {
        [SerializeField] private RoadHazardType hazardType = RoadHazardType.SpeedBump;
        [SerializeField] private string warningText = "CAUTION: Speed Bumps Ahead";

        private float lastNotifyTime = -99f;

        public RoadHazardType HazardType => hazardType;
        public string WarningText => warningText;

        public void Configure(RoadHazardType type, string warning)
        {
            hazardType = type;
            warningText = warning;
            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == null || Time.unscaledTime - lastNotifyTime < 8f)
            {
                return;
            }

            if (other.GetComponentInParent<ContraptionPart>() != null)
            {
                lastNotifyTime = Time.unscaledTime;
                EventBus.Publish(new WorkshopNotificationEvent(warningText, isWarning: true));
            }
        }
    }
}

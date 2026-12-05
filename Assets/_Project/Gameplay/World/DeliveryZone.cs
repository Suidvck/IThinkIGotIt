using ITGI.Core;
using ITGI.Gameplay.Contracts;
using ITGI.Simulation;
using UnityEngine;

namespace ITGI.Gameplay.World
{
    /// <summary>
    /// Town Delivery Drop-off Zone (and Crane Lift Pad). Samples height & stability of contraptions
    /// inside its ZoneTrigger and reports progress to ContractManager during Simulate Mode.
    /// </summary>
    [RequireComponent(typeof(ZoneTrigger))]
    public class DeliveryZone : MonoBehaviour
    {
        [SerializeField] private ZoneTrigger zoneTrigger;
        [SerializeField] private ContractManager contractManager;
        [SerializeField] private float floorReferenceY;
        [SerializeField] private float maxStableSpeed = 2.5f;
        [SerializeField] private GameObject activeBeaconVisual;

        public ZoneTrigger Trigger => zoneTrigger != null ? zoneTrigger : (zoneTrigger = GetComponent<ZoneTrigger>());
        public string ZoneId => Trigger != null ? Trigger.ZoneId : string.Empty;
        public string DisplayName => Trigger != null ? Trigger.DisplayName : gameObject.name;

        private void Awake()
        {
            if (zoneTrigger == null) zoneTrigger = GetComponent<ZoneTrigger>();
            if (contractManager == null) contractManager = FindFirstObjectByType<ContractManager>();
            floorReferenceY = transform.position.y;
        }

        public void Configure(
            string id,
            string label,
            ContractManager manager,
            float floorY,
            GameObject beacon = null)
        {
            zoneTrigger = GetComponent<ZoneTrigger>();
            zoneTrigger.Configure(id, label, ZoneKind.Delivery);
            contractManager = manager;
            floorReferenceY = floorY;
            activeBeaconVisual = beacon;
        }

        private void FixedUpdate()
        {
            if (zoneTrigger == null)
            {
                return;
            }

            if (contractManager == null)
            {
                contractManager = FindFirstObjectByType<ContractManager>();
                if (contractManager == null) return;
            }

            if (activeBeaconVisual != null)
            {
                bool isTarget = contractManager.HasActiveContract &&
                                contractManager.ActiveContract.DeliveryZoneId == zoneTrigger.ZoneId;
                if (activeBeaconVisual.activeSelf != isTarget)
                {
                    activeBeaconVisual.SetActive(isTarget);
                }
            }

            zoneTrigger.PruneDestroyedParts();
            if (!zoneTrigger.IsContraptionInside || !contractManager.HasActiveContract)
            {
                return;
            }

            float maxHeightAboveFloor = 0f;
            float maxSpeed = 0f;
            foreach (ContraptionPart part in zoneTrigger.PartsInside)
            {
                if (part == null) continue;
                float h = part.transform.position.y - floorReferenceY;
                if (h > maxHeightAboveFloor) maxHeightAboveFloor = h;

                Rigidbody rb = part.Rigidbody;
                if (rb != null)
                {
#if UNITY_6000_0_OR_NEWER
                    float spd = rb.linearVelocity.magnitude;
#else
                    float spd = rb.velocity.magnitude;
#endif
                    if (spd > maxSpeed) maxSpeed = spd;
                }
            }

            bool isStable = maxSpeed <= maxStableSpeed;
            contractManager.NotifyContraptionInDeliveryZone(
                zoneTrigger.ZoneId,
                maxHeightAboveFloor,
                Time.fixedDeltaTime,
                isStable);
        }
    }
}

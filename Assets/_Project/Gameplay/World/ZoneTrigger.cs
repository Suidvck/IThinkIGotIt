using System.Collections.Generic;
using ITGI.Core;
using ITGI.Simulation;
using UnityEngine;

namespace ITGI.Gameplay.World
{
    public enum ZoneKind
    {
        Delivery = 0,
        HardwareStore = 1,
        BlackMarket = 2,
        Hazard = 3,
        Workshop = 4
    }

    /// <summary>
    /// Trigger volume tracking ContraptionPart and Player presence inside town landmarks and delivery zones.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ZoneTrigger : MonoBehaviour
    {
        [SerializeField] private string zoneId = "Zone_DockA";
        [SerializeField] private string displayName = "Dock A";
        [SerializeField] private ZoneKind zoneKind = ZoneKind.Delivery;

        private readonly HashSet<ContraptionPart> partsInside = new HashSet<ContraptionPart>();
        private bool isPlayerInside;

        public string ZoneId => zoneId;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? zoneId : displayName;
        public ZoneKind Kind => zoneKind;
        public bool IsPlayerInside => isPlayerInside;
        public bool IsContraptionInside => partsInside.Count > 0;
        public int ContraptionPartCount => partsInside.Count;
        public IReadOnlyCollection<ContraptionPart> PartsInside => partsInside;

        public void Configure(string id, string label, ZoneKind kind)
        {
            zoneId = id;
            displayName = label;
            zoneKind = kind;
            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void Awake()
        {
            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == null)
            {
                return;
            }

            if (other.gameObject.layer == GameLayers.Player)
            {
                isPlayerInside = true;
                if (zoneKind == ZoneKind.HardwareStore)
                {
                    EventBus.Publish(new WorkshopNotificationEvent("Hardware Store nearby — Press K to shop"));
                }
                else if (zoneKind == ZoneKind.BlackMarket)
                {
                    EventBus.Publish(new WorkshopNotificationEvent("Black Market Alley — Press K for 40-60% OFF shady deals"));
                }
                return;
            }

            ContraptionPart part = other.GetComponentInParent<ContraptionPart>();
            if (part != null)
            {
                bool wasEmpty = partsInside.Count == 0;
                partsInside.Add(part);
                if (wasEmpty && zoneKind == ZoneKind.Delivery)
                {
                    EventBus.Publish(new DeliveryZoneEnteredEvent(zoneId, DisplayName));
                    EventBus.Publish(new WorkshopNotificationEvent($"Entered {DisplayName} — Hold steady to deliver!"));
                }
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other == null)
            {
                return;
            }

            if (other.gameObject.layer == GameLayers.Player)
            {
                isPlayerInside = false;
                return;
            }

            ContraptionPart part = other.GetComponentInParent<ContraptionPart>();
            if (part != null)
            {
                partsInside.Remove(part);
            }
        }

        public void PruneDestroyedParts()
        {
            partsInside.RemoveWhere(p => p == null);
        }
    }
}

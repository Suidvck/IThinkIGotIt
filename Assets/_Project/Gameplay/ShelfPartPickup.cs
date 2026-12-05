using ITGI.Core;
using ITGI.Data;
using UnityEngine;

namespace ITGI.Gameplay
{
    /// <summary>
    /// Physical 3D shelf bay on PartShelfRacks (A Dusty Trip / Dead Rails style).
    /// Hosts a real 3D physical LoosePhysicsPart sitting directly on the shelf deck.
    /// When the player grabs and drags that part > 0.6m away from this bay, the bay
    /// automatically restocks a fresh physical part if inventory stock remains, or stays
    /// visibly empty until more parts are ordered from the Workshop Computer.
    /// </summary>
    public class ShelfPartPickup : MonoBehaviour, IWorkshopInteractable
    {
        public const float RestockPullDistance = 0.6f;

        [SerializeField] private PartDataSO partData;
        [SerializeField] private string partId;
        [SerializeField] private AudioClip pickupSfx;
        [SerializeField] private Transform restAnchor;
        [SerializeField] private Vector3 shelfFitScale = Vector3.one;
        [SerializeField] private LoosePhysicsPart currentShelfPart;
        [SerializeField] private BoxCollider emptyBayCollider;

        private WorkshopController workshopController;
        private LoosePhysicsPart pendingPullAwayPart;
        private bool isQuittingOrDestroying;

        public PartDataSO PartData => partData;
        public string PartId => !string.IsNullOrEmpty(partId) ? partId : (partData != null ? partData.PartId : string.Empty);
        public AudioClip PickupSfx => pickupSfx;
        public LoosePhysicsPart CurrentShelfPart => currentShelfPart;
        public bool HasPartOnShelf => currentShelfPart != null && currentShelfPart.IsRestingOnShelf;
        public Vector3 RestWorldPosition => restAnchor != null ? restAnchor.position : transform.position;
        public Quaternion RestWorldRotation => restAnchor != null ? restAnchor.rotation : transform.rotation;
        public Transform Transform => transform;

        private void Awake()
        {
            if (emptyBayCollider == null)
            {
                emptyBayCollider = GetComponent<BoxCollider>();
            }
            if (restAnchor == null)
            {
                restAnchor = transform;
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<InventoryChangedEvent>(OnInventoryChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<InventoryChangedEvent>(OnInventoryChanged);
        }

        private void OnDestroy()
        {
            isQuittingOrDestroying = true;
        }

        private void OnApplicationQuit()
        {
            isQuittingOrDestroying = true;
        }

        private void Start()
        {
            workshopController = FindFirstObjectByType<WorkshopController>();
            if (currentShelfPart != null)
            {
                currentShelfPart.BindHomeShelfSlot(this, shelfFitScale);
            }

            SyncShelfPresenceWithInventory();
        }

        public void Configure(
            PartDataSO data,
            AudioClip sfx,
            Transform anchor,
            Vector3 fitScale,
            LoosePhysicsPart initialPhysicalPart,
            BoxCollider emptyBayCol)
        {
            partData = data;
            partId = data != null ? data.PartId : string.Empty;
            pickupSfx = sfx;
            restAnchor = anchor != null ? anchor : transform;
            shelfFitScale = fitScale;
            currentShelfPart = initialPhysicalPart;
            emptyBayCollider = emptyBayCol;
            UpdateEmptyBayColliderState();
        }

        public void OnShelfPartGrabbed(LoosePhysicsPart grabbedPart)
        {
            if (currentShelfPart == grabbedPart)
            {
                currentShelfPart = null;
            }

            pendingPullAwayPart = grabbedPart;
            UpdateEmptyBayColliderState();
        }

        public void RevertShelfPartGrab(LoosePhysicsPart part)
        {
            if (pendingPullAwayPart == part)
            {
                pendingPullAwayPart = null;
            }

            if (currentShelfPart == null && part != null)
            {
                currentShelfPart = part;
                part.BindHomeShelfSlot(this, shelfFitScale);
            }

            UpdateEmptyBayColliderState();
        }

        public void NotifyPartPulledAway(LoosePhysicsPart part)
        {
            if (pendingPullAwayPart == part)
            {
                pendingPullAwayPart = null;
            }

            if (currentShelfPart == part)
            {
                currentShelfPart = null;
            }

            TryRestockShelfPart(playPopIn: true);
        }

        public void NotifyPartDetachedOrDestroyed(LoosePhysicsPart part)
        {
            if (pendingPullAwayPart == part)
            {
                pendingPullAwayPart = null;
            }

            if (currentShelfPart == part)
            {
                currentShelfPart = null;
            }

            if (Application.isPlaying && !isQuittingOrDestroying && isActiveAndEnabled && gameObject.scene.isLoaded)
            {
                TryRestockShelfPart(playPopIn: true);
            }
        }

        public bool TryRestockShelfPart(bool playPopIn = true)
        {
            if (!Application.isPlaying || isQuittingOrDestroying || !isActiveAndEnabled || !gameObject.scene.isLoaded || partData == null)
            {
                UpdateEmptyBayColliderState();
                return false;
            }

            if (currentShelfPart != null && currentShelfPart.IsRestingOnShelf)
            {
                UpdateEmptyBayColliderState();
                return true;
            }

            if (pendingPullAwayPart != null)
            {
                UpdateEmptyBayColliderState();
                return false;
            }

            if (!HasAvailableStock())
            {
                UpdateEmptyBayColliderState();
                return false;
            }

            currentShelfPart = LoosePhysicsPart.CreateOnShelf(
                partData,
                this,
                RestWorldPosition,
                RestWorldRotation,
                shelfFitScale,
                transform,
                playPopIn);

            UpdateEmptyBayColliderState();
            return currentShelfPart != null;
        }

        public bool CanInteract(WorkshopController controller)
        {
            return controller != null &&
                   partData != null &&
                   controller.CurrentMode == WorkshopMode.Build &&
                   !controller.IsAnyModalOpen &&
                   !controller.IsCarryingPhysicsPart;
        }

        public string GetInteractPrompt(WorkshopController controller)
        {
            if (partData == null)
            {
                return string.Empty;
            }

            if (controller != null && controller.UsesInventoryStock)
            {
                int stock = controller.GetAvailablePartCount(PartId);
                if (stock <= 0)
                {
                    return $"{partData.DisplayName} — ของหมด (สั่งซื้อที่คอมพิวเตอร์)";
                }

                return $"[คลิกซ้ายค้าง] ลาก {partData.DisplayName} ออกจากชั้น (เหลือ {stock})";
            }

            return $"[คลิกซ้ายค้าง] ลาก {partData.DisplayName} ออกจากชั้น";
        }

        public bool IsWarningPrompt(WorkshopController controller)
        {
            if (partData == null || controller == null || !controller.UsesInventoryStock)
            {
                return false;
            }

            return controller.GetAvailablePartCount(PartId) <= 0;
        }

        public void Interact(WorkshopController controller)
        {
            if (!CanInteract(controller))
            {
                return;
            }

            if (currentShelfPart != null && currentShelfPart.IsRestingOnShelf)
            {
                controller.PickUpLoosePart(currentShelfPart);
                return;
            }

            if (!HasAvailableStock())
            {
                EventBus.Publish(new WorkshopNotificationEvent(
                    $"อะไหล่หมด: {partData.DisplayName} — สั่งซื้อเพิ่มได้ที่คอมพิวเตอร์โรงรถ",
                    isWarning: true));
            }
        }

        private void OnInventoryChanged(InventoryChangedEvent evt)
        {
            SyncShelfPresenceWithInventory();
        }

        private void SyncShelfPresenceWithInventory()
        {
            if (!Application.isPlaying || partData == null)
            {
                UpdateEmptyBayColliderState();
                return;
            }

            if (workshopController == null)
            {
                workshopController = FindFirstObjectByType<WorkshopController>();
            }

            bool hasStock = HasAvailableStock();
            if (!hasStock)
            {
                if (currentShelfPart != null && currentShelfPart.IsRestingOnShelf)
                {
                    LoosePhysicsPart toRemove = currentShelfPart;
                    currentShelfPart = null;
                    Destroy(toRemove.gameObject);
                }
            }
            else if (currentShelfPart == null && pendingPullAwayPart == null)
            {
                TryRestockShelfPart(playPopIn: true);
            }

            UpdateEmptyBayColliderState();
        }

        private bool HasAvailableStock()
        {
            if (workshopController == null)
            {
                workshopController = FindFirstObjectByType<WorkshopController>();
            }

            if (workshopController == null || !workshopController.UsesInventoryStock)
            {
                return true;
            }

            return workshopController.GetAvailablePartCount(PartId) > 0;
        }

        private void UpdateEmptyBayColliderState()
        {
            if (emptyBayCollider != null)
            {
                // Keep bay collider disabled while a physical part sits on the shelf so raycasts hit the real 3D part directly.
                emptyBayCollider.enabled = currentShelfPart == null;
            }
        }
    }
}

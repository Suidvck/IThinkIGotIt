using System.Collections.Generic;
using ITGI.Core;
using ITGI.Data;
using ITGI.Simulation;
using ITGI.Simulation.Actuators;
using UnityEngine;

namespace ITGI.Gameplay
{
    /// <summary>
    /// Real 3D physical vehicle part sitting directly on a Workshop shelf rack OR existing loosely
    /// on the floor / vehicle. Uses the part's real Blender FBX mesh, BoxCollider, and Rigidbody.
    /// Players hold Left-Click (or toggle [E]) to grab and physically drag it right off the shelf
    /// or floor (A Dusty Trip / Dead Rails style), release to drop with real gravity, and weld
    /// free-form with [Z]. Pulling a shelf part > 0.6m away auto-restocks the shelf bay if stock remains.
    /// </summary>
    public class LoosePhysicsPart : MonoBehaviour, IWorkshopInteractable
    {
        [SerializeField] private PartDataSO partData;
        [SerializeField] private string reservedInstanceId;
        [SerializeField] private string hiddenTraitId;
        [SerializeField] private ShelfPartPickup homeShelfSlot;
        [SerializeField] private Vector3 shelfDisplayScale = Vector3.one;
        [SerializeField] private bool isRestingOnShelf;
        [SerializeField] private Rigidbody body;
        [SerializeField] private BoxCollider mainCollider;
        [SerializeField] private Vector3 localHalfExtents = Vector3.one * 0.25f;
        [SerializeField] private Vector3 localBoundsCenter = Vector3.zero;

        private readonly List<Collider> ignoredPlayerColliders = new List<Collider>();
        private bool isCarried;
        private bool hasNotifiedShelfPullAway;
        private bool animatingScaleToReal;
        private float popInTimer;
        private Vector3 restWorldAnchorPos;

        public PartDataSO PartData => partData;
        public string PartId => partData != null ? partData.PartId : string.Empty;
        public string ReservedInstanceId => reservedInstanceId;
        public string HiddenTraitId => hiddenTraitId;
        public ShelfPartPickup HomeShelfSlot => homeShelfSlot;
        public bool IsRestingOnShelf => isRestingOnShelf;
        public bool HasTriggeredShelfRestock => hasNotifiedShelfPullAway;
        public Rigidbody Body => body;
        public BoxCollider MainCollider => mainCollider;
        public Vector3 LocalHalfExtents => Vector3.Scale(localHalfExtents, transform.localScale);
        public Vector3 UnscaledLocalHalfExtents => localHalfExtents;
        public Vector3 LocalBoundsCenter => localBoundsCenter;
        public bool IsCarried => isCarried;
        public Transform Transform => transform;

        private void Awake()
        {
            EnsurePhysicsReferences();
            if (isRestingOnShelf && homeShelfSlot != null)
            {
                restWorldAnchorPos = homeShelfSlot.RestWorldPosition;
            }
            else
            {
                restWorldAnchorPos = transform.position;
            }
        }

        private void Update()
        {
            if (isRestingOnShelf)
            {
                if (popInTimer > 0f)
                {
                    popInTimer = Mathf.Max(0f, popInTimer - Time.deltaTime * 5.5f);
                    float s = 1f - popInTimer * 0.35f;
                    transform.localScale = shelfDisplayScale * s;
                }
                return;
            }

            if (animatingScaleToReal)
            {
                float t = 1f - Mathf.Exp(-14f * Time.deltaTime);
                transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one, t);
                if ((transform.localScale - Vector3.one).sqrMagnitude < 0.0001f)
                {
                    transform.localScale = Vector3.one;
                    animatingScaleToReal = false;
                }
            }

            CheckShelfPullAwayRestock();
        }

        private void OnDestroy()
        {
            RestorePlayerCollisions();
            if (!hasNotifiedShelfPullAway && homeShelfSlot != null)
            {
                hasNotifiedShelfPullAway = true;
                homeShelfSlot.NotifyPartDetachedOrDestroyed(this);
            }
        }

        public static LoosePhysicsPart CreateOnShelf(
            PartDataSO data,
            ShelfPartPickup slot,
            Vector3 worldPos,
            Quaternion worldRot,
            Vector3 displayScale,
            Transform parent,
            bool playPopIn = false)
        {
            if (data == null)
            {
                return null;
            }

            GameObject obj = InstantiatePartVisualObject(data, worldPos, worldRot, parent);
            obj.name = $"ShelfPhysicalPart_{data.PartId}";
            obj.transform.localScale = displayScale;
            StripWeldedRuntimeComponents(obj);

            EnsurePhysicsComponentsOnObject(obj, data, isOnShelf: true, out Rigidbody rb, out BoxCollider col);
            GameLayers.SetLayerRecursively(obj, 0);

            LoosePhysicsPart loose = obj.AddComponent<LoosePhysicsPart>();
            loose.InitializeOnShelf(data, slot, displayScale, rb, col, playPopIn);
            return loose;
        }

        public static LoosePhysicsPart CreateFromPartData(
            PartDataSO data,
            string instanceId,
            string traitId,
            Vector3 worldPos,
            Quaternion worldRot,
            Transform parent = null)
        {
            if (data == null)
            {
                return null;
            }

            GameObject obj = InstantiatePartVisualObject(data, worldPos, worldRot, parent);
            obj.name = $"LoosePart_{data.PartId}_{instanceId}";
            obj.transform.localScale = Vector3.one;
            StripWeldedRuntimeComponents(obj);

            EnsurePhysicsComponentsOnObject(obj, data, isOnShelf: false, out Rigidbody rb, out BoxCollider col);
            GameLayers.SetLayerRecursively(obj, 0);

            LoosePhysicsPart loose = obj.AddComponent<LoosePhysicsPart>();
            loose.InitializeLoose(data, instanceId, traitId, rb, col);
            return loose;
        }

        public void BindHomeShelfSlot(ShelfPartPickup slot, Vector3 displayScale)
        {
            homeShelfSlot = slot;
            shelfDisplayScale = displayScale;
            isRestingOnShelf = true;
            hasNotifiedShelfPullAway = false;
            restWorldAnchorPos = slot != null ? slot.RestWorldPosition : transform.position;
            EnsurePhysicsReferences();
            if (body != null)
            {
                body.isKinematic = true;
                body.useGravity = false;
            }
            if (mainCollider != null)
            {
                mainCollider.enabled = true;
                mainCollider.isTrigger = false;
            }
        }

        public void DetachFromShelfOnGrab(string instanceId, string traitId, Transform looseRoot)
        {
            reservedInstanceId = instanceId;
            hiddenTraitId = traitId;
            restWorldAnchorPos = homeShelfSlot != null ? homeShelfSlot.RestWorldPosition : transform.position;
            isRestingOnShelf = false;
            hasNotifiedShelfPullAway = false;
            popInTimer = 0f;
            animatingScaleToReal = (transform.localScale - Vector3.one).sqrMagnitude > 0.0004f;

            if (looseRoot != null)
            {
                transform.SetParent(looseRoot, worldPositionStays: true);
            }
            else
            {
                transform.SetParent(null, worldPositionStays: true);
            }

            name = $"LoosePart_{PartId}_{instanceId}";
        }

        public void SnapToRealScaleImmediate()
        {
            transform.localScale = Vector3.one;
            animatingScaleToReal = false;
        }

        public bool CheckShelfPullAwayRestock()
        {
            if (isRestingOnShelf || hasNotifiedShelfPullAway || homeShelfSlot == null)
            {
                return false;
            }

            float dist = Vector3.Distance(transform.position, restWorldAnchorPos);
            if (dist > ShelfPartPickup.RestockPullDistance)
            {
                hasNotifiedShelfPullAway = true;
                homeShelfSlot.NotifyPartPulledAway(this);
                return true;
            }

            return false;
        }

        public void ForceNotifyShelfCleared()
        {
            if (!hasNotifiedShelfPullAway && homeShelfSlot != null)
            {
                hasNotifiedShelfPullAway = true;
                homeShelfSlot.NotifyPartDetachedOrDestroyed(this);
            }
        }

        public void SetCarriedState(bool carried, Vector3 dropVelocity = default, Collider[] playerColliders = null)
        {
            EnsurePhysicsReferences();
            isCarried = carried;
            GameLayers.SetLayerRecursively(gameObject, 0);

            if (carried)
            {
                if (mainCollider != null)
                {
                    mainCollider.enabled = true;
                    mainCollider.isTrigger = false;
                }

                IgnorePlayerCollisions(playerColliders);

                if (body != null)
                {
                    body.interpolation = RigidbodyInterpolation.Interpolate;
                    body.isKinematic = false;
                    body.useGravity = false;
                    body.linearDamping = 4.5f;
                    body.angularDamping = 6.5f;
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                    body.WakeUp();
                }
            }
            else
            {
                SnapToRealScaleImmediate();

                if (mainCollider != null)
                {
                    mainCollider.enabled = true;
                    mainCollider.isTrigger = false;
                }

                RestorePlayerCollisions();

                if (body != null)
                {
                    body.interpolation = RigidbodyInterpolation.Interpolate;
                    body.isKinematic = false;
                    body.useGravity = true;
                    body.linearDamping = 0.55f;
                    body.angularDamping = 1.10f;
                    body.linearVelocity = Vector3.ClampMagnitude(dropVelocity, 4.5f);
                    body.angularVelocity = Vector3.ClampMagnitude(body.angularVelocity, 6.0f);
                    body.WakeUp();
                }
            }
        }

        public bool CanInteract(WorkshopController controller)
        {
            return controller != null &&
                   partData != null &&
                   !isCarried &&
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

            if (isRestingOnShelf)
            {
                if (controller != null && controller.UsesInventoryStock)
                {
                    int stock = controller.GetAvailablePartCount(PartId);
                    return stock > 0
                        ? $"[คลิกซ้ายค้าง] ลาก {partData.DisplayName} ออกจากชั้น (เหลือ {stock})"
                        : $"{partData.DisplayName} — ของหมด (สั่งซื้อที่คอมพิวเตอร์)";
                }

                return $"[คลิกซ้ายค้าง] ลาก {partData.DisplayName} ออกจากชั้น";
            }

            return $"[คลิกซ้ายค้าง] ลาก {partData.DisplayName}";
        }

        public bool IsWarningPrompt(WorkshopController controller)
        {
            if (!isRestingOnShelf || partData == null || controller == null || !controller.UsesInventoryStock)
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

            controller.PickUpLoosePart(this);
        }

        private void InitializeOnShelf(
            PartDataSO data,
            ShelfPartPickup slot,
            Vector3 displayScale,
            Rigidbody rb,
            BoxCollider col,
            bool playPopIn)
        {
            partData = data;
            reservedInstanceId = string.Empty;
            hiddenTraitId = string.Empty;
            homeShelfSlot = slot;
            shelfDisplayScale = displayScale;
            isRestingOnShelf = true;
            hasNotifiedShelfPullAway = false;
            restWorldAnchorPos = slot != null ? slot.RestWorldPosition : transform.position;
            body = rb;
            mainCollider = col;
            localHalfExtents = col != null ? col.size * 0.5f : (data != null ? data.DefaultSize * 0.5f : Vector3.one * 0.25f);
            localBoundsCenter = col != null ? col.center : Vector3.zero;
            popInTimer = playPopIn ? 1f : 0f;
            if (playPopIn)
            {
                transform.localScale = displayScale * 0.65f;
            }
        }

        private void InitializeLoose(
            PartDataSO data,
            string instanceId,
            string traitId,
            Rigidbody rb,
            BoxCollider col)
        {
            partData = data;
            reservedInstanceId = instanceId;
            hiddenTraitId = traitId;
            homeShelfSlot = null;
            shelfDisplayScale = Vector3.one;
            isRestingOnShelf = false;
            hasNotifiedShelfPullAway = true;
            restWorldAnchorPos = transform.position;
            body = rb;
            mainCollider = col;
            localHalfExtents = col != null ? col.size * 0.5f : (data != null ? data.DefaultSize * 0.5f : Vector3.one * 0.25f);
            localBoundsCenter = col != null ? col.center : Vector3.zero;
        }

        private void EnsurePhysicsReferences()
        {
            if (body == null) body = GetComponent<Rigidbody>();
            if (mainCollider == null) mainCollider = GetComponent<BoxCollider>();
            if (mainCollider != null)
            {
                localHalfExtents = mainCollider.size * 0.5f;
                localBoundsCenter = mainCollider.center;
            }
        }

        private void IgnorePlayerCollisions(Collider[] playerColliders)
        {
            RestorePlayerCollisions();
            if (mainCollider == null || playerColliders == null)
            {
                return;
            }

            for (int i = 0; i < playerColliders.Length; i++)
            {
                Collider pc = playerColliders[i];
                if (pc != null && pc != mainCollider)
                {
                    Physics.IgnoreCollision(mainCollider, pc, true);
                    ignoredPlayerColliders.Add(pc);
                }
            }
        }

        private void RestorePlayerCollisions()
        {
            if (mainCollider != null)
            {
                for (int i = 0; i < ignoredPlayerColliders.Count; i++)
                {
                    Collider pc = ignoredPlayerColliders[i];
                    if (pc != null)
                    {
                        Physics.IgnoreCollision(mainCollider, pc, false);
                    }
                }
            }
            ignoredPlayerColliders.Clear();
        }

        private static GameObject InstantiatePartVisualObject(PartDataSO data, Vector3 worldPos, Quaternion worldRot, Transform parent)
        {
            if (data.Prefab != null)
            {
                return Instantiate(data.Prefab, worldPos, worldRot, parent);
            }

            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.transform.SetParent(parent, true);
            obj.transform.SetPositionAndRotation(worldPos, worldRot);
            obj.transform.localScale = data.DefaultSize;
            return obj;
        }

        private static void EnsurePhysicsComponentsOnObject(
            GameObject obj,
            PartDataSO data,
            bool isOnShelf,
            out Rigidbody rb,
            out BoxCollider col)
        {
            col = obj.GetComponent<BoxCollider>();
            if (col == null)
            {
                col = obj.AddComponent<BoxCollider>();
                col.size = data.DefaultSize;
            }
            col.enabled = true;
            col.isTrigger = false;

            rb = obj.GetComponent<Rigidbody>();
            if (rb == null)
            {
                rb = obj.AddComponent<Rigidbody>();
            }
            rb.mass = Mathf.Clamp(data.BaseMass, 2f, 40f);
            rb.linearDamping = 0.55f;
            rb.angularDamping = 1.10f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.isKinematic = isOnShelf;
            rb.useGravity = !isOnShelf;
        }

        private static void StripWeldedRuntimeComponents(GameObject target)
        {
            foreach (ActuatorBase act in target.GetComponentsInChildren<ActuatorBase>(true)) DestroyImmediateSafe(act);
            foreach (SeatController seat in target.GetComponentsInChildren<SeatController>(true)) DestroyImmediateSafe(seat);
            foreach (ControlSwitchController sw in target.GetComponentsInChildren<ControlSwitchController>(true)) DestroyImmediateSafe(sw);
            foreach (ContraptionPart cp in target.GetComponentsInChildren<ContraptionPart>(true)) DestroyImmediateSafe(cp);
            foreach (WheelCollider wc in target.GetComponentsInChildren<WheelCollider>(true)) DestroyImmediateSafe(wc);
            foreach (AudioSource src in target.GetComponentsInChildren<AudioSource>(true)) DestroyImmediateSafe(src);
            foreach (Light light in target.GetComponentsInChildren<Light>(true)) DestroyImmediateSafe(light);
            foreach (LineRenderer lr in target.GetComponentsInChildren<LineRenderer>(true)) DestroyImmediateSafe(lr);
        }

        private static void DestroyImmediateSafe(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying)
            {
                Destroy(obj);
            }
            else
            {
                DestroyImmediate(obj);
            }
        }
    }
}

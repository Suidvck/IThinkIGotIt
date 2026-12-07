using System.Collections.Generic;
using ITGI.BuildSystem;
using ITGI.Core;
using ITGI.Data;
using ITGI.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ITGI.Gameplay
{
    public enum GrabInputMode
    {
        None = 0,
        HoldLeftMouse = 1,
        ToggleE = 2
    }

    /// <summary>
    /// 100% A Dusty Trip / Dead Rails tactile 3D Physics Hand Drag & Free-Form Weld/Unweld controller.
    /// Players hold Left-Click (or toggle [E]) directly on real 3D physical parts sitting on shelves
    /// or lying on the floor, drag them via Physics Spring / Velocity Follow with a Dead Rails grab
    /// ring + tether beam, adjust distance (Scroll), free-rotate (R/Q/T or Hold RMB + Mouse),
    /// release LMB to drop with real gravity, weld free-form at the exact dragged pose ([Z]),
    /// and unweld welded parts back into dynamic loose objects ([X]).
    /// </summary>
    public class PhysicsPartCarrier : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private WorkshopController workshopController;
        [SerializeField] private BuildManager buildManager;
        [SerializeField] private Camera carryCamera;
        [SerializeField] private Transform loosePartsRoot;

        [Header("Audio & VFX")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip pickupSfx;
        [SerializeField] private AudioClip weldSfx;
        [SerializeField] private AudioClip unweldSfx;
        [SerializeField] private AudioClip dropSfx;
        [SerializeField] private AudioClip stickerSlapSfx;
        [SerializeField] private Material weldHighlightMaterial;
        [SerializeField] private Material sparkParticleMaterial;

        [Header("Physics Spring Drag Tuning")]
        [SerializeField] private float minHoldDistance = 1.25f;
        [SerializeField] private float maxHoldDistance = 4.6f;
        [SerializeField] private float defaultHoldDistance = 2.45f;
        [SerializeField] private float scrollDistanceStep = 0.30f;
        [SerializeField] private float springFollowGain = 16f;
        [SerializeField] private float maxFollowSpeed = 14f;
        [SerializeField] private float rotationSpringGain = 14f;
        [SerializeField] private float keyRotateDegPerSec = 115f;
        [SerializeField] private float freeMouseRotateSensitivity = 0.38f;
        [SerializeField] private float maxSnagDropDistance = 6.5f;
        [SerializeField] private float snagReleaseDelay = 0.65f;
        [SerializeField] private float weldExpandMargin = 0.32f;

        [Header("Build Pad Anchor Bounds")]
        [SerializeField] private Vector3 buildPadCenter = Vector3.zero;
        [SerializeField] private float buildPadHalfExtent = 5.4f;
        [SerializeField] private float buildPadMaxWeldHeight = 2.4f;

        private readonly List<LoosePhysicsPart> activeLooseParts = new List<LoosePhysicsPart>();
        private readonly List<ContraptionPart> detectedWeldTargets = new List<ContraptionPart>();
        private readonly Collider[] overlapBuffer = new Collider[32];

        private LoosePhysicsPart carriedPart;
        private GrabInputMode currentGrabMode = GrabInputMode.None;
        private bool grabbedFromLiveMouseHold;
        private int grabStartFrame = -1;

        private ContraptionPart primaryWeldTarget;
        private bool canWeldToBuildPad;
        private Vector3 currentWeldWorldPoint;
        private Vector3 currentWeldAxis = Vector3.up;

        private float holdDistance = 2.45f;
        private Quaternion targetRotation = Quaternion.identity;
        private bool holdPoseLockedForTest;
        private bool isFreeRotatingWithMouse;
        private float snagElapsed;

        private GameObject weldHighlightMarker;
        private ParticleSystem weldSparkSystem;
        private LineRenderer grabBeamRenderer;
        private LineRenderer grabRingRenderer;
        private Material runtimeIndicatorMaterial;

        public bool IsCarrying => carriedPart != null;
        public bool IsCarryingSticker => CarriedSticker != null;
        public FakeSpecSticker CarriedSticker => carriedPart != null ? carriedPart.GetComponent<FakeSpecSticker>() : null;
        public GrabInputMode CurrentGrabMode => currentGrabMode;
        public bool IsFreeRotatingWithMouse => isFreeRotatingWithMouse;
        public LoosePhysicsPart CarriedPart => carriedPart;
        public PartDataSO CarriedPartData => carriedPart != null ? carriedPart.PartData : null;
        public ContraptionPart CurrentWeldTarget => primaryWeldTarget;
        public bool CanWeldToBuildPad => canWeldToBuildPad;
        public bool CanWeldNow => carriedPart != null &&
                                  (CarriedSticker != null
                                      ? primaryWeldTarget != null
                                      : (primaryWeldTarget != null || canWeldToBuildPad));
        public Vector3 CurrentWeldWorldPoint => currentWeldWorldPoint;
        public float HoldDistance => holdDistance;
        public Quaternion TargetRotation => targetRotation;
        public bool IsGrabIndicatorVisible => grabRingRenderer != null && grabRingRenderer.enabled;
        public int ActiveLoosePartCount
        {
            get
            {
                PruneDestroyedLooseParts();
                return activeLooseParts.Count;
            }
        }

        private void Awake()
        {
            if (workshopController == null) workshopController = GetComponent<WorkshopController>() ?? FindFirstObjectByType<WorkshopController>();
            if (buildManager == null) buildManager = GetComponent<BuildManager>() ?? FindFirstObjectByType<BuildManager>();
            if (carryCamera == null) carryCamera = Camera.main;
            holdDistance = Mathf.Clamp(defaultHoldDistance, minHoldDistance, maxHoldDistance);

            EnsureLoosePartsRoot();
            EnsureGrabIndicators();
            EnsureWeldHighlightMarker();
            EnsureWeldSparkSystem();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<ModeChangedEvent>(OnModeChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ModeChangedEvent>(OnModeChanged);
            SetPlayerLookSuppressed(false);
        }

        private void OnDestroy()
        {
            SetPlayerLookSuppressed(false);
            if (weldHighlightMarker != null) DestroySafe(weldHighlightMarker);
            if (weldSparkSystem != null) DestroySafe(weldSparkSystem.gameObject);
            if (grabBeamRenderer != null) DestroySafe(grabBeamRenderer.gameObject);
            if (grabRingRenderer != null) DestroySafe(grabRingRenderer.gameObject);
            if (runtimeIndicatorMaterial != null) DestroySafe(runtimeIndicatorMaterial);
        }

        public void ConfigureReferences(
            WorkshopController controller,
            BuildManager build,
            Camera cam,
            AudioSource audioSource,
            AudioClip pickupClip,
            AudioClip weldClip,
            AudioClip unweldClip,
            AudioClip dropClip,
            Material highlightMat,
            Material sparkMat,
            AudioClip stickerSlapClip = null)
        {
            workshopController = controller;
            buildManager = build;
            carryCamera = cam;
            sfxSource = audioSource;
            pickupSfx = pickupClip;
            weldSfx = weldClip;
            unweldSfx = unweldClip;
            dropSfx = dropClip;
            weldHighlightMaterial = highlightMat;
            sparkParticleMaterial = sparkMat;
            stickerSlapSfx = stickerSlapClip;
        }

        private void Update()
        {
            if (workshopController == null || buildManager == null)
            {
                return;
            }

            if (carryCamera == null)
            {
                carryCamera = Camera.main;
            }

            if (workshopController.CurrentMode != WorkshopMode.Build ||
                workshopController.IsAnyModalOpen ||
                workshopController.IsWiringMode)
            {
                SetPlayerLookSuppressed(false);
                SetWeldMarkerVisible(false);
                SetGrabIndicatorsVisible(false);
                return;
            }

            if (carriedPart == null)
            {
                SetPlayerLookSuppressed(false);
                SetWeldMarkerVisible(false);
                SetGrabIndicatorsVisible(false);
                return;
            }

            HandleCarryInputs();
            if (carriedPart == null)
            {
                return;
            }

            RefreshWeldDetection();
            UpdateWeldHighlightVisual();
            UpdateGrabIndicatorsVisual();
        }

        private void FixedUpdate()
        {
            if (carriedPart == null || holdPoseLockedForTest || workshopController == null)
            {
                return;
            }

            if (workshopController.CurrentMode != WorkshopMode.Build ||
                workshopController.IsAnyModalOpen ||
                workshopController.IsWiringMode)
            {
                return;
            }

            Rigidbody rb = carriedPart.Body;
            if (rb == null || rb.isKinematic)
            {
                return;
            }

            Vector3 targetPos = ComputeIdealCarryPosition(carriedPart.LocalHalfExtents);
            Vector3 delta = targetPos - rb.position;

            // If snagged far behind world geometry continuously, release cleanly like Dead Rails / A Dusty Trip
            if (delta.sqrMagnitude > maxSnagDropDistance * maxSnagDropDistance)
            {
                snagElapsed += Time.fixedDeltaTime;
                if (snagElapsed >= snagReleaseDelay)
                {
                    DropCarriedPart(playAudio: true);
                    return;
                }
            }
            else
            {
                snagElapsed = 0f;
            }

            Vector3 desiredVel = delta * springFollowGain;
            if (desiredVel.sqrMagnitude > maxFollowSpeed * maxFollowSpeed)
            {
                desiredVel = desiredVel.normalized * maxFollowSpeed;
            }
            rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, desiredVel, Mathf.Clamp01(Time.fixedDeltaTime * 22f));

            Quaternion deltaRot = targetRotation * Quaternion.Inverse(rb.rotation);
            deltaRot.ToAngleAxis(out float angleDeg, out Vector3 axis);
            if (angleDeg > 180f) angleDeg -= 360f;
            if (Mathf.Abs(angleDeg) > 0.25f && axis.sqrMagnitude > 0.0001f)
            {
                Vector3 angVel = axis.normalized * (angleDeg * Mathf.Deg2Rad * rotationSpringGain);
                rb.angularVelocity = Vector3.ClampMagnitude(angVel, 16f);
            }
            else
            {
                rb.angularVelocity = Vector3.zero;
            }
        }

        /// <summary>
        /// Grabs an existing real 3D LoosePhysicsPart — whether resting directly on a Workshop shelf
        /// or lying loosely on the floor/vehicle — into Physics Spring Hand Drag mode.
        /// </summary>
        public bool GrabPart(
            LoosePhysicsPart loosePart,
            GrabInputMode grabMode = GrabInputMode.HoldLeftMouse,
            bool trackLiveMouseButton = false)
        {
            if (loosePart == null || loosePart.PartData == null || workshopController == null || buildManager == null)
            {
                return false;
            }

            if (workshopController.CurrentMode != WorkshopMode.Build || workshopController.IsAnyModalOpen)
            {
                return false;
            }

            if (carriedPart == loosePart)
            {
                return true;
            }

            if (carriedPart != null)
            {
                DropCarriedPart(playAudio: false);
            }

            AudioClip grabClip = pickupSfx;
            if (loosePart.IsRestingOnShelf)
            {
                ShelfPartPickup slot = loosePart.HomeShelfSlot;
                if (slot != null && slot.PickupSfx != null)
                {
                    grabClip = slot.PickupSfx;
                }

                // Mark shelf slot as grabbed BEFORE reserving inventory so synchronous InventoryChangedEvent
                // never destroys the last-in-stock part mid-grab or restocks prematurely before 0.6m pull-away.
                slot?.OnShelfPartGrabbed(loosePart);

                if (!buildManager.TryReservePartForLoosePickup(loosePart.PartData, out string reservedId, out string hiddenTraitId))
                {
                    slot?.RevertShelfPartGrab(loosePart);
                    return false;
                }

                EnsureLoosePartsRoot();
                loosePart.DetachFromShelfOnGrab(reservedId, hiddenTraitId, loosePartsRoot);
            }

            if (!activeLooseParts.Contains(loosePart))
            {
                activeLooseParts.Add(loosePart);
            }

            BeginCarryingPart(loosePart, grabClip, grabMode, trackLiveMouseButton);
            return true;
        }

        public bool PickUpLoosePart(LoosePhysicsPart loosePart)
        {
            return GrabPart(loosePart, GrabInputMode.ToggleE, trackLiveMouseButton: false);
        }

        public bool SpawnAndCarryFromShelf(PartDataSO partData, AudioClip overridePickupSfx = null)
        {
            if (partData == null)
            {
                return false;
            }

            // Prefer grabbing the real physical 3D part currently resting on that part's shelf bay
            ShelfPartPickup[] shelves = FindObjectsByType<ShelfPartPickup>(FindObjectsSortMode.None);
            for (int i = 0; i < shelves.Length; i++)
            {
                ShelfPartPickup shelf = shelves[i];
                if (shelf != null && shelf.PartId == partData.PartId && shelf.CurrentShelfPart != null && shelf.CurrentShelfPart.IsRestingOnShelf)
                {
                    return GrabPart(shelf.CurrentShelfPart, GrabInputMode.ToggleE, trackLiveMouseButton: false);
                }
            }

            return false;
        }

        public bool DropCarriedPart(bool playAudio = true)
        {
            if (carriedPart == null)
            {
                return false;
            }

            LoosePhysicsPart dropped = carriedPart;
            Vector3 carryVel = dropped.Body != null && !dropped.Body.isKinematic
                ? dropped.Body.linearVelocity * 0.65f
                : Vector3.zero;

            ClearCarryStateInternal();
            dropped.SetCarriedState(false, carryVel);

            if (playAudio)
            {
                PlaySfx(dropSfx ?? pickupSfx);
            }

            EventBus.Publish(new CarriedPartChangedEvent(false, string.Empty, string.Empty));
            return true;
        }

        public bool ReturnCarriedPartToStock()
        {
            if (carriedPart == null || buildManager == null)
            {
                return false;
            }

            LoosePhysicsPart returning = carriedPart;
            PartDataSO data = returning.PartData;
            string reservedId = returning.ReservedInstanceId;
            string traitId = returning.HiddenTraitId;

            ClearCarryStateInternal();

            activeLooseParts.Remove(returning);
            returning.ForceNotifyShelfCleared();
            DestroySafe(returning.gameObject);

            if (data != null)
            {
                buildManager.ReturnLoosePartToInventory(reservedId, data.PartId, traitId);
                EventBus.Publish(new WorkshopNotificationEvent($"เก็บ {data.DisplayName} คืนคลังแล้ว"));
            }

            PlaySfx(unweldSfx ?? pickupSfx);
            EventBus.Publish(new CarriedPartChangedEvent(false, string.Empty, string.Empty));
            return true;
        }

        public void RotateCarriedFree(Vector3 worldAxis, float deltaDegrees)
        {
            if (carriedPart == null || worldAxis.sqrMagnitude < 0.0001f || Mathf.Abs(deltaDegrees) < 0.0001f)
            {
                return;
            }

            targetRotation = Quaternion.AngleAxis(deltaDegrees, worldAxis.normalized) * targetRotation;
            holdPoseLockedForTest = false;
        }

        public void RotateCarriedByMouseDelta(Vector2 mouseDelta)
        {
            if (carriedPart == null)
            {
                return;
            }

            Vector3 camUp = carryCamera != null ? carryCamera.transform.up : Vector3.up;
            Vector3 camRight = carryCamera != null ? carryCamera.transform.right : Vector3.right;
            if (Mathf.Abs(mouseDelta.x) > 0.0001f)
            {
                RotateCarriedFree(camUp, -mouseDelta.x * freeMouseRotateSensitivity);
            }
            if (Mathf.Abs(mouseDelta.y) > 0.0001f)
            {
                RotateCarriedFree(camRight, mouseDelta.y * freeMouseRotateSensitivity);
            }
        }

        public void RotateCarriedYawStep(float deltaDegrees = 15f)
        {
            RotateCarriedFree(Vector3.up, deltaDegrees);
        }

        public void RotateCarriedPitchStep(float deltaDegrees = 15f)
        {
            Vector3 axis = carryCamera != null ? carryCamera.transform.right : Vector3.right;
            RotateCarriedFree(axis, deltaDegrees);
        }

        public void RotateCarriedRollStep(float deltaDegrees = 15f)
        {
            Vector3 axis = carryCamera != null ? carryCamera.transform.forward : Vector3.forward;
            RotateCarriedFree(axis, deltaDegrees);
        }

        public void AdjustHoldDistance(float delta)
        {
            holdDistance = Mathf.Clamp(holdDistance + delta, minHoldDistance, maxHoldDistance);
        }

        public void SetCarriedWorldPoseForTest(Vector3 worldPos, Quaternion worldRot)
        {
            if (carriedPart == null)
            {
                return;
            }

            holdPoseLockedForTest = true;
            carriedPart.SnapToRealScaleImmediate();
            targetRotation = worldRot;

            if (carriedPart.Body != null)
            {
                carriedPart.Body.interpolation = RigidbodyInterpolation.None;
                if (!carriedPart.Body.isKinematic)
                {
                    carriedPart.Body.linearVelocity = Vector3.zero;
                    carriedPart.Body.angularVelocity = Vector3.zero;
                }
                carriedPart.Body.position = worldPos;
                carriedPart.Body.rotation = worldRot;
                carriedPart.Body.Sleep();
            }

            carriedPart.transform.SetPositionAndRotation(worldPos, worldRot);
            Physics.SyncTransforms();

            carriedPart.CheckShelfPullAwayRestock();
            RefreshWeldDetection();
            UpdateWeldHighlightVisual();
            UpdateGrabIndicatorsVisual();
        }

        public bool TryWeldCarriedPart()
        {
            return TryWeldCarriedPart(out _);
        }

        public bool TryWeldCarriedPart(out ContraptionPart weldedPart)
        {
            weldedPart = null;
            if (carriedPart == null || buildManager == null || workshopController == null)
            {
                return false;
            }

            if (workshopController.CurrentMode != WorkshopMode.Build)
            {
                return false;
            }

            FakeSpecSticker carriedSticker = CarriedSticker;
            if (carriedSticker != null)
            {
                return TrySlapCarriedSticker(carriedSticker);
            }

            carriedPart.SnapToRealScaleImmediate();
            Physics.SyncTransforms();
            RefreshWeldDetection();
            if (!CanWeldNow)
            {
                EventBus.Publish(new WorkshopNotificationEvent(
                    "ลากชิ้นส่วนไปแตะตัวรถ หรือเหนือลานประกอบสีเหลืองก่อนกด [Z] เชื่อมติด",
                    isWarning: true));
                return false;
            }

            // Free-form Weld: commits at the EXACT dragged position & rotation (zero grid locking!)
            PartDataSO partData = carriedPart.PartData;
            string reservedId = carriedPart.ReservedInstanceId;
            string traitId = carriedPart.HiddenTraitId;
            Vector3 weldPos = carriedPart.transform.position;
            Quaternion weldRot = carriedPart.transform.rotation;
            string targetDisplayName = primaryWeldTarget != null && primaryWeldTarget.PartData != null
                ? primaryWeldTarget.PartData.DisplayName
                : string.Empty;
            Vector3 sparkPoint = currentWeldWorldPoint;

            weldedPart = buildManager.CommitPhysicsWeldedPart(
                partData,
                reservedId,
                traitId,
                weldPos,
                weldRot,
                detectedWeldTargets,
                currentWeldWorldPoint,
                currentWeldAxis,
                autoWire: true);

            if (weldedPart == null)
            {
                return false;
            }

            LoosePhysicsPart consumed = carriedPart;
            ClearCarryStateInternal();

            activeLooseParts.Remove(consumed);
            consumed.ForceNotifyShelfCleared();
            DestroySafe(consumed.gameObject);

            PlaySfx(weldSfx);
            PlayWeldSparks(sparkPoint);

            EventBus.Publish(new CarriedPartChangedEvent(false, string.Empty, string.Empty));
            string toast = !string.IsNullOrEmpty(targetDisplayName)
                ? $"เชื่อม {partData.DisplayName} ติดกับ {targetDisplayName} แล้ว"
                : $"เชื่อมฐาน {partData.DisplayName} บนลานประกอบแล้ว";
            EventBus.Publish(new WorkshopNotificationEvent(toast));
            return true;
        }

        /// <summary>
        /// [Z] on a carried fake spec sticker: slaps it onto the aimed welded contraption part,
        /// locking it as a child so the counterfeit grade plate hides the real spec and drives with the car.
        /// </summary>
        public bool TrySlapCarriedSticker()
        {
            return TrySlapCarriedSticker(CarriedSticker);
        }

        private bool TrySlapCarriedSticker(FakeSpecSticker sticker)
        {
            if (sticker == null || carriedPart == null || workshopController == null)
            {
                return false;
            }

            if (workshopController.CurrentMode != WorkshopMode.Build)
            {
                return false;
            }

            Physics.SyncTransforms();
            RefreshWeldDetection();

            ContraptionPart target = primaryWeldTarget;
            if (target == null)
            {
                EventBus.Publish(new WorkshopNotificationEvent(
                    "ลากสติ๊กเกอร์ไปจ่อผิวชิ้นส่วนที่เชื่อมติดรถก่อนกด [Z] แปะ",
                    isWarning: true));
                return false;
            }

            Vector3 slapPoint = currentWeldWorldPoint;
            if (!sticker.TryApplyTo(target))
            {
                EventBus.Publish(new WorkshopNotificationEvent("แปะสติ๊กเกอร์ไม่สำเร็จ", isWarning: true));
                return false;
            }

            LoosePhysicsPart consumed = carriedPart;
            ClearCarryStateInternal();
            activeLooseParts.Remove(consumed);

            if (consumed != null)
            {
                consumed.ForceNotifyShelfCleared();
                consumed.enabled = false;
            }

            PlaySfx(stickerSlapSfx != null ? stickerSlapSfx : weldSfx);
            PlayWeldSparks(slapPoint);
            EventBus.Publish(new CarriedPartChangedEvent(false, string.Empty, string.Empty));
            return true;
        }

        public bool TryUnweldPart(ContraptionPart weldedPart)
        {
            return TryUnweldPart(weldedPart, out _);
        }

        public bool TryUnweldPart(ContraptionPart weldedPart, out LoosePhysicsPart spawnedLoosePart)
        {
            spawnedLoosePart = null;
            if (weldedPart == null || buildManager == null || workshopController == null)
            {
                return false;
            }

            if (workshopController.CurrentMode != WorkshopMode.Build)
            {
                return false;
            }

            PartDataSO partData = weldedPart.PartData;
            Vector3 pos = weldedPart.transform.position;
            Quaternion rot = weldedPart.transform.rotation;

            if (!buildManager.DetachWeldedPartForUnweld(weldedPart.InstanceId, out BlueprintPartData detached))
            {
                return false;
            }

            EnsureLoosePartsRoot();
            spawnedLoosePart = LoosePhysicsPart.CreateFromPartData(
                partData,
                detached.instanceId,
                detached.hiddenTraitId,
                pos + Vector3.up * 0.04f,
                rot,
                loosePartsRoot);

            if (spawnedLoosePart != null)
            {
                activeLooseParts.Add(spawnedLoosePart);
                spawnedLoosePart.SetCarriedState(false, Vector3.up * 0.65f);
            }

            PlaySfx(unweldSfx);
            if (partData != null)
            {
                EventBus.Publish(new WorkshopNotificationEvent($"ถอดเชื่อม {partData.DisplayName} แล้ว"));
            }

            return spawnedLoosePart != null;
        }

        public void ClearAllLooseParts(bool returnToInventory = true)
        {
            if (carriedPart != null)
            {
                ClearCarryStateInternal();
                EventBus.Publish(new CarriedPartChangedEvent(false, string.Empty, string.Empty));
            }

            for (int i = activeLooseParts.Count - 1; i >= 0; i--)
            {
                LoosePhysicsPart part = activeLooseParts[i];
                if (part != null && !part.IsRestingOnShelf)
                {
                    part.ForceNotifyShelfCleared();
                    if (returnToInventory && buildManager != null && part.PartData != null)
                    {
                        buildManager.ReturnLoosePartToInventory(part.ReservedInstanceId, part.PartData.PartId, part.HiddenTraitId);
                    }
                    DestroySafe(part.gameObject);
                }
            }

            activeLooseParts.Clear();
            primaryWeldTarget = null;
            canWeldToBuildPad = false;
            detectedWeldTargets.Clear();
        }

        public string GetCarryPromptText()
        {
            if (carriedPart == null)
            {
                return string.Empty;
            }

            string dropHint = currentGrabMode == GrabInputMode.ToggleE ? "[E] วาง" : "ปล่อยคลิกซ้ายเพื่อวาง";

            if (CarriedSticker != null)
            {
                if (primaryWeldTarget != null)
                {
                    string stickerTargetName = primaryWeldTarget.PartData != null
                        ? primaryWeldTarget.PartData.DisplayName
                        : primaryWeldTarget.InstanceId;
                    return $"[Z] แปะสติ๊กเกอร์ปลอมทับ {stickerTargetName} • [R/Q/T/คลิกขวา] หมุน • [Scroll] ระยะ • {dropHint}";
                }

                return $"เล็งสติ๊กเกอร์ไปจ่อผิวชิ้นส่วนที่เชื่อมติดรถ แล้วกด [Z] แปะ • [Scroll] ระยะ • {dropHint}";
            }

            if (primaryWeldTarget != null)
            {
                string targetName = primaryWeldTarget.PartData != null
                    ? primaryWeldTarget.PartData.DisplayName
                    : primaryWeldTarget.InstanceId;
                return $"[Z] เชื่อมติดกับ {targetName} • [R/Q/T/คลิกขวา] หมุน • [Scroll] ระยะ • {dropHint}";
            }

            if (canWeldToBuildPad)
            {
                return $"[Z] เชื่อมติดฐานรถ • [R/Q/T/คลิกขวา] หมุน • [Scroll] ระยะ • {dropHint}";
            }

            return $"[R/Q/T/คลิกขวา] หมุน • [Scroll] ระยะ • {dropHint} • [Backspace] เก็บคืน";
        }

        public void RefreshWeldDetection()
        {
            detectedWeldTargets.Clear();
            primaryWeldTarget = null;
            canWeldToBuildPad = false;

            if (carriedPart == null || buildManager == null)
            {
                return;
            }

            Transform t = carriedPart.transform;
            Vector3 worldCenter = t.TransformPoint(carriedPart.LocalBoundsCenter);
            Vector3 expandedHalf = carriedPart.LocalHalfExtents + Vector3.one * weldExpandMargin;
            int weldedMask = 1 << GameLayers.BuildPreview;

            int hitCount = Physics.OverlapBoxNonAlloc(
                worldCenter,
                expandedHalf,
                overlapBuffer,
                t.rotation,
                weldedMask,
                QueryTriggerInteraction.Ignore);

            float nearestDistSq = float.MaxValue;
            Vector3 nearestWeldPt = worldCenter;

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = overlapBuffer[i];
                if (col == null) continue;
                ContraptionPart candidate = col.GetComponentInParent<ContraptionPart>();
                if (candidate == null) continue;
                if (candidate.PartData != null && !candidate.PartData.CanBeWelded) continue;

                if (!detectedWeldTargets.Contains(candidate))
                {
                    detectedWeldTargets.Add(candidate);
                }

                Vector3 closest = col.ClosestPoint(worldCenter);
                float distSq = (closest - worldCenter).sqrMagnitude;
                if (distSq < nearestDistSq)
                {
                    nearestDistSq = distSq;
                    primaryWeldTarget = candidate;
                    nearestWeldPt = closest;
                }
            }

            if (primaryWeldTarget != null)
            {
                int idx = detectedWeldTargets.IndexOf(primaryWeldTarget);
                if (idx > 0)
                {
                    detectedWeldTargets.RemoveAt(idx);
                    detectedWeldTargets.Insert(0, primaryWeldTarget);
                }

                currentWeldWorldPoint = nearestWeldPt;
                Vector3 delta = worldCenter - primaryWeldTarget.transform.position;
                currentWeldAxis = delta.sqrMagnitude > 0.0001f ? delta.normalized : Vector3.up;
                return;
            }

            if (buildManager.PartCount == 0 && IsOverBuildPad(worldCenter))
            {
                canWeldToBuildPad = true;
                currentWeldWorldPoint = new Vector3(worldCenter.x, 0.06f, worldCenter.z);
                currentWeldAxis = Vector3.up;
            }
        }

        private bool IsOverBuildPad(Vector3 worldPos)
        {
            float dx = Mathf.Abs(worldPos.x - buildPadCenter.x);
            float dz = Mathf.Abs(worldPos.z - buildPadCenter.z);
            return dx <= buildPadHalfExtent &&
                   dz <= buildPadHalfExtent &&
                   worldPos.y >= 0.05f &&
                   worldPos.y <= buildPadMaxWeldHeight;
        }

        private void BeginCarryingPart(
            LoosePhysicsPart part,
            AudioClip sfx,
            GrabInputMode grabMode,
            bool trackLiveMouseButton)
        {
            carriedPart = part;
            currentGrabMode = grabMode;
            grabbedFromLiveMouseHold = trackLiveMouseButton && grabMode == GrabInputMode.HoldLeftMouse;
            grabStartFrame = Time.frameCount;
            holdPoseLockedForTest = false;
            snagElapsed = 0f;
            targetRotation = part.transform.rotation;

            if (carryCamera != null)
            {
                float currentDist = Vector3.Distance(carryCamera.transform.position, part.transform.position);
                holdDistance = Mathf.Clamp(currentDist, minHoldDistance, maxHoldDistance);
            }
            else
            {
                holdDistance = Mathf.Clamp(defaultHoldDistance, minHoldDistance, maxHoldDistance);
            }

            Collider[] playerColliders = CollectPlayerColliders();
            carriedPart.SetCarriedState(true, default, playerColliders);

            PlaySfx(sfx);
            RefreshWeldDetection();
            UpdateWeldHighlightVisual();
            UpdateGrabIndicatorsVisual();

            string partId = part.PartData != null ? part.PartData.PartId : string.Empty;
            string displayName = part.PartData != null ? part.PartData.DisplayName : part.name;
            EventBus.Publish(new CarriedPartChangedEvent(true, partId, displayName));
        }

        private void ClearCarryStateInternal()
        {
            carriedPart = null;
            currentGrabMode = GrabInputMode.None;
            grabbedFromLiveMouseHold = false;
            holdPoseLockedForTest = false;
            snagElapsed = 0f;
            primaryWeldTarget = null;
            canWeldToBuildPad = false;
            detectedWeldTargets.Clear();
            SetPlayerLookSuppressed(false);
            SetWeldMarkerVisible(false);
            SetGrabIndicatorsVisible(false);
        }

        private void HandleCarryInputs()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            bool sameFrameAsGrab = Time.frameCount == grabStartFrame;

            // 1. Hold-LMB release check (Dead Rails / A Dusty Trip primary control)
            if (!sameFrameAsGrab &&
                currentGrabMode == GrabInputMode.HoldLeftMouse &&
                grabbedFromLiveMouseHold &&
                !holdPoseLockedForTest)
            {
                if (mouse == null || !mouse.leftButton.isPressed)
                {
                    DropCarriedPart(playAudio: true);
                    return;
                }
            }

            // 2. Toggle-E release check (secondary accessibility option)
            if (!sameFrameAsGrab &&
                currentGrabMode == GrabInputMode.ToggleE &&
                kb != null &&
                (kb.eKey.wasPressedThisFrame || kb.gKey.wasPressedThisFrame))
            {
                DropCarriedPart(playAudio: true);
                return;
            }

            // 3. Mouse Scroll distance + Hold RMB + Mouse free-rotation (A Dusty Trip style)
            //    Plus mobile touch FreeRotate + continuous Yaw/Pitch hold buttons without Cursor Lock.
            bool rmbRotating = false;
            if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                float scrollY = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scrollY) > 0.01f)
                {
                    AdjustHoldDistance(Mathf.Sign(scrollY) * scrollDistanceStep);
                }

                if (mouse.rightButton.isPressed)
                {
                    rmbRotating = true;
                    Vector2 delta = mouse.delta.ReadValue();
                    if (delta.sqrMagnitude > 0.0001f)
                    {
                        RotateCarriedByMouseDelta(delta);
                    }
                }
            }

            bool mobileActive = MobileInputBridge.IsMobileControlsActive;
            bool mobileFreeRotating = mobileActive && MobileInputBridge.FreeRotateHeld;
            if (mobileFreeRotating)
            {
                Vector2 touchDelta = MobileInputBridge.ConsumeLookDelta();
                if (touchDelta.sqrMagnitude > 0.0001f)
                {
                    RotateCarriedByMouseDelta(touchDelta);
                }
            }

            SetPlayerLookSuppressed(rmbRotating || mobileFreeRotating);

            if (kb != null)
            {
                bool ctrlHeld = kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed;

                if (kb.backspaceKey.wasPressedThisFrame)
                {
                    ReturnCarriedPartToStock();
                    return;
                }

                if (!ctrlHeld && kb.zKey.wasPressedThisFrame)
                {
                    TryWeldCarriedPart();
                    return;
                }
            }

            // Continuous free-form rotation: R/Mobile Yaw (Y-axis), Q/Mobile Pitch (X-axis), T (Z-axis)
            float step = keyRotateDegPerSec * Time.deltaTime;
            if ((kb != null && kb.rKey.isPressed) || (mobileActive && MobileInputBridge.RotateYawHeld))
            {
                RotateCarriedFree(Vector3.up, step);
            }
            if ((kb != null && kb.qKey.isPressed) || (mobileActive && MobileInputBridge.RotatePitchHeld))
            {
                Vector3 axis = carryCamera != null ? carryCamera.transform.right : Vector3.right;
                RotateCarriedFree(axis, step);
            }
            if (kb != null && kb.tKey.isPressed)
            {
                Vector3 axis = carryCamera != null ? carryCamera.transform.forward : Vector3.forward;
                RotateCarriedFree(axis, step);
            }
        }

        private Vector3 ComputeIdealCarryPosition(Vector3 halfExtents)
        {
            if (carryCamera == null)
            {
                return new Vector3(0f, Mathf.Max(0.8f, halfExtents.y + 0.1f), 0f);
            }

            Vector3 origin = carryCamera.transform.position;
            Vector3 dir = carryCamera.transform.forward;
            float clampedDist = holdDistance;

            float sweepRadius = Mathf.Clamp(Mathf.Min(halfExtents.x, Mathf.Min(halfExtents.y, halfExtents.z)) * 0.45f, 0.10f, 0.24f);
            int wallMask = 1 << GameLayers.WorkshopFloor;
            if (Physics.SphereCast(origin, sweepRadius, dir, out RaycastHit wallHit, holdDistance, wallMask, QueryTriggerInteraction.Ignore))
            {
                clampedDist = Mathf.Max(0.95f, wallHit.distance - 0.12f);
            }

            Vector3 pos = origin + dir * clampedDist;
            float minY = Mathf.Max(0.14f, halfExtents.y) + 0.04f;
            if (pos.y < minY)
            {
                pos.y = minY;
            }

            return pos;
        }

        private void UpdateWeldHighlightVisual()
        {
            if (weldHighlightMarker == null)
            {
                return;
            }

            if (!CanWeldNow)
            {
                SetWeldMarkerVisible(false);
                return;
            }

            SetWeldMarkerVisible(true);
            float pulse = 1f + Mathf.Sin(Time.time * 7.5f) * 0.14f;
            weldHighlightMarker.transform.position = currentWeldWorldPoint;

            if (primaryWeldTarget != null)
            {
                weldHighlightMarker.transform.rotation = Quaternion.Euler(0f, Time.time * 70f, 45f);
                weldHighlightMarker.transform.localScale = Vector3.one * (0.16f * pulse);
            }
            else
            {
                weldHighlightMarker.transform.rotation = Quaternion.identity;
                weldHighlightMarker.transform.localScale = new Vector3(0.48f * pulse, 0.05f, 0.48f * pulse);
            }
        }

        private void UpdateGrabIndicatorsVisual()
        {
            if (carriedPart == null)
            {
                SetGrabIndicatorsVisible(false);
                return;
            }

            EnsureGrabIndicators();
            SetGrabIndicatorsVisible(true);

            Vector3 partCenter = carriedPart.transform.TransformPoint(carriedPart.LocalBoundsCenter);
            Color accent = CanWeldNow
                ? new Color(1.0f, 0.72f, 0.16f, 0.95f)
                : new Color(0.96f, 0.97f, 0.99f, 0.78f);

            if (grabBeamRenderer != null && carryCamera != null)
            {
                Transform camT = carryCamera.transform;
                Vector3 handAnchor = camT.position + camT.right * 0.24f - camT.up * 0.20f + camT.forward * 0.42f;
                grabBeamRenderer.SetPosition(0, handAnchor);
                grabBeamRenderer.SetPosition(1, partCenter);
                grabBeamRenderer.startColor = new Color(accent.r, accent.g, accent.b, 0.18f);
                grabBeamRenderer.endColor = accent;
            }

            if (grabRingRenderer != null)
            {
                Vector3 right = carryCamera != null ? carryCamera.transform.right : Vector3.right;
                Vector3 up = carryCamera != null ? carryCamera.transform.up : Vector3.up;
                Vector3 towardCam = carryCamera != null ? (carryCamera.transform.position - partCenter).normalized : Vector3.back;
                float radius = 0.13f + Mathf.Sin(Time.time * 6f) * 0.01f;
                Vector3 ringCenter = partCenter + towardCam * 0.06f;

                int segs = grabRingRenderer.positionCount;
                for (int i = 0; i < segs; i++)
                {
                    float ang = (i / (float)segs) * Mathf.PI * 2f;
                    Vector3 pt = ringCenter + (right * Mathf.Cos(ang) + up * Mathf.Sin(ang)) * radius;
                    grabRingRenderer.SetPosition(i, pt);
                }

                grabRingRenderer.startColor = accent;
                grabRingRenderer.endColor = accent;
            }
        }

        private void SetGrabIndicatorsVisible(bool visible)
        {
            if (grabBeamRenderer != null && grabBeamRenderer.enabled != visible)
            {
                grabBeamRenderer.enabled = visible;
            }

            if (grabRingRenderer != null && grabRingRenderer.enabled != visible)
            {
                grabRingRenderer.enabled = visible;
            }
        }

        private void SetWeldMarkerVisible(bool visible)
        {
            if (weldHighlightMarker != null && weldHighlightMarker.activeSelf != visible)
            {
                weldHighlightMarker.SetActive(visible);
            }
        }

        private void SetPlayerLookSuppressed(bool suppressed)
        {
            isFreeRotatingWithMouse = suppressed;
            if (workshopController != null && workshopController.PlayerController != null)
            {
                workshopController.PlayerController.LookInputSuppressed = suppressed;
            }
        }

        private Collider[] CollectPlayerColliders()
        {
            if (workshopController != null && workshopController.PlayerController != null)
            {
                return workshopController.PlayerController.GetComponentsInChildren<Collider>(true);
            }
            return null;
        }

        private void PlayWeldSparks(Vector3 worldPos)
        {
            EnsureWeldSparkSystem();
            if (weldSparkSystem == null)
            {
                return;
            }

            weldSparkSystem.transform.position = worldPos;
            weldSparkSystem.Clear();
            weldSparkSystem.Emit(28);
        }

        private void EnsureLoosePartsRoot()
        {
            if (loosePartsRoot == null)
            {
                GameObject rootObj = new GameObject("LoosePhysicsPartsRoot");
                loosePartsRoot = rootObj.transform;
            }
        }

        private Material GetIndicatorMaterial()
        {
            if (weldHighlightMaterial != null)
            {
                return weldHighlightMaterial;
            }

            if (runtimeIndicatorMaterial == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
                runtimeIndicatorMaterial = new Material(shader)
                {
                    color = new Color(1.0f, 0.72f, 0.16f, 1f)
                };
            }

            return runtimeIndicatorMaterial;
        }

        private void EnsureGrabIndicators()
        {
            Material mat = GetIndicatorMaterial();

            if (grabBeamRenderer == null)
            {
                GameObject beamObj = new GameObject("DeadRails_GrabBeam");
                grabBeamRenderer = beamObj.AddComponent<LineRenderer>();
                grabBeamRenderer.useWorldSpace = true;
                grabBeamRenderer.positionCount = 2;
                grabBeamRenderer.startWidth = 0.008f;
                grabBeamRenderer.endWidth = 0.014f;
                grabBeamRenderer.numCapVertices = 4;
                grabBeamRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                grabBeamRenderer.receiveShadows = false;
                grabBeamRenderer.sharedMaterial = mat;
                grabBeamRenderer.enabled = false;
            }

            if (grabRingRenderer == null)
            {
                GameObject ringObj = new GameObject("DeadRails_GrabRing");
                grabRingRenderer = ringObj.AddComponent<LineRenderer>();
                grabRingRenderer.useWorldSpace = true;
                grabRingRenderer.loop = true;
                grabRingRenderer.positionCount = 24;
                grabRingRenderer.startWidth = 0.012f;
                grabRingRenderer.endWidth = 0.012f;
                grabRingRenderer.numCapVertices = 4;
                grabRingRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                grabRingRenderer.receiveShadows = false;
                grabRingRenderer.sharedMaterial = mat;
                grabRingRenderer.enabled = false;
            }
        }

        private void EnsureWeldHighlightMarker()
        {
            if (weldHighlightMarker != null) return;

            weldHighlightMarker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            weldHighlightMarker.name = "WeldPointIndicator";
            Collider col = weldHighlightMarker.GetComponent<Collider>();
            if (col != null) DestroySafe(col);

            MeshRenderer mr = weldHighlightMarker.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = GetIndicatorMaterial();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            weldHighlightMarker.SetActive(false);
        }

        private void EnsureWeldSparkSystem()
        {
            if (weldSparkSystem != null) return;

            GameObject sparkObj = new GameObject("WeldSparkBurst");
            ParticleSystem ps = sparkObj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.45f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.42f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 5.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
            main.gravityModifier = 1.4f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.0f, 0.88f, 0.36f, 1f),
                new Color(1.0f, 0.56f, 0.14f, 1f));

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.08f;

            ParticleSystemRenderer psr = sparkObj.GetComponent<ParticleSystemRenderer>();
            if (psr != null && sparkParticleMaterial != null)
            {
                psr.sharedMaterial = sparkParticleMaterial;
            }

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            weldSparkSystem = ps;
        }

        private void OnModeChanged(ModeChangedEvent evt)
        {
            if (evt.CurrentMode == WorkshopMode.Simulate && carriedPart != null)
            {
                DropCarriedPart(playAudio: false);
            }
        }

        private void PruneDestroyedLooseParts()
        {
            for (int i = activeLooseParts.Count - 1; i >= 0; i--)
            {
                if (activeLooseParts[i] == null)
                {
                    activeLooseParts.RemoveAt(i);
                }
            }
        }

        private void PlaySfx(AudioClip clip)
        {
            if (sfxSource != null && clip != null)
            {
                sfxSource.PlayOneShot(clip);
            }
        }

        private static void DestroySafe(Object obj)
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

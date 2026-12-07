using ITGI.Core;
using ITGI.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ITGI.Gameplay
{
    /// <summary>
    /// Manages First-Person (FPS) and Third-Person (TPS) camera modes, automatically switching
    /// to Third-Person chase/orbit view when boarding a Driver Seat and returning to First-Person on exit.
    /// Supports toggling between Seat-FPS and TPS with V while driving.
    /// </summary>
    public class CameraModeController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private PlayerFPSController playerController;
        [SerializeField] private Transform fpsCameraParent;

        [Header("Third-Person Chase / Orbit")]
        [SerializeField] private float tpsDistance = 7.5f;
        [SerializeField] private float minTpsDistance = 3.0f;
        [SerializeField] private float maxTpsDistance = 16.0f;
        [SerializeField] private float tpsHeightOffset = 2.0f;
        [SerializeField] private float orbitSensitivity = 0.16f;
        [SerializeField] private float touchOrbitSensitivity = 0.25f;
        [SerializeField] private float zoomSpeed = 0.6f;
        [SerializeField] private float minPitch = -20f;
        [SerializeField] private float maxPitch = 65f;
        [SerializeField] private float followSmoothness = 12f;
        [SerializeField] private float collisionRadius = 0.3f;
        [SerializeField] private LayerMask collisionMask;

        private CameraViewMode currentMode = CameraViewMode.FirstPerson;
        private Transform seatedTarget;
        private SeatController seatedController;
        private Vector3 fpsRestLocalPosition = new Vector3(0f, 1.6f, 0f);
        private float orbitYaw;
        private float orbitPitch = 18f;

        public CameraViewMode CurrentCameraMode => currentMode;
        public bool IsSeated => seatedTarget != null;
        public Transform FollowTarget => seatedTarget != null ? seatedTarget : (playerController != null ? playerController.transform : null);

        private void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }

            if (playerController == null)
            {
                playerController = FindFirstObjectByType<PlayerFPSController>();
            }

            if (fpsCameraParent == null && playerController != null)
            {
                fpsCameraParent = playerController.transform;
            }

            if (targetCamera != null && fpsCameraParent != null && targetCamera.transform.parent == fpsCameraParent)
            {
                fpsRestLocalPosition = targetCamera.transform.localPosition;
            }

            if (collisionMask.value == 0)
            {
                collisionMask = (1 << 0) | (1 << GameLayers.WorkshopFloor);
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<SeatOccupancyChangedEvent>(OnSeatOccupancyChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<SeatOccupancyChangedEvent>(OnSeatOccupancyChanged);
        }

        public void ConfigureReferences(Camera cam, PlayerFPSController fps, Transform cameraParent)
        {
            targetCamera = cam;
            playerController = fps;
            fpsCameraParent = cameraParent != null ? cameraParent : (fps != null ? fps.transform : null);
            if (targetCamera != null && fpsCameraParent != null && targetCamera.transform.parent == fpsCameraParent)
            {
                fpsRestLocalPosition = targetCamera.transform.localPosition;
            }
        }

        public void SetCameraMode(CameraViewMode mode)
        {
            if (currentMode == mode)
            {
                return;
            }

            currentMode = mode;
            ApplyCameraAttachment();
            EventBus.Publish(new CameraModeChangedEvent(currentMode));
        }

        public void ToggleCameraMode()
        {
            SetCameraMode(currentMode == CameraViewMode.FirstPerson
                ? CameraViewMode.ThirdPerson
                : CameraViewMode.FirstPerson);
        }

        public void AttachToSeat(Transform seatTransform)
        {
            seatedTarget = seatTransform;
            seatedController = seatTransform != null ? seatTransform.GetComponent<SeatController>() : null;

            if (playerController != null)
            {
                playerController.MovementAndLookEnabled = false;
            }

            if (seatTransform != null)
            {
                orbitYaw = seatTransform.eulerAngles.y;
                orbitPitch = 18f;
            }

            SetCameraMode(CameraViewMode.ThirdPerson);
            ApplyCameraAttachment();
        }

        public void DetachFromSeat()
        {
            Vector3 exitPos = seatedTarget != null
                ? seatedTarget.position + seatedTarget.right * 1.8f + Vector3.up * 0.6f
                : Vector3.zero;

            bool hadSeat = seatedTarget != null;
            seatedTarget = null;
            seatedController = null;

            if (playerController != null)
            {
                if (hadSeat)
                {
                    CharacterController cc = playerController.GetComponent<CharacterController>();
                    if (cc != null) cc.enabled = false;
                    playerController.transform.position = new Vector3(exitPos.x, Mathf.Max(1.1f, exitPos.y), exitPos.z);
                    if (cc != null) cc.enabled = true;
                }

                playerController.MovementAndLookEnabled = true;
            }

            SetCameraMode(CameraViewMode.FirstPerson);
            ApplyCameraAttachment();
        }

        private void LateUpdate()
        {
            if (targetCamera == null)
            {
                return;
            }

            if (currentMode == CameraViewMode.ThirdPerson)
            {
                UpdateThirdPersonCamera();
            }
            else if (IsSeated)
            {
                UpdateSeatedFirstPersonCamera();
            }
        }

        private void OnSeatOccupancyChanged(SeatOccupancyChangedEvent evt)
        {
            if (evt.IsSeated)
            {
                AttachToSeat(evt.SeatTransform);
            }
            else
            {
                DetachFromSeat();
            }
        }

        private void ApplyCameraAttachment()
        {
            if (targetCamera == null)
            {
                return;
            }

            if (currentMode == CameraViewMode.FirstPerson && !IsSeated)
            {
                if (fpsCameraParent != null)
                {
                    targetCamera.transform.SetParent(fpsCameraParent, false);
                    targetCamera.transform.localPosition = fpsRestLocalPosition;
                    targetCamera.transform.localRotation = Quaternion.identity;
                }

                if (playerController != null)
                {
                    playerController.MovementAndLookEnabled = true;
                }
            }
            else
            {
                if (targetCamera.transform.parent != null)
                {
                    targetCamera.transform.SetParent(null, true);
                }

                if (currentMode == CameraViewMode.ThirdPerson && FollowTarget != null)
                {
                    orbitYaw = FollowTarget.eulerAngles.y;
                }
            }
        }

        private void UpdateSeatedFirstPersonCamera()
        {
            if (MobileInputBridge.IsMobileControlsActive)
            {
                MobileInputBridge.ConsumeLookDelta();
            }

            Transform eyeAnchor = seatedController != null ? seatedController.DriverEyeAnchor : seatedTarget;
            if (eyeAnchor == null)
            {
                return;
            }

            targetCamera.transform.position = eyeAnchor.position;
            targetCamera.transform.rotation = eyeAnchor.rotation;
        }

        private void UpdateThirdPersonCamera()
        {
            Transform target = FollowTarget;
            if (target == null)
            {
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    Vector2 delta = mouse.delta.ReadValue();
                    orbitYaw += delta.x * orbitSensitivity;
                    orbitPitch = Mathf.Clamp(orbitPitch - delta.y * orbitSensitivity, minPitch, maxPitch);
                }

                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                {
                    tpsDistance = Mathf.Clamp(tpsDistance - Mathf.Sign(scroll) * zoomSpeed, minTpsDistance, maxTpsDistance);
                }
            }

            if (MobileInputBridge.IsMobileControlsActive)
            {
                Vector2 touchDelta = MobileInputBridge.ConsumeLookDelta();
                if (touchDelta.sqrMagnitude > 0.0001f)
                {
                    orbitYaw += touchDelta.x * touchOrbitSensitivity;
                    orbitPitch = Mathf.Clamp(orbitPitch - touchDelta.y * touchOrbitSensitivity, minPitch, maxPitch);
                }
            }

            Vector3 pivotPoint = target.position + Vector3.up * tpsHeightOffset;
            Quaternion orbitRot = Quaternion.Euler(orbitPitch, orbitYaw, 0f);
            Vector3 desiredOffset = orbitRot * new Vector3(0f, 0f, -tpsDistance);
            Vector3 desiredPos = pivotPoint + desiredOffset;

            Vector3 dir = desiredPos - pivotPoint;
            float dist = dir.magnitude;
            if (dist > 0.01f && Physics.SphereCast(pivotPoint, collisionRadius, dir / dist, out RaycastHit hit, dist, collisionMask, QueryTriggerInteraction.Ignore))
            {
                desiredPos = pivotPoint + (dir / dist) * Mathf.Max(1.0f, hit.distance - collisionRadius);
            }

            float lerpFactor = 1f - Mathf.Exp(-followSmoothness * Time.deltaTime);
            targetCamera.transform.position = Vector3.Lerp(targetCamera.transform.position, desiredPos, lerpFactor);
            targetCamera.transform.LookAt(pivotPoint);
        }
    }
}

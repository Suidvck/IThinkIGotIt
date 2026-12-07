using ITGI.BuildSystem;
using ITGI.Core;
using ITGI.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ITGI.Gameplay
{
    /// <summary>
    /// Crosshair raycast interactor for Diegetic Workshop objects (3D Part Shelves, Workshop PC,
    /// Driver Seats, and Control Switches). Runs before BuildManager so [E] shelf/PC interactions
    /// take clean priority over part rotation and hide the ghost preview while looking at shelves/PC.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class WorkshopInteractor : MonoBehaviour
    {
        [SerializeField] private WorkshopController workshopController;
        [SerializeField] private BuildManager buildManager;
        [SerializeField] private Camera interactCamera;
        [SerializeField] private float interactDistance = 5.0f;
        [SerializeField] private float vehicleInteractDistance = 6.5f;

        private IWorkshopInteractable currentInteractable;
        private bool lastHasPrompt;
        private string lastPromptText = string.Empty;
        private bool lastPromptWarning;

        public IWorkshopInteractable CurrentInteractable => currentInteractable;

        private void Awake()
        {
            if (workshopController == null) workshopController = GetComponent<WorkshopController>() ?? FindFirstObjectByType<WorkshopController>();
            if (buildManager == null) buildManager = GetComponent<BuildManager>() ?? FindFirstObjectByType<BuildManager>();
            if (interactCamera == null) interactCamera = Camera.main;
        }

        public void ConfigureReferences(WorkshopController controller, BuildManager build, Camera cam, float maxRange = 5.0f)
        {
            workshopController = controller;
            buildManager = build;
            interactCamera = cam;
            interactDistance = Mathf.Max(2f, maxRange);
        }

        private void Update()
        {
            if (workshopController == null)
            {
                return;
            }

            if (interactCamera == null)
            {
                interactCamera = Camera.main;
            }

            if (workshopController.IsAnyModalOpen)
            {
                ClearInteractTarget();
                PublishPromptIfChanged(false, string.Empty, false);
                return;
            }

            if (workshopController.CurrentMode == WorkshopMode.Build)
            {
                UpdateBuildModeInteractable();
            }
            else
            {
                ClearInteractTarget();
                UpdateDriveModePrompt();
            }
        }

        public bool TryInteractWith(IWorkshopInteractable target)
        {
            if (target == null || workshopController == null || !target.CanInteract(workshopController))
            {
                return false;
            }

            target.Interact(workshopController);
            return true;
        }

        public bool TryGetMobilePrimaryAction(out string label, out bool isGrabPart)
        {
            label = string.Empty;
            isGrabPart = false;

            if (workshopController == null || workshopController.CurrentMode != WorkshopMode.Build || workshopController.IsAnyModalOpen)
            {
                return false;
            }

            IWorkshopInteractable target = currentInteractable ?? RaycastInteractable();
            if (target == null || !target.CanInteract(workshopController))
            {
                return false;
            }

            if (target is LoosePhysicsPart || target is ShelfPartPickup)
            {
                label = "หยิบ";
                isGrabPart = true;
                return true;
            }

            label = "ใช้งาน";
            isGrabPart = false;
            return true;
        }

        public bool TryTriggerMobilePrimaryAction()
        {
            if (workshopController == null || workshopController.CurrentMode != WorkshopMode.Build || workshopController.IsAnyModalOpen)
            {
                return false;
            }

            IWorkshopInteractable target = currentInteractable ?? RaycastInteractable();
            if (target == null || !target.CanInteract(workshopController))
            {
                return false;
            }

            if (target is LoosePhysicsPart looseTarget)
            {
                bool grabbed = workshopController.GrabLoosePart(looseTarget, GrabInputMode.ToggleE, trackLiveMouseButton: false);
                RefreshPromptAfterAction(target);
                return grabbed;
            }

            if (target is ShelfPartPickup shelfTarget)
            {
                if (shelfTarget.CurrentShelfPart != null && shelfTarget.CurrentShelfPart.IsRestingOnShelf)
                {
                    bool grabbed = workshopController.GrabLoosePart(shelfTarget.CurrentShelfPart, GrabInputMode.ToggleE, trackLiveMouseButton: false);
                    RefreshPromptAfterAction(target);
                    return grabbed;
                }

                shelfTarget.Interact(workshopController);
                RefreshPromptAfterAction(target);
                return true;
            }

            target.Interact(workshopController);
            RefreshPromptAfterAction(target);
            return true;
        }

        public bool TryGetMobileWeldedPartAction(out string label, out bool isStickerPeel)
        {
            label = string.Empty;
            isStickerPeel = false;

            if (workshopController == null ||
                workshopController.CurrentMode != WorkshopMode.Build ||
                workshopController.IsAnyModalOpen ||
                workshopController.IsWiringMode ||
                workshopController.IsCarryingPhysicsPart ||
                !workshopController.IsPhysicsCarryMode ||
                buildManager == null)
            {
                return false;
            }

            if (currentInteractable != null)
            {
                return false;
            }

            ContraptionPart aimedWelded = buildManager.RaycastBuildPart();
            if (aimedWelded == null)
            {
                return false;
            }

            FakeSpecSticker appliedSticker = FakeSpecSticker.FindAppliedOnPart(aimedWelded);
            if (appliedSticker != null)
            {
                label = "ลอกสติ๊กเกอร์";
                isStickerPeel = true;
                return true;
            }

            label = "ถอดเชื่อม";
            isStickerPeel = false;
            return true;
        }

        public bool TryTriggerMobileWeldedPartAction()
        {
            if (workshopController == null ||
                workshopController.CurrentMode != WorkshopMode.Build ||
                workshopController.IsAnyModalOpen ||
                workshopController.IsWiringMode ||
                workshopController.IsCarryingPhysicsPart ||
                !workshopController.IsPhysicsCarryMode ||
                buildManager == null)
            {
                return false;
            }

            ContraptionPart aimedWelded = buildManager.RaycastBuildPart();
            if (aimedWelded == null)
            {
                return false;
            }

            FakeSpecSticker appliedSticker = FakeSpecSticker.FindAppliedOnPart(aimedWelded);
            if (appliedSticker != null)
            {
                appliedSticker.Peel();
                return true;
            }

            return workshopController.PhysicsCarrier != null &&
                   workshopController.PhysicsCarrier.TryUnweldPart(aimedWelded);
        }

        private void RefreshPromptAfterAction(IWorkshopInteractable target)
        {
            if (workshopController == null)
            {
                return;
            }

            if (workshopController.IsCarryingPhysicsPart && workshopController.PhysicsCarrier != null)
            {
                PublishPromptIfChanged(true, workshopController.PhysicsCarrier.GetCarryPromptText(), false);
            }
            else if (target != null)
            {
                PublishPromptIfChanged(true, target.GetInteractPrompt(workshopController), target.IsWarningPrompt(workshopController));
            }
        }

        private void UpdateBuildModeInteractable()
        {
            if (workshopController.IsWiringMode)
            {
                ClearInteractTarget();
                string bindingTh = LocalizeBinding(workshopController.ActiveWireBinding);
                string wireKey = workshopController.IsPhysicsCarryMode ? "[C]" : "[T]";
                string wirePrompt = string.IsNullOrEmpty(workshopController.SelectedWireSourceId)
                    ? $"โหมดเดินสาย: คลิกเบาะคนขับ / สวิตช์  •  Q/E สัญญาณ: {bindingTh}  •  {wireKey} เสร็จสิ้น"
                    : $"คลิก ล้อ / มอเตอร์ เพื่อต่อสาย [{bindingTh}]  •  คลิกขวา ยกเลิก";
                PublishPromptIfChanged(true, wirePrompt, false);
                return;
            }

            if (workshopController.IsCarryingPhysicsPart && workshopController.PhysicsCarrier != null)
            {
                ClearInteractTarget();
                PublishPromptIfChanged(true, workshopController.PhysicsCarrier.GetCarryPromptText(), false);
                return;
            }

            IWorkshopInteractable hitTarget = RaycastInteractable();
            currentInteractable = hitTarget;
            buildManager?.SetInteractableAimOverride(hitTarget != null);

            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;

            if (hitTarget != null)
            {
                string prompt = hitTarget.GetInteractPrompt(workshopController);
                bool warn = hitTarget.IsWarningPrompt(workshopController);
                PublishPromptIfChanged(true, prompt, warn);

                bool pressedE = kb != null && kb.eKey.wasPressedThisFrame;
                bool pressedLmb = workshopController.IsPhysicsCarryMode &&
                                  mouse != null &&
                                  Cursor.lockState == CursorLockMode.Locked &&
                                  mouse.leftButton.wasPressedThisFrame;

                if (pressedLmb && hitTarget is LoosePhysicsPart looseTarget)
                {
                    workshopController.GrabLoosePart(looseTarget, GrabInputMode.HoldLeftMouse, trackLiveMouseButton: true);
                    if (workshopController.IsCarryingPhysicsPart && workshopController.PhysicsCarrier != null)
                    {
                        PublishPromptIfChanged(true, workshopController.PhysicsCarrier.GetCarryPromptText(), false);
                    }
                    else
                    {
                        PublishPromptIfChanged(true, hitTarget.GetInteractPrompt(workshopController), hitTarget.IsWarningPrompt(workshopController));
                    }
                    return;
                }

                if (pressedLmb && hitTarget is ShelfPartPickup shelfTarget)
                {
                    if (shelfTarget.CurrentShelfPart != null && shelfTarget.CurrentShelfPart.IsRestingOnShelf)
                    {
                        workshopController.GrabLoosePart(shelfTarget.CurrentShelfPart, GrabInputMode.HoldLeftMouse, trackLiveMouseButton: true);
                    }
                    else
                    {
                        shelfTarget.Interact(workshopController);
                    }

                    if (workshopController.IsCarryingPhysicsPart && workshopController.PhysicsCarrier != null)
                    {
                        PublishPromptIfChanged(true, workshopController.PhysicsCarrier.GetCarryPromptText(), false);
                    }
                    else
                    {
                        PublishPromptIfChanged(true, hitTarget.GetInteractPrompt(workshopController), hitTarget.IsWarningPrompt(workshopController));
                    }
                    return;
                }

                if (pressedE)
                {
                    hitTarget.Interact(workshopController);
                    if (workshopController.IsCarryingPhysicsPart && workshopController.PhysicsCarrier != null)
                    {
                        PublishPromptIfChanged(true, workshopController.PhysicsCarrier.GetCarryPromptText(), false);
                    }
                    else
                    {
                        PublishPromptIfChanged(true, hitTarget.GetInteractPrompt(workshopController), hitTarget.IsWarningPrompt(workshopController));
                    }
                }
                return;
            }

            if (workshopController.IsPhysicsCarryMode)
            {
                ContraptionPart aimedWelded = buildManager != null ? buildManager.RaycastBuildPart() : null;
                if (aimedWelded != null)
                {
                    string partName = aimedWelded.PartData != null ? aimedWelded.PartData.DisplayName : aimedWelded.InstanceId;
                    FakeSpecSticker appliedSticker = FakeSpecSticker.FindAppliedOnPart(aimedWelded);

                    if (appliedSticker != null)
                    {
                        PublishPromptIfChanged(true, $"[X] ลอกสติ๊กเกอร์ปลอม ({appliedSticker.GradeDisplayName}) ออกจาก {partName}  •  [C] เดินสาย  •  [Tab] ขับทดสอบ", false);
                        if (kb != null && kb.xKey.wasPressedThisFrame)
                        {
                            appliedSticker.Peel();
                        }
                        return;
                    }

                    PublishPromptIfChanged(true, $"[X] ถอดเชื่อม {partName}  •  [C] เดินสาย  •  [Tab] ขับทดสอบ", false);

                    if (kb != null && kb.xKey.wasPressedThisFrame && workshopController.PhysicsCarrier != null)
                    {
                        workshopController.PhysicsCarrier.TryUnweldPart(aimedWelded);
                    }
                    return;
                }

                // Idle (not aiming at any interactable while walking / dragging nothing): hide the prompt bar.
                PublishPromptIfChanged(false, string.Empty, false);
                return;
            }

            if (workshopController.SelectedPart != null)
            {
                PublishPromptIfChanged(true, "คลิกซ้าย วาง  •  Q/E หมุน  •  คลิกขวา เก็บ/ถอด  •  [T] เดินสาย  •  [Tab] ขับทดสอบ", false);
            }
            else
            {
                PublishPromptIfChanged(false, string.Empty, false);
            }
        }

        private void UpdateDriveModePrompt()
        {
            if (workshopController.IsSeated)
            {
                PublishPromptIfChanged(true, "WASD ขับรถ  •  Space เบรก  •  V มุมกล้อง  •  [F] ลงจากรถ  •  [Tab] ประกอบรถ", false);
                return;
            }

            if (interactCamera != null)
            {
                Ray ray = interactCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                int contraptionMask = 1 << GameLayers.Contraption;
                if (Physics.Raycast(ray, out RaycastHit hit, vehicleInteractDistance, contraptionMask, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider.GetComponentInParent<SeatController>() != null)
                    {
                        PublishPromptIfChanged(true, "[F] นั่งเบาะคนขับ", false);
                        return;
                    }

                    if (hit.collider.GetComponentInParent<ControlSwitchController>() != null)
                    {
                        PublishPromptIfChanged(true, "[F] สับสวิตช์ควบคุม", false);
                        return;
                    }
                }
            }

            // Not seated and not aiming at a seat/switch: hide the prompt bar while driving/walking around.
            PublishPromptIfChanged(false, string.Empty, false);
        }

        private static string LocalizeBinding(string bindingName)
        {
            switch (bindingName)
            {
                case InputBindings.Throttle: return "คันเร่ง";
                case InputBindings.Steer: return "เลี้ยว";
                case InputBindings.Brake: return "เบรก";
                case InputBindings.Action1: return "แอคชัน 1";
                case InputBindings.Action2: return "แอคชัน 2";
                case InputBindings.Winch: return "รอกกว้าน";
                case InputBindings.Horn: return "แตร";
                case InputBindings.Lights: return "ไฟหน้า";
                case InputBindings.Toggle: return "สวิตช์";
                default: return bindingName ?? string.Empty;
            }
        }

        private IWorkshopInteractable RaycastInteractable()
        {
            if (interactCamera == null)
            {
                return null;
            }

            Ray ray = interactCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            int mask = ~(1 << GameLayers.Player);
            if (Physics.Raycast(ray, out RaycastHit hit, interactDistance, mask, QueryTriggerInteraction.Ignore))
            {
                IWorkshopInteractable interactable = hit.collider.GetComponentInParent<IWorkshopInteractable>();
                if (interactable != null && interactable.CanInteract(workshopController))
                {
                    return interactable;
                }
            }

            return null;
        }

        private void ClearInteractTarget()
        {
            currentInteractable = null;
            buildManager?.SetInteractableAimOverride(false);
        }

        private void PublishPromptIfChanged(bool hasPrompt, string text, bool isWarning)
        {
            string normalized = text ?? string.Empty;
            if (hasPrompt == lastHasPrompt && normalized == lastPromptText && isWarning == lastPromptWarning)
            {
                return;
            }

            lastHasPrompt = hasPrompt;
            lastPromptText = normalized;
            lastPromptWarning = isWarning;
            EventBus.Publish(new InteractPromptChangedEvent(hasPrompt, normalized, isWarning));
        }
    }
}

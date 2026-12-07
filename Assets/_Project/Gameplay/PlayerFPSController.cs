using ITGI.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ITGI.Gameplay
{
    /// <summary>
    /// First-Person workshop character controller using CharacterController and the New Input System.
    /// Supports WASD movement, sprint, jump, smooth mouse look, and Alt/Esc cursor unlock for HUD interaction.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerFPSController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform cameraPivot;

        [Header("Movement")]
        [SerializeField] private float walkSpeed = 6f;
        [SerializeField] private float sprintSpeed = 10f;
        [SerializeField] private float jumpHeight = 1.5f;
        [SerializeField] private float gravity = -22f;

        [Header("Look")]
        [SerializeField] private float mouseSensitivity = 0.14f;
        [SerializeField] private float touchLookSensitivity = 0.25f;
        [SerializeField] private float minPitch = -85f;
        [SerializeField] private float maxPitch = 85f;
        [SerializeField] private bool lockCursorOnStart = true;
        [SerializeField] private bool pauseOwnsEscape;

        private CharacterController characterController;
        private Vector3 velocity;
        private float pitch;
        private float jumpBufferTimer;
        private bool cursorLockDesired;
        private bool tempCursorUnlock;
        private bool movementAndLookEnabled = true;
        private bool lookInputSuppressed;

        public Transform CameraPivot => cameraPivot;
        public bool IsCursorLocked => Cursor.lockState == CursorLockMode.Locked;
        public bool MovementAndLookEnabled
        {
            get => movementAndLookEnabled;
            set => movementAndLookEnabled = value;
        }
        public bool LookInputSuppressed
        {
            get => lookInputSuppressed;
            set => lookInputSuppressed = value;
        }

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            if (cameraPivot == null)
            {
                Camera childCam = GetComponentInChildren<Camera>();
                if (childCam != null)
                {
                    cameraPivot = childCam.transform;
                }
            }

            gameObject.layer = GameLayers.Player;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<MobileControlsModeChangedEvent>(OnMobileControlsModeChanged);
        }

        private void Start()
        {
            cursorLockDesired = lockCursorOnStart;
            ApplyCursorState();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<MobileControlsModeChangedEvent>(OnMobileControlsModeChanged);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnMobileControlsModeChanged(MobileControlsModeChangedEvent evt)
        {
            ApplyCursorState();
        }

        private void Update()
        {
            if (MobileInputBridge.IsMobileControlsActive && Cursor.lockState == CursorLockMode.Locked)
            {
                ApplyCursorState();
            }

            HandleCursorToggle();
            if (!movementAndLookEnabled)
            {
                return;
            }

            HandleLook();
            HandleMovement();
        }

        public void ConfigureCameraPivot(Transform pivot)
        {
            cameraPivot = pivot;
        }

        public void SetPauseOwnsEscape(bool ownsEscape)
        {
            pauseOwnsEscape = ownsEscape;
        }

        public void SetCursorLocked(bool locked)
        {
            cursorLockDesired = locked;
            tempCursorUnlock = false;
            ApplyCursorState();
        }

        public void ToggleCursorLock()
        {
            SetCursorLocked(!cursorLockDesired);
        }

        private void HandleCursorToggle()
        {
            // When a UI modal has explicitly disabled player control and unlocked the cursor,
            // let the modal own Escape so closing it doesn't fight cursor lock state.
            if (!movementAndLookEnabled && !cursorLockDesired)
            {
                return;
            }

            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return;
            }

            if (!pauseOwnsEscape && kb.escapeKey.wasPressedThisFrame)
            {
                cursorLockDesired = !cursorLockDesired;
                tempCursorUnlock = false;
                ApplyCursorState();
            }

            bool altPressed = kb.leftAltKey.isPressed || kb.rightAltKey.isPressed;
            if (cursorLockDesired && altPressed != tempCursorUnlock)
            {
                tempCursorUnlock = altPressed;
                ApplyCursorState();
            }
        }

        private void ApplyCursorState()
        {
            if (MobileInputBridge.IsMobileControlsActive)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                return;
            }

            bool shouldLock = cursorLockDesired && !tempCursorUnlock;
            Cursor.lockState = shouldLock ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !shouldLock;
        }

        private void HandleLook()
        {
            if (lookInputSuppressed || cameraPivot == null)
            {
                return;
            }

            bool mobileActive = MobileInputBridge.IsMobileControlsActive;
            if (mobileActive && MobileInputBridge.FreeRotateHeld)
            {
                return;
            }

            float yawDelta = 0f;
            float pitchDelta = 0f;
            bool hasLookInput = false;

            if (IsCursorLocked)
            {
                Mouse mouse = Mouse.current;
                if (mouse != null)
                {
                    Vector2 delta = mouse.delta.ReadValue();
                    if (delta.sqrMagnitude > 0.0001f)
                    {
                        yawDelta += delta.x * mouseSensitivity;
                        pitchDelta += delta.y * mouseSensitivity;
                        hasLookInput = true;
                    }
                }
            }

            if (mobileActive)
            {
                Vector2 touchDelta = MobileInputBridge.ConsumeLookDelta();
                if (touchDelta.sqrMagnitude > 0.0001f)
                {
                    yawDelta += touchDelta.x * touchLookSensitivity;
                    pitchDelta += touchDelta.y * touchLookSensitivity;
                    hasLookInput = true;
                }
            }

            if (!hasLookInput)
            {
                return;
            }

            transform.Rotate(Vector3.up, yawDelta, Space.World);
            pitch = Mathf.Clamp(pitch - pitchDelta, minPitch, maxPitch);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void HandleMovement()
        {
            if (characterController == null)
            {
                return;
            }

            Keyboard kb = Keyboard.current;
            float moveX = 0f;
            float moveZ = 0f;
            bool sprint = false;
            bool jumpPressed = false;

            if (kb != null)
            {
                if (kb.aKey.isPressed) moveX -= 1f;
                if (kb.dKey.isPressed) moveX += 1f;
                if (kb.sKey.isPressed) moveZ -= 1f;
                if (kb.wKey.isPressed) moveZ += 1f;
                sprint = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                jumpPressed = kb.spaceKey.wasPressedThisFrame;
            }

            if (MobileInputBridge.IsMobileControlsActive)
            {
                Vector2 mobileMove = MobileInputBridge.MoveAxis;
                moveX = Mathf.Clamp(moveX + mobileMove.x, -1f, 1f);
                moveZ = Mathf.Clamp(moveZ + mobileMove.y, -1f, 1f);
                if (mobileMove.magnitude > 0.85f)
                {
                    sprint = true;
                }

                if (MobileInputBridge.ConsumeJumpPressed())
                {
                    jumpPressed = true;
                }
            }

            if (jumpPressed)
            {
                jumpBufferTimer = 0.12f;
            }
            else if (jumpBufferTimer > 0f)
            {
                jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - Time.deltaTime);
            }

            Vector3 moveDir = transform.right * moveX + transform.forward * moveZ;
            if (moveDir.sqrMagnitude > 1f)
            {
                moveDir.Normalize();
            }

            float speed = sprint ? sprintSpeed : walkSpeed;

            if (characterController.isGrounded)
            {
                if (velocity.y < 0f)
                {
                    velocity.y = -2f;
                }

                if (jumpBufferTimer > 0f)
                {
                    velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                    jumpBufferTimer = 0f;
                }
            }

            velocity.y += gravity * Time.deltaTime;
            characterController.Move((moveDir * speed + velocity) * Time.deltaTime);
        }
    }
}

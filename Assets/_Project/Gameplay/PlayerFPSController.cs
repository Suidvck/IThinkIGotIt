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
        [SerializeField] private float minPitch = -85f;
        [SerializeField] private float maxPitch = 85f;
        [SerializeField] private bool lockCursorOnStart = true;
        [SerializeField] private bool pauseOwnsEscape;

        private CharacterController characterController;
        private Vector3 velocity;
        private float pitch;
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

        private void Start()
        {
            cursorLockDesired = lockCursorOnStart;
            ApplyCursorState();
        }

        private void OnDisable()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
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
            bool shouldLock = cursorLockDesired && !tempCursorUnlock;
            Cursor.lockState = shouldLock ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !shouldLock;
        }

        private void HandleLook()
        {
            if (lookInputSuppressed || !IsCursorLocked || cameraPivot == null)
            {
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return;
            }

            Vector2 delta = mouse.delta.ReadValue();
            float yawDelta = delta.x * mouseSensitivity;
            float pitchDelta = delta.y * mouseSensitivity;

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

            Vector3 moveDir = transform.right * moveX + transform.forward * moveZ;
            if (moveDir.sqrMagnitude > 1f)
            {
                moveDir.Normalize();
            }

            float speed = sprint ? sprintSpeed : walkSpeed;
            characterController.Move(moveDir * (speed * Time.deltaTime));

            if (characterController.isGrounded)
            {
                if (velocity.y < 0f)
                {
                    velocity.y = -2f;
                }

                if (jumpPressed)
                {
                    velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                }
            }

            velocity.y += gravity * Time.deltaTime;
            characterController.Move(velocity * Time.deltaTime);
        }
    }
}

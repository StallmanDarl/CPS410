
using UnityEngine;

namespace ArchivesBeneath
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(ArchivesPlayerInput))]
    public class ArchivesFirstPersonController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform cameraRoot;

        [Header("Movement")]
        [SerializeField] private float walkSpeed = 5f;
        [SerializeField] private float sprintSpeed = 8f;
        [SerializeField] private float jumpHeight = 1.5f;
        [SerializeField] private float gravity = -20f;

        [Header("Mouse Look")]
        [SerializeField] private float mouseSensitivity = 0.08f;
        [SerializeField] private float minimumPitch = -85f;
        [SerializeField] private float maximumPitch = 85f;

        private CharacterController characterController;
        private ArchivesPlayerInput playerInput;

        private float verticalVelocity;
        private float cameraPitch;

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            playerInput = GetComponent<ArchivesPlayerInput>();
        }

        private void Start()
        {
            LockCursor();
        }

        private void Update()
        {
            if (cameraRoot == null)
                return;

            HandleLook();
            HandleMovement();

            if (playerInput.PausePressed)
                ToggleCursor();
        }

        private void HandleLook()
        {
            if (Cursor.lockState != CursorLockMode.Locked)
                return;

            Vector2 look = playerInput.Look * mouseSensitivity;

            transform.Rotate(Vector3.up * look.x);

            cameraPitch -= look.y;
            cameraPitch = Mathf.Clamp(cameraPitch, minimumPitch, maximumPitch);

            cameraRoot.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
        }

        private void HandleMovement()
        {
            Vector2 input = playerInput.Move;

            Vector3 direction =
                transform.right * input.x +
                transform.forward * input.y;

            direction = Vector3.ClampMagnitude(direction, 1f);

            float speed = playerInput.SprintHeld
                ? sprintSpeed
                : walkSpeed;

            if (characterController.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f;

            if (characterController.isGrounded && playerInput.JumpPressed)
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }

            verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = direction * speed;
            velocity.y = verticalVelocity;

            characterController.Move(velocity * Time.deltaTime);
        }

        public void LockCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public void UnlockCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void ToggleCursor()
        {
            if (Cursor.lockState == CursorLockMode.Locked)
                UnlockCursor();
            else
                LockCursor();
        }
    }
}
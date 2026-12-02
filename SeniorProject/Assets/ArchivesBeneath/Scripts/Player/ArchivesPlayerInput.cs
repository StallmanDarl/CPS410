
using UnityEngine;
using UnityEngine.InputSystem;

namespace ArchivesBeneath
{
    public class ArchivesPlayerInput : MonoBehaviour
    {
        [Header("Input Actions")]
        [SerializeField] private InputActionAsset actions;

        private InputActionMap playerMap;
        private InputAction moveAction;
        private InputAction lookAction;
        private InputAction jumpAction;
        private InputAction sprintAction;
        private InputAction interactAction;
        private InputAction pauseAction;

        public Vector2 Move => moveAction != null
            ? moveAction.ReadValue<Vector2>() : Vector2.zero;

        public Vector2 Look => lookAction != null
            ? lookAction.ReadValue<Vector2>() : Vector2.zero;

        public bool JumpPressed => jumpAction != null && jumpAction.WasPressedThisFrame();
        public bool SprintHeld => sprintAction != null && sprintAction.IsPressed();
        public bool InteractPressed => interactAction != null && interactAction.WasPressedThisFrame();
        public bool PausePressed => pauseAction != null && pauseAction.WasPressedThisFrame();

        private void Awake()
        {
            if (actions == null)
            {
                Debug.LogError("ArchivesPlayerInput: Assign ArchivesInputActions.", this);
                enabled = false;
                return;
            }

            playerMap = actions.FindActionMap("Player", true);
            moveAction = playerMap.FindAction("Move", true);
            lookAction = playerMap.FindAction("Look", true);
            jumpAction = playerMap.FindAction("Jump", true);
            sprintAction = playerMap.FindAction("Sprint", true);
            interactAction = playerMap.FindAction("Interact", true);
            pauseAction = playerMap.FindAction("Pause", true);
        }

        private void OnEnable()
        {
            if (playerMap != null)
                playerMap.Enable();
        }

        private void OnDisable()
        {
            if (playerMap != null)
                playerMap.Disable();
        }
    }
}

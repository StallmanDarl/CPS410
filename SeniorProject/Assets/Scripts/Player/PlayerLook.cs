using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(PlayerInputHandler))]
public class PlayerLook : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private QuestionUI questionUI;

    [Header("Mouse Settings")]
    [SerializeField] private float lookSensitivity = 0.1f;
    [SerializeField] private float minimumPitch = -80f;
    [SerializeField] private float maximumPitch = 80f;

    private PlayerInputHandler inputHandler;
    private float cameraPitch;

    private void Awake()
    {
        inputHandler = GetComponent<PlayerInputHandler>();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (!IsOwner)
            return;

        if (PlayerStateController.GameHasStarted && !GameManager.IsGameplayBlocked)
        {
            LockCursor();
        }
    }

    private void Update()
    {
        if (!IsOwner)
            return;

        if (!PlayerStateController.GameHasStarted ||
            GameManager.IsGameplayBlocked ||
            (questionUI != null && questionUI.IsOpen))
        {
            return;
        }

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            LockCursor();
        }

        HandleLook();
    }

    private void HandleLook()
    {
        Vector2 lookInput = inputHandler.LookInput;

        transform.Rotate(
            Vector3.up * lookInput.x * lookSensitivity
        );

        cameraPitch -= lookInput.y * lookSensitivity;

        cameraPitch = Mathf.Clamp(
            cameraPitch,
            minimumPitch,
            maximumPitch
        );

        if (cameraPivot != null)
        {
            cameraPivot.localRotation =
                Quaternion.Euler(cameraPitch, 0f, 0f);
        }
    }

    private void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}
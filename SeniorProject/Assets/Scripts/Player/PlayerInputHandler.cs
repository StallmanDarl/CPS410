using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputHandler : NetworkBehaviour
{
    public Vector2 MoveInput { get; private set; }
    public Vector2 LookInput { get; private set; }

    public bool SprintHeld { get; private set; }
    public bool JumpPressed { get; private set; }
    public bool AttackPressed { get; private set; }

    public void OnMove(InputAction.CallbackContext context)
    {
        if (!IsOwner || !PlayerStateController.GameHasStarted) return;

        if (context.canceled)
        {
            MoveInput = Vector2.zero;
            return;
        }

        MoveInput = context.ReadValue<Vector2>();
    }

    public void OnLook(InputAction.CallbackContext context)
    {
        if (!IsOwner || !PlayerStateController.GameHasStarted) return;

        if (context.canceled)
        {
            LookInput = Vector2.zero;
            return;
        }

        LookInput = context.ReadValue<Vector2>();
    }

    public void OnSprint(InputAction.CallbackContext context)
    {
        if (!IsOwner || !PlayerStateController.GameHasStarted) return;
        SprintHeld = context.ReadValueAsButton();
    }

    public void OnJump(InputAction.CallbackContext context)
    {
        if (!IsOwner || !PlayerStateController.GameHasStarted) return;

        if (context.performed)
            JumpPressed = true;
    }

    public void OnAttack(InputAction.CallbackContext context)
    {
        if (!IsOwner || !PlayerStateController.GameHasStarted) return;

        if (context.performed)
            AttackPressed = true;
    }

    public void ClearOneFrameInputs()
    {
        JumpPressed = false;
        AttackPressed = false;
    }
}
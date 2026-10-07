using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputHandler : MonoBehaviour
{
    // Stores the player's movement input.
    public Vector2 MoveInput { get; private set; }

    // Stores the player's mouse/controller look input.
    public Vector2 LookInput { get; private set; }

    // True while the player is holding the sprint button.
    public bool SprintHeld { get; private set; }

    // True when the player presses the jump button.
    public bool JumpPressed { get; private set; }

    // True when the player presses the attack button.
    public bool AttackPressed { get; private set; }

    public void OnMove(InputAction.CallbackContext context)
    {
        MoveInput = context.ReadValue<Vector2>();
    }

    public void OnLook(InputAction.CallbackContext context)
    {
        LookInput = context.ReadValue<Vector2>();
    }

    public void OnSprint(InputAction.CallbackContext context)
    {
        SprintHeld = context.ReadValueAsButton();
    }

    public void OnJump(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            JumpPressed = true;
        }
    }

    public void OnAttack(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            AttackPressed = true;
        }
    }

    // Called after the movement script has processed the one-frame inputs.
    public void ClearOneFrameInputs()
    {
        JumpPressed = false;
        AttackPressed = false;
    }
}
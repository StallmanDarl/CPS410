using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerInputHandler))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float sprintSpeed = 8f;

    [Header("Jump")]
    [SerializeField] private float jumpHeight = 1.5f;

    [Header("Gravity")]
    [SerializeField] private float gravity = -20f;

    private CharacterController controller;
    private PlayerInputHandler inputHandler;

    private Vector3 verticalVelocity;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        inputHandler = GetComponent<PlayerInputHandler>();
    }

    private void Update()
    {
        HandleMovement();
        HandleGravity();
        HandleJump();

        ApplyMovement();

        inputHandler.ClearOneFrameInputs();
    }

    private void HandleMovement()
    {
        Vector2 input = inputHandler.MoveInput;

        // Convert the 2D input into a 3D movement direction.
        Vector3 moveDirection = new Vector3(input.x, 0f, input.y);

        // Prevent diagonal movement from being faster.
        moveDirection = Vector3.ClampMagnitude(moveDirection, 1f);

        // Move relative to the direction the player is facing.
        moveDirection = transform.TransformDirection(moveDirection);

        float currentSpeed = inputHandler.SprintHeld
            ? sprintSpeed
            : walkSpeed;

        // Store the horizontal movement.
        horizontalMovement = moveDirection * currentSpeed;
    }

    private Vector3 horizontalMovement;

    private void HandleGravity()
    {
        if (controller.isGrounded && verticalVelocity.y < 0f)
        {
            // Keeps the player grounded instead of accumulating downward speed.
            verticalVelocity.y = -2f;
        }

        verticalVelocity.y += gravity * Time.deltaTime;
    }

    private void HandleJump()
    {
        if (!inputHandler.JumpPressed)
        {
            return;
        }

        if (!controller.isGrounded)
        {
            return;
        }

        // Calculate the initial upward velocity required for the jump height.
        verticalVelocity.y = Mathf.Sqrt(
            jumpHeight * -2f * gravity
        );
    }

    private void ApplyMovement()
    {
        Vector3 finalMovement = horizontalMovement + verticalVelocity;

        // CharacterController.Move expects a movement delta,
        // so multiply velocity by Time.deltaTime.
        controller.Move(finalMovement * Time.deltaTime);
    }
}
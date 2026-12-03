using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerInputHandler))]
public class PlayerMovement : NetworkBehaviour
{
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float sprintSpeed = 8f;

    [Header("Jump")]
    [SerializeField] private float jumpHeight = 1.5f;

    [Header("Gravity")]
    [SerializeField] private float gravity = -20f;

    [Header("Interaction")]
    [SerializeField] private QuestionUI questionUI;

    private CharacterController controller;
    private PlayerInputHandler inputHandler;

    private Vector3 verticalVelocity;
    private Vector3 horizontalMovement;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        inputHandler = GetComponent<PlayerInputHandler>();
    }

    private void Update()
    {
        if (!IsOwner)
            return;

        if (GameManager.IsGameplayBlocked || (questionUI != null && questionUI.IsOpen))
        {
            inputHandler.ClearOneFrameInputs();
            return;
        }

        HandleMovement();
        HandleGravity();
        HandleJump();
        ApplyMovement();

        inputHandler.ClearOneFrameInputs();
    }

    private void HandleMovement()
    {
        Vector2 input = inputHandler.MoveInput;

        Vector3 moveDirection =
            new Vector3(input.x, 0f, input.y);

        moveDirection = Vector3.ClampMagnitude(moveDirection, 1f);
        moveDirection = transform.TransformDirection(moveDirection);

        float currentSpeed = inputHandler.SprintHeld
            ? sprintSpeed
            : walkSpeed;

        horizontalMovement = moveDirection * currentSpeed;
    }

    private void HandleGravity()
    {
        if (controller.isGrounded && verticalVelocity.y < 0f)
            verticalVelocity.y = -2f;

        verticalVelocity.y += gravity * Time.deltaTime;
    }

    private void HandleJump()
    {
        if (!inputHandler.JumpPressed || !controller.isGrounded)
            return;

        verticalVelocity.y = Mathf.Sqrt(
            jumpHeight * -2f * gravity
        );
    }

    private void ApplyMovement()
    {
        Vector3 finalMovement =
            horizontalMovement + verticalVelocity;

        controller.Move(finalMovement * Time.deltaTime);
    }
}
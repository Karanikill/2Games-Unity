using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerInput))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Движение")]
    public float moveSpeed = 5f;
    public float rotationSpeed = 12f;
    public bool allowDepthMovement = true;

    [Header("Прыжок и гравитация")]
    public float jumpHeight = 1.6f;
    public float gravity = -20f;

    private CharacterController controller;
    private Transform camTransform;
    private Vector2 moveInput;
    private Vector3 velocity;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (Camera.main != null) camTransform = Camera.main.transform;
    }

    // Вызывается автоматически компонентом Player Input (Action: Move)
    public void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();
    }

    // Вызывается автоматически компонентом Player Input (Action: Jump)
    public void OnJump(InputValue value)
    {
        if (value.isPressed && controller.isGrounded)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }
    }

    private void Update()
    {
        Vector3 right = camTransform != null ? camTransform.right : Vector3.right;
        Vector3 forward = camTransform != null ? camTransform.forward : Vector3.forward;
        right.y = 0f;
        forward.y = 0f;
        right.Normalize();
        forward.Normalize();

        Vector3 moveDir = right * moveInput.x;
        if (allowDepthMovement)
        {
            moveDir += forward * moveInput.y;
            if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();
        }

        if (moveDir.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDir);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
        }

        if (controller.isGrounded && velocity.y < 0f)
        {
            velocity.y = -2f;
        }

        velocity.y += gravity * Time.deltaTime;

        Vector3 finalMove = (moveDir * moveSpeed) + Vector3.up * velocity.y;
        controller.Move(finalMove * Time.deltaTime);
    }
}
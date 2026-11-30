using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float jumpHeight = 2f;
    [SerializeField] private float gravity = -20f;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundDistance = 0.4f;
    [SerializeField] private LayerMask groundMask;

    private CharacterController controller;
    private Vector3 velocity;
    private bool isGrounded;

    public bool IsGrounded { get { return isGrounded; } }

    void Start()
    {
        controller = GetComponent<CharacterController>();
        if (groundCheck == null)
        {
            Debug.LogError("Assign a groundCheck object under the player feet!");
        }
    }

    void Update()
    {
        if (controller == null) controller = GetComponent<CharacterController>();
        if (controller == null || !controller.enabled) return;

        // Do not move while on the home screen, paused, or while driving the boat.
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
        if (BoatController.IsControlling) return;

        // --- Ground Check ---
        if (groundCheck != null)
        {
            isGrounded = Physics.CheckSphere(groundCheck.position, groundDistance, groundMask);
        }

        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
        }

        // --- Movement (joystick or keyboard) ---
        Vector2 stick = MobileInput.Move;
        float x;
        float z;

        if (stick.magnitude > 0.08f)
        {
            x = stick.x;
            z = stick.y;
        }
        else
        {
            x = Input.GetAxis("Horizontal");
            z = Input.GetAxis("Vertical");
        }

        Vector3 move = transform.right * x + transform.forward * z;
        if (move.sqrMagnitude > 1f) move.Normalize();
        controller.Move(move * moveSpeed * Time.deltaTime);

        // --- Jump ---
        bool jumpPressed = Input.GetButtonDown("Jump");
        if (MobileInput.JumpRequested)
        {
            MobileInput.JumpRequested = false;
            jumpPressed = true;
        }

        if (jumpPressed && isGrounded)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        // --- Apply Gravity ---
        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }

    public void ResetVerticalVelocity()
    {
        velocity.y = -2f;
    }
}

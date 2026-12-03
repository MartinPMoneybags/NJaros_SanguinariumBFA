using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed;
    public float walkSpeed;
    public float sprintSpeed;
    public float crouchSpeed;

    public float groundDrag;

    [Header("Crouching")]
    public float crouchYScale;
    private float startYScale;

    public PlayerCam playerCam;
    public float standCamHeight;
    public float crouchCamHeight;

    [Header("Ground Check")]
    public float playerHeight;
    public LayerMask whatIsGround;
    bool grounded;

    public Transform orientation;

    float horizontalInput;
    float verticalInput;

    Vector3 moveDirection;

    Rigidbody rb;
    private CapsuleCollider capsule;
    private bool wasGrounded;

    [Header("Stairs")]
    [SerializeField] private float maxStepheight = 0.4f;
    [SerializeField] private float stepCheckDistance = 0.6f;
    [SerializeField] private float stepSmooth = 0.1f;

    [Header("Jumping")]
    public float jumpForce;
    public float jumpCooldown;
    public float airMultiplier;
    public float fallGravityMultiplier = 2.5f;
    private bool readyToJump = true;

    private void Start()
    { 
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;

        capsule = GetComponentInChildren<CapsuleCollider>();

        startYScale = transform.localScale.y;
    }

    private void Update()
    {
        // ground check
        Bounds b = capsule.bounds;
        grounded = Physics.Raycast(b.center, Vector3.down, out RaycastHit groundHit, b.extents.y +0.1f, whatIsGround, QueryTriggerInteraction.Ignore);
        if (grounded != wasGrounded)
        {
            Debug.Log("grounded: " + grounded + (grounded ? " on " + groundHit.collider.name : ""));
            wasGrounded = grounded;
        }

        MyInput();
        SpeedControl();
        StateHandler();

        // handle drag
        if (grounded)
            rb.linearDamping = groundDrag;
        else
            rb.linearDamping = 0;
    }

    private void FixedUpdate()
    {
        MovePlayer();
        StepClimb();
        ApplyExtraGravity();
    }

    private void MyInput()
    {
        var keyboard = Keyboard.current;

        horizontalInput = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
        verticalInput = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);

        if (keyboard.spaceKey.wasPressedThisFrame && readyToJump && grounded && !keyboard.leftCtrlKey.isPressed)
        {
            readyToJump = false;
            Jump();
            Invoke(nameof(ResetJump), jumpCooldown);
        }
    }

    private void MovePlayer()
    {
        // calculate movement direction
        moveDirection = orientation.forward * verticalInput + orientation.right * horizontalInput;

        float multiplier = grounded ? 10f : 10f * airMultiplier;
        rb.AddForce(moveDirection.normalized * moveSpeed * multiplier, ForceMode.Force);
    }

    private void SpeedControl()
    {
        Vector3 flatVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

        //limit velocity if needed
        if(flatVel.magnitude > moveSpeed)
        {
            Vector3 limitedVel = flatVel.normalized * moveSpeed;
            rb.linearVelocity = new Vector3(limitedVel.x, rb.linearVelocity.y, limitedVel.z);
        }
    }

    private void StateHandler()
    { 
        // Crouching
        if (Keyboard.current.leftCtrlKey.isPressed)
        {
            moveSpeed = crouchSpeed;
            transform.localScale = new Vector3(transform.localScale.x, crouchYScale, transform.localScale.z);
            playerCam.SetCrouchHeight(crouchCamHeight);
        }
        // Sprinting 
        else if (Keyboard.current.leftShiftKey.isPressed && grounded)
        {
            moveSpeed = sprintSpeed;
            transform.localScale = new Vector3(transform.localScale.x, startYScale, transform.localScale.z);
            playerCam.SetCrouchHeight(standCamHeight);
        }
        // Walking
        else
        {
            moveSpeed = walkSpeed;
            transform.localScale = new Vector3(transform.localScale.x, startYScale, transform.localScale.z);
            playerCam.SetCrouchHeight(standCamHeight);
        }
    }

    private void StepClimb()
    {
        if (!grounded || moveDirection.sqrMagnitude < 0.01f)
            return;

        Vector3 dir = moveDirection.normalized;
        Vector3 feet = transform.position + Vector3.down * (playerHeight * 0.5f - 0.05f);

        // something low in front of us...
        if (Physics.Raycast(feet, dir, stepCheckDistance, whatIsGround))
        {
            // ...but open space at step height, so it's a step and not a wall
            if (!Physics.Raycast(feet + Vector3.up * maxStepheight, dir, stepCheckDistance, whatIsGround))
                rb.position += Vector3.up * stepSmooth;
        }
    }

    private void Jump()
    {
        // reset verticle velocity so every jump is the same height
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        rb.AddForce(transform.up * jumpForce, ForceMode.Impulse);
    }

    private void ResetJump()
    {
        readyToJump = true;
    }

    private void ApplyExtraGravity()
    {
        if (!grounded && rb.linearVelocity.y < 0f)
            rb.AddForce(Physics.gravity * (fallGravityMultiplier - 1f), ForceMode.Acceleration);
    }
}

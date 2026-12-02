using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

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

    [Header("Stairs")]
    [SerializeField] private float maxStepheight = 0.4f;
    [SerializeField] private float stepCheckDistance = 0.6f;
    [SerializeField] private float stepSmooth = 0.1f;

    private void Start()
    { 
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;

        startYScale = transform.localScale.y;
    }

    private void Update()
    {
        // ground check
        grounded = Physics.Raycast(transform.position, Vector3.down, playerHeight * 0.5f + 0.2f, whatIsGround);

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
    }

    private void MyInput()
    {
        var keyboard = Keyboard.current;

        horizontalInput = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
        verticalInput = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
    }

    private void MovePlayer()
    {
        // calculate movement direction
        moveDirection = orientation.forward * verticalInput + orientation.right * horizontalInput;

        rb.AddForce(moveDirection.normalized * moveSpeed * 10f, ForceMode.Force);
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
}

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Rigidbody))]
public class playerMovementScript : MonoBehaviour
{
    [Header("Basic Initialization Parameters")]
    [SerializeField] private float maxSpeed;
    [SerializeField] private float groundForce;
    [SerializeField] private float airForce;
    [SerializeField] private float groundCheckDistance;
    [SerializeField] private float groundAngleThreshhold;
    [SerializeField] private LayerMask groundLayer;

    [Header("Jump Related Parameters")]
    [SerializeField] private float groundDamping;
    [SerializeField] private float airDamping;
    [SerializeField] private float jumpForce;
    [SerializeField] private float maxJumpSpeed;
    [SerializeField] private float highJumpGravity;
    [SerializeField] private float gravityMultiplier;

    private CapsuleCollider[] cols;
    private CapsuleCollider col;
    private Rigidbody rb;
    private Vector2 moveInput;
    private Vector3 move;
    private Camera playerCamera;
    private RaycastHit hit;

    private bool isGrounded;
    private bool isSloped;
    private bool jumpQueued;
    private bool jumpHeld;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;
        cols = GetComponents<CapsuleCollider>();
        col = cols[0];
        playerCamera = Camera.main;
    }

    void Update()
    {
        move = transform.right * moveInput.x + transform.forward * moveInput.y;
        CheckGround();
        if (jumpQueued && isGrounded)
        {
            jumpQueued = false;
            Jump();
        }
    }

    void FixedUpdate()
    {
        // Adjust damping so grounded movement isn't slippery, but gravity isn't messy
        rb.linearDamping = isGrounded ? groundDamping : airDamping;
        Move();
        if (!isGrounded)
        {
            BetterJumpFeel();
        }
    }

    public void OnMove(InputAction.CallbackContext context)
    {
        moveInput = context.ReadValue<Vector2>();
    }

    public void OnJump(InputAction.CallbackContext context)
    {
        if (context.started)
        {
            jumpQueued = true;
            jumpHeld = true;
        }
        if (context.canceled)
        {
            jumpQueued = false;
            jumpHeld = false;
        }
    }

    private void Move()
    {
        // Assume use of gravity
        rb.useGravity = true;

        if (isGrounded) // Grounded, meaning the player can Jump
        {
            if (isSloped) // Angled, but still jumpable
            {
                // Disabling gravity prevents sliding down without moving
                // Only disabled for this specific case
                rb.useGravity = false;
                // Project movement to be parallel to the slope
                move = Vector3.ProjectOnPlane(move, hit.normal).normalized;
            }
            // Accelerate in desired direction using Grounded force
            rb.AddForce(move * groundForce, ForceMode.Acceleration);
        }
        else // Airborne, no jumping
        {
            // Same accleration, but using Airborne force
            rb.AddForce(move * airForce, ForceMode.Acceleration);
        }

        // Prevent the force from exceeding the max speed
        Vector3 flatVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        if (flatVel.magnitude > maxSpeed)
        {
            Vector3 clampedVel = flatVel.normalized * maxSpeed;
            rb.linearVelocity = new Vector3(clampedVel.x, rb.linearVelocity.y, clampedVel.z);
        }
    }

    private void Jump()
    {
        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);

        // Clamp the jump speed for slopes
        Vector3 flatVel = new Vector3(0f, rb.linearVelocity.y, 0f);
        if (flatVel.magnitude > maxJumpSpeed)
        {
            Vector3 clampedVel = flatVel.normalized * maxSpeed;
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, clampedVel.y, rb.linearVelocity.z);
        }
    }

    private void CheckGround()
    {
        // From the center to the bottom + check distance, radius smaller than frictionless collider
        Vector3 origin = col.bounds.center;
        float castRadius = col.radius * 1.05f;
        float castDist = (col.bounds.extents.y - col.radius) + groundCheckDistance;
        
        if (Physics.SphereCast(origin, castRadius, Vector3.down, out hit, castDist, groundLayer))
        {
            float angle = Vector3.Angle(hit.normal, Vector3.up);
            if (angle <= groundAngleThreshhold)
            {
                isGrounded = true; // Within threshold = Grounded
                if (angle != 0f) // Any amount of angle = Sloped
                {
                    isSloped = true;
                }
            }
            else
            {
                isGrounded = false;
            }
        }
        else // No valid hit = Airborne
        {
            isGrounded = false;
            isSloped = false;
        }

    }

    private void BetterJumpFeel()
    {
        float yVel = rb.linearVelocity.y;
        if (yVel < 0f) // If you're falling, just apply normal gravity
        {
            rb.AddForce(Physics.gravity * (gravityMultiplier - 1f), ForceMode.Acceleration);
        }
        else if (yVel > 0f) // If you're rising from jumping, holding space decreases your gravity
        {
            // bool condition ? valueIfTrue : valueIfFalse
            float mult = jumpHeld ? highJumpGravity : gravityMultiplier;
            rb.AddForce(Physics.gravity * (mult - 1f), ForceMode.Acceleration);
        }
    }

}

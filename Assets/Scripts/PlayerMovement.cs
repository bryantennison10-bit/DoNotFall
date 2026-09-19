using UnityEngine;

// Smooth arcade player movement for Do Not Fall .io.
// Supports both Keyboard (WASD/Arrows/Space) and Mobile Virtual Joystick + Jump Button.
[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 6.5f;
    public float rotationSpeed = 15f;
    public float jumpForce = 7f;

    [Header("Ground Detection")]
    public float groundCheckDistance = 0.35f;
    public LayerMask groundLayers = ~0; // Default all layers

    private Rigidbody rb;
    private Animator animator;
    private bool isGrounded;
    private bool canControl = true;

    // Animator parameter hashes
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int GroundedHash = Animator.StringToHash("Grounded");
    private static readonly int JumpHash = Animator.StringToHash("Jump");

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponent<Animator>();
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        // Lock rotation so character doesn't tip over
        rb.freezeRotation = true;
    }

    public void SetControlEnabled(bool enabled)
    {
        canControl = enabled;
        if (!enabled && rb != null)
        {
            rb.velocity = new Vector3(0, rb.velocity.y, 0);
            UpdateAnimator(0f, isGrounded);
        }
    }

    void Update()
    {
        CheckGrounded();

        if (!canControl || (GameManager.Instance != null && !GameManager.Instance.IsGameActive))
        {
            UpdateAnimator(0f, isGrounded);
            return;
        }

        // Combine Keyboard Input and Virtual Joystick Input
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        Vector2 joy = VirtualJoystick.InputDirection;
        if (joy.sqrMagnitude > 0.01f)
        {
            h = joy.x;
            v = joy.y;
        }

        Vector3 moveDir = new Vector3(h, 0f, v).normalized;
        float inputMagnitude = Mathf.Clamp01(new Vector2(h, v).magnitude);

        // Apply horizontal velocity
        Vector3 targetVel = moveDir * (moveSpeed * inputMagnitude);
        rb.velocity = new Vector3(targetVel.x, rb.velocity.y, targetVel.z);

        // Smooth rotation towards movement direction
        if (moveDir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        // Keyboard Jump
        if (Input.GetKeyDown(KeyCode.Space))
        {
            Jump();
        }

        // Update animation
        UpdateAnimator(inputMagnitude, isGrounded);
    }

    public void Jump()
    {
        if (!canControl || (GameManager.Instance != null && !GameManager.Instance.IsGameActive)) return;

        if (isGrounded)
        {
            rb.velocity = new Vector3(rb.velocity.x, jumpForce, rb.velocity.z);
            isGrounded = false;

            AudioManager.Instance?.PlayJump();

            if (animator != null)
            {
                animator.SetTrigger(JumpHash);
            }
        }
    }

    private void CheckGrounded()
    {
        // SphereCast or Raycast downwards from slightly above character base
        Vector3 origin = transform.position + Vector3.up * 0.2f;
        isGrounded = Physics.Raycast(origin, Vector3.down, groundCheckDistance + 0.2f, groundLayers, QueryTriggerInteraction.Ignore);
    }

    private void UpdateAnimator(float speed, bool grounded)
    {
        if (animator == null) return;

        animator.SetFloat(SpeedHash, speed);
        animator.SetBool(GroundedHash, grounded);
    }

    void OnCollisionStay(Collision col)
    {
        // Ground backup check
        for (int i = 0; i < col.contactCount; i++)
        {
            if (col.contacts[i].normal.y > 0.6f)
            {
                isGrounded = true;
                break;
            }
        }
    }
}

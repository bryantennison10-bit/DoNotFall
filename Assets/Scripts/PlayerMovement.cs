using UnityEngine;

// Smooth arcade player movement for Do Not Fall .io.
// Features smooth running and SUPER LONG, HIGH JUMPS across huge gaps to reach far tiles!
[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed     = 4.6f;
    public float rotationSpeed = 14f;

    [Header("Super Long Jump Settings")]
    [Tooltip("Upward jump force for high athletic soaring jump")]
    public float jumpForce     = 10.5f; // High upward height
    [Tooltip("Forward speed maintained throughout the jump to leap far across multiple tiles!")]
    public float leapSpeed     = 12.0f; // Long distance reach
    public float jumpCooldown  = 0.35f;
    public float fallGravity   = 14.0f; // Smooth floaty airtime

    [Header("Ground Detection")]
    public float groundCheckDistance = 0.25f;
    public LayerMask groundLayers    = ~0;

    [Header("Auto-Jump Settings")]
    [Tooltip("Auto-jumps as soon as there are no tiles in front to walk on")]
    public bool enableAutoJump = true;

    private Rigidbody        rb;
    private CapsuleCollider  capsuleCollider;
    private Animator         animator;
    private bool             isGrounded;
    private float            lastGroundedTime;
    private bool             canControl = true;
    private bool             isEliminated = false;
    private float            lastJumpTime = -10f;
    private Vector3          currentMoveDir;
    private Vector3          airVelocity;

    // Animator parameter hashes
    private static readonly int SpeedHash    = Animator.StringToHash("Speed");
    private static readonly int GroundedHash = Animator.StringToHash("Grounded");
    private static readonly int JumpHash     = Animator.StringToHash("Jump");

    private bool hasSpeedParam    = false;
    private bool hasGroundedParam = false;
    private bool hasJumpParam     = false;

    void Awake()
    {
        // 1. Tag as Player
        try { if (!CompareTag("Player")) tag = "Player"; } catch {}

        // 2. Rigidbody setup
        rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.freezeRotation         = true;
        rb.constraints            = RigidbodyConstraints.FreezeRotation;
        rb.interpolation          = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        // 3. Smooth CapsuleCollider with zero friction
        capsuleCollider = GetComponent<CapsuleCollider>();
        if (capsuleCollider == null)
        {
            capsuleCollider = gameObject.AddComponent<CapsuleCollider>();
        }
        capsuleCollider.center = new Vector3(0f, 0.95f, 0f);
        capsuleCollider.radius = 0.28f;
        capsuleCollider.height = 1.7f;

        PhysicMaterial zeroFrictionMat = new PhysicMaterial("PlayerZeroFriction")
        {
            dynamicFriction = 0f,
            staticFriction  = 0f,
            frictionCombine = PhysicMaterialCombine.Minimum,
            bounciness      = 0f,
            bounceCombine   = PhysicMaterialCombine.Minimum
        };
        capsuleCollider.material = zeroFrictionMat;

        // 4. Animator setup
        animator = GetComponent<Animator>();
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (animator != null)
        {
            RuntimeAnimatorController cleanController = Resources.Load<RuntimeAnimatorController>("DoNotFall_Character");
            if (cleanController != null)
            {
                animator.runtimeAnimatorController = cleanController;
            }
        }

        CheckAnimatorParameters();
    }

    private void CheckAnimatorParameters()
    {
        if (animator == null) return;
        foreach (AnimatorControllerParameter param in animator.parameters)
        {
            if (param.nameHash == SpeedHash) hasSpeedParam = true;
            if (param.nameHash == GroundedHash) hasGroundedParam = true;
            if (param.nameHash == JumpHash) hasJumpParam = true;
        }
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
        if (isEliminated) return;

        CheckGrounded();
        if (isGrounded)
        {
            lastGroundedTime = Time.time;
        }

        // Fail-safe fall threshold check
        if (transform.position.y < -35f)
        {
            isEliminated = true;
            GameManager.Instance?.OnPlayerEliminated(gameObject);
            return;
        }

        // Freeze during pre-match / countdown
        if (!canControl || (GameManager.Instance != null && !GameManager.Instance.IsGameActive))
        {
            if (rb != null)
            {
                rb.velocity = new Vector3(0, rb.velocity.y, 0);
            }
            UpdateAnimator(0f, isGrounded);
            return;
        }

        // ── Input: Keyboard (WASD/Arrows) + Mobile Virtual Joystick ──
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        Vector2 joy = VirtualJoystick.InputDirection;
        if (joy.sqrMagnitude > 0.01f)
        {
            h = joy.x;
            v = joy.y;
        }

        currentMoveDir = new Vector3(h, 0f, v).normalized;
        float inputMagnitude = Mathf.Clamp01(new Vector2(h, v).magnitude);

        // ── Physics Velocity ──
        float yVel = rb.velocity.y;
        if (!isGrounded)
        {
            yVel -= fallGravity * Time.deltaTime;
        }

        if (isGrounded)
        {
            Vector3 targetVel = currentMoveDir * (moveSpeed * inputMagnitude);
            rb.velocity = new Vector3(targetVel.x, yVel, targetVel.z);
            airVelocity = targetVel;
        }
        else
        {
            // Airborne: Maintain high-speed forward leap momentum throughout the jump
            if (currentMoveDir.sqrMagnitude > 0.05f)
            {
                Vector3 desiredAir = currentMoveDir * Mathf.Max(leapSpeed, airVelocity.magnitude);
                airVelocity = Vector3.Lerp(airVelocity, desiredAir, 4f * Time.deltaTime);
            }
            rb.velocity = new Vector3(airVelocity.x, yVel, airVelocity.z);
        }

        // ── Smooth Rotation ──────────────────────────────────────────
        if (currentMoveDir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(currentMoveDir, Vector3.up);
            transform.rotation  = Quaternion.Slerp(transform.rotation, targetRot,
                                                    rotationSpeed * Time.deltaTime);
        }

        // ── Manual Jump (Spacebar) ───────────────────────────────────
        if (Input.GetKeyDown(KeyCode.Space))
        {
            Jump();
        }

        // ── Auto-Jump: Triggers when moving and no tiles are left ahead to walk on ──
        bool canJumpTiming = (isGrounded || (Time.time - lastGroundedTime < 0.20f)) && (Time.time - lastJumpTime >= jumpCooldown);
        if (enableAutoJump && canJumpTiming && inputMagnitude > 0.25f)
        {
            if (HasNoTileAhead(currentMoveDir))
            {
                Jump();
            }
        }

        // ── Animation ────────────────────────────────────────────────
        UpdateAnimator(inputMagnitude, isGrounded);
    }

    // Returns true ONLY when the player has reached the brink of an empty hole/abyss and is about to fall.
    // Checks multi-point overlap spheres (0.35m and 0.70m) to ensure zero false jumps over solid ground or seams.
    private bool HasNoTileAhead(Vector3 moveDir)
    {
        if (!isGrounded) return false;
        if (moveDir.sqrMagnitude < 0.01f) return false;

        Vector3 dir = moveDir.normalized;
        float playerY = transform.position.y;

        // 1. Check immediate step directly in front of feet (0.35m ahead, 0.32m radius)
        Vector3 probePointNear = transform.position + dir * 0.35f + Vector3.up * 0.2f;
        Collider[] nearCols = Physics.OverlapSphere(probePointNear, 0.32f, groundLayers, QueryTriggerInteraction.Ignore);
        foreach (var col in nearCols)
        {
            if (col == capsuleCollider || col.transform.IsChildOf(transform) || col.isTrigger) continue;
            // Check if collider top surface is at roughly current floor height
            if (col.bounds.max.y >= playerY - 0.7f && col.bounds.min.y <= playerY + 1.2f)
            {
                // Walkable tile exists directly at feet -> smooth running, DO NOT JUMP
                return false;
            }
        }

        // 2. Check second step (0.70m ahead, 0.32m radius)
        Vector3 probePointFar = transform.position + dir * 0.70f + Vector3.up * 0.2f;
        Collider[] farCols = Physics.OverlapSphere(probePointFar, 0.32f, groundLayers, QueryTriggerInteraction.Ignore);
        foreach (var col in farCols)
        {
            if (col == capsuleCollider || col.transform.IsChildOf(transform) || col.isTrigger) continue;
            if (col.bounds.max.y >= playerY - 0.7f && col.bounds.min.y <= playerY + 1.2f)
            {
                // Next tile is right ahead -> smooth running, DO NOT JUMP
                return false;
            }
        }

        // 3. Downward raycast fallback from near step
        RaycastHit hit;
        if (Physics.Raycast(probePointNear + Vector3.up * 0.3f, Vector3.down, out hit, 1.2f, groundLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider != capsuleCollider && !hit.collider.transform.IsChildOf(transform) && !hit.collider.isTrigger)
            {
                if (hit.point.y >= playerY - 0.7f)
                {
                    return false;
                }
            }
        }

        // Both near step (0.35m) and far step (0.70m) are empty air / hole!
        // Player is literally on the ledge stepping into thin air -> SUPER JUMP!
        return true;
    }

    public void Jump()
    {
        if (!canControl) return;
        if (GameManager.Instance != null && !GameManager.Instance.IsGameActive) return;

        bool canJump = isGrounded || (Time.time - lastGroundedTime < 0.20f);
        if (!canJump || (Time.time - lastJumpTime < jumpCooldown)) return;

        lastJumpTime = Time.time;

        // High & Far Leap: Upward force (10.5) + Forward leap speed (12.0 m/s)
        Vector3 leapDirection = (currentMoveDir.sqrMagnitude > 0.01f) ? currentMoveDir : transform.forward;
        airVelocity = leapDirection * leapSpeed;

        rb.velocity = new Vector3(airVelocity.x, jumpForce, airVelocity.z);
        isGrounded  = false;

        AudioManager.Instance?.PlayJump();

        if (animator != null && hasJumpParam)
            animator.SetTrigger(JumpHash);
    }

    private void CheckGrounded()
    {
        Vector3 origin = transform.position + Vector3.up * 0.3f;
        RaycastHit hit;
        if (Physics.SphereCast(origin, 0.2f, Vector3.down, out hit, groundCheckDistance + 0.15f, groundLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider != capsuleCollider && !hit.collider.transform.IsChildOf(transform))
            {
                isGrounded = hit.normal.y > 0.5f;
                return;
            }
        }
        isGrounded = false;
    }

    private void UpdateAnimator(float speed, bool grounded)
    {
        if (animator == null) return;
        if (hasSpeedParam)    animator.SetFloat(SpeedHash, speed);
        if (hasGroundedParam) animator.SetBool(GroundedHash, grounded);
    }

    void OnCollisionStay(Collision col)
    {
        for (int i = 0; i < col.contactCount; i++)
        {
            Vector3 normal = col.contacts[i].normal;

            if (normal.y > 0.6f)
            {
                isGrounded = true;
            }
            else if (normal.y < 0.3f)
            {
                Vector3 wallNormal = new Vector3(normal.x, 0, normal.z).normalized;
                float dot = Vector3.Dot(airVelocity, wallNormal);
                if (dot < 0)
                {
                    airVelocity -= wallNormal * dot;
                }
            }
        }
    }
}

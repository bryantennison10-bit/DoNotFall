using UnityEngine;

// AI Opponent controller for Do Not Fall .io.
// Intelligently runs across hex tiles, avoids falling/empty spaces,
// jumps across single-tile gaps, and falls to lower floors when out of tiles.
[RequireComponent(typeof(Rigidbody))]
public class BotController : MonoBehaviour
{
    [Header("Bot Attributes")]
    public string botName = "Bot";
    public float moveSpeed = 5.5f;
    public float rotationSpeed = 10f;
    public float jumpForce = 6.5f;

    [Header("Sensors & AI")]
    public float lookAheadDist = 1.6f;
    public float groundCheckDist = 0.4f;
    public float decisionInterval = 0.2f;

    private Rigidbody rb;
    private Animator animator;
    private bool isGrounded;
    private Vector3 currentMoveDir;
    private float nextDecisionTime;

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

        rb.freezeRotation = true;
        // Start with a random horizontal direction
        float angle = Random.Range(0f, 360f);
        currentMoveDir = Quaternion.Euler(0, angle, 0) * Vector3.forward;
    }

    void Update()
    {
        CheckGrounded();

        if (GameManager.Instance != null && !GameManager.Instance.IsGameActive)
        {
            rb.velocity = new Vector3(0, rb.velocity.y, 0);
            UpdateAnimator(0f, isGrounded);
            return;
        }

        if (Time.time >= nextDecisionTime)
        {
            nextDecisionTime = Time.time + decisionInterval;
            EvaluateMovement();
        }

        // Apply horizontal velocity
        Vector3 targetVel = currentMoveDir * moveSpeed;
        rb.velocity = new Vector3(targetVel.x, rb.velocity.y, targetVel.z);

        // Smooth rotation
        if (currentMoveDir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(currentMoveDir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }

        UpdateAnimator(1f, isGrounded);
    }

    private void EvaluateMovement()
    {
        if (!isGrounded) return;

        // Check if tile directly ahead is safe
        if (!IsDirectionSafe(currentMoveDir))
        {
            // Search alternative directions: +/- 45, 90, 135, 180 degrees
            float[] checkAngles = { 45f, -45f, 90f, -90f, 135f, -135f, 180f };
            bool foundSafe = false;

            foreach (float angle in checkAngles)
            {
                Vector3 candidateDir = Quaternion.Euler(0, angle, 0) * currentMoveDir;
                if (IsDirectionSafe(candidateDir))
                {
                    currentMoveDir = candidateDir;
                    foundSafe = true;
                    break;
                }
            }

            // If no adjacent safe tile found, try jumping forward across gap
            if (!foundSafe)
            {
                Jump();
            }
        }
        else
        {
            // Occasionally curve slightly to wander organically
            if (Random.value < 0.15f)
            {
                float nudge = Random.Range(-30f, 30f);
                Vector3 newDir = Quaternion.Euler(0, nudge, 0) * currentMoveDir;
                if (IsDirectionSafe(newDir))
                {
                    currentMoveDir = newDir;
                }
            }
        }
    }

    private bool IsDirectionSafe(Vector3 dir)
    {
        // Probe point ahead of the bot
        Vector3 probePoint = transform.position + dir.normalized * lookAheadDist + Vector3.up * 0.2f;

        RaycastHit hit;
        if (Physics.Raycast(probePoint, Vector3.down, out hit, 1.2f, ~0, QueryTriggerInteraction.Ignore))
        {
            Tile tile = hit.collider.GetComponentInParent<Tile>();
            if (tile != null)
            {
                // Prefer tiles that haven't been triggered yet
                return !tile.isTriggered;
            }
            return true; // Another solid surface
        }

        return false; // Abyss / gap ahead
    }

    private void Jump()
    {
        if (isGrounded)
        {
            rb.velocity = new Vector3(rb.velocity.x, jumpForce, rb.velocity.z);
            isGrounded = false;
            if (animator != null)
            {
                animator.SetTrigger(JumpHash);
            }
        }
    }

    private void CheckGrounded()
    {
        Vector3 origin = transform.position + Vector3.up * 0.2f;
        isGrounded = Physics.Raycast(origin, Vector3.down, groundCheckDist + 0.2f, ~0, QueryTriggerInteraction.Ignore);
    }

    private void UpdateAnimator(float speed, bool grounded)
    {
        if (animator == null) return;
        animator.SetFloat(SpeedHash, speed);
        animator.SetBool(GroundedHash, grounded);
    }

    void OnCollisionStay(Collision col)
    {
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

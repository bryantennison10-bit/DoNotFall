using System.Collections.Generic;
using UnityEngine;

// AI Opponent controller for Do Not Fall .io.
// Highly intelligent Last-Stand Survival AI:
// Actively tracks safe un-triggered tiles, evades collapsing tiles,
// leaps across gaps created by rivals, and fights to stay alive till the end!
[RequireComponent(typeof(Rigidbody))]
public class BotController : MonoBehaviour
{
    [Header("Bot Attributes")]
    public string botName = "Bot";
    public float moveSpeed = 4.0f;
    public float rotationSpeed = 10f;
    public float jumpForce = 6.8f;

    [Header("Sensors & AI")]
    public float lookAheadDist = 1.6f;
    public float groundCheckDist = 0.45f;
    public float decisionInterval = 0.15f;
    public float searchRadius = 9f;

    private Rigidbody rb;
    private Animator animator;
    private bool isGrounded;
    private Vector3 currentMoveDir;
    private float nextDecisionTime;

    // Anti-stuck detection
    private Vector3 lastStuckCheckPos;
    private float stuckCheckTimer;
    private bool isEliminated = false;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int GroundedHash = Animator.StringToHash("Grounded");
    private static readonly int JumpHash = Animator.StringToHash("Jump");

    private bool hasSpeedParam;
    private bool hasGroundedParam;
    private bool hasJumpParam;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();

        animator = GetComponent<Animator>();
        if (animator == null) animator = GetComponentInChildren<Animator>();

        rb.freezeRotation = true;
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        CheckAnimatorParameters();

        float angle = Random.Range(0f, 360f);
        currentMoveDir = Quaternion.Euler(0, angle, 0) * Vector3.forward;
        lastStuckCheckPos = transform.position;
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

    void Update()
    {
        if (isEliminated) return;

        CheckGrounded();

        // Fail-safe fall threshold check
        if (transform.position.y < -35f)
        {
            isEliminated = true;
            GameManager.Instance?.OnBotEliminated(gameObject);
            return;
        }

        // Freeze during pre-match / countdown
        if (GameManager.Instance != null && !GameManager.Instance.IsGameActive)
        {
            rb.velocity = new Vector3(0, rb.velocity.y, 0);
            UpdateAnimator(0f, isGrounded);
            return;
        }

        // Periodic survival decision making
        if (Time.time >= nextDecisionTime)
        {
            nextDecisionTime = Time.time + decisionInterval + Random.Range(-0.03f, 0.03f);
            EvaluateSurvivalMovement();
        }

        // Anti-stuck check every 0.4s
        stuckCheckTimer += Time.deltaTime;
        if (stuckCheckTimer >= 0.4f)
        {
            stuckCheckTimer = 0f;
            if (isGrounded && Vector3.Distance(transform.position, lastStuckCheckPos) < 0.3f)
            {
                // Unstick: Find nearest safe tile and leap towards it
                Vector3 safeDir = FindDirectionToNearestSafeTile();
                if (safeDir != Vector3.zero)
                {
                    currentMoveDir = safeDir;
                }
                else
                {
                    float unstickAngle = Random.Range(90f, 270f);
                    currentMoveDir = Quaternion.Euler(0, unstickAngle, 0) * currentMoveDir;
                }
                Jump();
            }
            lastStuckCheckPos = transform.position;
        }

        // Apply horizontal velocity with snappy downward gravity when airborne
        float yVel = rb.velocity.y;
        if (!isGrounded)
        {
            yVel -= 28f * Time.deltaTime;
        }

        Vector3 targetVel = currentMoveDir * moveSpeed;
        rb.velocity = new Vector3(targetVel.x, yVel, targetVel.z);

        // Smooth rotation
        if (currentMoveDir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(currentMoveDir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }

        UpdateAnimator(1f, isGrounded);
    }

    private void EvaluateSurvivalMovement()
    {
        if (!isGrounded) return;

        // 1. Check if current standing tile is already triggered (crumbling!)
        Tile standingTile = GetCurrentTile();
        bool isCurrentTileCollapsing = (standingTile != null && standingTile.isTriggered);

        // 2. Check if the direction ahead is safe
        bool isFrontSafe = IsDirectionSafe(currentMoveDir);

        if (isCurrentTileCollapsing || !isFrontSafe)
        {
            // Urgent: Look around 8 radial directions (360 degrees) for the safest tile
            float[] checkAngles = { 45f, -45f, 90f, -90f, 135f, -135f, 180f };
            bool foundImmediateSafe = false;

            foreach (float angle in checkAngles)
            {
                Vector3 candidateDir = Quaternion.Euler(0, angle, 0) * currentMoveDir;
                if (IsDirectionSafe(candidateDir))
                {
                    currentMoveDir = candidateDir;
                    foundImmediateSafe = true;
                    break;
                }
            }

            // 3. If no adjacent tile is safe, search wider for safe tile cluster and jump across gap
            if (!foundImmediateSafe)
            {
                Vector3 clusterDir = FindDirectionToNearestSafeTile();
                if (clusterDir != Vector3.zero)
                {
                    currentMoveDir = clusterDir;
                    // If there's a gap between us and the safe tile, jump!
                    if (!IsDirectionSafe(clusterDir) && CanJumpAcross(clusterDir))
                    {
                        Jump();
                    }
                }
                else
                {
                    // Desperation jump in current direction
                    Jump();
                }
            }
        }
        else
        {
            // Organic wandering: slight curve to keep moving on safe ground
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

    private Tile GetCurrentTile()
    {
        RaycastHit hit;
        if (Physics.Raycast(transform.position + Vector3.up * 0.35f, Vector3.down, out hit, 1.2f, ~0, QueryTriggerInteraction.Ignore))
        {
            return hit.collider.GetComponentInParent<Tile>();
        }
        return null;
    }

    private bool IsDirectionSafe(Vector3 dir)
    {
        Vector3 probePoint = transform.position + dir.normalized * lookAheadDist + Vector3.up * 0.35f;

        RaycastHit hit;
        if (Physics.SphereCast(probePoint, 0.2f, Vector3.down, out hit, 1.4f, ~0, QueryTriggerInteraction.Ignore))
        {
            Tile tile = hit.collider.GetComponentInParent<Tile>();
            if (tile != null)
            {
                return !tile.isTriggered;
            }
            return true;
        }

        return false;
    }

    private bool CanJumpAcross(Vector3 dir)
    {
        Vector3 acrossPoint = transform.position + dir.normalized * (lookAheadDist + 1.6f) + Vector3.up * 0.35f;

        RaycastHit hit;
        if (Physics.SphereCast(acrossPoint, 0.25f, Vector3.down, out hit, 1.8f, ~0, QueryTriggerInteraction.Ignore))
        {
            Tile tile = hit.collider.GetComponentInParent<Tile>();
            if (tile != null)
            {
                return !tile.isTriggered;
            }
            return true;
        }
        return false;
    }

    private Vector3 FindDirectionToNearestSafeTile()
    {
        Collider[] colliders = Physics.OverlapSphere(transform.position, searchRadius);
        Tile bestTile = null;
        float bestDistSq = float.MaxValue;

        foreach (Collider col in colliders)
        {
            Tile t = col.GetComponentInParent<Tile>();
            if (t != null && !t.isTriggered)
            {
                // Only consider tiles roughly on the same floor level
                if (Mathf.Abs(t.transform.position.y - transform.position.y) < 2.0f)
                {
                    float distSq = (t.transform.position - transform.position).sqrMagnitude;
                    if (distSq > 0.5f && distSq < bestDistSq)
                    {
                        bestDistSq = distSq;
                        bestTile = t;
                    }
                }
            }
        }

        if (bestTile != null)
        {
            Vector3 dir = bestTile.transform.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f)
            {
                return dir.normalized;
            }
        }

        return Vector3.zero;
    }

    private void Jump()
    {
        if (isGrounded)
        {
            Vector3 forwardBoost = (currentMoveDir.sqrMagnitude > 0.01f) ? (currentMoveDir.normalized * (moveSpeed * 1.2f)) : Vector3.zero;
            rb.velocity = new Vector3(forwardBoost.x, jumpForce, forwardBoost.z);
            isGrounded = false;
            if (animator != null && hasJumpParam)
            {
                animator.SetTrigger(JumpHash);
            }
        }
    }

    private void CheckGrounded()
    {
        Vector3 origin = transform.position + Vector3.up * 0.35f;
        isGrounded = Physics.SphereCast(origin, 0.22f, Vector3.down, out _,
                                         groundCheckDist + 0.2f, ~0, QueryTriggerInteraction.Ignore);
    }

    private void UpdateAnimator(float speed, bool grounded)
    {
        if (animator == null) return;
        if (hasSpeedParam) animator.SetFloat(SpeedHash, speed);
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
                break;
            }
            else if (normal.y < 0.3f)
            {
                Vector3 wallNormal = new Vector3(normal.x, 0, normal.z).normalized;
                float dot = Vector3.Dot(currentMoveDir, wallNormal);
                if (dot < 0)
                {
                    currentMoveDir -= wallNormal * dot;
                }
            }
        }
    }
}

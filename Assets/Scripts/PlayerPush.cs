using UnityEngine;

// Attached to players and bots.
// Applies a reciprocal horizontal shove on contact,
// enabling the iconic .io mechanic of bumping rivals off hex tiles.
[RequireComponent(typeof(Rigidbody))]
public class PlayerPush : MonoBehaviour
{
    [Tooltip("Strength of the push impulse on collision")]
    public float pushForce = 7f;

    [Tooltip("Minimum time between push events to avoid vibration")]
    public float cooldown = 0.2f;

    private float lastPushTime = -1f;
    private Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void OnCollisionEnter(Collision col)
    {
        if (Time.time - lastPushTime < cooldown) return;

        bool isRival = col.gameObject.CompareTag("Player") ||
                       col.gameObject.CompareTag("Bot") ||
                       col.gameObject.GetComponent<PlayerPush>() != null;

        if (isRival)
        {
            lastPushTime = Time.time;

            Vector3 pushDir = transform.position - col.transform.position;
            pushDir.y = 0f;
            if (pushDir.sqrMagnitude < 0.001f)
            {
                pushDir = Random.insideUnitSphere;
                pushDir.y = 0f;
            }
            pushDir.Normalize();

            // Push self away
            rb.AddForce(pushDir * pushForce, ForceMode.Impulse);

            // Also push the other character in opposite direction if it has a Rigidbody
            Rigidbody otherRb = col.gameObject.GetComponent<Rigidbody>();
            if (otherRb != null && !otherRb.isKinematic)
            {
                otherRb.AddForce(-pushDir * pushForce, ForceMode.Impulse);
            }
        }
    }
}

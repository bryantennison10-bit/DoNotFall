using UnityEngine;

// Smooth isometric/third-person camera follow for Do Not Fall .io.
public class CameraFollow : MonoBehaviour
{
    [Tooltip("Target character to follow. Auto-finds Player if left empty.")]
    public Transform target;

    [Tooltip("Offset from player (high angle for good arena visibility)")]
    public Vector3 offset = new Vector3(0f, 8f, -9f);

    [Tooltip("Follow smoothness")]
    public float smoothSpeed = 6f;

    [Tooltip("Minimum Y camera position to prevent falling endlessly with eliminated player")]
    public float minY = -25f;

    void Start()
    {
        FindPlayerTarget();
    }

    void FindPlayerTarget()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                target = player.transform;
            }
        }
    }

    void LateUpdate()
    {
        if (target == null)
        {
            FindPlayerTarget();
            return;
        }

        Vector3 targetPos = target.position;
        if (targetPos.y < minY)
        {
            targetPos.y = minY;
        }

        Vector3 desiredPosition = targetPos + offset;
        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
        transform.LookAt(targetPos + Vector3.up * 1.2f);
    }
}

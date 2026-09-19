using System.Collections;
using UnityEngine;

// Attach this to every hex tile. When a player or bot steps on it,
// the tile shakes and flashes warning color, then drops with gravity.
[RequireComponent(typeof(Rigidbody))]
public class Tile : MonoBehaviour
{
    [Tooltip("Seconds between stepping on the tile and it falling")]
    public float fallDelay = 0.65f;

    [Tooltip("Seconds after falling before the tile is destroyed")]
    public float destroyAfter = 2.5f;

    [Tooltip("Intensity of the warning shake effect")]
    public float shakeMagnitude = 0.08f;

    [Tooltip("Speed of the warning shake oscillation")]
    public float shakeFrequency = 35f;

    [Tooltip("Color to tint the tile during the warning state")]
    public Color warningColor = new Color(1f, 0.3f, 0.2f);

    public bool isTriggered { get; private set; } = false;

    private Rigidbody rb;
    private Collider tileCollider;
    private Renderer[] tileRenderers;
    private Color[] originalColors;
    private Vector3 originalLocalPos;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        tileCollider = GetComponent<Collider>();
        if (tileCollider == null)
        {
            tileCollider = GetComponentInChildren<Collider>();
        }

        rb.isKinematic = true;
        rb.useGravity = false;

        tileRenderers = GetComponentsInChildren<Renderer>();
        if (tileRenderers != null && tileRenderers.Length > 0)
        {
            originalColors = new Color[tileRenderers.Length];
            for (int i = 0; i < tileRenderers.Length; i++)
            {
                if (tileRenderers[i].material.HasProperty("_Color"))
                {
                    originalColors[i] = tileRenderers[i].material.color;
                }
                else if (tileRenderers[i].material.HasProperty("_BaseColor"))
                {
                    originalColors[i] = tileRenderers[i].material.GetColor("_BaseColor");
                }
            }
        }
    }

    void OnCollisionEnter(Collision col)
    {
        if (isTriggered) return;

        // Verify if the colliding object is a Player or a Bot
        bool isCharacter = col.gameObject.CompareTag("Player") ||
                           col.gameObject.CompareTag("Bot") ||
                           col.collider.CompareTag("Player") ||
                           col.collider.CompareTag("Bot");

        if (!isCharacter)
        {
            if (col.gameObject.GetComponentInParent<PlayerMovement>() != null ||
                col.gameObject.GetComponentInParent<BotController>() != null)
            {
                isCharacter = true;
            }
        }

        if (isCharacter)
        {
            // Only trigger if stepping from top (contact normal pointing down roughly)
            if (col.contactCount > 0)
            {
                Vector3 normal = col.contacts[0].normal;
                if (normal.y < -0.3f || col.transform.position.y >= transform.position.y)
                {
                    TriggerCollapse();
                }
            }
            else
            {
                TriggerCollapse();
            }
        }
    }

    public void TriggerCollapse()
    {
        if (isTriggered) return;
        isTriggered = true;
        AudioManager.Instance?.PlayTileWarning();
        StartCoroutine(CollapseSequence());
    }

    private IEnumerator CollapseSequence()
    {
        originalLocalPos = transform.localPosition;
        float elapsed = 0f;

        while (elapsed < fallDelay)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / fallDelay;

            // Shake horizontally
            float offsetX = Mathf.Sin(elapsed * shakeFrequency) * shakeMagnitude * (0.5f + t * 0.5f);
            float offsetZ = Mathf.Cos(elapsed * shakeFrequency * 1.3f) * shakeMagnitude * (0.5f + t * 0.5f);
            transform.localPosition = originalLocalPos + new Vector3(offsetX, 0f, offsetZ);

            // Interpolate color towards warning color
            if (tileRenderers != null && originalColors != null)
            {
                for (int i = 0; i < tileRenderers.Length; i++)
                {
                    if (tileRenderers[i] == null) continue;
                    Material mat = tileRenderers[i].material;
                    Color blended = Color.Lerp(originalColors[i], warningColor, t);

                    if (mat.HasProperty("_Color"))
                    {
                        mat.color = blended;
                    }
                    if (mat.HasProperty("_BaseColor"))
                    {
                        mat.SetColor("_BaseColor", blended);
                    }
                }
            }

            yield return null;
        }

        FallDown();
    }

    private void FallDown()
    {
        transform.localPosition = originalLocalPos;
        rb.isKinematic = false;
        rb.useGravity = true;

        rb.velocity = new Vector3(0, -3f, 0);

        AudioManager.Instance?.PlayTileDrop();
        StartCoroutine(DisableColliderRoutine());

        Destroy(gameObject, destroyAfter);
    }

    private IEnumerator DisableColliderRoutine()
    {
        yield return new WaitForSeconds(0.12f);
        if (tileCollider != null)
        {
            tileCollider.enabled = false;
        }
    }
}

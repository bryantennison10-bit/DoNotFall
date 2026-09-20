using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Attach this to every hex tile. When a player or bot steps on it,
// the tile shakes and flashes warning color, then drops with gravity.
[RequireComponent(typeof(Rigidbody))]
public class Tile : MonoBehaviour
{
    [Tooltip("Seconds between stepping on the tile and it falling")]
    public float fallDelay = 1.3f;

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
    private Collider[] tileColliders;
    private Renderer[] tileRenderers;
    private Material[] cachedMaterials;
    private Color[] originalColors;
    private Vector3 originalLocalPos;
    private bool isFalling = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();

        rb.isKinematic = true;
        rb.useGravity = false;

        tileColliders = GetComponentsInChildren<Collider>();
        tileRenderers = GetComponentsInChildren<Renderer>();

        if (tileRenderers != null && tileRenderers.Length > 0)
        {
            cachedMaterials = new Material[tileRenderers.Length];
            originalColors = new Color[tileRenderers.Length];

            for (int i = 0; i < tileRenderers.Length; i++)
            {
                if (tileRenderers[i] != null)
                {
                    cachedMaterials[i] = tileRenderers[i].material;
                    if (cachedMaterials[i].HasProperty("_Color"))
                    {
                        originalColors[i] = cachedMaterials[i].color;
                    }
                    else if (cachedMaterials[i].HasProperty("_BaseColor"))
                    {
                        originalColors[i] = cachedMaterials[i].GetColor("_BaseColor");
                    }
                    else
                    {
                        originalColors[i] = Color.white;
                    }
                }
            }
        }
    }

    void OnCollisionEnter(Collision col)
    {
        CheckCharacterStep(col);
    }

    void OnCollisionStay(Collision col)
    {
        CheckCharacterStep(col);
    }

    private void CheckCharacterStep(Collision col)
    {
        if (isTriggered || isFalling) return;

        // Do not trigger collapse before match starts (e.g. during countdown)
        if (GameManager.Instance != null && !GameManager.Instance.IsGameActive) return;

        // Verify if colliding object is Player or Bot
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
            // Only trigger if stepping from top / standing on it
            if (col.contactCount > 0)
            {
                Vector3 normal = col.contacts[0].normal;
                if (normal.y < -0.2f || col.transform.position.y >= transform.position.y - 0.2f)
                {
                    TriggerCollapse();
                }
            }
            else if (col.transform.position.y >= transform.position.y - 0.2f)
            {
                TriggerCollapse();
            }
        }
    }

    public void TriggerCollapse()
    {
        if (isTriggered || isFalling) return;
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
            float t = Mathf.Clamp01(elapsed / fallDelay);

            // Shake horizontally
            float offsetX = Mathf.Sin(elapsed * shakeFrequency) * shakeMagnitude * (0.5f + t * 0.5f);
            float offsetZ = Mathf.Cos(elapsed * shakeFrequency * 1.3f) * shakeMagnitude * (0.5f + t * 0.5f);
            transform.localPosition = originalLocalPos + new Vector3(offsetX, 0f, offsetZ);

            // Smoothly interpolate colors towards warning color
            if (cachedMaterials != null && originalColors != null)
            {
                for (int i = 0; i < cachedMaterials.Length; i++)
                {
                    if (cachedMaterials[i] == null) continue;
                    Color blended = Color.Lerp(originalColors[i], warningColor, t);

                    if (cachedMaterials[i].HasProperty("_Color"))
                    {
                        cachedMaterials[i].color = blended;
                    }
                    if (cachedMaterials[i].HasProperty("_BaseColor"))
                    {
                        cachedMaterials[i].SetColor("_BaseColor", blended);
                    }
                }
            }

            yield return null;
        }

        FallDown();
    }

    private void FallDown()
    {
        isFalling = true;
        transform.localPosition = originalLocalPos;

        // Detach from parent floor so parent transform doesn't interfere with physics
        transform.SetParent(null);

        // Immediately disable all colliders so falling tile doesn't drag the player or block paths
        if (tileColliders != null)
        {
            foreach (Collider col in tileColliders)
            {
                if (col != null) col.enabled = false;
            }
        }

        rb.isKinematic = false;
        rb.useGravity  = true;

        // Zero out any existing velocity and give a strong downward velocity
        rb.velocity        = new Vector3(0f, -12f, 0f);
        rb.angularVelocity = Vector3.zero;
        rb.drag            = 0f;

        AudioManager.Instance?.PlayTileDrop();

        Destroy(gameObject, destroyAfter);
    }
}

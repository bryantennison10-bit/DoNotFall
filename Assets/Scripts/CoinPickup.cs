using UnityEngine;

// Floating, spinning coin collectible that spawns on random hex tiles.
// Collectible by the human player to earn extra in-game coins.
public class CoinPickup : MonoBehaviour
{
    public int coinValue = 5;
    public float rotateSpeed = 120f;
    public float bobSpeed = 3f;
    public float bobHeight = 0.2f;

    private Vector3 startPos;

    void Start()
    {
        startPos = transform.position;
    }

    void Update()
    {
        // Rotate around Y-axis
        transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);

        // Bob up and down smoothly
        float newY = startPos.y + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        transform.position = new Vector3(transform.position.x, newY, transform.position.z);
    }

    void OnTriggerEnter(Collider other)
    {
        PlayerMovement player = other.GetComponentInParent<PlayerMovement>();
        if (player != null)
        {
            SaveSystem.AddCoins(coinValue);
            UIManager.Instance?.UpdateCoinsDisplay();
            AudioManager.Instance?.PlayCoin();

            Destroy(gameObject);
        }
    }
}

using UnityEngine;

// Attached to the trigger plane below the bottom floor.
// Eliminates any falling player or bot upon entry.
public class KillZone : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsGameActive) return;

        // Play elimination water splash
        AudioManager.Instance?.PlaySplash();

        // Check if character
        PlayerMovement player = other.GetComponentInParent<PlayerMovement>();
        if (player != null)
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnPlayerEliminated(player.gameObject);
            }
            return;
        }

        BotController bot = other.GetComponentInParent<BotController>();
        if (bot != null)
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnBotEliminated(bot.gameObject);
            }
            return;
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Master match controller for Do Not Fall .io.
// Handles Countdown (3-2-1-GO), alive tracking, elimination order, and win/lose screens.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public enum MatchState { PreMatch, Countdown, Playing, GameOver }
    public MatchState CurrentState { get; private set; } = MatchState.PreMatch;

    public bool IsGameActive => CurrentState == MatchState.Playing;

    [Header("Match Settings")]
    public float countdownDuration = 3f;
    public GameObject playerObject;

    private List<GameObject> activeBots = new List<GameObject>();
    private int totalCompetitors;
    private int aliveCompetitors;
    private bool playerEliminated = false;
    private int playerRank = 1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoInit()
    {
        if (Instance == null && FindObjectOfType<GameManager>() == null)
        {
            GameObject gmObj = new GameObject("GameManager");
            gmObj.AddComponent<GameManager>();
            gmObj.AddComponent<BotSpawner>();
            gmObj.AddComponent<UIManager>();
            gmObj.AddComponent<AudioManager>();
        }
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Ensure BotSpawner, UIManager, and AudioManager exist on this GameObject
        if (GetComponent<BotSpawner>() == null) gameObject.AddComponent<BotSpawner>();
        if (GetComponent<UIManager>() == null) gameObject.AddComponent<UIManager>();
        if (GetComponent<AudioManager>() == null) gameObject.AddComponent<AudioManager>();
    }

    void Start()
    {
        StartCoroutine(MatchFlowRoutine());
    }

    public void RegisterBot(GameObject bot)
    {
        if (!activeBots.Contains(bot))
        {
            activeBots.Add(bot);
        }
    }

    private IEnumerator MatchFlowRoutine()
    {
        CurrentState = MatchState.PreMatch;

        // Give a frame for Arena and Bots to initialize
        yield return null;

        if (BotSpawner.Instance != null)
        {
            BotSpawner.Instance.SpawnBots();
        }

        // Reposition player onto top floor spawn
        if (playerObject == null)
        {
            playerObject = GameObject.FindGameObjectWithTag("Player");
        }

        if (playerObject != null && ArenaGenerator.Instance != null)
        {
            List<Vector3> playerSpawns = ArenaGenerator.Instance.GetSpawnPositions(1);
            if (playerSpawns.Count > 0)
            {
                playerObject.transform.position = playerSpawns[0];
            }
        }

        totalCompetitors = 1 + activeBots.Count;
        aliveCompetitors = totalCompetitors;
        playerEliminated = false;

        UIManager.Instance?.UpdateAliveCount(aliveCompetitors, totalCompetitors);

        // --- COUNTDOWN SEQUENCE ---
        CurrentState = MatchState.Countdown;
        int count = Mathf.RoundToInt(countdownDuration);

        while (count > 0)
        {
            UIManager.Instance?.ShowCountdownText(count.ToString());
            AudioManager.Instance?.PlayCountdown(false);
            yield return new WaitForSeconds(1f);
            count--;
        }

        UIManager.Instance?.ShowCountdownText("GO!");
        AudioManager.Instance?.PlayCountdown(true);
        yield return new WaitForSeconds(0.6f);
        UIManager.Instance?.HideCountdown();

        // --- MATCH PLAYING ---
        CurrentState = MatchState.Playing;
    }

    public void OnBotEliminated(GameObject bot)
    {
        if (!activeBots.Contains(bot)) return;

        activeBots.Remove(bot);
        aliveCompetitors = 1 + activeBots.Count;
        UIManager.Instance?.UpdateAliveCount(aliveCompetitors, totalCompetitors);

        // If currently spectating this bot, switch to next alive bot
        if (playerEliminated && activeBots.Count > 0)
        {
            CameraFollow cf = FindObjectOfType<CameraFollow>();
            if (cf != null && cf.target == bot.transform && activeBots[0] != null)
            {
                cf.target = activeBots[0].transform;
            }
        }

        Destroy(bot);

        // Check if player won
        if (aliveCompetitors <= 1 && !playerEliminated)
        {
            TriggerVictory();
        }
    }

    public void OnPlayerEliminated(GameObject player)
    {
        if (playerEliminated) return;
        playerEliminated = true;

        playerRank = aliveCompetitors; // Placed at current remaining count
        aliveCompetitors = Mathf.Max(0, aliveCompetitors - 1);
        UIManager.Instance?.UpdateAliveCount(aliveCompetitors, totalCompetitors);

        // Disable player control
        PlayerMovement pm = player.GetComponent<PlayerMovement>();
        if (pm != null) pm.SetControlEnabled(false);

        AudioManager.Instance?.PlayDefeat();

        // Switch camera to spectate the leading remaining bot
        if (activeBots.Count > 0 && activeBots[0] != null)
        {
            CameraFollow cf = FindObjectOfType<CameraFollow>();
            if (cf != null)
            {
                cf.target = activeBots[0].transform;
            }
        }

        CurrentState = MatchState.GameOver;
        UIManager.Instance?.ShowGameOver(false, playerRank, totalCompetitors);
    }

    private void TriggerVictory()
    {
        CurrentState = MatchState.GameOver;
        AudioManager.Instance?.PlayVictory();
        UIManager.Instance?.ShowGameOver(true, 1, totalCompetitors);
    }

    public void RestartMatch()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}

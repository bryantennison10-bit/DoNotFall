using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Master match controller for Do Not Fall .io.
// Handles Menu state, Countdown (3-2-1-GO), alive tracking, elimination order,
// rank rewards, level progression, and win/lose screens.
public class GameManager : MonoBehaviour
{
    private static GameManager _instance;
    public static GameManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<GameManager>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    public enum MatchState { Menu, PreMatch, Countdown, Playing, GameOver }
    public MatchState CurrentState { get; private set; } = MatchState.Menu;

    public bool IsGameActive => CurrentState == MatchState.Playing;

    [Header("Match Settings")]
    public float countdownDuration = 3f;
    public GameObject playerObject;

    private List<GameObject> activeBots = new List<GameObject>();
    private int totalCompetitors;
    private int aliveCompetitors;
    private bool playerEliminated = false;
    private int playerRank = 1;
    private int currentLevel = 1;

    void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;

        if (GetComponent<BotSpawner>() == null) gameObject.AddComponent<BotSpawner>();
        if (GetComponent<UIManager>() == null) gameObject.AddComponent<UIManager>();
        if (GetComponent<AudioManager>() == null) gameObject.AddComponent<AudioManager>();

        currentLevel = SaveSystem.GetLevel();
    }

    void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }

    void Start()
    {
        StartCoroutine(SetupMatchRoutine());
    }

    public void RegisterBot(GameObject bot)
    {
        if (!activeBots.Contains(bot))
        {
            activeBots.Add(bot);
        }
    }

    private IEnumerator SetupMatchRoutine()
    {
        CurrentState = MatchState.Menu;

        // Wait for Arena to generate top floor tiles
        while (ArenaGenerator.Instance == null || ArenaGenerator.Instance.GetSpawnPositions(1).Count == 0)
        {
            yield return null;
        }

        // Apply comfortable level difficulty (plenty of reaction time)
        float dynamicFallDelay = Mathf.Max(0.7f, 1.35f - (currentLevel - 1) * 0.05f);
        foreach (Tile tile in FindObjectsOfType<Tile>())
        {
            tile.fallDelay = dynamicFallDelay;
        }

        // Spawn optional floating coin pickups on random top floor tiles
        SpawnLevelCoins();

        // Find and tag player
        if (playerObject == null)
        {
            PlayerMovement pm = FindObjectOfType<PlayerMovement>();
            if (pm != null)
            {
                playerObject = pm.gameObject;
                playerObject.tag = "Player";
            }
        }

        // Apply saved skin to player
        ApplyPlayerSkin();

        // Reposition player onto top floor spawn
        if (playerObject != null && ArenaGenerator.Instance != null)
        {
            List<Vector3> playerSpawns = ArenaGenerator.Instance.GetSpawnPositions(1);
            if (playerSpawns.Count > 0)
            {
                playerObject.transform.position = playerSpawns[0];
            }
        }

        // Spawn bots
        if (BotSpawner.Instance != null)
        {
            BotSpawner.Instance.SpawnBots();
        }

        totalCompetitors = 1 + activeBots.Count;
        aliveCompetitors = totalCompetitors;
        playerEliminated = false;

        UIManager.Instance?.UpdateAliveCount(aliveCompetitors, totalCompetitors);
        UIManager.Instance?.UpdateCoinsDisplay();
        UIManager.Instance?.ShowMainMenu(currentLevel);
    }

    public void ApplyPlayerSkin()
    {
        if (playerObject == null) return;
        int skinIndex = SaveSystem.GetSelectedSkinIndex();
        if (skinIndex < SaveSystem.AvailableSkins.Length)
        {
            Color skinColor = SaveSystem.AvailableSkins[skinIndex].Color;
            Renderer[] rends = playerObject.GetComponentsInChildren<Renderer>();
            foreach (Renderer r in rends)
            {
                if (r.sharedMaterial != null)
                {
                    Material mat = new Material(r.sharedMaterial);
                    if (mat.HasProperty("_Color")) mat.color = skinColor;
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", skinColor);
                    if (mat.HasProperty("_EmissionColor"))
                    {
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", skinColor * 0.5f);
                    }
                    r.material = mat;
                }
            }

            // Add or update an overhead glowing crown/marker above the player
            Transform existingMarker = playerObject.transform.Find("PlayerMarker");
            if (existingMarker == null)
            {
                GameObject markerObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                markerObj.name = "PlayerMarker";
                markerObj.transform.SetParent(playerObject.transform);
                markerObj.transform.localPosition = new Vector3(0, 2.2f, 0);
                markerObj.transform.localScale = new Vector3(0.35f, 0.35f, 0.35f);
                Destroy(markerObj.GetComponent<Collider>());
                existingMarker = markerObj.transform;
            }

            Renderer markerRend = existingMarker.GetComponent<Renderer>();
            if (markerRend != null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Diffuse");
                Material mMat = (shader != null) ? new Material(shader) : (markerRend.sharedMaterial != null ? new Material(markerRend.sharedMaterial) : new Material(Shader.Find("Sprites/Default")));
                if (mMat.HasProperty("_BaseColor")) mMat.SetColor("_BaseColor", skinColor);
                if (mMat.HasProperty("_Color")) mMat.color = skinColor;
                if (mMat.HasProperty("_EmissionColor"))
                {
                    mMat.EnableKeyword("_EMISSION");
                    mMat.SetColor("_EmissionColor", skinColor * 0.8f);
                }
                markerRend.material = mMat;
            }

            // Add colorful motion trail behind the player
            TrailRenderer trail = playerObject.GetComponent<TrailRenderer>();
            if (trail == null)
            {
                trail = playerObject.AddComponent<TrailRenderer>();
                trail.time = 0.35f;
                trail.startWidth = 0.4f;
                trail.endWidth = 0.05f;
                trail.material = new Material(Shader.Find("Sprites/Default"));
            }
            trail.startColor = skinColor;
            trail.endColor = new Color(skinColor.r, skinColor.g, skinColor.b, 0f);
        }
    }

    private void SpawnLevelCoins()
    {
        if (ArenaGenerator.Instance == null) return;
        List<Vector3> spawns = ArenaGenerator.Instance.GetSpawnPositions(10);
        for (int i = 1; i < Mathf.Min(6, spawns.Count); i++)
        {
            GameObject coin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            coin.name = "CoinPickup";
            coin.transform.position = spawns[i] + Vector3.up * 0.5f;
            coin.transform.localScale = new Vector3(0.5f, 0.08f, 0.5f);
            coin.transform.rotation = Quaternion.Euler(90f, 0, 0);

            Collider col = coin.GetComponent<Collider>();
            if (col != null) col.isTrigger = true;

            Renderer rend = coin.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material.color = new Color(1f, 0.85f, 0.1f);
            }

            coin.AddComponent<CoinPickup>();
        }
    }

    public void StartMatch()
    {
        if (CurrentState == MatchState.Menu)
        {
            UIManager.Instance?.HideMainMenu();
            StartCoroutine(CountdownRoutine());
        }
    }

    private IEnumerator CountdownRoutine()
    {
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

        CurrentState = MatchState.Playing;
    }

    public void OnBotEliminated(GameObject bot)
    {
        if (!activeBots.Contains(bot)) return;

        activeBots.Remove(bot);
        Destroy(bot);

        if (CurrentState != MatchState.Playing) return;

        aliveCompetitors = (playerEliminated ? 0 : 1) + activeBots.Count;
        UIManager.Instance?.UpdateAliveCount(aliveCompetitors, totalCompetitors);

        // If player is still alive and no bots are left -> VICTORY!
        if (!playerEliminated && activeBots.Count == 0)
        {
            TriggerVictory();
        }
    }

    public void OnPlayerEliminated(GameObject player)
    {
        if (CurrentState != MatchState.Playing) return;
        if (playerEliminated) return;
        playerEliminated = true;

        CurrentState = MatchState.GameOver;

        // Player rank is based on how many competitors were still alive
        playerRank = 1 + activeBots.Count;
        aliveCompetitors = activeBots.Count;
        UIManager.Instance?.UpdateAliveCount(aliveCompetitors, totalCompetitors);

        PlayerMovement pm = player.GetComponent<PlayerMovement>();
        if (pm != null) pm.SetControlEnabled(false);

        AudioManager.Instance?.PlayDefeat();

        // Calculate coin reward
        int coinsEarned = CalculateCoinsReward(playerRank);
        SaveSystem.AddCoins(coinsEarned);
        UIManager.Instance?.UpdateCoinsDisplay();

        if (activeBots.Count > 0 && activeBots[0] != null)
        {
            CameraFollow cf = FindObjectOfType<CameraFollow>();
            if (cf != null)
            {
                cf.target = activeBots[0].transform;
            }
        }

        UIManager.Instance?.ShowGameOver(false, playerRank, totalCompetitors, coinsEarned);
    }

    private void TriggerVictory()
    {
        if (CurrentState != MatchState.Playing) return;
        if (playerEliminated) return;

        CurrentState = MatchState.GameOver;
        AudioManager.Instance?.PlayVictory();

        int coinsEarned = 100;
        SaveSystem.AddCoins(coinsEarned);
        SaveSystem.AdvanceLevel(); // Unlock next level!
        UIManager.Instance?.UpdateCoinsDisplay();

        UIManager.Instance?.ShowGameOver(true, 1, totalCompetitors, coinsEarned);
    }

    private int CalculateCoinsReward(int rank)
    {
        if (rank == 1) return 100;
        if (rank <= 5) return 50;
        if (rank <= 10) return 25;
        return 10;
    }

    public void RestartMatch()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}

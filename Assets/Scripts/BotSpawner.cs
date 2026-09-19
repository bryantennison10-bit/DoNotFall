using System.Collections.Generic;
using UnityEngine;

// Spawns AI opponents on the top floor of the hex arena at match start.
public class BotSpawner : MonoBehaviour
{
    public static BotSpawner Instance { get; private set; }

    [Header("Bot Prefab & Configuration")]
    [Tooltip("Character prefab to spawn as bots (uses player template if unassigned)")]
    public GameObject botPrefab;

    [Tooltip("Number of AI bots to compete with the player (20 competitors total in Do Not Fall .io)")]
    public int botCount = 19;

    private static readonly string[] BotNames = new string[]
    {
        "DashMaster", "HexRunner", "NeverFall", "ProGamer", "BounceKing",
        "Speedy", "Acrobat", "Shadow", "Glider", "Turbo",
        "Apex", "Zenith", "Blaze", "Vortex", "Echo"
    };

    private static readonly Color[] BotColors = new Color[]
    {
        new Color(0.95f, 0.25f, 0.25f), // Red
        new Color(0.2f, 0.65f, 0.95f),  // Blue
        new Color(0.95f, 0.8f, 0.2f),   // Yellow
        new Color(0.85f, 0.2f, 0.85f),  // Purple
        new Color(0.2f, 0.85f, 0.65f),  // Mint
        new Color(0.95f, 0.5f, 0.15f),  // Orange
        new Color(0.4f, 0.9f, 0.3f),    // Lime
        new Color(0.3f, 0.3f, 0.85f)    // Navy
    };

    private List<GameObject> activeBots = new List<GameObject>();

    void Awake()
    {
        Instance = this;
    }

    public void SpawnBots()
    {
        ClearBots();

        // If no bot prefab assigned, clone the player's 3D model template
        if (botPrefab == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                botPrefab = player;
            }
        }

        // Get spawn positions from top floor
        List<Vector3> spawnPoints = null;
        if (ArenaGenerator.Instance != null)
        {
            spawnPoints = ArenaGenerator.Instance.GetSpawnPositions(botCount + 1);
        }

        for (int i = 0; i < botCount; i++)
        {
            Vector3 pos = (spawnPoints != null && i < spawnPoints.Count)
                ? spawnPoints[i]
                : new Vector3(Random.Range(-5f, 5f), 1.5f, Random.Range(-5f, 5f));

            GameObject botObj = null;
            if (botPrefab != null)
            {
                botObj = Instantiate(botPrefab, pos, Quaternion.identity);
            }
            else
            {
                botObj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                botObj.transform.position = pos;
            }

            botObj.name = $"Bot_{i + 1}_{BotNames[i % BotNames.Length]}";
            botObj.tag = "Bot";

            // Remove any player-specific scripts on the clone
            PlayerMovement pMove = botObj.GetComponent<PlayerMovement>();
            if (pMove != null) Destroy(pMove);

            // Ensure BotController
            BotController botCtrl = botObj.GetComponent<BotController>();
            if (botCtrl == null) botCtrl = botObj.AddComponent<BotController>();
            botCtrl.botName = BotNames[i % BotNames.Length];

            // Ensure PlayerPush
            if (botObj.GetComponent<PlayerPush>() == null)
            {
                botObj.AddComponent<PlayerPush>();
            }

            // Ensure Rigidbody
            Rigidbody rb = botObj.GetComponent<Rigidbody>();
            if (rb == null) rb = botObj.AddComponent<Rigidbody>();
            rb.mass = 1f;
            rb.freezeRotation = true;

            // Colorize bot meshes
            Color botColor = BotColors[i % BotColors.Length];
            Renderer[] rends = botObj.GetComponentsInChildren<Renderer>();
            foreach (var r in rends)
            {
                if (r.material.HasProperty("_Color"))
                {
                    r.material.color = botColor;
                }
                else if (r.material.HasProperty("_BaseColor"))
                {
                    r.material.SetColor("_BaseColor", botColor);
                }
            }

            activeBots.Add(botObj);
            GameManager.Instance?.RegisterBot(botObj);
        }

        Debug.Log($"BotSpawner: Successfully spawned {activeBots.Count} bots.");
    }

    public void ClearBots()
    {
        foreach (var bot in activeBots)
        {
            if (bot != null) Destroy(bot);
        }
        activeBots.Clear();
    }
}

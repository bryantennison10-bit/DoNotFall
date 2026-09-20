using System.Collections.Generic;
using UnityEngine;

// Spawns 3-4 AI opponents on the top floor of the hex arena at match start.
// Each bot gets a distinct unique color, while the human player remains the glowing colorful star!
public class BotSpawner : MonoBehaviour
{
    public static BotSpawner Instance { get; private set; }

    [Header("Bot Prefab & Configuration")]
    [Tooltip("Character prefab to spawn as bots (uses player template if unassigned)")]
    public GameObject botPrefab;

    [Tooltip("Number of AI bots to compete with the player (3 bots + 1 player = 4 competitors)")]
    public int botCount = 3;

    private static readonly string[] BotNames = new string[]
    {
        "DashMaster", "HexRunner", "ShadowGlider", "SpeedyPro", "BounceKing", "Acrobat"
    };

    // Distinct colorful palette for each bot
    private static readonly Color[] BotColors = new Color[]
    {
        new Color(0.95f, 0.30f, 0.25f), // Bot 1: Coral Crimson Red
        new Color(0.20f, 0.65f, 0.98f), // Bot 2: Sky Azure Blue
        new Color(0.98f, 0.82f, 0.18f), // Bot 3: Sunshine Amber Yellow
        new Color(0.25f, 0.85f, 0.55f), // Bot 4: Mint Emerald Green
        new Color(0.78f, 0.32f, 0.92f), // Bot 5: Vivid Violet Purple
        new Color(0.98f, 0.55f, 0.15f)  // Bot 6: Warm Flame Orange
    };

    private List<GameObject> activeBots = new List<GameObject>();

    void Awake()
    {
        Instance = this;
    }

    public void SpawnBots()
    {
        ClearBots();

        // If no bot prefab assigned, find player in scene to use as 3D template
        if (botPrefab == null)
        {
            PlayerMovement p = FindObjectOfType<PlayerMovement>();
            if (p != null)
            {
                botPrefab = p.gameObject;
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
            Vector3 pos = (spawnPoints != null && (i + 1) < spawnPoints.Count)
                ? spawnPoints[i + 1]
                : new Vector3(Random.Range(-3f, 3f), 1.5f, Random.Range(-3f, 3f));

            GameObject botObj = null;
            if (botPrefab != null)
            {
                botObj = Instantiate(botPrefab, pos, Quaternion.identity);

                // Destroy cloned cameras, listeners, and player trails so bot doesn't interfere
                foreach (Camera c in botObj.GetComponentsInChildren<Camera>())
                {
                    Destroy(c.gameObject);
                }
                foreach (AudioListener a in botObj.GetComponentsInChildren<AudioListener>())
                {
                    Destroy(a);
                }
                foreach (TrailRenderer tr in botObj.GetComponentsInChildren<TrailRenderer>())
                {
                    Destroy(tr);
                }
                Transform marker = botObj.transform.Find("PlayerMarker");
                if (marker != null) Destroy(marker.gameObject);
            }
            else
            {
                botObj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                botObj.transform.position = pos;
            }

            botObj.name = $"Bot_{i + 1}_{BotNames[i % BotNames.Length]}";
            try { botObj.tag = "Bot"; } catch {}

            // Remove player movement so AI controls this character
            PlayerMovement pMove = botObj.GetComponent<PlayerMovement>();
            if (pMove != null) Destroy(pMove);

            // Ensure BotController
            BotController botCtrl = botObj.GetComponent<BotController>();
            if (botCtrl == null) botCtrl = botObj.AddComponent<BotController>();
            botCtrl.botName = BotNames[i % BotNames.Length];
            botCtrl.moveSpeed = Random.Range(3.8f, 4.2f);
            botCtrl.jumpForce = 6.8f;

            // Ensure PlayerPush
            if (botObj.GetComponent<PlayerPush>() == null)
            {
                botObj.AddComponent<PlayerPush>();
            }

            // Ensure smooth CapsuleCollider with zero friction
            CapsuleCollider capsule = botObj.GetComponent<CapsuleCollider>();
            if (capsule == null)
            {
                capsule = botObj.AddComponent<CapsuleCollider>();
                capsule.center = new Vector3(0f, 0.9f, 0f);
                capsule.radius = 0.32f;
                capsule.height = 1.8f;
            }
            capsule.material = new PhysicMaterial("BotNoFriction")
            {
                dynamicFriction = 0f,
                staticFriction  = 0f,
                frictionCombine = PhysicMaterialCombine.Minimum
            };

            // Ensure Rigidbody
            Rigidbody rb = botObj.GetComponent<Rigidbody>();
            if (rb == null) rb = botObj.AddComponent<Rigidbody>();
            rb.mass = 1f;
            rb.freezeRotation = true;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            // Apply unique distinct color to this bot
            Color botColor = BotColors[i % BotColors.Length];
            Renderer[] rends = botObj.GetComponentsInChildren<Renderer>();
            foreach (var r in rends)
            {
                if (r.sharedMaterial != null)
                {
                    Material m = new Material(r.sharedMaterial);
                    if (m.HasProperty("_Color")) m.color = botColor;
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", botColor);
                    if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
                    r.material = m;
                }
            }

            // Assign clean animator controller
            RuntimeAnimatorController cleanController = Resources.Load<RuntimeAnimatorController>("DoNotFall_Character");
            if (cleanController != null)
            {
                Animator a = botObj.GetComponentInChildren<Animator>();
                if (a != null) a.runtimeAnimatorController = cleanController;
            }

            activeBots.Add(botObj);
            GameManager.Instance?.RegisterBot(botObj);
        }

        Debug.Log($"BotSpawner: Successfully spawned {activeBots.Count} colorful bots.");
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

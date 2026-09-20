using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

// Generates a multi-floor hexagonal arena made of hex tiles, arranged in rings
// around the center, exactly like Do Not Fall .io.
public class ArenaGenerator : MonoBehaviour
{
    public static ArenaGenerator Instance { get; private set; }

    [Header("Tile Prefabs")]
    [Tooltip("Tile prefabs to use — one is picked at random for each spot")]
    public GameObject[] tilePrefabs;

    [Header("Arena Dimensions")]
    [Tooltip("How many rings of tiles around center per floor (0 = 1, 1 = 7, 2 = 19, 3 = 37, 4 = 61 tiles)")]
    public int radius = 4;

    [Tooltip("Distance between tile centers — 0 to auto-calculate from tile width")]
    public float tileSpacing = 0f;

    [Tooltip("Visible gap between adjacent tiles so they do not overlap or clip into each other")]
    public float tileGap = 0.08f;

    [Header("Multi-Floor Settings")]
    [Tooltip("Number of floors stacked vertically (typically 3 in Do Not Fall .io)")]
    public int floorCount = 3;

    [Tooltip("Vertical distance between consecutive floors")]
    public float floorHeightSpacing = 7.5f;

    public enum ColorfulMode { MosaicAllTiles, PerFloorTheme }

    [Header("Colorful Tiles System (Do Not Fall .io)")]
    [Tooltip("Choose between a vibrant mosaic of all 5 tiles or distinct floor themes")]
    public ColorfulMode colorfulMode = ColorfulMode.MosaicAllTiles;

    [Tooltip("If true, force-override every tile's color with the palette (Grass/Sand/Dirt/Stone/Water). "
           + "If false, each hextile prefab uses its own natural material color when multiple different prefabs are assigned.")]
    [FormerlySerializedAs("useColorfulPalette")]
    public bool overrideTileColors = false;

    // Authentic vibrant colors matching Kenney's Hextiles
    public static readonly Color ColorGrass = new Color(0.28f, 0.78f, 0.35f);  // Lush Green
    public static readonly Color ColorSand  = new Color(0.96f, 0.82f, 0.32f);  // Golden Sand
    public static readonly Color ColorDirt  = new Color(0.62f, 0.42f, 0.25f);  // Earth Brown
    public static readonly Color ColorStone = new Color(0.55f, 0.58f, 0.65f);  // Slate Grey
    public static readonly Color ColorWater = new Color(0.22f, 0.68f, 0.95f);  // Cyan Water

    public static readonly Color[] AllColorfulTiles = new Color[]
    {
        ColorGrass,
        ColorSand,
        ColorDirt,
        ColorStone,
        ColorWater
    };

    [Header("Floor Level Colors")]
    [Tooltip("Colors to tint each floor for floor badges and progression")]
    public Color[] floorColors = new Color[]
    {
        new Color(0.28f, 0.78f, 0.35f), // Floor 1: Grass Green
        new Color(0.96f, 0.82f, 0.32f), // Floor 2: Sand Gold
        new Color(0.62f, 0.42f, 0.25f)  // Floor 3: Dirt/Stone
    };

    [Header("Generation")]
    [Tooltip("Generate the arena automatically on Start")]
    public bool generateOnStart = true;

    [Tooltip("Create an elimination KillZone trigger automatically below the lowest floor")]
    public bool createKillZone = true;

    private List<Vector3> topFloorSpawnPositions = new List<Vector3>();

    void Awake()
    {
        Instance = this;
    }

    (float xStep, float zStep) MeasureSpacing(GameObject prefab)
    {
        GameObject temp = Instantiate(prefab, Vector3.zero, Quaternion.identity);

        // Apply the same scale EnsureTileComponents would apply,
        // so measured spacing matches actual in-game tile size.
        if (temp.transform.localScale == Vector3.one)
        {
            temp.transform.localScale = new Vector3(2f, 2f, 2f);
        }

        Renderer[] renderers = temp.GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
        {
            DestroyImmediate(temp);
            return (2.0f + tileGap, 1.732f + tileGap);
        }

        Bounds bounds = renderers[0].bounds;
        foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);

        float measuredWidth = bounds.size.x;
        float measuredDepth = bounds.size.z;

        // Correct regular pointy-topped hex packing:
        // Horizontal distance between adjacent tile columns:
        float xStep = measuredWidth + tileGap;
        // Vertical distance between adjacent tile rows:
        float zStep = (measuredDepth * 0.75f) + (tileGap * 0.75f);

        DestroyImmediate(temp);
        return (xStep, zStep);
    }

    void Start()
    {
        if (generateOnStart)
        {
            Generate();
        }

        // Auto-ensure GameManager exists so match, bots, and UI start properly
        if (FindObjectOfType<GameManager>() == null)
        {
            GameObject gmObj = new GameObject("GameManager");
            gmObj.AddComponent<GameManager>();
        }
    }

    [ContextMenu("Generate Arena")]
    public void Generate()
    {
        if (tilePrefabs == null || tilePrefabs.Length == 0)
        {
            Debug.LogWarning("ArenaGenerator: no tile prefabs assigned!");
            return;
        }

        // Clear any previously generated tiles
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(transform.GetChild(i).gameObject);
        }
        topFloorSpawnPositions.Clear();

        float xStep, zStep;
        if (tileSpacing > 0f)
        {
            xStep = tileSpacing + tileGap;
            zStep = (tileSpacing * (Mathf.Sqrt(3f) / 2f)) + (tileGap * 0.75f);
        }
        else
        {
            (xStep, zStep) = MeasureSpacing(tilePrefabs[0]);
        }

        // Generate each floor
        for (int floor = 0; floor < floorCount; floor++)
        {
            float floorY = -floor * floorHeightSpacing;
            GameObject floorParent = new GameObject($"Floor_{floor + 1}");
            floorParent.transform.SetParent(transform);
            floorParent.transform.localPosition = new Vector3(0, floorY, 0);

            Color floorColor = (floorColors != null && floor < floorColors.Length)
                ? floorColors[floor]
                : Color.white;

            for (int q = -radius; q <= radius; q++)
            {
                int r1 = Mathf.Max(-radius, -q - radius);
                int r2 = Mathf.Min(radius, -q + radius);

                for (int r = r1; r <= r2; r++)
                {
                    // Regular hex axial coordinate mapping:
                    float x = xStep * (q + r / 2f);
                    float z = zStep * r;

                    // Pick from tilePrefabs (grass, sand, dirt, stone, water)
                    GameObject prefab = tilePrefabs[Random.Range(0, tilePrefabs.Length)];
                    GameObject tileObj = Instantiate(prefab, new Vector3(x, floorY, z), Quaternion.identity, floorParent.transform);
                    tileObj.name = $"Tile_{prefab.name}_F{floor + 1}_{q}_{r}";

                    // Ensure required components (Collider, Rigidbody, Tile)
                    EnsureTileComponents(tileObj);

                    // Apply tile colors:
                    // - If overrideTileColors = true  → force-apply palette color (MosaicAllTiles or PerFloorTheme)
                    // - If overrideTileColors = false  → let each hextile prefab use its own natural material
                    //   (this gives authentic Kenney look: grass=green, sand=yellow, dirt=brown, stone=grey, water=blue)
                    if (overrideTileColors)
                    {
                        Color chosenColor = ColorGrass;
                        if (colorfulMode == ColorfulMode.MosaicAllTiles)
                        {
                            chosenColor = AllColorfulTiles[Random.Range(0, AllColorfulTiles.Length)];
                        }
                        else
                        {
                            // Per floor theme: Floor 1 = Grass, Floor 2 = Sand, Floor 3 = Dirt/Stone
                            if (floor == 0) chosenColor = ColorGrass;
                            else if (floor == 1) chosenColor = ColorSand;
                            else chosenColor = (Random.value > 0.5f) ? ColorDirt : ColorStone;
                        }

                        Renderer[] rends = tileObj.GetComponentsInChildren<Renderer>();
                        foreach (var rend in rends)
                        {
                            if (rend.material.HasProperty("_Color"))
                            {
                                rend.material.color = chosenColor;
                            }
                            else if (rend.material.HasProperty("_BaseColor"))
                            {
                                rend.material.SetColor("_BaseColor", chosenColor);
                            }
                        }
                    }
                    // else: natural prefab materials are used as-is (authentic hextile look)

                    // Save top floor positions for player & bot spawning
                    if (floor == 0)
                    {
                        topFloorSpawnPositions.Add(new Vector3(x, floorY + 1.2f, z));
                    }
                }
            }
        }

        if (createKillZone)
        {
            SetupKillZone();
        }

        Debug.Log($"ArenaGenerator: Generated {floorCount} floors with radius {radius} using {tilePrefabs.Length} colorful tile types.");
    }

    private void EnsureTileComponents(GameObject tileObj)
    {
        // 1. Auto-scale only if the tile is still at default scale 1
        //    (prefabs baked at scale 2 won't be re-scaled)
        if (tileObj.transform.localScale == Vector3.one)
        {
            tileObj.transform.localScale = new Vector3(2f, 2f, 2f);
        }

        // 2. Ensure Collider: prefer exact convex MeshCollider matching the hex tile
        Collider existingCol = tileObj.GetComponentInChildren<Collider>();
        if (existingCol == null)
        {
            MeshFilter mf = tileObj.GetComponentInChildren<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                MeshCollider mc = tileObj.AddComponent<MeshCollider>();
                mc.convex = true;
                mc.sharedMesh = mf.sharedMesh;
                existingCol = mc;
            }
            else
            {
                BoxCollider box = tileObj.AddComponent<BoxCollider>();
                box.size = new Vector3(1f, 0.2f, 1.155f);
                box.center = new Vector3(0f, 0.1f, 0f);
                existingCol = box;
            }
        }

        if (existingCol != null && existingCol.material == null)
        {
            PhysicMaterial tileMat = new PhysicMaterial("TileLowFriction")
            {
                dynamicFriction = 0.05f,
                staticFriction = 0.05f,
                frictionCombine = PhysicMaterialCombine.Minimum
            };
            existingCol.material = tileMat;
        }

        // 3. Ensure Rigidbody
        Rigidbody rb = tileObj.GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = tileObj.AddComponent<Rigidbody>();
            rb.mass = 1f;
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        // 4. Ensure Tile script
        Tile tile = tileObj.GetComponent<Tile>();
        if (tile == null)
        {
            tile = tileObj.AddComponent<Tile>();
            tile.fallDelay = 0.65f;
            tile.destroyAfter = 2.5f;
        }
    }

    private void SetupKillZone()
    {
        float killY = -(floorCount * floorHeightSpacing + 5f);
        GameObject killObj = new GameObject("KillZone");
        killObj.transform.SetParent(transform);
        killObj.transform.position = new Vector3(0, killY, 0);

        BoxCollider col = killObj.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(200f, 4f, 200f);

        killObj.AddComponent<KillZone>();

        // Optional visual water plane
        GameObject waterVis = GameObject.CreatePrimitive(PrimitiveType.Plane);
        waterVis.name = "WaterVisual";
        waterVis.transform.SetParent(killObj.transform);
        waterVis.transform.localPosition = new Vector3(0, 1.5f, 0);
        waterVis.transform.localScale = new Vector3(20f, 1f, 20f);
        DestroyImmediate(waterVis.GetComponent<Collider>());

        Renderer rend = waterVis.GetComponent<Renderer>();
        if (rend != null)
        {
            rend.material.color = new Color(0.1f, 0.45f, 0.85f, 0.85f);
        }
    }

    public List<Vector3> GetSpawnPositions(int count)
    {
        List<Vector3> results = new List<Vector3>();
        if (topFloorSpawnPositions.Count == 0)
        {
            results.Add(new Vector3(0, 1.5f, 0));
            return results;
        }

        List<Vector3> pool = new List<Vector3>(topFloorSpawnPositions);
        // Shuffle pool
        for (int i = 0; i < pool.Count; i++)
        {
            int r = Random.Range(i, pool.Count);
            Vector3 temp = pool[i];
            pool[i] = pool[r];
            pool[r] = temp;
        }

        for (int i = 0; i < Mathf.Min(count, pool.Count); i++)
        {
            results.Add(pool[i]);
        }

        return results;
    }
}

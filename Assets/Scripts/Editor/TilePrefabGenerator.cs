#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// ============================================================
// Tools > Generate All Hextile Prefabs
// Creates 5 authentic hex tile prefabs:
//   dirt1, grass1, sand1, stone1, water1
// Each gets: BoxCollider + Rigidbody(kinematic) + Tile script
// Colors are baked per tile type to fix colormap texture issue.
// Automatically assigns all 5 to ArenaGenerator in the scene.
// ============================================================
public class TilePrefabGenerator : MonoBehaviour
{
    // Authentic Kenney Hextiles colors (matches Do Not Fall .io look)
    private static readonly (string name, Color color)[] TileData = new (string, Color)[]
    {
        ("dirt",  new Color(0.62f, 0.42f, 0.25f)),  // Earth Brown
        ("grass", new Color(0.28f, 0.78f, 0.35f)),  // Lush Green
        ("sand",  new Color(0.96f, 0.82f, 0.32f)),  // Golden Sand
        ("stone", new Color(0.55f, 0.58f, 0.65f)),  // Slate Grey
        ("water", new Color(0.22f, 0.68f, 0.95f)),  // Cyan Blue
    };

    [MenuItem("Tools/Generate All Hextile Prefabs")]
    public static void GenerateAllPrefabs()
    {
        int successCount = 0;
        var generatedPrefabPaths = new List<string>();

        foreach (var (tileName, tileColor) in TileData)
        {
            string glbPath    = $"Assets/Hextiles/{tileName}.glb";
            string prefabPath = $"Assets/Hextiles/{tileName}1.prefab";
            string matPath    = $"Assets/Hextiles/{tileName}_mat.mat";

            // Load the GLB model asset
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(glbPath);
            if (model == null)
            {
                Debug.LogWarning($"[HextileGen] GLB not found: {glbPath} — skipping.");
                continue;
            }

            // Instantiate a copy in the scene (temporary)
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.name = tileName;
            instance.transform.localScale = new Vector3(2f, 2f, 2f);

            // ---- Create & apply unique material with authentic color ----
            // This bypasses the missing colormap.png texture issue in GLB imports.
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                Shader lit = Shader.Find("Universal Render Pipeline/Lit") 
                          ?? Shader.Find("Standard");
                Material mat = new Material(lit) { name = $"Mat_{tileName}" };

                if (mat.HasProperty("_BaseColor"))
                    mat.SetColor("_BaseColor", tileColor);
                else if (mat.HasProperty("_Color"))
                    mat.color = tileColor;

                // Enable smoothness / metallic for a nice shiny look
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.35f);
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.35f);

                // Delete old material asset if it exists, then save fresh
                AssetDatabase.DeleteAsset(matPath);
                AssetDatabase.CreateAsset(mat, matPath);
                AssetDatabase.SaveAssets();

                Material savedMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                foreach (Renderer r in renderers)
                {
                    r.sharedMaterial = savedMat;
                }
            }

            // ---- BoxCollider (sized for hex tile at scale 5) ----
            BoxCollider col = instance.GetComponentInChildren<BoxCollider>();
            if (col == null) col = instance.GetComponent<BoxCollider>();
            if (col == null)
            {
                col = instance.AddComponent<BoxCollider>();
                col.size   = new Vector3(1f, 0.2f, 1.155f);
                col.center = new Vector3(0f, 0.1f, 0f);
            }

            // ---- Rigidbody (kinematic — physics handled by Tile script) ----
            Rigidbody rb = instance.GetComponent<Rigidbody>();
            if (rb == null)
            {
                rb             = instance.AddComponent<Rigidbody>();
                rb.mass        = 1f;
                rb.isKinematic = true;
                rb.useGravity  = false;
            }

            // ---- Tile script ----
            Tile tile = instance.GetComponent<Tile>();
            if (tile == null)
            {
                tile             = instance.AddComponent<Tile>();
                tile.fallDelay   = 0.65f;
                tile.destroyAfter = 2.5f;
            }

            // ---- Save as Prefab ----
            PrefabUtility.SaveAsPrefabAssetAndConnect(
                instance, prefabPath, InteractionMode.AutomatedAction);
            DestroyImmediate(instance);

            generatedPrefabPaths.Add(prefabPath);
            successCount++;
            Debug.Log($"[HextileGen] Saved prefab: {prefabPath}");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // ---- Auto-assign all prefabs to ArenaGenerator in the scene ----
        ArenaGenerator arena = FindObjectOfType<ArenaGenerator>();
        if (arena != null && generatedPrefabPaths.Count > 0)
        {
            GameObject[] prefabArray = new GameObject[generatedPrefabPaths.Count];
            for (int i = 0; i < generatedPrefabPaths.Count; i++)
            {
                prefabArray[i] = AssetDatabase.LoadAssetAtPath<GameObject>(generatedPrefabPaths[i]);
            }

            arena.tilePrefabs = prefabArray;
            EditorUtility.SetDirty(arena);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            Debug.Log($"[HextileGen] Auto-assigned {prefabArray.Length} tile prefabs to ArenaGenerator!");
        }
        else
        {
            Debug.LogWarning("[HextileGen] ArenaGenerator not found in scene — manually drag " +
                             "dirt1/grass1/sand1/stone1/water1 prefabs into ArenaGenerator.tilePrefabs[].");
        }

        Debug.Log($"[HextileGen] Complete! {successCount}/{TileData.Length} prefabs generated. " +
                  "Press Ctrl+S to save scene.");
    }
}
#endif

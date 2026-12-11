using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ForestCollisionUtility
{
    [MenuItem("Tools/Forest/Inspect Collision Coverage")]
    public static void Inspect()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid()) { Debug.LogError("No active scene."); return; }
        StringBuilder report = BuildReport(scene);
        string path = Path.Combine(Application.dataPath, "../Logs/ForestCollisionReport.txt");
        File.WriteAllText(path, report.ToString());
        Debug.Log("Forest collision inspection saved to " + path + "\n" + report);
    }

    [MenuItem("Tools/Forest/Apply Complete Collisions")]
    public static void Apply()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.name != "Forest")
        {
            Debug.LogError("Open the Forest scene before applying forest collisions.");
            return;
        }

        int obstacleLayer = LayerMask.NameToLayer("Obstacle");
        if (obstacleLayer < 0)
        {
            Debug.LogError("The project has no Obstacle layer.");
            return;
        }

        int meshCount = 0, added = 0, rocksFixed = 0, layersSet = 0, skippedWalkable = 0, skippedDynamic = 0;
        foreach (MeshFilter filter in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
        {
            Mesh mesh = filter.sharedMesh;
            if (mesh == null || !IsForestEnvironment(filter.transform)) continue;
            meshCount++;
            if (ShouldSkipWalkableSurface(filter.transform))
            {
                skippedWalkable++;
                continue;
            }

            GameObject go = filter.gameObject;
            Rigidbody body = go.GetComponent<Rigidbody>();
            Collider[] existing = go.GetComponents<Collider>();
            bool isRock = IsRock(filter.transform);
            MeshCollider meshCollider = go.GetComponent<MeshCollider>();

            if (isRock)
            {
                foreach (Collider collider in existing)
                {
                    if (collider == null || collider.isTrigger || collider is MeshCollider) continue;
                    Undo.DestroyObjectImmediate(collider);
                    rocksFixed++;
                }
                if (meshCollider == null)
                {
                    if (body != null && !body.isKinematic) { skippedDynamic++; continue; }
                    meshCollider = Undo.AddComponent<MeshCollider>(go);
                    added++;
                }
                meshCollider.sharedMesh = mesh;
                meshCollider.convex = body != null;
                EditorUtility.SetDirty(meshCollider);
            }
            else
            {
                bool hasSolidCollider = false;
                foreach (Collider collider in existing)
                    if (collider != null && !collider.isTrigger) { hasSolidCollider = true; break; }

                if (!hasSolidCollider)
                {
                    if (body != null && !body.isKinematic) { skippedDynamic++; continue; }
                    if (meshCollider == null)
                    {
                        meshCollider = Undo.AddComponent<MeshCollider>(go);
                        added++;
                    }
                    meshCollider.sharedMesh = mesh;
                    meshCollider.convex = body != null;
                    EditorUtility.SetDirty(meshCollider);
                }
            }

            bool hasObstacleCollider = false;
            foreach (Collider collider in go.GetComponents<Collider>())
                if (collider != null && collider.enabled && !collider.isTrigger) { hasObstacleCollider = true; break; }
            if (hasObstacleCollider && go.layer != obstacleLayer)
            {
                Undo.RecordObject(go, "Set Forest obstacle layer");
                go.layer = obstacleLayer;
                PrefabUtility.RecordPrefabInstancePropertyModifications(go);
                layersSet++;
            }
        }

        // Include primitive and compound colliders placed on separate child objects,
        // even when their GameObjects do not have a MeshFilter.
        foreach (Collider collider in Object.FindObjectsByType<Collider>(FindObjectsInactive.Include))
        {
            if (collider == null || !collider.enabled || collider.isTrigger) continue;
            if (!collider.gameObject.scene.Equals(scene) || !IsForestEnvironment(collider.transform) || ShouldSkipWalkableSurface(collider.transform)) continue;
            if (collider.gameObject.layer != obstacleLayer)
            {
                Undo.RecordObject(collider.gameObject, "Set Forest obstacle layer");
                collider.gameObject.layer = obstacleLayer;
                PrefabUtility.RecordPrefabInstancePropertyModifications(collider.gameObject);
                layersSet++;
            }
        }

        // The hand-made invisible perimeter already uses BoxColliders. Put every
        // physical segment on the layer checked by PlayerMovement.
        GameObject walls = FindSceneObject(scene, "ParedesInvisiveis");
        int wallColliders = 0;
        if (walls != null)
        {
            foreach (Collider collider in walls.GetComponentsInChildren<Collider>(true))
            {
                if (collider == null || collider.isTrigger) continue;
                if (collider.gameObject.layer != obstacleLayer)
                {
                    Undo.RecordObject(collider.gameObject, "Set invisible wall obstacle layer");
                    collider.gameObject.layer = obstacleLayer;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(collider.gameObject);
                    layersSet++;
                }
                wallColliders++;
            }
        }

        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene);
        StringBuilder report = new StringBuilder();
        report.AppendLine("Applied Forest collision coverage");
        report.AppendLine("Mesh objects reviewed: " + meshCount);
        report.AppendLine("MeshColliders added: " + added);
        report.AppendLine("Primitive rock colliders replaced: " + rocksFixed);
        report.AppendLine("Objects moved to Obstacle layer: " + layersSet);
        report.AppendLine("Walkable ground meshes skipped: " + skippedWalkable);
        report.AppendLine("Dynamic meshes skipped: " + skippedDynamic);
        report.AppendLine("Invisible wall colliders on Obstacle: " + wallColliders);
        report.AppendLine("Scene saved: " + saved);
        report.Append(BuildReport(scene));
        string reportPath = Path.Combine(Application.dataPath, "../Logs/ForestCollisionReport.txt");
        File.WriteAllText(reportPath, report.ToString());
        Debug.Log(report.ToString());
    }

    private static StringBuilder BuildReport(Scene scene)
    {
        StringBuilder report = new StringBuilder();
        report.AppendLine("Forest collision coverage: " + scene.name);
        int terrainCount = 0, terrainColliderCount = 0, treeCount = 0, prototypeCount = 0;
        foreach (Terrain terrain in Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include))
        {
            if (!terrain.gameObject.scene.Equals(scene) || terrain.terrainData == null) continue;
            terrainCount++;
            TreePrototype[] prototypes = terrain.terrainData.treePrototypes;
            TreeInstance[] trees = terrain.terrainData.treeInstances;
            treeCount += trees.Length;
            prototypeCount += prototypes.Length;
            report.AppendLine("Terrain " + terrain.name + ": trees=" + trees.Length + ", prototypes=" + prototypes.Length);
            for (int i = 0; i < prototypes.Length; i++)
            {
                GameObject prefab = prototypes[i].prefab;
                int colliders = prefab == null ? 0 : prefab.GetComponentsInChildren<Collider>(true).Length;
                report.AppendLine("  Tree prototype " + i + ": " + (prefab == null ? "<null>" : prefab.name) + ", prefabColliders=" + colliders);
            }
        }
        foreach (TerrainCollider collider in Object.FindObjectsByType<TerrainCollider>(FindObjectsInactive.Include))
            if (collider.gameObject.scene.Equals(scene)) terrainColliderCount++;

        int meshCount = 0, missingCollider = 0, obstacleMeshes = 0;
        foreach (MeshFilter filter in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
        {
            if (filter.sharedMesh == null || !filter.gameObject.scene.Equals(scene) || !IsForestEnvironment(filter.transform) || ShouldSkipWalkableSurface(filter.transform)) continue;
            meshCount++;
            if (filter.GetComponents<Collider>().Length == 0) missingCollider++;
            else if (filter.gameObject.layer == LayerMask.NameToLayer("Obstacle")) obstacleMeshes++;
        }
        report.AppendLine("Terrain components=" + terrainCount + ", TerrainColliders=" + terrainColliderCount + ", tree instances=" + treeCount + ", tree prototypes=" + prototypeCount);
        report.AppendLine("Forest solid mesh filters=" + meshCount + ", missing colliders=" + missingCollider + ", already on Obstacle=" + obstacleMeshes);
        return report;
    }

    private static GameObject FindSceneObject(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == name) return root;
            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform child in children)
                if (child.name == name) return child.gameObject;
        }
        return null;
    }

    private static bool IsForestEnvironment(Transform current)
    {
        while (current != null)
        {
            if (current.name == "exemplo area da floresta" || current.name == "Troncos" || current.name == "ParedesInvisiveis") return true;
            if (current.name.StartsWith("Trunk")) return true;
            current = current.parent;
        }
        return false;
    }

    private static bool IsRock(Transform current)
    {
        while (current != null)
        {
            string lower = current.name.ToLowerInvariant();
            if (lower.Contains("pedra") || lower.Contains("rock") || lower.Contains("rocha")) return true;
            if (current.name == "exemplo area da floresta") return false;
            current = current.parent;
        }
        return false;
    }

    private static bool ShouldSkipWalkableSurface(Transform current)
    {
        while (current != null)
        {
            string lower = current.name.ToLowerInvariant();
            if (lower.Contains("chão") || lower.Contains("chao") || lower.Contains("floor") || lower.Contains("ground") || lower.Contains("piso") || lower.StartsWith("terrain")) return true;
            if (current.name == "exemplo area da floresta") return false;
            current = current.parent;
        }
        return false;
    }
}


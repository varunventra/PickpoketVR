using UnityEngine;
using UnityEditor;
using UnityEngine.AI;

/// <summary>
/// Rebuilds Pedestrian and Cop prefabs using Synty PolygonGeneric/PolygonStarter character models.
/// Menu: PickpoketVR > Rebuild NPC Prefabs
/// </summary>
public static class NPCPrefabBuilder
{
    static readonly string[] pedestrianModels = {
        "Assets/Synty/PolygonGeneric/Prefabs/Characters/SM_Gen_Chr_Street_Male_01.prefab",
        "Assets/Synty/PolygonGeneric/Prefabs/Characters/SM_Gen_Chr_Street_Male_02.prefab",
        "Assets/Synty/PolygonGeneric/Prefabs/Characters/SM_Gen_Chr_Street_Male_03.prefab",
        "Assets/Synty/PolygonGeneric/Prefabs/Characters/SM_Gen_Chr_Street_Male_04.prefab",
        "Assets/Synty/PolygonGeneric/Prefabs/Characters/SM_Gen_Chr_Street_Female_01.prefab",
        "Assets/Synty/PolygonGeneric/Prefabs/Characters/SM_Gen_Chr_Street_Female_02.prefab",
        "Assets/Synty/PolygonGeneric/Prefabs/Characters/SM_Gen_Chr_Street_Female_03.prefab",
        "Assets/Synty/PolygonGeneric/Prefabs/Characters/SM_Gen_Chr_Street_Female_04.prefab",
    };

    const string copModelPath = "Assets/Synty/PolygonStarter/Prefabs/Characters/SM_Bean_Cop_01.prefab";

    [MenuItem("PickpoketVR/Rebuild NPC Prefabs")]
    public static void RebuildAll()
    {
        BuildPedestrianPrefabs();
        BuildCopPrefab();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[NPCPrefabBuilder] All NPC prefabs rebuilt.");
    }

    static void BuildPedestrianPrefabs()
    {
        // Build an array of pedestrian variant prefabs
        for (int i = 0; i < pedestrianModels.Length; i++)
        {
            var modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(pedestrianModels[i]);
            if (modelPrefab == null)
            {
                Debug.LogWarning($"[NPCPrefabBuilder] Model not found: {pedestrianModels[i]}");
                continue;
            }

            string savePath = $"Assets/Prefabs/Pedestrian_{i}.prefab";
            BuildPedestrianFromModel(modelPrefab, savePath, i);
        }

        // Also update the main Pedestrian.prefab to use variant 0
        var mainModel = AssetDatabase.LoadAssetAtPath<GameObject>(pedestrianModels[0]);
        if (mainModel != null)
            BuildPedestrianFromModel(mainModel, "Assets/Prefabs/Pedestrian.prefab", 0);
    }

    static void BuildPedestrianFromModel(GameObject modelPrefab, string savePath, int index)
    {
        var root = new GameObject("Pedestrian");

        // Add the character model — raised by 0.72 to compensate for humanoid muscle
        // animation pushing feet below the root transform
        var model = Object.Instantiate(modelPrefab, root.transform);
        model.name = "Model";
        model.transform.localPosition = new Vector3(0f, 0.72f, 0f);
        model.transform.localRotation = Quaternion.identity;

        // Disable root motion so NavMeshAgent controls position
        var modelAnimator = model.GetComponentInChildren<Animator>();
        if (modelAnimator != null)
            modelAnimator.applyRootMotion = false;

        // NavMeshAgent
        var agent = root.AddComponent<NavMeshAgent>();
        agent.speed = 2f;
        agent.angularSpeed = 120f;
        agent.acceleration = 8f;
        agent.stoppingDistance = 0.5f;
        agent.radius = 0.4f;
        agent.height = 2f;
        agent.baseOffset = 0f;

        // Pedestrian script
        root.AddComponent<Pedestrian>();

        // NPCAnimator — drives walk/idle from NavMeshAgent speed
        root.AddComponent<NPCAnimator>();

        // Assign animator controller to the model's Animator
        var animator = model.GetComponentInChildren<Animator>();
        if (animator != null)
        {
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/NPC_Controller.controller");
            if (controller != null)
                animator.runtimeAnimatorController = controller;
        }

        // Capsule collider for physics
        var col = root.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0, 1f, 0);
        col.radius = 0.4f;
        col.height = 2f;

        // Pocket zone (trigger collider at hip/back for pickpocketing)
        // Large enough to reliably trigger with keyboard hand controls
        var pocketZone = new GameObject("PocketZone");
        pocketZone.transform.SetParent(root.transform);
        pocketZone.transform.localPosition = new Vector3(0, 0.85f, -0.35f);
        pocketZone.tag = "PocketZone";
        var pocketCol = pocketZone.AddComponent<SphereCollider>();
        pocketCol.radius = 0.6f;
        pocketCol.isTrigger = true;

        // Save prefab
        PrefabUtility.SaveAsPrefabAssetAndConnect(root, savePath, InteractionMode.AutomatedAction);
        Object.DestroyImmediate(root);
        Debug.Log($"[NPCPrefabBuilder] Created {savePath}");
    }

    static void BuildCopPrefab()
    {
        var modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(copModelPath);
        if (modelPrefab == null)
        {
            Debug.LogWarning($"[NPCPrefabBuilder] Cop model not found: {copModelPath}");
            return;
        }

        var root = new GameObject("Cop");

        // Add the cop model
        var model = Object.Instantiate(modelPrefab, root.transform);
        model.name = "Model";
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;

        // NavMeshAgent
        var agent = root.AddComponent<NavMeshAgent>();
        agent.speed = 2.5f;
        agent.angularSpeed = 180f;
        agent.acceleration = 10f;
        agent.stoppingDistance = 0.5f;
        agent.radius = 0.5f;
        agent.height = 2.1f;
        agent.baseOffset = 0f;

        // CopAI script
        root.AddComponent<CopAI>();

        // CopBob — walk bob animation for bean cop (no humanoid rig)
        root.AddComponent<CopBob>();

        // Capsule collider
        var col = root.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0, 1.05f, 0);
        col.radius = 0.5f;
        col.height = 2.1f;

        // Save prefab
        string savePath = "Assets/Prefabs/Cop.prefab";
        PrefabUtility.SaveAsPrefabAssetAndConnect(root, savePath, InteractionMode.AutomatedAction);
        Object.DestroyImmediate(root);
        Debug.Log($"[NPCPrefabBuilder] Created {savePath}");
    }
}

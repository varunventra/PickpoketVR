using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Spawns pedestrians + cops using Quaternius character models.
/// Each NPC gets a personality from the template pool + visual tint.
/// </summary>
public class NPCSpawner : MonoBehaviour
{
    [Header("Spawn Counts")]
    public int pedestrianCount = 50;
    public int copCount = 3;

    [System.Serializable]
    public struct ModelEntry
    {
        public string path;        // Asset path (as returned by NPCPersonality.GetModelPath)
        public GameObject prefab;  // Serialized reference — this is what ships in a build
    }

    [Header("Model Registry (auto-filled in editor, required for builds)")]
    [Tooltip("Serialized model references so NPCs spawn in standalone builds. " +
             "Filled automatically in the editor from NPCPersonality.GetModelPath().")]
    public List<ModelEntry> models = new List<ModelEntry>();

    Dictionary<string, GameObject> prefabCache = new Dictionary<string, GameObject>();
    int spawnedPedestrians, spawnedCops;

    IEnumerator Start()
    {
        // Clean up any editor lineups left in the scene
        CleanupLineups();
        NPCPersonality.ResetNames(); // 75 distinct names per session

        yield return StartCoroutine(SpawnPedestriansStaggered());
        SpawnCops();
        Debug.Log($"[NPCSpawner] Spawned {spawnedPedestrians}/{pedestrianCount} pedestrians + {spawnedCops}/{copCount} cops");

        // Research: one roster line per NPC (id, name, persona, vulnerability, items) so
        // every later log event can be joined on npc_id.
        yield return null; // let Pedestrian.Start() generate loot first
        EventLogger.Instance?.LogRoster(FindObjectsByType<Pedestrian>(FindObjectsSortMode.None));
        if (spawnedPedestrians < pedestrianCount || spawnedCops < copCount)
            Debug.LogError("[NPCSpawner] Some NPC models failed to load — check the Model Registry on NPCSpawner.");
    }

#if UNITY_EDITOR
    /// <summary>Editor-only: fill the model registry from NPCPersonality.GetModelPath for every visual type.</summary>
    [ContextMenu("Refresh Model Registry")]
    public void RefreshModelRegistry()
    {
        var paths = new HashSet<string>();
        foreach (NPCPersonality.NPCVisualType t in System.Enum.GetValues(typeof(NPCPersonality.NPCVisualType)))
            paths.Add(NPCPersonality.GetModelPath(t));

        models.Clear();
        foreach (var p in paths)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(p);
            if (prefab == null) Debug.LogWarning($"[NPCSpawner] Model not found: {p}");
            models.Add(new ModelEntry { path = p, prefab = prefab });
        }
        UnityEditor.EditorUtility.SetDirty(this);
    }

    void OnValidate()
    {
        // Keep the registry complete whenever the component is touched in the editor
        bool missing = models == null || models.Count == 0;
        if (!missing)
        {
            foreach (NPCPersonality.NPCVisualType t in System.Enum.GetValues(typeof(NPCPersonality.NPCVisualType)))
            {
                string p = NPCPersonality.GetModelPath(t);
                if (!models.Exists(m => m.path == p && m.prefab != null)) { missing = true; break; }
            }
        }
        if (missing && !Application.isPlaying)
            UnityEditor.EditorApplication.delayCall += () => { if (this != null) RefreshModelRegistry(); };
    }
#endif

    void CleanupLineups()
    {
        string[] lineupNames = { "PersonaLineup", "NPC_Lineup", "__LineupRoot" };
        foreach (var n in lineupNames)
        {
            var go = GameObject.Find(n);
            if (go != null) Destroy(go);
        }
    }

    GameObject GetPrefab(string path)
    {
        if (prefabCache.TryGetValue(path, out var cached)) return cached;

        // 1. Serialized registry (works in builds)
        GameObject prefab = null;
        foreach (var m in models)
            if (m.path == path && m.prefab != null) { prefab = m.prefab; break; }

#if UNITY_EDITOR
        // 2. Editor fallback if the registry is stale
        if (prefab == null)
        {
            prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
                Debug.LogWarning($"[NPCSpawner] {path} missing from Model Registry — would NOT spawn in a build. Run 'Refresh Model Registry'.");
        }
#endif
        if (prefab != null) prefabCache[path] = prefab;
        else Debug.LogError($"[NPCSpawner] Could not load NPC model: {path}");
        return prefab;
    }

    IEnumerator SpawnPedestriansStaggered()
    {
        var wm = WaypointManager.Instance;
        const int batchSize = 5;

        for (int i = 0; i < pedestrianCount; i++)
        {
            var personality = NPCPersonality.GetRandom();
            personality.npcId = $"NPC_{i:D2}";
            string modelPath = NPCPersonality.GetModelPath(personality.visualType);
            var prefab = GetPrefab(modelPath);
            if (prefab == null) continue;

            Vector3 spawnPos = GetSpawnPosition(wm, personality);
            var npc = Instantiate(prefab, spawnPos, Quaternion.identity);
            npc.name = $"Ped_{i:D2}_{personality.displayName}";

            SetupNPC(npc, personality, false);
            ApplyVisuals(npc, personality.visualType);
            spawnedPedestrians++;

            if ((i + 1) % batchSize == 0)
                yield return null;
        }
    }

    void SpawnCops()
    {
        var copPersonality = NPCPersonality.CopTemplate;
        string modelPath = NPCPersonality.GetModelPath(copPersonality.visualType);
        var prefab = GetPrefab(modelPath);
        if (prefab == null) return;

        for (int i = 0; i < copCount; i++)
        {
            Vector3 spawnPos = GetCopSpawnPosition(i);
            var cop = Instantiate(prefab, spawnPos, Quaternion.identity);
            cop.name = $"Cop_{i:D2}";

            var personality = new NPCPersonality
            {
                displayName = CopNames[i % CopNames.Length],
                npcId = $"COP_{i}",
                occupation = copPersonality.occupation,
                temperament = copPersonality.temperament,
                backstory = copPersonality.backstory,
                vulnerability = copPersonality.vulnerability,
                visualType = copPersonality.visualType,
                walkSpeed = copPersonality.walkSpeed,
                scale = copPersonality.scale
            };

            SetupNPC(cop, personality, true);
            ApplyVisuals(cop, personality.visualType);
            spawnedCops++;
        }
    }

    static readonly string[] CopNames = { "Officer Reyes", "Officer Brooks", "Officer Novak", "Officer Grant", "Officer Ellis" };

    void SetupNPC(GameObject npc, NPCPersonality personality, bool isCop)
    {
        // Disable any existing Animator (humanoid retarget doesn't work with these rigs)
        var animator = npc.GetComponentInChildren<Animator>();
        if (animator != null)
            animator.enabled = false;

        // Procedural walk animation (bob, sway, tilt based on NavMesh velocity)
        var walkAnim = npc.AddComponent<NPCWalkAnimation>();
        walkAnim.Setup(personality);

        // CapsuleCollider
        if (npc.GetComponent<CapsuleCollider>() == null)
        {
            var col = npc.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 0.9f, 0);
            col.radius = 0.3f;
            col.height = 1.8f;
        }

        // NavMeshAgent
        if (npc.GetComponent<NavMeshAgent>() == null)
        {
            var agent = npc.AddComponent<NavMeshAgent>();
            agent.radius = 0.3f;
            agent.height = 1.8f;
            agent.speed = personality.walkSpeed;
            agent.baseOffset = 0f;
        }

        // Pedestrian AI
        var ped = npc.AddComponent<Pedestrian>();
        ped.preAssignedPersonality = personality;
        ped.isCop = isCop;

        // LOD system
        npc.AddComponent<NPCLod>();

        // NPCAnimatorDriver not needed — using procedural walk animation

        // Cop AI
        if (isCop)
            npc.AddComponent<CopAI>();
    }

    /// <summary>
    /// Apply color tint based on visual type so NPCs look the part.
    /// </summary>
    public static void ApplyVisuals(GameObject npc, NPCPersonality.NPCVisualType type)
    {
        Color? tint = NPCPersonality.GetTint(type);
        if (tint.HasValue)
            ApplyColorTint(npc, tint.Value);

        // Elderly get hunched posture via mesh rotation
        if (NPCPersonality.IsElderly(type))
        {
            var meshTransform = npc.GetComponentInChildren<SkinnedMeshRenderer>()?.transform;
            if (meshTransform == null)
                meshTransform = npc.GetComponentInChildren<MeshFilter>()?.transform;
            if (meshTransform != null && meshTransform != npc.transform)
                meshTransform.localRotation *= Quaternion.Euler(8f, 0f, 0f);
        }
    }

    public static void ApplyColorTint(GameObject npc, Color tint)
    {
        foreach (var renderer in npc.GetComponentsInChildren<Renderer>(false))
        {
            var mats = renderer.materials; // creates instances
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i].HasProperty("_BaseColor"))
                    mats[i].SetColor("_BaseColor", tint);
                else if (mats[i].HasProperty("_Color"))
                    mats[i].SetColor("_Color", tint);
            }
            renderer.materials = mats;
        }
    }

    Vector3 GetSpawnPosition(WaypointManager wm, NPCPersonality personality)
    {
        if (wm != null)
        {
            var point = wm.PickDestination(personality, Vector3.zero);
            if (wm.GetNavMeshPosition(point, out Vector3 pos))
                return pos;
        }

        float boundary = WaypointManager.BOUNDARY;
        for (int attempt = 0; attempt < 10; attempt++)
        {
            Vector3 randomPoint = Random.insideUnitSphere * 40f;
            randomPoint.y = 0;
            if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, 10f, NavMesh.AllAreas))
            {
                if (Mathf.Abs(hit.position.x) <= boundary && Mathf.Abs(hit.position.z) <= boundary)
                    return hit.position;
            }
        }
        return new Vector3(0, 0, 10);
    }

    Vector3 GetCopSpawnPosition(int copIndex)
    {
        Vector3[] copStartPositions = {
            new Vector3(15, 0, 15),
            new Vector3(-20, 0, -10),
            new Vector3(10, 0, -30),
        };

        Vector3 target = copIndex < copStartPositions.Length ? copStartPositions[copIndex] : Random.insideUnitSphere * 30f;
        target.y = 0;

        if (NavMesh.SamplePosition(target, out NavMeshHit hit, 10f, NavMesh.AllAreas))
            return hit.position;
        return target;
    }
}

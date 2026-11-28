using UnityEngine;
using UnityEngine.AI;

public class NPCSpawner : MonoBehaviour
{
    [Header("Prefabs")]
    public GameObject pedestrianPrefab;
    public GameObject[] pedestrianVariants;  // multiple Synty character variants
    public GameObject copPrefab;

    [Header("Spawn Settings")]
    public int pedestrianCount = 45;
    public int copCount = 3;
    public float spawnRadius = 80f;

    [Header("Spawn Area")]
    public Transform spawnCenter;

    void Start()
    {
        if (spawnCenter == null)
        {
            transform.position = new Vector3(0, 0, 0);
            spawnCenter = transform;
        }

        // SpawnNPCs();
    }

    void SpawnNPCs()
    {
        for (int i = 0; i < pedestrianCount; i++)
        {
            // Pick a random variant if available, otherwise use main prefab
            GameObject prefab = pedestrianPrefab;
            if (pedestrianVariants != null && pedestrianVariants.Length > 0)
                prefab = pedestrianVariants[Random.Range(0, pedestrianVariants.Length)];
            SpawnAtRandomPoint(prefab, $"Pedestrian_{i}");
        }

        for (int i = 0; i < copCount; i++)
        {
            SpawnAtRandomPoint(copPrefab, $"Cop_{i}");
        }
    }

    void SpawnAtRandomPoint(GameObject prefab, string name)
    {
        for (int attempt = 0; attempt < 10; attempt++)
        {
            Vector3 randomPoint = spawnCenter.position + Random.insideUnitSphere * spawnRadius;
            randomPoint.y = spawnCenter.position.y;

            if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, 5f, NavMesh.AllAreas))
            {
                // Raycast down from above to find exact ground surface
                Vector3 spawnPos = hit.position;
                if (Physics.Raycast(hit.position + Vector3.up * 5f, Vector3.down, out RaycastHit groundHit, 10f))
                    spawnPos.y = groundHit.point.y;

                var npc = Instantiate(prefab, spawnPos, Quaternion.Euler(0, Random.Range(0, 360), 0));
                npc.name = name;
                return;
            }
        }

        Debug.LogWarning($"Could not find valid spawn point for {name}");
    }
}

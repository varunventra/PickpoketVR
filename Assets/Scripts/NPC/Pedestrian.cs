using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

[RequireComponent(typeof(NavMeshAgent))]
public class Pedestrian : MonoBehaviour
{
    [Header("Movement")]
    public float wanderRadius = 20f;
    public float minWaitTime = 1f;
    public float maxWaitTime = 4f;

    [Header("Detection")]
    public float viewAngle = 120f;
    public float viewDistance = 5f;
    public float detectionRate = 15f;
    public float peripheralMultiplier = 0.5f;

    [Header("Loot")]
    public List<LootItem> carriedItems = new List<LootItem>();
    public bool fullyLooted; // all items stolen

    [Header("Personality")]
    public NPCPersonality personality;

    [Header("Awareness")]
    public float awareness;
    public float awarenessDecay = 10f;
    public float alertThreshold = 60f;

    // Legacy compatibility
    public LootItem carriedItem => carriedItems.Count > 0 ? carriedItems[0] : null;
    public bool hasBeenPickpocketed => fullyLooted;

    NavMeshAgent agent;
    float waitTimer;
    Transform playerTransform;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.speed = Random.Range(1.2f, 2.5f);

        // Assign a random personality
        personality = NPCPersonality.GetRandom();

        // Add dialogue component if not already present
        if (GetComponent<NPCDialogue>() == null)
            gameObject.AddComponent<NPCDialogue>();

        // Each NPC carries 1-4 random items
        int itemCount = Random.Range(1, 5);
        for (int i = 0; i < itemCount; i++)
            carriedItems.Add(LootItem.GetRandom());

        SetNewDestination();

        var xrOrigin = FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
        if (xrOrigin != null)
            playerTransform = xrOrigin.transform;
    }

    void Update()
    {
        HandleMovement();
        HandleDetection();
    }

    void HandleMovement()
    {
        if (!agent.pathPending && agent.remainingDistance < 0.5f)
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
                SetNewDestination();
        }
    }

    void SetNewDestination()
    {
        Vector3 randomDir = Random.insideUnitSphere * wanderRadius;
        randomDir += transform.position;

        if (NavMesh.SamplePosition(randomDir, out NavMeshHit hit, wanderRadius, NavMesh.AllAreas))
            agent.SetDestination(hit.position);

        waitTimer = Random.Range(minWaitTime, maxWaitTime);
    }

    void HandleDetection()
    {
        if (playerTransform == null || !GameManager.Instance || !GameManager.Instance.isGameActive) return;

        Vector3 dirToPlayer = playerTransform.position - transform.position;
        float distance = dirToPlayer.magnitude;

        if (distance > viewDistance)
        {
            awareness = Mathf.Max(0f, awareness - awarenessDecay * Time.deltaTime);
            return;
        }

        float angle = Vector3.Angle(transform.forward, dirToPlayer.normalized);

        if (angle < viewAngle * 0.5f)
        {
            if (Physics.Raycast(transform.position + Vector3.up * 1.5f, dirToPlayer.normalized, out RaycastHit hit, viewDistance))
            {
                if (hit.transform.IsChildOf(playerTransform) || hit.transform == playerTransform)
                {
                    float distanceFactor = 1f - (distance / viewDistance);
                    float angleFactor = angle < viewAngle * 0.25f ? 1f : peripheralMultiplier;
                    float detectionAmount = detectionRate * distanceFactor * angleFactor * Time.deltaTime;

                    awareness = Mathf.Min(100f, awareness + detectionAmount * 3f);

                    if (awareness > 20f)
                        DetectionManager.Instance?.AddDetection(detectionAmount);

                    if (awareness > alertThreshold)
                    {
                        Vector3 lookDir = dirToPlayer.normalized;
                        lookDir.y = 0;
                        transform.rotation = Quaternion.Slerp(transform.rotation,
                            Quaternion.LookRotation(lookDir), 3f * Time.deltaTime);
                        agent.isStopped = true;
                    }
                }
            }
        }
        else
        {
            awareness = Mathf.Max(0f, awareness - awarenessDecay * Time.deltaTime);
            if (agent.isStopped && awareness < alertThreshold * 0.5f)
                agent.isStopped = false;
        }
    }

    /// <summary>
    /// Steal the next available item. Returns the stolen item or null.
    /// </summary>
    public LootItem StealNextItem()
    {
        if (carriedItems.Count == 0) return null;

        var item = carriedItems[0];
        carriedItems.RemoveAt(0);

        if (carriedItems.Count == 0)
            fullyLooted = true;

        return item;
    }

    /// <summary>
    /// Check if there are still items to steal.
    /// </summary>
    public bool HasItemsLeft()
    {
        return carriedItems.Count > 0;
    }

    public void OnFumble()
    {
        awareness = 100f;
        DetectionManager.Instance?.AddDetection(30f);

        if (playerTransform != null)
        {
            Vector3 lookDir = (playerTransform.position - transform.position).normalized;
            lookDir.y = 0;
            transform.rotation = Quaternion.LookRotation(lookDir);
        }

        agent.isStopped = true;
    }
}

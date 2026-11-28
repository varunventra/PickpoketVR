using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class CopAI : MonoBehaviour
{
    [Header("Patrol")]
    public float patrolRadius = 25f;
    public float minWaitTime = 2f;
    public float maxWaitTime = 5f;

    [Header("Detection")]
    public float viewAngle = 160f;
    public float viewDistance = 12f;
    public float detectionRate = 25f;
    public float chaseSpeed = 4.5f;

    [Header("Pickpocket Detection")]
    public float pickpocketDetectionMultiplier = 3f; // detection multiplier when player is near a pedestrian
    public float nearPedestrianRange = 3f;           // range to check if player is near a pedestrian

    [Header("State")]
    public CopState state = CopState.Patrolling;
    public float suspicion;

    public float suspicionThreshold = 50f;
    public float catchThreshold = 90f;

    NavMeshAgent agent;
    float waitTimer;
    float normalSpeed;
    Transform playerTransform;

    public enum CopState { Patrolling, Suspicious, Chasing }

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        normalSpeed = Random.Range(1.5f, 2.2f);
        agent.speed = normalSpeed;
        SetNewPatrolPoint();

        var xrOrigin = FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
        if (xrOrigin != null)
            playerTransform = xrOrigin.transform;
    }

    void Update()
    {
        bool gameActive = GameManager.Instance != null && GameManager.Instance.isGameActive;

        switch (state)
        {
            case CopState.Patrolling:
                Patrol();
                if (gameActive) CheckForPlayer();
                break;
            case CopState.Suspicious:
                if (gameActive) { ApproachPlayer(); CheckForPlayer(); }
                else { state = CopState.Patrolling; agent.speed = normalSpeed; }
                break;
            case CopState.Chasing:
                if (gameActive) ChasePlayer();
                else { state = CopState.Patrolling; agent.speed = normalSpeed; }
                break;
        }
    }

    void Patrol()
    {
        if (!agent.pathPending && agent.remainingDistance < 0.5f)
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
                SetNewPatrolPoint();
        }
    }

    void SetNewPatrolPoint()
    {
        Vector3 randomDir = Random.insideUnitSphere * patrolRadius;
        randomDir += transform.position;

        if (NavMesh.SamplePosition(randomDir, out NavMeshHit hit, patrolRadius, NavMesh.AllAreas))
            agent.SetDestination(hit.position);

        waitTimer = Random.Range(minWaitTime, maxWaitTime);
    }

    void CheckForPlayer()
    {
        if (playerTransform == null) return;

        Vector3 dirToPlayer = playerTransform.position - transform.position;
        float distance = dirToPlayer.magnitude;

        if (distance > viewDistance)
        {
            suspicion = Mathf.Max(0f, suspicion - 10f * Time.deltaTime);
            if (state == CopState.Suspicious && suspicion < suspicionThreshold * 0.3f)
            {
                state = CopState.Patrolling;
                agent.speed = normalSpeed;
                SetNewPatrolPoint();
            }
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
                    float rate = detectionRate * distanceFactor;

                    // Extra suspicion if player is standing behind a pedestrian (pickpocketing!)
                    if (IsPlayerNearPedestrian())
                        rate *= pickpocketDetectionMultiplier;

                    suspicion += rate * Time.deltaTime;
                    DetectionManager.Instance?.AddDetection(rate * 0.4f * Time.deltaTime);

                    if (suspicion >= catchThreshold)
                    {
                        state = CopState.Chasing;
                        agent.speed = chaseSpeed;
                    }
                    else if (suspicion >= suspicionThreshold && state == CopState.Patrolling)
                    {
                        state = CopState.Suspicious;
                        agent.speed = normalSpeed * 1.3f;
                    }
                }
            }
        }
        else
        {
            suspicion = Mathf.Max(0f, suspicion - 5f * Time.deltaTime);
        }
    }

    /// <summary>
    /// Check if the player is standing close to and behind a pedestrian —
    /// indicates potential pickpocketing, so cop should be more suspicious.
    /// </summary>
    bool IsPlayerNearPedestrian()
    {
        if (playerTransform == null) return false;

        foreach (var ped in FindObjectsByType<Pedestrian>(FindObjectsSortMode.None))
        {
            float dist = Vector3.Distance(playerTransform.position, ped.transform.position);
            if (dist > nearPedestrianRange) continue;

            // Is the player behind this pedestrian?
            Vector3 pedForward = ped.transform.forward;
            Vector3 toPlayer = (playerTransform.position - ped.transform.position).normalized;
            float angle = Vector3.Angle(pedForward, toPlayer);

            // Behind = angle > 100 degrees from forward
            if (angle > 100f)
                return true;
        }

        return false;
    }

    void ApproachPlayer()
    {
        if (playerTransform == null) return;
        agent.SetDestination(playerTransform.position);
    }

    void ChasePlayer()
    {
        if (playerTransform == null) return;
        agent.SetDestination(playerTransform.position);

        float dist = Vector3.Distance(transform.position, playerTransform.position);
        if (dist < 2f)
        {
            DetectionManager.Instance?.InstantCatch();
        }
    }
}

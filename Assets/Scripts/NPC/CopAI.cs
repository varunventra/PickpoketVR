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
    public float viewAngle = 150f;   // wider than pedestrians (120°)
    public float viewDistance = 8f;
    public float detectionRate = 20f;
    public float chaseSpeed = 4f;

    [Header("Pickpocket Detection")]
    public float pickpocketDetectionMultiplier = 2f;
    public float nearPedestrianRange = 3f;

    [Header("State")]
    public CopState state = CopState.Patrolling;
    public float suspicion;

    public float suspicionThreshold = 50f;
    public float catchThreshold = 90f;

    [Header("Chase / LOS")]
    public float losBreakTime = 4f;       // seconds out of sight before cop gives up chase
    public float suspicionDecayRate = 15f; // how fast suspicion drops when player not visible
    [Tooltip("Suspicion ceiling for an innocent-looking player in view (below suspicionThreshold)")]
    public float innocentSuspicionCap = 30f;

    [Header("Memory")]
    [Tooltip("Seconds a cop remembers you: strong lurker memory stays above the 'connect the dots' " +
             "threshold (20) for this long, and after losing a chase they recognise you on sight for this long")]
    public float memoryDuration = 300f;   // doc: "saw you lurking ... five minutes ago"
    [Tooltip("Chance a cop says aloud where they're heading next when picking a patrol point (overhearable intel)")]
    [Range(0f, 1f)] public float announcePatrolChance = 0.4f;
    [Tooltip("Suspicion build-up multiplier when a cop recognises someone they chased before")]
    public float recognitionMultiplier = 4f;

    [Header("Running draws attention")]
    [Tooltip("A patrolling cop hears a sprinting player within this range and walks over")]
    public float sprintHearRange = 12f;
    [Tooltip("Suspicion multiplier while the cop can SEE the player sprinting")]
    public float sprintSeenMultiplier = 1.75f;

    NavMeshAgent agent;
    float waitTimer;
    float normalSpeed;
    Transform playerTransform;

    // Line-of-sight tracking
    float timeSinceLastSeen;
    bool canSeePlayer;
    Vector3 lastKnownPlayerPos;

    // Memory: past observations
    float lurkerMemory;               // how much "lurking behind NPCs" this cop has seen (0-100)
    float rememberedUntil = -1f;      // Time.time until which this cop recognises the player (after a lost chase)
    bool saidRecognition;
    float nextNoiseReaction;
    float nextAnnounceTime;
    string copName;

    /// <summary>All cops in the scene (for overheard "where are the cops" intel).</summary>
    public static readonly System.Collections.Generic.List<CopAI> All = new System.Collections.Generic.List<CopAI>();
    public string CopName => copName;
    /// <summary>Where this cop is walking to right now.</summary>
    public Vector3 Destination => agent != null && agent.hasPath ? agent.destination : transform.position;

    void OnEnable() { if (!All.Contains(this)) All.Add(this); }
    void OnDisable() { All.Remove(this); }
    bool receivedTheftReport;         // heard a victim/bystander report
    Vector3 reportLocation;           // where the report came from

    static Transform s_cachedPlayer;
    static Pedestrian[] s_pedestrians;
    static float s_nextPedRefresh;

    public enum CopState { Patrolling, Suspicious, Investigating, Chasing }

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        copName = GetComponent<Pedestrian>()?.preAssignedPersonality?.displayName ?? name;
        normalSpeed = Random.Range(1.5f, 2.2f);
        agent.speed = normalSpeed;
        SetNewPatrolPoint();

        if (s_cachedPlayer == null)
        {
            var xrOrigin = FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
            if (xrOrigin != null) s_cachedPlayer = xrOrigin.transform;
        }
        playerTransform = s_cachedPlayer;
    }

    void Update()
    {
        bool gameActive = GameManager.Instance != null && GameManager.Instance.isGameActive;

        // Update LOS check
        UpdateLineOfSight();

        // Lurker memory fades over memoryDuration (minutes, not seconds)
        lurkerMemory = Mathf.Max(0f, lurkerMemory - (80f / Mathf.Max(1f, memoryDuration)) * Time.deltaTime);

        // Running draws attention: a patrolling cop hears sprinting and walks over to look
        if (gameActive && state == CopState.Patrolling && SimpleVRSimulator.IsSprinting &&
            playerTransform != null && Time.time >= nextNoiseReaction &&
            Vector3.Distance(transform.position, playerTransform.position) < sprintHearRange)
        {
            nextNoiseReaction = Time.time + 8f;
            agent.SetDestination(playerTransform.position);
            agent.speed = normalSpeed * 1.3f;
            investigateTimer = 0f;
            SetState(CopState.Investigating, "heard_running");
        }

        switch (state)
        {
            case CopState.Patrolling:
                Patrol();
                if (gameActive) CheckForPlayer();
                break;
            case CopState.Suspicious:
                if (gameActive) { ApproachPlayer(); CheckForPlayer(); }
                else ReturnToPatrol();
                break;
            case CopState.Investigating:
                if (gameActive) HandleInvestigation();
                else ReturnToPatrol();
                break;
            case CopState.Chasing:
                if (gameActive) ChasePlayer();
                else ReturnToPatrol();
                break;
        }
    }

    // ── Line of Sight ────────────────────────────────────────────

    void UpdateLineOfSight()
    {
        canSeePlayer = false;
        if (playerTransform == null) return;

        Vector3 dirToPlayer = playerTransform.position - transform.position;
        float distance = dirToPlayer.magnitude;

        if (distance > viewDistance) return;

        float angle = Vector3.Angle(transform.forward, dirToPlayer.normalized);
        if (angle > viewAngle * 0.5f) return;

        if (Physics.Raycast(transform.position + Vector3.up * 1.5f, dirToPlayer.normalized, out RaycastHit hit, viewDistance))
        {
            if (hit.transform.IsChildOf(playerTransform) || hit.transform == playerTransform)
            {
                canSeePlayer = true;
                timeSinceLastSeen = 0f;
                lastKnownPlayerPos = playerTransform.position;
            }
        }
    }

    // ── Patrol ───────────────────────────────────────────────────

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
        // Patrol the main roads + plaza (doc), not random alleys
        Vector3 target = Landmarks.RandomMainRoadPoint();
        if (NavMesh.SamplePosition(target, out NavMeshHit hit, 6f, NavMesh.AllAreas) ||
            NavMesh.SamplePosition(transform.position + Random.insideUnitSphere * patrolRadius, out hit, patrolRadius, NavMesh.AllAreas))
        {
            agent.SetDestination(hit.position);

            // Overhearable intel: "where cops plan to patrol next"
            if (state == CopState.Patrolling && Time.time >= nextAnnounceTime && Random.value < announcePatrolChance)
            {
                nextAnnounceTime = Time.time + 20f;
                string where = Landmarks.Describe(hit.position);
                string[] lines = {
                    $"Dispatch, heading {where.Replace("on ", "up ")} next.",
                    $"Gonna swing by {StripPrep(where)} next.",
                    $"Checking {StripPrep(where)} on my next loop.",
                };
                GetComponent<NPCDialogue>()?.ShowReaction(lines[Random.Range(0, lines.Length)], 4f, true);
            }
        }

        waitTimer = Random.Range(minWaitTime, maxWaitTime);
    }

    /// <summary>"by the fountain" → "the fountain", "on North Street" → "North Street".</summary>
    static string StripPrep(string where)
    {
        foreach (var prep in new[] { "up by ", "down by ", "by ", "on ", "in " })
            if (where.StartsWith(prep)) return where.Substring(prep.Length);
        return where;
    }

    /// <summary>All state changes go through here so they are logged for research.</summary>
    void SetState(CopState next, string reason)
    {
        if (next == state) return;
        EventLogger.Instance?.LogCopState(copName, state.ToString(), next.ToString(), suspicion, reason);
        state = next;
    }

    void ReturnToPatrol()
    {
        SetState(CopState.Patrolling, "nothing_found");
        agent.speed = normalSpeed;
        suspicion = 0f;
        receivedTheftReport = false;
        SetNewPatrolPoint();
    }

    // ── Detection ────────────────────────────────────────────────

    void CheckForPlayer()
    {
        if (playerTransform == null) return;

        if (!canSeePlayer)
        {
            // Can't see player — suspicion decays
            timeSinceLastSeen += Time.deltaTime;
            suspicion = Mathf.Max(0f, suspicion - suspicionDecayRate * Time.deltaTime);

            if (state == CopState.Suspicious && suspicion < suspicionThreshold * 0.3f)
                ReturnToPatrol();
            return;
        }

        // Can see player — build suspicion
        float distance = Vector3.Distance(transform.position, playerTransform.position);
        float distanceFactor = 1f - (distance / viewDistance);
        float rate = detectionRate * distanceFactor;

        // Doc: cops notice anyone LURKING behind pedestrians — not people walking past in a crowd
        bool strange = false;
        if (IsPlayerLurking())
        {
            strange = true;
            rate *= pickpocketDetectionMultiplier;
            lurkerMemory = Mathf.Min(100f, lurkerMemory + rate * Time.deltaTime);
        }

        // Running in plain view of a cop
        if (SimpleVRSimulator.IsSprinting) { strange = true; rate *= sprintSeenMultiplier; }
        if (Time.time < rememberedUntil || receivedTheftReport || state == CopState.Chasing) strange = true;

        // Memory: this cop lost you in a chase recently — they recognise you
        if (Time.time < rememberedUntil)
        {
            rate *= recognitionMultiplier;
            if (!saidRecognition)
            {
                saidRecognition = true;
                GetComponent<NPCDialogue>()?.ShowReaction("Hey — YOU again! Stop right there!");
            }
        }

        // Memory boost: if cop remembers lurking AND got a theft report, suspicion spikes
        if (receivedTheftReport && lurkerMemory > 20f)
        {
            rate *= 3f; // connect the dots — "that's the guy!"
            var dialogue = GetComponent<NPCDialogue>();
            if (suspicion < catchThreshold * 0.9f) // only say it once
                dialogue?.ShowReaction("That person was lurking earlier... it's them!");
        }

        if (strange)
        {
            suspicion += rate * Time.deltaTime;
            DetectionManager.Instance?.AddDetection(rate * 0.4f * Time.deltaTime);
        }
        else if (suspicion < innocentSuspicionCap)
        {
            // An ordinary pedestrian in view: the cop keeps half an eye on you, nothing more
            suspicion = Mathf.Min(innocentSuspicionCap, suspicion + rate * 0.35f * Time.deltaTime);
        }
        else
        {
            suspicion = Mathf.Max(innocentSuspicionCap, suspicion - suspicionDecayRate * 0.3f * Time.deltaTime);
        }

        if (suspicion >= catchThreshold)
        {
            SetState(CopState.Chasing, "suspicion_full");
            agent.speed = chaseSpeed;
        }
        else if (suspicion >= suspicionThreshold && (state == CopState.Patrolling || state == CopState.Investigating))
        {
            SetState(CopState.Suspicious, "saw_player");
            agent.speed = normalSpeed * 1.3f;
        }
    }

    /// <summary>Lurking = holding a pickpocket prompt / hand in a pocket, or standing still right behind someone.</summary>
    bool IsPlayerLurking()
    {
        if (PickpocketHand.EngagedTarget != null) return true;
        var pcc = playerTransform != null ? playerTransform.GetComponent<CharacterController>() : null;
        float pSpeed = pcc != null ? new Vector3(pcc.velocity.x, 0f, pcc.velocity.z).magnitude : 0f;
        return pSpeed < 0.8f && IsPlayerNearPedestrian(lurkStillRange);
    }

    [Tooltip("Standing still within this distance behind someone, facing their back, counts as lurking")]
    public float lurkStillRange = 1.8f;

    bool IsPlayerNearPedestrian() => IsPlayerNearPedestrian(nearPedestrianRange);

    bool IsPlayerNearPedestrian(float range)
    {
        if (playerTransform == null) return false;

        if (s_pedestrians == null || Time.time > s_nextPedRefresh)
        {
            s_pedestrians = FindObjectsByType<Pedestrian>(FindObjectsSortMode.None);
            s_nextPedRefresh = Time.time + 2f;
        }

        foreach (var ped in s_pedestrians)
        {
            if (ped == null || ped.isCop) continue;
            float dist = Vector3.Distance(playerTransform.position, ped.transform.position);
            if (dist > range) continue;

            Vector3 pedForward = ped.transform.forward;
            Vector3 toPlayer = (playerTransform.position - ped.transform.position).normalized;
            float angle = Vector3.Angle(pedForward, toPlayer);

            if (angle <= 100f) continue;
            // Facing their back (not just standing near them while listening to someone else)
            Vector3 lookDir = Vector3.ProjectOnPlane(playerTransform.forward, Vector3.up).normalized;
            Vector3 toPed = Vector3.ProjectOnPlane(ped.transform.position - playerTransform.position, Vector3.up).normalized;
            if (Vector3.Dot(lookDir, toPed) > 0.5f) return true;
        }

        return false;
    }

    // ── Investigation (responding to theft reports) ───────────────

    /// <summary>
    /// Called when a victim or bystander reports a theft.
    /// Cop moves to investigate. If cop has lurker memory, connects the dots.
    /// </summary>
    public void InvestigateLocation(Vector3 location)
    {
        if (state == CopState.Chasing) return;

        receivedTheftReport = true;
        reportLocation = location;

        // If cop remembers seeing player lurking — instant high suspicion
        if (lurkerMemory > 30f)
        {
            suspicion = Mathf.Max(suspicion, catchThreshold * 0.8f);
            var dialogue = GetComponent<NPCDialogue>();
            dialogue?.ShowReaction("I saw someone suspicious earlier... heading there now!");
            agent.speed = chaseSpeed * 0.9f;
        }
        else
        {
            suspicion = Mathf.Max(suspicion, suspicionThreshold * 0.8f);
            var dialogue = GetComponent<NPCDialogue>();
            dialogue?.ShowReaction("Dispatch: reports of a theft nearby.");
            agent.speed = normalSpeed * 1.4f;
        }

        agent.SetDestination(location);
        investigateTimer = 0f;
        SetState(CopState.Investigating, "theft_report");
    }

    /// <summary>
    /// A pedestrian warned people about the player (full suspicion, no theft yet).
    /// The cop remembers it and, if free, walks over to take a look.
    /// </summary>
    public void ReportSuspiciousPerson(Vector3 location)
    {
        lurkerMemory = Mathf.Max(lurkerMemory, 35f);
        if (state != CopState.Patrolling) return;

        GetComponent<NPCDialogue>()?.ShowReaction("Someone acting shifty? I'll take a look.");
        agent.SetDestination(location);
        agent.speed = normalSpeed * 1.2f;
        investigateTimer = 0f;
        SetState(CopState.Investigating, "suspicious_person_report");
    }

    float investigateTimer;

    void HandleInvestigation()
    {
        // While heading to scene, keep checking for player
        CheckForPlayer();
        if (state == CopState.Chasing || state == CopState.Suspicious) return;

        // Arrived at investigation point
        if (!agent.pathPending && agent.remainingDistance < 2f)
        {
            // Look around for player
            if (canSeePlayer)
            {
                // A theft report puts you under real suspicion; a "someone's acting shifty" tip only makes them watch you
                if (receivedTheftReport) suspicion = Mathf.Min(100f, suspicion + 30f);
                if (suspicion >= catchThreshold)
                {
                    SetState(CopState.Chasing, "found_at_scene");
                    agent.speed = chaseSpeed;
                    return;
                }
                SetState(CopState.Suspicious, "found_at_scene");
                return;
            }

            // Nobody here — linger for 8 seconds, then resume patrol
            investigateTimer += Time.deltaTime;
            if (investigateTimer >= 8f)
            {
                investigateTimer = 0f;
                ReturnToPatrol();
            }
        }
    }

    // ── Chase with LOS break ─────────────────────────────────────

    void ChasePlayer()
    {
        if (playerTransform == null) return;

        if (canSeePlayer)
        {
            // Can see player — keep chasing
            agent.SetDestination(playerTransform.position);

            float dist = Vector3.Distance(transform.position, playerTransform.position);
            if (dist < 2f)
            {
                DetectionManager.Instance?.InstantCatch();
            }
        }
        else
        {
            // Lost sight — go to last known position
            agent.SetDestination(lastKnownPlayerPos);
            timeSinceLastSeen += Time.deltaTime;

            // Arrived at last known position and still can't see player
            if (!agent.pathPending && agent.remainingDistance < 2f)
                timeSinceLastSeen += Time.deltaTime * 2f; // speed up give-up timer

            // Give up after losBreakTime seconds without sight
            if (timeSinceLastSeen >= losBreakTime)
            {
                var dialogue = GetComponent<NPCDialogue>();
                dialogue?.ShowReaction("Lost them... but I'll remember that face.");
                suspicion = suspicionThreshold * 0.5f; // keep some suspicion
                // Memory: recognise the player on sight for the next few minutes
                rememberedUntil = Time.time + memoryDuration;
                saidRecognition = false;
                lurkerMemory = 100f;
                SetState(CopState.Patrolling, "lost_sight");
                agent.speed = normalSpeed;
                SetNewPatrolPoint();
            }
        }
    }

    // ── Suspicious approach ──────────────────────────────────────

    void ApproachPlayer()
    {
        if (playerTransform == null) return;
        agent.SetDestination(playerTransform.position);
    }
}

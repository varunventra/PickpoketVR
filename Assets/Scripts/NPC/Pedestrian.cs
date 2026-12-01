using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

[RequireComponent(typeof(NavMeshAgent))]
public class Pedestrian : MonoBehaviour
{
    [Header("Detection")]
    public float viewAngle = 120f;
    public float viewDistance = 5f;
    public float detectionRate = 15f;
    public float peripheralMultiplier = 0.5f;

    [Header("Strange behaviour (doc: suspicion fills from STRANGE behaviour, not mere presence)")]
    [Tooltip("Awareness multiplier for just being seen nearby — crowds are cover")]
    public float presenceFactor = 0.25f;
    public float closeFactor = 0.6f;          // within 2.5 m
    public float watchingFactor = 0.7f;       // player stood still near me, in view, for > 3 s
    public float lurkingFactor = 1.0f;        // player is in someone else's pocket zone
    public float witnessFactor = 1.5f;        // player's hand is in someone's pocket right in front of me
    float watchTimer;
    [Tooltip("Awareness ceiling from mere presence (no strange behaviour) — stays below the alert threshold")]
    public float presenceAwarenessCap = 30f;

    [Header("Loot")]
    public List<LootItem> carriedItems = new List<LootItem>();
    public bool fullyLooted;
    [HideInInspector] public List<LootItem> originalItems = new List<LootItem>(); // everything carried at spawn (reflection screen)
    [HideInInspector] public List<LootItem> stolenItems = new List<LootItem>();   // what the player took (robbed lines must match)

    [Header("Personality")]
    public NPCPersonality personality;
    [HideInInspector] public NPCPersonality preAssignedPersonality;
    [HideInInspector] public bool isCop;

    [Header("Awareness")]
    public float awareness;
    public float awarenessDecay = 10f;
    public float alertThreshold = 60f;

    [Header("Running draws attention")]
    [Tooltip("Pedestrians HEAR a sprinting player within this range, even behind them")]
    public float sprintNoticeRange = 8f;
    public float sprintAwarenessRate = 25f;   // awareness/sec at point-blank range

    [Header("Personal space")]
    [Tooltip("Standing this close for longer than the grace time makes them uneasy, even from behind (doc: 'standing too close')")]
    public float personalSpace = 1.4f;
    public float personalSpaceGrace = 2.5f;
    public float personalSpaceRate = 10f;

    [Header("Full-suspicion reaction")]
    [Tooltip("At 100 awareness while watching the player: back away, warn people within this radius")]
    public float warnRadius = 6f;
    public float backAwayDistance = 7f;
    public float warnCooldown = 30f;
    public float copTipRange = 10f;

    // Legacy compatibility
    public LootItem carriedItem => carriedItems.Count > 0 ? carriedItems[0] : null;
    public bool hasBeenPickpocketed => fullyLooted;

    NavMeshAgent agent;
    Transform playerTransform;

    // Shared across all Pedestrians — found once, used by all 50
    static Transform s_cachedPlayer;

    // Smart movement state
    enum MoveState { Walking, Lingering, Turning }
    MoveState moveState = MoveState.Lingering; // start lingering until first destination is set
    float lingerTimer;
    float walkGraceTimer; // prevents immediate arrival detection after setting a new destination
    WaypointManager.AttractionPoint currentDestination;
    bool firstDestination = true;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        // Use pre-assigned personality from spawner, or random fallback
        personality = preAssignedPersonality ?? NPCPersonality.GetRandom();
        if (string.IsNullOrEmpty(personality.npcId)) personality.npcId = name; // fallback for hand-placed NPCs
        EventLogger.RegisterNPC(personality);

        // Cops keep this component only as a personality holder (used by NPCDialogue).
        // CopAI owns their movement, detection and NavMeshAgent — no loot, no civilian AI.
        if (isCop)
        {
            if (GetComponent<NPCDialogue>() == null)
                gameObject.AddComponent<NPCDialogue>();
            enabled = false;
            return;
        }

        // Personality-driven speed
        agent.speed = personality.walkSpeed;
        agent.angularSpeed = 120f;
        agent.acceleration = 6f;
        agent.stoppingDistance = 0.5f;
        agent.autoBraking = true;
        agent.radius = 0.4f;
        agent.obstacleAvoidanceType = UnityEngine.AI.ObstacleAvoidanceType.HighQualityObstacleAvoidance;

        // Visual appearance is handled by the spawner (model selection + optional tint)
        // NPCVisualSetup.Apply() was for the old Synty PolygonGeneric system

        // Add dialogue component
        if (GetComponent<NPCDialogue>() == null)
            gameObject.AddComponent<NPCDialogue>();

        // Generate loot — wealthy carry more valuable items
        int minItems = personality.vulnerability > 0.6f ? 1 : 2;
        int maxItems = personality.vulnerability > 0.6f ? 3 : 5;
        int itemCount = Random.Range(minItems, maxItems);
        for (int i = 0; i < itemCount; i++)
        {
            // No duplicates (two wallets / two sets of car keys read as a bug); re-roll a few times
            LootItem item = null;
            for (int tries = 0; tries < 10; tries++)
            {
                var candidate = LootItem.GetRandomForVulnerability(personality.vulnerability);
                if (!carriedItems.Exists(c => c.itemName == candidate.itemName)) { item = candidate; break; }
            }
            if (item != null) carriedItems.Add(item);
        }
        originalItems.AddRange(carriedItems);

        // Find player (cached across all instances)
        if (s_cachedPlayer == null)
        {
            var xrOrigin = FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
            if (xrOrigin != null) s_cachedPlayer = xrOrigin.transform;
        }
        playerTransform = s_cachedPlayer;

        // Stagger initial movement — each NPC waits a random time before first walk
        // This prevents 50 simultaneous NavMesh path requests from choking
        lingerTimer = Random.Range(0.5f, 4f);
        moveState = MoveState.Lingering;
    }

    void Update()
    {
        HandleMovement();
        HandleDetection();
        CheckDelayedNotice();
    }

    void HandleMovement()
    {
        switch (moveState)
        {
            case MoveState.Walking:
                // Grace period: don't check arrival for 1s after setting destination
                if (walkGraceTimer > 0f)
                {
                    walkGraceTimer -= Time.deltaTime;
                    break;
                }
                // Check if we've arrived
                if (!agent.pathPending && agent.remainingDistance < 1.5f)
                {
                    // Arrived — start lingering
                    agent.isStopped = true;
                    float lingerMin = currentDestination?.lingerMin ?? 2f;
                    float lingerMax = currentDestination?.lingerMax ?? 5f;
                    lingerTimer = Random.Range(lingerMin, lingerMax);
                    moveState = MoveState.Lingering;
                }
                break;

            case MoveState.Lingering:
                lingerTimer -= Time.deltaTime;
                if (lingerTimer <= 0f)
                {
                    PickNewDestination();
                }
                break;
        }
    }

    void PickNewDestination()
    {
        var wm = WaypointManager.Instance;
        if (wm == null)
        {
            Vector3 randomDir = Random.insideUnitSphere * 20f + transform.position;
            randomDir.x = Mathf.Clamp(randomDir.x, -WaypointManager.BOUNDARY, WaypointManager.BOUNDARY);
            randomDir.z = Mathf.Clamp(randomDir.z, -WaypointManager.BOUNDARY, WaypointManager.BOUNDARY);
            if (NavMesh.SamplePosition(randomDir, out NavMeshHit hit, 20f, NavMesh.AllAreas))
            {
                agent.isStopped = false;
                agent.SetDestination(hit.position);
            }
            moveState = MoveState.Walking;
            return;
        }

        // Try up to 5 times to find a destination that's not too close
        float minDist = firstDestination ? 15f : 5f;
        firstDestination = false;

        for (int attempt = 0; attempt < 5; attempt++)
        {
            currentDestination = wm.PickDestination(personality, transform.position);
            if (wm.GetNavMeshPosition(currentDestination, out Vector3 navPos))
            {
                float dist = Vector3.Distance(transform.position, navPos);
                if (dist >= minDist || attempt == 4)
                {
                    agent.isStopped = false;
                    agent.SetDestination(navPos);
                    walkGraceTimer = 1.5f; // don't check arrival for 1.5s
                    moveState = MoveState.Walking;
                    return;
                }
            }
        }

        moveState = MoveState.Walking;
    }

    void HandleDetection()
    {
        if (playerTransform == null || !GameManager.Instance || !GameManager.Instance.isGameActive) return;

        // Decay player suspicion over time
        playerSuspicion = Mathf.Max(0f, playerSuspicion - 1f * Time.deltaTime);

        Vector3 dirToPlayer = playerTransform.position - transform.position;
        float distance = dirToPlayer.magnitude;

        if (backAwayTimer > 0f) backAwayTimer -= Time.deltaTime;

        // Standing too close (any direction) makes people uneasy — the pocket zone has a soft time limit
        tooCloseNow = false;
        var ccPlayer = playerTransform.GetComponent<CharacterController>();
        float playerSpeedNow = ccPlayer != null ? new Vector3(ccPlayer.velocity.x, 0f, ccPlayer.velocity.z).magnitude : 0f;
        if (distance < personalSpace && !beingPickpocketed && playerSpeedNow < 1.2f)
        {
            closeTimer += Time.deltaTime;
            if (closeTimer > personalSpaceGrace)
            {
                tooCloseNow = true;
                float amt = personalSpaceRate * (IsDistracted ? 0.4f : 1f) * Time.deltaTime;
                awareness = Mathf.Min(100f, awareness + amt);
                playerSuspicion = Mathf.Min(100f, playerSuspicion + amt * 0.5f);
            }
        }
        else closeTimer = 0f;

        // Running draws attention: footsteps are HEARD (any direction), so this sits before the sight checks
        if (SimpleVRSimulator.IsSprinting && distance < sprintNoticeRange)
        {
            var pcc = playerTransform.GetComponent<CharacterController>();
            float pSpeed = pcc != null ? new Vector3(pcc.velocity.x, 0f, pcc.velocity.z).magnitude : 0f;
            if (pSpeed > 4f)
            {
                float closeness = 1f - distance / sprintNoticeRange;
                float amt = sprintAwarenessRate * (0.4f + 0.6f * closeness) * Time.deltaTime;
                awareness = Mathf.Min(100f, awareness + amt);
                playerSuspicion = Mathf.Min(100f, playerSuspicion + amt * 0.5f);
                if (awareness > 20f)
                    DetectionManager.Instance?.AddDetection(amt * 0.05f);
            }
        }

        if (distance > viewDistance)
        {
            awareness = Mathf.Max(0f, awareness - AwarenessDecayNow * Time.deltaTime);
            if (agent.isStopped && awareness < alertThreshold * 0.5f && moveState == MoveState.Walking)
                agent.isStopped = false;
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
                    float strangeF = Strangeness(distance);
                    float detectionAmount = detectionRate * distanceFactor * angleFactor * Time.deltaTime * strangeF;

                    // Alerted NPCs detect faster; distracted ones (on the phone, zoned out) far slower
                    if (isAlerted)
                        detectionAmount *= 1.5f;
                    if (IsDistracted)
                        detectionAmount *= 0.4f;

                    // Just being seen walking around never builds past mild interest — only strange behaviour escalates
                    bool strange = strangeF > presenceFactor + 0.01f || tooCloseNow;
                    float cap = strange ? 100f : presenceAwarenessCap;
                    if (awareness < cap) awareness = Mathf.Min(cap, awareness + detectionAmount * 3f);
                    if (!strange) detectionAmount *= 0.25f;

                    // Memory: remember seeing the player
                    lastSawPlayerTime = Time.time;
                    playerSuspicion = Mathf.Min(100f, playerSuspicion + detectionAmount * 2f);

                    if (awareness > 20f)
                        DetectionManager.Instance?.AddDetection(detectionAmount);

                    // Full suspicion: stop staring — warn people nearby and put distance between us
                    if (awareness >= 100f && !wasPickpocketed && Time.time >= nextWarnTime)
                        WarnOthersAndBackAway();

                    if (awareness > alertThreshold && backAwayTimer <= 0f)
                    {
                        Vector3 lookDir = dirToPlayer.normalized;
                        lookDir.y = 0;
                        transform.rotation = Quaternion.Slerp(transform.rotation,
                            Quaternion.LookRotation(lookDir), 3f * Time.deltaTime);
                        agent.isStopped = true;

                        // Memory: if player is close and behind another NPC, remember that
                        if (distance < 4f && !sawPlayerLurking)
                        {
                            foreach (var other in FindObjectsByType<Pedestrian>(FindObjectsSortMode.None))
                            {
                                if (other == this || other.isCop) continue;
                                float d = Vector3.Distance(playerTransform.position, other.transform.position);
                                if (d > 2f) continue;
                                Vector3 toPlayer = (playerTransform.position - other.transform.position).normalized;
                                float a = Vector3.Angle(other.transform.forward, toPlayer);
                                if (a > 100f)
                                {
                                    sawPlayerLurking = true;
                                    playerSuspicion = Mathf.Min(100f, playerSuspicion + 30f);
                                    break;
                                }
                            }
                        }
                    }
                }
            }
        }
        else
        {
            awareness = Mathf.Max(0f, awareness - AwarenessDecayNow * Time.deltaTime);
            if (agent.isStopped && awareness < alertThreshold * 0.5f && moveState != MoveState.Lingering)
                agent.isStopped = false;
        }
    }

    /// <summary>Set by PickpocketHand while a hand is in (or reaching for / leaving) this NPC's pocket.</summary>
    [HideInInspector] public bool beingPickpocketed;
    // Awareness doesn't fade while someone's hand is in your pocket — otherwise lingering was free
    float AwarenessDecayNow => (beingPickpocketed || tooCloseNow) ? 0f : awarenessDecay;
    float closeTimer;
    bool tooCloseNow;

    /// <summary>On the phone / zoned out (from their own dialogue): notices far less. Doc: distracted marks.</summary>
    [HideInInspector] public float distractedUntil;
    public bool IsDistracted => Time.time < distractedUntil;
    public void SetDistracted(float seconds) => distractedUntil = Mathf.Max(distractedUntil, Time.time + seconds);

    // --- NPC Memory ---
    [HideInInspector] public float playerSuspicion;  // how suspicious this NPC is of the player (0-100)
    [HideInInspector] public bool sawPlayerLurking;   // remembers seeing player behind another NPC
    [HideInInspector] public float lastSawPlayerTime; // Time.time when player was last noticed

    /// <summary>How strange the player's behaviour looks to this NPC right now (multiplies awareness gain).</summary>
    float Strangeness(float distance)
    {
        var pcc = playerTransform.GetComponent<CharacterController>();
        float pSpeed = pcc != null ? new Vector3(pcc.velocity.x, 0f, pcc.velocity.z).magnitude : 0f;
        if (pSpeed < 0.5f && distance < 4f) watchTimer += Time.deltaTime; else watchTimer = 0f;

        float s = presenceFactor;
        if (distance < 2.5f && pSpeed < 1f) s = Mathf.Max(s, closeFactor);   // hovering close, not walking past
        if (watchTimer > 3f) s = Mathf.Max(s, watchingFactor);
        if (warnedAboutPlayer || sawPlayerLurking) s = Mathf.Max(s, 0.6f);
        var engaged = PickpocketHand.EngagedTarget;
        if (engaged != null && engaged != this)
            s = Mathf.Max(s, PickpocketHand.HandInPocket ? witnessFactor : lurkingFactor);
        return s;
    }

    // --- Suspicion reaction state ---
    float nextWarnTime;          // per-NPC cooldown for WarnOthersAndBackAway
    float backAwayTimer;         // while > 0 the NPC walks away instead of stopping to stare
    bool warnedAboutPlayer;      // already told by someone else to watch the player

    static readonly string[] SuspicionWarnLines = {
        "Watch your pockets — that one's been hanging around.",
        "Hey, keep an eye on that person. Something's off.",
        "Why are you following me? ...Everyone, watch your bags.",
        "That one's been lurking. Stay sharp, people.",
    };
    static readonly string[] SuspicionReplyLines = {
        "Thanks. I'll keep my eyes open.",
        "Huh. Yeah, I noticed them too.",
        "Okay... holding my bag a little tighter.",
    };

    /// <summary>
    /// Full suspicion (awareness 100 while watching the player): say something, warn pedestrians
    /// within warnRadius, tip off cops within copTipRange, then walk away from the player.
    /// </summary>
    void WarnOthersAndBackAway()
    {
        nextWarnTime = Time.time + warnCooldown;
        backAwayTimer = 4f;
        string myName = personality?.displayName ?? name;
        GetComponent<NPCDialogue>()?.ShowReaction(SuspicionWarnLines[Random.Range(0, SuspicionWarnLines.Length)]);
        EventLogger.Instance?.LogNPCReaction(myName, "suspicion_warning", true);

        // Back away from the player
        Vector3 away = transform.position - playerTransform.position;
        away.y = 0f;
        if (away.sqrMagnitude < 0.01f) away = -transform.forward;
        Vector3 dest = transform.position + away.normalized * backAwayDistance;
        if (NavMesh.SamplePosition(dest, out NavMeshHit hit, 4f, NavMesh.AllAreas))
        {
            agent.isStopped = false;
            agent.SetDestination(hit.position);
            currentDestination = null;
            walkGraceTimer = 1.5f;
            moveState = MoveState.Walking;
        }

        // Warn the people around them
        Vector3 myPos = transform.position;
        foreach (var ped in FindObjectsByType<Pedestrian>(FindObjectsSortMode.None))
        {
            if (ped == this || ped.isCop || !ped.enabled) continue;
            float d = Vector3.Distance(myPos, ped.transform.position);
            if (d > warnRadius) continue;
            if (ped.HearSuspicionWarning(playerTransform.position))
                EventLogger.Instance?.LogAlertSpread(myName, ped.personality?.displayName ?? ped.name, d);
        }

        // Tip off nearby cops: they now "remember" someone suspicious around here
        foreach (var cop in FindObjectsByType<CopAI>(FindObjectsSortMode.None))
        {
            if (cop == null) continue;
            float d = Vector3.Distance(myPos, cop.transform.position);
            if (d > copTipRange) continue;
            cop.ReportSuspiciousPerson(playerTransform.position);
            EventLogger.Instance?.LogCopAlert(cop.GetComponent<Pedestrian>()?.personality?.displayName ?? cop.name,
                myName, d, false, "suspicious_person");
        }
    }

    /// <summary>Another pedestrian warned this one about the player. Returns false if already warned.</summary>
    public bool HearSuspicionWarning(Vector3 suspectPos)
    {
        if (warnedAboutPlayer || wasPickpocketed) return false;
        warnedAboutPlayer = true;

        awareness = Mathf.Min(100f, awareness + 25f);
        playerSuspicion = Mathf.Min(100f, playerSuspicion + 40f);
        viewAngle = Mathf.Min(viewAngle + 20f, 200f);   // more vigilant from now on
        detectionRate *= 1.25f;

        Vector3 lookDir = suspectPos - transform.position;
        lookDir.y = 0f;
        if (lookDir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(lookDir);

        if (Random.value < 0.4f)
            GetComponent<NPCDialogue>()?.ShowReaction(SuspicionReplyLines[Random.Range(0, SuspicionReplyLines.Length)]);
        EventLogger.Instance?.LogNPCReaction(personality?.displayName ?? name, "heard_suspicion_warning", false);
        return true;
    }

    // --- Theft reaction state ---
    [HideInInspector] public bool isAlerted;         // heard about a theft nearby
    [HideInInspector] public bool wasPickpocketed;   // this NPC was a victim
    float delayedNoticeTimer = -1f;                   // countdown until clean-steal noticed

    // Reaction lines
    static readonly string[] VictimLinesImmediate = {
        "HEY! What are you doing?!",
        "Someone just robbed me!",
        "THIEF! Stop right there!",
        "Help! My pocket — someone took my things!",
        "I've been pickpocketed! Someone help!",
    };
    // {0} = what was taken ("wallet", "phone"...). Used when the thief is no longer around.
    static readonly string[] VictimLinesConfused = {
        "*pats pockets* Wait... where's my {0}?",
        "I think someone just took my {0}.",
        "My {0}... it was right here. *checks pockets again*",
        "Hold on — my {0} is gone. Did I drop it?",
    };
    // Thief still nearby and in sight: point and shout
    static readonly string[] VictimLinesPointShout = {
        "HEY! You! You took my {0}!",
        "That's them — they've got my {0}! Stop them!",
        "Thief! Right there — that one took my {0}!",
    };

    /// <summary>"Wallet ($40)" → "wallet"; what the victim would say they lost.</summary>
    string LostItemWord()
    {
        for (int i = stolenItems.Count - 1; i >= 0; i--)
        {
            var it = stolenItems[i];
            if (it == null) continue;
            if (it.isJunk && it.itemName != "Car Keys") continue;
            string n = it.itemName;
            int paren = n.IndexOf('(');
            if (paren > 0) n = n.Substring(0, paren);
            return n.Trim().ToLowerInvariant();
        }
        return "stuff";
    }

    /// <summary>Only junk nobody misses (receipt, gum wrapper...) was taken.</summary>
    bool OnlyForgettableJunkTaken()
    {
        if (stolenItems.Count == 0) return false;
        foreach (var it in stolenItems)
            if (it != null && (!it.isJunk || it.itemName == "Car Keys")) return false;
        return true;
    }
    static readonly string[] BystanderLines = {
        "Everyone check your pockets!",
        "Did you hear that? Someone got pickpocketed.",
        "Keep your bags close, there's a thief around.",
        "I'm watching my stuff more carefully now...",
        "That's scary... right here on the street.",
    };

    public LootItem StealItem(int index)
    {
        if (index < 0 || index >= carriedItems.Count) return null;
        var item = carriedItems[index];
        carriedItems.RemoveAt(index);
        stolenItems.Add(item);
        if (carriedItems.Count == 0) fullyLooted = true;

        // Nobody notices a missing gum wrapper — only items people actually miss trigger a delayed notice
        if (delayedNoticeTimer < 0f && !OnlyForgettableJunkTaken())
            delayedNoticeTimer = Random.Range(10f, 30f);

        return item;
    }

    public int ItemCount => carriedItems.Count;
    public LootItem GetItem(int index) => (index >= 0 && index < carriedItems.Count) ? carriedItems[index] : null;

    public bool HasItemsLeft() => !isCop && carriedItems.Count > 0;

    /// <summary>
    /// Called when player is caught red-handed (fumble).
    /// Immediate reaction + social spread.
    /// </summary>
    public void OnFumble()
    {
        delayedNoticeTimer = -1f; // cancel delayed notice
        ReactToTheft(true);
    }

    /// <summary>
    /// Core reaction: victim reacts, warns nearby NPCs, alerts cops.
    /// </summary>
    void ReactToTheft(bool immediate)
    {
        if (wasPickpocketed) return; // already reacted
        wasPickpocketed = true;

        // --- Victim reaction ---
        awareness = 100f;
        agent.isStopped = true;

        // Steal and drift (doc): a delayed notice only points at you if you're still nearby and in sight
        bool thiefSpotted = immediate || ThiefStillNearby();
        var dialogue = GetComponent<NPCDialogue>();
        string what = LostItemWord();

        if (thiefSpotted && playerTransform != null)
        {
            Vector3 lookDir = (playerTransform.position - transform.position).normalized;
            lookDir.y = 0;
            if (lookDir.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(lookDir);
            string line = immediate ? VictimLinesImmediate[Random.Range(0, VictimLinesImmediate.Length)]
                                    : string.Format(VictimLinesPointShout[Random.Range(0, VictimLinesPointShout.Length)], what);
            dialogue?.ShowReaction(line);
        }
        else
        {
            // Confused: look around, check pockets — the thief is long gone
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y + Random.Range(90f, 180f), 0f);
            dialogue?.ShowReaction(string.Format(VictimLinesConfused[Random.Range(0, VictimLinesConfused.Length)], what));
        }

        string reaction = immediate ? "fumble_caught" : (thiefSpotted ? "delayed_notice_spotted" : "delayed_notice_confused");
        EventLogger.Instance?.LogNPCReaction(personality?.displayName ?? name, reaction, immediate);

        // Detection hit: being pointed at is far worse than a stranger checking their pockets
        float detectionAmount = immediate ? 30f : (thiefSpotted ? 20f : 5f);
        DetectionManager.Instance?.AddDetection(detectionAmount);
        EventLogger.Instance?.LogDetectionSource(
            DetectionManager.Instance?.detectionLevel ?? 0f, reaction, detectionAmount);

        // --- Social spreading (the warning spreads either way; cops head to the thief if spotted) ---
        float spreadRange = immediate ? 15f : 10f;
        float awarenessBoost = immediate ? 40f : 20f;
        SpreadWarning(spreadRange, awarenessBoost,
            thiefSpotted && playerTransform != null ? playerTransform.position : transform.position);
    }

    /// <summary>Thief within 8 m and in line of sight when the victim notices.</summary>
    bool ThiefStillNearby()
    {
        if (playerTransform == null) return false;
        Vector3 eye = transform.position + Vector3.up * 1.5f;
        Vector3 to = playerTransform.position + Vector3.up * 1.2f - eye;
        if (to.magnitude > 8f) return false;
        if (Physics.Raycast(eye, to.normalized, out RaycastHit hit, to.magnitude + 0.5f, ~0, QueryTriggerInteraction.Ignore))
            return hit.transform == playerTransform || hit.transform.IsChildOf(playerTransform);
        return true;
    }

    /// <summary>
    /// Warn nearby pedestrians and alert cops.
    /// </summary>
    void SpreadWarning(float range, float awarenessBoost, Vector3 copTarget)
    {
        Vector3 myPos = transform.position;

        foreach (var ped in FindObjectsByType<Pedestrian>(FindObjectsSortMode.None))
        {
            if (ped == this || ped.isAlerted || ped.isCop) continue; // cops handled below
            float dist = Vector3.Distance(myPos, ped.transform.position);
            if (dist > range) continue;

            ped.HearWarning(myPos, awarenessBoost);
            EventLogger.Instance?.LogAlertSpread(
                personality?.displayName ?? name,
                ped.personality?.displayName ?? ped.name, dist);
        }

        // Alert cops within range
        float copRange = range * 1.5f;
        foreach (var cop in FindObjectsByType<CopAI>(FindObjectsSortMode.None))
        {
            if (cop == null) continue;
            float dist = Vector3.Distance(myPos, cop.transform.position);
            if (dist > copRange) continue;

            EventLogger.Instance?.LogCopAlert(cop.GetComponent<Pedestrian>()?.personality?.displayName ?? cop.name,
                personality?.displayName ?? name, dist,
                false); // lurker memory checked inside CopAI
            cop.InvestigateLocation(copTarget);
        }
    }

    /// <summary>
    /// Called on bystander NPCs when a nearby victim shouts.
    /// </summary>
    public void HearWarning(Vector3 incidentLocation, float awarenessBoost)
    {
        isAlerted = true;
        awareness = Mathf.Min(100f, awareness + awarenessBoost);

        // Become more vigilant — harder to pickpocket
        viewAngle = Mathf.Min(viewAngle + 30f, 200f);
        detectionRate *= 1.5f;

        // Look toward the incident
        Vector3 lookDir = (incidentLocation - transform.position).normalized;
        lookDir.y = 0;
        if (lookDir.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(lookDir);

        // Brief stop
        agent.isStopped = true;
        lingerTimer = Random.Range(3f, 6f);
        moveState = MoveState.Lingering;

        // Memory: if this NPC saw player lurking, they connect the dots
        var dialogue = GetComponent<NPCDialogue>();
        if (sawPlayerLurking && Time.time - lastSawPlayerTime < 120f)
        {
            dialogue?.ShowReaction("I KNEW that person looked suspicious!");
            playerSuspicion = 100f;
            // Boost global detection significantly
            DetectionManager.Instance?.AddDetection(20f);
        }
        else
        {
            dialogue?.ShowReaction(BystanderLines[Random.Range(0, BystanderLines.Length)]);
        }
    }

    void CheckDelayedNotice()
    {
        if (delayedNoticeTimer < 0f) return;
        delayedNoticeTimer -= Time.deltaTime;
        if (delayedNoticeTimer <= 0f)
        {
            delayedNoticeTimer = -1f;
            ReactToTheft(false);
        }
    }
}

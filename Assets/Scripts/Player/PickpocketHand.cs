using UnityEngine;

/// <summary>
/// Pickpocket mechanic with VR + desktop dual-path.
/// Flow: Get behind NPC → WorldPocketUI shows → Reach in → Grab item → Withdraw slowly
///
/// Desktop: G = reach in (auto, timed by C/D ratio), mouse X = pick item, G = grab,
///          then drag the mouse DOWN to pull the hand out (speed-checked, heavier/vulnerable = more travel).
///          Escape while in the pocket = back out empty-handed (still a mouse pull).
/// VR: XR controller position tracking (virtual hand with C/D lag), grip = grab.
///
/// Speed check both directions: too fast = detection hit, too slow / stalling = gradual buildup
/// </summary>
public class PickpocketHand : MonoBehaviour
{
    [Header("Proximity Detection")]
    public float detectRange = 2.5f;
    public float behindAngle = 120f;

    [Header("Speed Thresholds (progress/sec)")]
    [Tooltip("Below this = lingering, detection builds")]
    public float minSafeSpeed = 0.12f;
    [Tooltip("Above this = too jerky, instant detection")]
    public float maxSafeSpeed = 2.0f;
    public float tooSlowDetectionRate = 6f;
    public float tooFastDetectionHit = 25f;

    [Header("Desktop Controls")]
    public float reachDuration = 1.2f;

    [Header("Desktop Withdraw (mouse pull-back)")]
    [Tooltip("Withdraw progress per 'Mouse Y' unit at C/D 1 (~10 px per unit) — 0.03 ≈ 330 px for a light item")]
    public float mousePullSensitivity = 0.03f;
    [Tooltip("Hand speed (Mouse Y units/sec) below this = stalling")]
    public float desktopMinPullSpeed = 4f;
    [Tooltip("Hand speed (Mouse Y units/sec) above this = jerky, the target feels it")]
    public float desktopMaxPullSpeed = 40f;
    [Tooltip("Max safe speed is multiplied by this for the heaviest item (heavy things must come out slower)")]
    [Range(0.4f, 1f)] public float heavyItemSpeedFactor = 0.75f;
    [Tooltip("Jolt charged when a too-fast episode ends: hit × (peak speed / limit)^1.5 — " +
             "a hard yank costs far more than a slightly quick pull, however short it is")]
    public float desktopTooFastHit = 12f;
    [Tooltip("Extra detection per second while over the limit (× how far over)")]
    public float desktopTooFastRate = 6f;
    [Tooltip("Seconds of stalling before suspicion starts building")]
    public float stallGrace = 0.6f;
    public float stallDetectionRate = 15f;

    [Header("Detection Penalties")]
    public float fumbleDetection = 35f;
    public float lingerDetectionRate = 15f;
    public float lingerGracePeriod = 1.5f;

    [Header("Cooldown")]
    public float cooldownAfterSteal = 0.5f;
    public float cooldownAfterFail = 1.5f;

    [Header("Slow-Mo")]
    public float peekSlowMo = 0.5f;

    [Header("Pocket Entry")]
    [Tooltip("reachProgress threshold to enter InPocket state")]
    public float pocketEntryThreshold = 0.92f;
    [Tooltip("reachProgress threshold to complete withdrawal")]
    public float withdrawCompleteThreshold = 0.08f;

    [Header("VR Pseudo-Haptics")]
    [Tooltip("C/D ratio while the hand is inside the pocket (VR): movement is heavily damped, like a snug pocket")]
    [Range(0.1f, 1f)] public float inPocketCDRatio = 0.35f;
    [Tooltip("VR: the reach C/D lag only applies within this distance (m) of the pocket — " +
             "full-length lag would push the real reach past arm's length")]
    public float vrResistanceZone = 0.3f;

    [Header("State (read-only)")]
    public PickpocketState state = PickpocketState.Idle;

    /// <summary>Static flag for SimpleVRSimulator to check.</summary>
    /// <summary>True while either hand is reaching / in a pocket / withdrawing (derived from both hands' states).</summary>
    public static bool IsAnyHandActive => HandInPocket;

    /// <summary>
    /// Where the player SEES their hand (PlayerBody renders the hand here).
    /// In VR this deliberately differs from the tracked controller: C/D lag, tremor and
    /// weight dip are applied here, which is what creates the pseudo-haptic illusion.
    /// </summary>
    public Vector3 VisualPosition { get; private set; }
    /// <summary>Uniform scale of the visible hand (shrinks inside the pocket).</summary>
    public float VisualScale { get; private set; } = 1f;

    // Internal
    Pedestrian currentTarget;
    float stateTimer;
    float reachProgress;
    float lastReachProgress;
    float handSpeed;
    int selectedItemIndex = -1;
    float lastStolenItemWeight;
    bool isVR;
    // Shared across both hands: only ONE hand may run the steal sequence (VR has two scanning hands)
    static PickpocketHand s_owner;
    static readonly System.Collections.Generic.List<PickpocketHand> s_hands = new System.Collections.Generic.List<PickpocketHand>();

    /// <summary>The NPC the player is currently lurking behind / stealing from (null if none).</summary>
    public static Pedestrian EngagedTarget
    {
        get
        {
            foreach (var h in s_hands)
            {
                if (h == null || h.currentTarget == null) continue;
                // Brushing past someone's back in a crowd isn't lurking: only a prompt held ≥ 1.5 s, or a hand going in
                bool lingering = h.state == PickpocketState.Prompted && Time.unscaledTime - h.peekStartTime >= 1.5f;
                bool stealing = h.state == PickpocketState.Reaching || h.state == PickpocketState.InPocket || h.state == PickpocketState.Withdrawing;
                if (lingering || stealing) return h.currentTarget;
            }
            return null;
        }
    }
    /// <summary>True while a hand is actually inside (or entering / leaving) someone's pocket.</summary>
    public static bool HandInPocket
    {
        get
        {
            foreach (var h in s_hands)
                if (h != null && (h.state == PickpocketState.Reaching || h.state == PickpocketState.InPocket || h.state == PickpocketState.Withdrawing))
                    return true;
            return false;
        }
    }

    void OnEnable() { if (!s_hands.Contains(this)) s_hands.Add(this); }
    static bool s_slowMoActive;
    float pocketHandOffsetX; // horizontal offset for item selection in pocket
    float peekStartTime; // when pocket UI appeared (for decision timing)

    // VR virtual-hand mapping: virtual = virtualAnchor + (real - realAnchor) * C/D
    Vector3 vrRealAnchor;
    Vector3 vrVirtualAnchor;
    Vector3 reachStartPos;       // virtual hand position when the reach began (progress denominator)
    Vector3 visualReturnOffset;  // eases the visible hand back after a steal/abort
    bool vrInResistanceZone;     // virtual hand has entered the pocket's resistance zone
    float tooFastCooldown;       // one "too fast" hit per jerk, not one per frame (frame-rate independent)
    bool tooSlowLogged;          // log one "too_slow" per stall episode, not one per frame
    float stallTimer;            // desktop: how long the pull has been stalled
    float withdrawStartTime;     // research: actual withdraw duration
    float withdrawPeakSpeed;
    float withdrawSpeedIntegral; // Σ handSpeed·dt → average hand speed in the same units as the peak
    float withdrawSpeedSqIntegral; // Σ handSpeed²·dt → steadiness (speed std-dev) for research
    string lastStolenItemName;   // drives per-item feel (keys stutter)
    bool midWithdrawSnapshotLogged;
    float jerkPeakRatio;         // desktop: peak speed/limit of the current too-fast episode (0 = none)
    const float SpeedSmoothing = 0.15f; // seconds — filters tracking jitter out of the speed check

    Vector3 handRestLocalPos;
    Vector3 handBaseScale;
    Transform handTransform;
    bool isLeftHand;

    // Cached
    Transform playerTransform;
    Camera playerCamera;

    public enum PickpocketState
    {
        Idle,
        Prompted,
        Reaching,
        InPocket,
        Withdrawing,
        Cooldown,
    }

    void Start()
    {
        playerCamera = GetComponentInParent<Camera>();
        if (playerCamera == null) playerCamera = Camera.main;
        playerTransform = transform.root;
        handTransform = transform;
        handRestLocalPos = handTransform.localPosition;
        isLeftHand = gameObject.name.ToLower().Contains("left");
        handBaseScale = handTransform.localScale;

        // Detect VR vs desktop (re-checked every frame — XR can initialise after Start)
        isVR = VRMode.IsActive;
        VisualPosition = handTransform.position;
    }

    void Update()
    {
        isVR = VRMode.IsActive;

        if (!GameManager.Instance || !GameManager.Instance.isGameActive)
        {
            if (state != PickpocketState.Idle) ResetState();
            UpdateIdleVisual();
            return;
        }

        switch (state)
        {
            case PickpocketState.Idle:
                ScanForTarget();
                break;
            case PickpocketState.Prompted:
                HandlePrompted();
                break;
            case PickpocketState.Reaching:
                HandleReaching();
                break;
            case PickpocketState.InPocket:
                HandleInPocket();
                break;
            case PickpocketState.Withdrawing:
                HandleWithdrawing();
                break;
            case PickpocketState.Cooldown:
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f) ResetState();
                break;
        }

        // Update static flag
        bool active = state == PickpocketState.Reaching ||
                      state == PickpocketState.InPocket ||
                      state == PickpocketState.Withdrawing;

        // Outside the steal sequence the visible hand eases back onto the real hand
        if (!active) UpdateIdleVisual();
    }

    void UpdateIdleVisual()
    {
        if (handTransform == null) return;
        visualReturnOffset = Vector3.Lerp(visualReturnOffset, Vector3.zero, 12f * Time.unscaledDeltaTime);
        VisualPosition = handTransform.position + visualReturnOffset;
        VisualScale = Mathf.Lerp(VisualScale, 1f, 10f * Time.unscaledDeltaTime);
    }

    // ========== IDLE: Scan for NPC behind player ==========
    void ScanForTarget()
    {
        if (IsAnyHandActive) return;
        if (s_owner != null && s_owner != this) return; // the other hand is mid-steal
        // Only right hand scans in desktop mode (avoid double-scanning)
        if (!isVR && isLeftHand) return;

        Pedestrian bestTarget = null;
        float bestDist = detectRange;

        foreach (var ped in FindObjectsByType<Pedestrian>(FindObjectsSortMode.None))
        {
            if (!ped.HasItemsLeft()) continue;

            float dist = Vector3.Distance(playerTransform.position, ped.transform.position);
            if (dist > detectRange || dist > bestDist) continue;

            if (IsBehindNPC(ped))
            {
                bestTarget = ped;
                bestDist = dist;
            }
        }

        if (bestTarget != null)
        {
            currentTarget = bestTarget;
            state = PickpocketState.Prompted;
            stateTimer = 0f;
            reachProgress = 0f;
            lastReachProgress = 0f;

            // Slow-mo for dramatic effect
            Time.timeScale = peekSlowMo;
            s_slowMoActive = true;
            peekStartTime = Time.unscaledTime;

            // Log peek for research
            EventLogger.Instance?.LogPeekStart(
                currentTarget.personality?.displayName ?? currentTarget.name,
                currentTarget.ItemCount,
                currentTarget.personality?.vulnerability ?? 0f);

            WorldPocketUI.Instance?.Show(currentTarget);
            WorldPocketUI.Instance?.SetHint("[G] Reach Into Pocket");
            PickpocketTimingUI.Instance?.HideTiming();
        }
    }

    // ========== PROMPTED: UI visible, waiting for player to start reaching ==========
    void HandlePrompted()
    {
        // VR: the other hand started reaching first — stand down without touching the shared UI
        if (s_owner != null && s_owner != this)
        {
            state = PickpocketState.Idle;
            currentTarget = null;
            return;
        }

        // The player was offered this pocket but never reached in → "skipped target" (research)
        if (currentTarget == null || !currentTarget.HasItemsLeft()) { SkipTarget("target_gone"); return; }

        float dist = Vector3.Distance(playerTransform.position, currentTarget.transform.position);
        if (dist > detectRange * 1.3f) { SkipTarget("walked_away"); return; }

        if (!IsBehindNPC(currentTarget)) { SkipTarget("lost_position"); return; }

        // Desktop: G key starts reaching
        if (!isVR && Input.GetKeyDown(KeyCode.G))
        {
            BeginReaching();
        }

        // VR: hand moving toward pocket starts reaching
        if (isVR)
        {
            Vector3 pocketPos = GetPocketWorldPos();
            float handDist = Vector3.Distance(handTransform.position, pocketPos);
            if (handDist < 0.8f)
            {
                BeginReaching();
            }
        }
    }

    void SkipTarget(string reason)
    {
        // Only a real decision counts: the prompt was up long enough to read (not a flicker at the edge
        // of range) and the player hasn't just robbed this person
        float prompted = Time.unscaledTime - peekStartTime;
        if (prompted >= 0.5f && currentTarget != null && !currentTarget.wasPickpocketed)
            EventLogger.Instance?.LogTargetSkipped(
                currentTarget.personality?.displayName ?? "Unknown", reason, prompted,
                currentTarget.ItemCount, GetTargetVulnerability(), currentTarget.stolenItems.Count > 0);
        ResetState();
    }

    void BeginReaching()
    {
        s_owner = this;
        if (currentTarget != null) currentTarget.beingPickpocketed = true;
        RestoreTime();
        LogStateTransition(PickpocketState.Reaching);
        state = PickpocketState.Reaching;
        stateTimer = 0f;
        reachProgress = 0f;
        lastReachProgress = 0f;
        visualReturnOffset = Vector3.zero;
        vrRealAnchor = handTransform.position;
        vrVirtualAnchor = handTransform.position;
        reachStartPos = handTransform.position;
        vrInResistanceZone = false;
        MoralTracker.Instance?.RecordAttempt();
        WorldPocketUI.Instance?.SetHint("Reaching in...");
        PickpocketTimingUI.Instance?.ShowReaching();
    }

    // ========== REACHING: Hand moving toward pocket ==========
    void HandleReaching()
    {
        if (!ValidateTarget()) return;

        if (!IsBehindNPC(currentTarget))
        {
            SoftReset("Lost position");
            return;
        }

        stateTimer += Time.deltaTime;
        lastReachProgress = reachProgress;

        // --- Input ---
        if (isVR)
        {
            // Entering the pocket's resistance zone: re-anchor so the lag starts here (no jump)
            if (!vrInResistanceZone &&
                Vector3.Distance(VirtualBasePosition(), GetPocketWorldPos()) < vrResistanceZone)
            {
                ReanchorVirtualHand();
                vrInResistanceZone = true;
            }

            UpdateReachProgressVR();
            // Speed check for VR (player controls hand directly)
            UpdateHandSpeed();
            CheckSpeed();
        }
        else
        {
            // Desktop: auto-animate reach; C/D ratio (× vulnerability) stretches the duration
            float cdRatio = Mathf.Max(CurrentCDRatio(), 0.1f);
            reachProgress = Mathf.Clamp01(stateTimer / (reachDuration / cdRatio));

            // Desktop: moving body while reaching raises suspicion
            CheckPlayerMovementDuringSteal();
        }

        // --- Visual hand position ---
        UpdateHandVisual();

        // --- Highlight closest item ---
        selectedItemIndex = WorldPocketUI.Instance != null
            ? WorldPocketUI.Instance.UpdateHighlight(VisualPosition)
            : -1;

        // --- UI feedback ---
        PickpocketTimingUI.Instance?.UpdateReachProgress(reachProgress);

        // --- Reached pocket? ---
        if (reachProgress >= pocketEntryThreshold)
        {
            LogStateTransition(PickpocketState.InPocket);
            ReanchorVirtualHand();
            state = PickpocketState.InPocket;
            stateTimer = 0f;
            reachProgress = 1f;
            pocketHandOffsetX = 0f;
            WorldPocketUI.Instance?.SetHint("[Mouse] Select Item  [G] Grab");
            PickpocketTimingUI.Instance?.ShowInPocket();
        }

        // Abort with Escape or walking away
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            SoftReset("Aborted");
        }
    }

    // ========== IN POCKET: Can grab an item ==========
    void HandleInPocket()
    {
        if (!ValidateTarget()) return;

        if (!IsBehindNPC(currentTarget))
        {
            SoftReset("Lost position");
            return;
        }

        stateTimer += Time.deltaTime;

        // Desktop: mouse X moves hand left/right to select item
        if (!isVR)
        {
            float mouseX = Input.GetAxis("Mouse X") * 0.15f;
            pocketHandOffsetX = Mathf.Clamp(pocketHandOffsetX + mouseX, -0.3f, 0.3f);
        }

        // Keep hand at pocket position (with horizontal offset)
        UpdateHandVisual();

        // Highlight item closest to the (visible) hand
        selectedItemIndex = WorldPocketUI.Instance != null
            ? WorldPocketUI.Instance.UpdateHighlight(VisualPosition)
            : 0;

        // Linger detection
        if (stateTimer > lingerGracePeriod)
        {
            float amount = lingerDetectionRate * Time.deltaTime;
            currentTarget.awareness = Mathf.Min(100f, currentTarget.awareness + amount);
            DetectionManager.Instance?.AddDetection(amount * 0.5f);
            EventLogger.Instance?.LogDetectionSource(
                DetectionManager.Instance?.detectionLevel ?? 0f,
                "linger_in_pocket", amount * 0.5f);

            if (currentTarget.awareness >= 100f)
            {
                FailGrab("They noticed your hand!");
                return;
            }
        }

        // --- Grab input ---
        bool grabPressed = isVR
            ? IsGripPressed()
            : Input.GetKeyDown(KeyCode.G);

        if (grabPressed)
        {
            GrabItem();
        }

        // Abort with Escape: back out empty-handed (still has to be pulled out carefully)
        if (state == PickpocketState.InPocket && Input.GetKeyDown(KeyCode.Escape))
        {
            BeginWithdrawing(0f);
        }
    }

    /// <summary>Enter Withdrawing (after a grab or an empty-handed abort).</summary>
    void BeginWithdrawing(float itemWeight)
    {
        LogStateTransition(PickpocketState.Withdrawing);
        ReanchorVirtualHand(); // before the state/weight change, so the new C/D starts where the hand is
        state = PickpocketState.Withdrawing;
        stateTimer = 0f;
        lastStolenItemWeight = itemWeight;
        handSpeed = 0f;
        stallTimer = -0.8f;     // reaction time before stalling counts
        tooSlowLogged = false;
        withdrawStartTime = Time.time;
        withdrawPeakSpeed = 0f;
        withdrawSpeedIntegral = 0f;
        withdrawSpeedSqIntegral = 0f;
        midWithdrawSnapshotLogged = false;
        jerkPeakRatio = 0f;
        WorldPocketUI.Instance?.SetHint(isVR ? "Pull back SLOWLY..." : "Drag mouse DOWN slowly to pull out");
        PickpocketTimingUI.Instance?.ShowWithdrawing(!isVR);
    }

    void GrabItem()
    {
        int idx = selectedItemIndex >= 0 ? selectedItemIndex : 0;
        var rawItem = currentTarget.StealItem(idx);
        var item = rawItem != null ? LootItem.ResolveValue(rawItem) : null;

        if (item != null)
        {
            GameManager.Instance.AddScore(item.value);
            StealNotification.Instance?.ShowSteal(item);
            MoralTracker.Instance?.RecordSteal(currentTarget, item);
            VisualEffects.Instance?.PlayStealEffect(handTransform.position);
            lastStolenItemWeight = item.weight;
            lastStolenItemName = item.itemName;
        }
        else
        {
            lastStolenItemWeight = 0f;
            lastStolenItemName = null;
        }

        // Log decision timing for research
        float peekToGrab = Time.unscaledTime - peekStartTime;
        EventLogger.Instance?.LogGrabTiming(
            currentTarget?.personality?.displayName ?? "Unknown",
            peekToGrab,
            lastStolenItemWeight);

        BeginWithdrawing(lastStolenItemWeight);

        // Log haptic snapshot at moment of grab
        LogHapticSnapshot();
    }

    // ========== WITHDRAWING: Hand pulling out ==========
    void HandleWithdrawing()
    {
        stateTimer += Time.deltaTime;

        // --- Input ---
        if (isVR)
        {
            lastReachProgress = reachProgress;
            UpdateReachProgressVR();
            UpdateHandSpeed();
            CheckSpeed();
        }
        else
        {
            // Desktop: the player pulls the hand out by dragging the mouse DOWN (toward them).
            // C/D (item weight × target vulnerability) scales how far the bar moves per unit of
            // mouse travel → heavy items / vulnerable targets need a longer, steadier pull.
            float mouseY = TestHooks.MouseYPerSecond.HasValue
                ? TestHooks.MouseYPerSecond.Value * Time.deltaTime
                : Input.GetAxis("Mouse Y");
            float cd = Mathf.Max(CurrentCDRatio(), 0.1f);
            reachProgress = Mathf.Clamp01(reachProgress + mouseY * mousePullSensitivity * cd);

            // Speed is measured on the HAND (raw mouse travel/sec), not on the bar
            float dt = Mathf.Max(Time.deltaTime, 0.001f);
            float instant = Mathf.Abs(mouseY) / dt;
            handSpeed = Mathf.Lerp(handSpeed, instant, 1f - Mathf.Exp(-dt / SpeedSmoothing));
            CheckDesktopPullSpeed();
            if (state != PickpocketState.Withdrawing) return; // caught

            CheckPlayerMovementDuringSteal();
        }
        withdrawPeakSpeed = Mathf.Max(withdrawPeakSpeed, handSpeed);
        withdrawSpeedIntegral += handSpeed * Time.deltaTime;
        withdrawSpeedSqIntegral += handSpeed * handSpeed * Time.deltaTime;

        // --- Visual ---
        UpdateHandVisual();

        // --- UI ---
        float withdrawProgress = 1f - reachProgress;
        PickpocketTimingUI.Instance?.UpdateWithdrawProgress(withdrawProgress);

        // --- Haptic snapshot mid-withdrawal (once) ---
        if (!midWithdrawSnapshotLogged && withdrawProgress > 0.4f && withdrawProgress < 0.6f)
        {
            midWithdrawSnapshotLogged = true;
            LogHapticSnapshot();
        }

        // --- Complete ---
        if (reachProgress <= withdrawCompleteThreshold)
        {
            if (!isVR && FinishJerkEpisode()) return; // yanked it out — they felt it
            Debug.Log("Clean steal! Smooth withdrawal.");
            float duration = Time.time - withdrawStartTime;
            EventLogger.Instance?.LogWithdrawComplete(
                currentTarget?.personality?.displayName ?? "Unknown", duration,
                withdrawSpeedIntegral / Mathf.Max(duration, 0.01f), // avg HAND speed, same units as peak
                withdrawPeakSpeed, lastStolenItemWeight, GetTargetVulnerability(),
                isVR ? "vr_progress_per_s" : "mouse_units_per_s",
                SpeedStdDev(duration), isVR ? ReadGrip() : -1f);
            LogStateTransition(PickpocketState.Cooldown);
            EnterCooldown(cooldownAfterSteal);
        }
    }

    // ========== SPEED CHECK ==========
    /// <summary>Smoothed hand speed in progress/sec (exponential filter — raw per-frame deltas are jittery).</summary>
    void UpdateHandSpeed()
    {
        float dt = Mathf.Max(Time.deltaTime, 0.001f);
        float instant = Mathf.Abs(reachProgress - lastReachProgress) / dt;
        handSpeed = Mathf.Lerp(handSpeed, instant, 1f - Mathf.Exp(-dt / SpeedSmoothing));
    }

    void CheckSpeed()
    {
        tooFastCooldown -= Time.deltaTime;

        // Only check when hand is actually moving (not idle frames)
        if (handSpeed < 0.01f) return;

        if (handSpeed > maxSafeSpeed)
        {
            // Too fast — one detection hit per jerk (cooldown keeps it frame-rate independent)
            if (tooFastCooldown > 0f) return;
            tooFastCooldown = 0.5f;
            DetectionManager.Instance?.AddDetection(tooFastDetectionHit);
            EventLogger.Instance?.LogSpeedViolation(
                currentTarget?.personality?.displayName ?? "Unknown",
                "too_fast", handSpeed, maxSafeSpeed);
            if (currentTarget != null)
                currentTarget.awareness = Mathf.Min(100f, currentTarget.awareness + tooFastDetectionHit);

            if (currentTarget != null && currentTarget.awareness >= 100f)
            {
                FailGrab("Moved too fast!");
                return;
            }
        }
        else if (handSpeed < minSafeSpeed)
        {
            // Too slow — gradual detection
            float amount = tooSlowDetectionRate * Time.deltaTime;
            DetectionManager.Instance?.AddDetection(amount);
            if (!tooSlowLogged)
            {
                tooSlowLogged = true;
                EventLogger.Instance?.LogSpeedViolation(
                    currentTarget?.personality?.displayName ?? "Unknown",
                    "too_slow", handSpeed, minSafeSpeed);
            }
            if (currentTarget != null)
                currentTarget.awareness = Mathf.Min(100f, currentTarget.awareness + amount);
        }
        else tooSlowLogged = false; // sweet spot — no detection
    }

    /// <summary>
    /// Desktop withdraw: "slow and steady". Jerky pull = the target feels it (detection hit);
    /// stalling with your hand in their pocket = suspicion builds. Heavy items lower the safe max.
    /// </summary>
    /// <summary>
    /// Charge a finished too-fast episode: jolt = hit × peak^1.5 (1.2× ≈ 16, 2× ≈ 34, 3× ≈ 62).
    /// Returns true if the target felt it and the steal failed.
    /// </summary>
    bool FinishJerkEpisode()
    {
        if (jerkPeakRatio <= 0f) return false;
        float peak = Mathf.Min(jerkPeakRatio, 3f);
        jerkPeakRatio = 0f;
        float jolt = desktopTooFastHit * Mathf.Pow(peak, 1.5f);
        float maxSafe = desktopMaxPullSpeed * Mathf.Lerp(1f, heavyItemSpeedFactor, lastStolenItemWeight);

        DetectionManager.Instance?.AddDetection(jolt);
        EventLogger.Instance?.LogSpeedViolation(currentTarget?.personality?.displayName ?? "Unknown",
            "too_fast", peak * maxSafe, maxSafe);
        EventLogger.Instance?.LogDetectionSource(DetectionManager.Instance?.detectionLevel ?? 0f,
            "withdraw_too_fast", jolt);

        if (state != PickpocketState.Withdrawing) return true; // detection hit ended the game
        if (currentTarget != null)
        {
            currentTarget.awareness = Mathf.Min(100f, currentTarget.awareness + jolt * 1.5f);
            if (currentTarget.awareness >= 100f) { FailGrab("They felt you yank it out!"); return true; }
        }
        return false;
    }

    void CheckDesktopPullSpeed()
    {
        float dt = Time.deltaTime;
        tooFastCooldown -= dt;
        float maxSafe = desktopMaxPullSpeed * Mathf.Lerp(1f, heavyItemSpeedFactor, lastStolenItemWeight);
        string npc = currentTarget?.personality?.displayName ?? "Unknown";

        if (handSpeed > maxSafe)
        {
            // Too fast: small continuous cost now, the big jolt when the jerk ends (scaled by its peak)
            stallTimer = 0f;
            float ratio = handSpeed / maxSafe;
            jerkPeakRatio = Mathf.Max(jerkPeakRatio, ratio);
            float amount = desktopTooFastRate * Mathf.Min(ratio, 3f) * dt;
            DetectionManager.Instance?.AddDetection(amount);
            if (currentTarget != null)
                currentTarget.awareness = Mathf.Min(100f, currentTarget.awareness + amount * 1.5f);
        }
        else if (handSpeed < desktopMinPullSpeed)
        {
            stallTimer += dt;
            if (stallTimer > stallGrace)
            {
                float amount = stallDetectionRate * dt;
                DetectionManager.Instance?.AddDetection(amount * 0.5f);
                if (!tooSlowLogged)
                {
                    tooSlowLogged = true;
                    EventLogger.Instance?.LogSpeedViolation(npc, "too_slow", handSpeed, desktopMinPullSpeed);
                }
                if (currentTarget != null)
                {
                    currentTarget.awareness = Mathf.Min(100f, currentTarget.awareness + amount);
                    if (currentTarget.awareness >= 100f) { FailGrab("They noticed your hand lingering!"); return; }
                }
            }
        }
        else
        {
            stallTimer = 0f;
            tooSlowLogged = false;
        }

        // Back under the limit → charge the jerk that just happened
        if (handSpeed <= maxSafe && jerkPeakRatio > 0f && FinishJerkEpisode()) return;

        PickpocketTimingUI.Instance?.UpdateSpeedGauge(handSpeed, desktopMinPullSpeed, maxSafe, stallTimer > stallGrace);
    }

    // ========== PLAYER MOVEMENT CHECK ==========
    void CheckPlayerMovementDuringSteal()
    {
        // Moving your body while stealing raises suspicion
        var cc = playerTransform.GetComponent<CharacterController>();
        if (cc == null) return;

        float playerSpeed = cc.velocity.magnitude;
        if (playerSpeed > 2f)
        {
            float amount = (playerSpeed - 2f) * 5f * Time.deltaTime;
            DetectionManager.Instance?.AddDetection(amount);
            if (currentTarget != null)
                currentTarget.awareness = Mathf.Min(100f, currentTarget.awareness + amount);
        }
    }

    // ========== VR INPUT ==========
    void UpdateReachProgressVR()
    {
        // Progress is measured on the VIRTUAL hand. Because the virtual hand moves at
        // C/D < 1 relative to the real hand, the player must physically push further
        // than they see — that mismatch is the pseudo-haptic "resistance".
        Vector3 pocketPos = GetPocketWorldPos();
        float totalDist = Mathf.Max(0.05f, Vector3.Distance(reachStartPos, pocketPos));
        float currentDist = Vector3.Distance(VirtualBasePosition(), pocketPos);
        reachProgress = Mathf.Clamp01(1f - currentDist / totalDist);
    }

    // ========== VIRTUAL HAND (C/D mapping) ==========

    /// <summary>Current control/display ratio for the active state (VR).</summary>
    float CurrentCDRatio()
    {
        var ph = PseudoHaptics.Instance;
        if (ph == null) return 1f;
        // Vulnerable targets: every ratio drops (more resistance) — felt, never shown
        float vuln = ph.GetVulnerabilityModifier(GetTargetVulnerability());
        switch (state)
        {
            case PickpocketState.Reaching:    return (!isVR || vrInResistanceZone) ? ph.reachCDRatio * vuln : 1f;
            case PickpocketState.InPocket:    return inPocketCDRatio * vuln;
            case PickpocketState.Withdrawing: return ph.ApplyWithdrawResistance(1f, lastStolenItemWeight) * vuln;
            default:                          return 1f;
        }
    }

    /// <summary>Virtual hand position before tremor/dip (VR): anchor + real displacement × C/D.</summary>
    Vector3 VirtualBasePosition()
    {
        return vrVirtualAnchor + (handTransform.position - vrRealAnchor) * CurrentCDRatio();
    }

    /// <summary>Call BEFORE changing state, so the new C/D ratio starts from where the hand is now (no jump).</summary>
    void ReanchorVirtualHand()
    {
        if (!isVR) return;
        vrVirtualAnchor = VirtualBasePosition();
        vrRealAnchor = handTransform.position;
    }

    bool IsGripPressed()
    {
        // Check XR grip input
        var device = isLeftHand
            ? UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.LeftHand)
            : UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.RightHand);

        if (device.isValid && device.TryGetFeatureValue(
            UnityEngine.XR.CommonUsages.gripButton, out bool pressed))
        {
            return pressed;
        }
        return false;
    }

    // ========== HAND VISUAL ==========
    void UpdateHandVisual()
    {
        var ph = PseudoHaptics.Instance;
        Vector3 handPos;

        if (isVR)
        {
            // VR: the controller is tracked — we never move it. The VISIBLE hand is
            // re-mapped with the C/D ratio, so it lags behind the real hand (resistance).
            handPos = VirtualBasePosition();
        }
        else
        {
            // Desktop: hand is animated along rest → pocket. The C/D ratio is applied to the
            // reach/withdraw timing in HandleReaching/HandleWithdrawing.
            Vector3 restWorld = handTransform.parent != null
                ? handTransform.parent.TransformPoint(handRestLocalPos)
                : playerTransform.position + Vector3.up * 1.2f + playerTransform.forward * 0.3f;
            handPos = Vector3.Lerp(restWorld, GetPocketWorldPos(), EaseInOut(reachProgress));

            // Horizontal offset for item selection when in pocket
            if (state == PickpocketState.InPocket && currentTarget != null)
                handPos += currentTarget.transform.right * pocketHandOffsetX;
        }

        float withdrawProgress = state == PickpocketState.Withdrawing ? 1f - reachProgress : 0f;

        if (ph != null)
        {
            // Anxiety tremor (detection-driven, boosted by target vulnerability)
            handPos += ph.GetTremorOffset(GetTargetVulnerability());

            // Weight dip during withdrawal
            if (state == PickpocketState.Withdrawing)
            {
                handPos.y += ph.GetWeightDip(lastStolenItemWeight, withdrawProgress);
                handPos += ph.GetItemFeel(lastStolenItemName, withdrawProgress, playerTransform != null ? playerTransform.right : Vector3.right);
            }

            // Hand scale distortion (shrinks in pocket, recovers while withdrawing)
            VisualScale = ph.GetHandScale(state, withdrawProgress, GetTargetVulnerability());
        }

        VisualPosition = handPos;

        // Desktop: the controller transform IS the hand, so drive it too
        if (!isVR)
            handTransform.position = handPos;
    }

    // ========== VALIDATE TARGET ==========
    bool ValidateTarget()
    {
        if (currentTarget == null || !currentTarget.HasItemsLeft())
        {
            FailGrab("Target lost");
            return false;
        }

        float dist = Vector3.Distance(playerTransform.position, currentTarget.transform.position);
        if (dist > detectRange * 1.5f)
        {
            SoftReset("Too far away");
            return false;
        }

        return true;
    }

    // ========== BEHIND CHECK ==========
    bool IsBehindNPC(Pedestrian ped)
    {
        Vector3 npcForward = ped.transform.forward;
        Vector3 toPlayer = (playerTransform.position - ped.transform.position).normalized;
        float angle = Vector3.Angle(npcForward, toPlayer);
        return angle > (180f - behindAngle * 0.5f);
    }

    // ========== POCKET POSITION ==========
    Vector3 GetPocketWorldPos()
    {
        if (WorldPocketUI.Instance != null && WorldPocketUI.Instance.IsShowing)
            return WorldPocketUI.Instance.GetPocketWorldPos();

        if (currentTarget != null)
        {
            return currentTarget.transform.position
                - currentTarget.transform.forward * 0.35f
                + Vector3.up * 1.05f;
        }
        return Vector3.zero;
    }

    // ========== FAIL / RESET ==========
    void FailGrab(string reason)
    {
        Debug.Log($"Pickpocket failed: {reason}");
        SessionSummary.Instance?.RecordFailedAttempt();
        EventLogger.Instance?.LogStealFail(
            currentTarget?.personality?.displayName ?? "Unknown", reason);
        currentTarget?.OnFumble();
        DetectionManager.Instance?.AddDetection(fumbleDetection);
        EnterCooldown(cooldownAfterFail);
    }

    void SoftReset(string reason)
    {
        Debug.Log($"Pickpocket interrupted: {reason}");
        EventLogger.Instance?.LogPickpocketAbort(
            currentTarget?.personality?.displayName ?? "Unknown",
            reason, reachProgress);
        ResetState();
    }

    void EnterCooldown(float duration)
    {
        if (currentTarget != null) currentTarget.beingPickpocketed = false;
        state = PickpocketState.Cooldown;
        stateTimer = duration;
        ReturnHandToRest();
        RestoreTime();
        WorldPocketUI.Instance?.Hide();
        PickpocketTimingUI.Instance?.HideTiming();
    }

    void ResetState()
    {
        if (currentTarget != null) currentTarget.beingPickpocketed = false;
        state = PickpocketState.Idle;
        stateTimer = 0f;
        reachProgress = 0f;
        lastReachProgress = 0f;
        handSpeed = 0f;
        currentTarget = null;
        selectedItemIndex = -1;
        if (s_owner == this) s_owner = null;

        ReturnHandToRest();

        RestoreTime();
        WorldPocketUI.Instance?.Hide();
        PickpocketTimingUI.Instance?.HideTiming();
    }

    /// <summary>Snap the controller back (desktop only — VR is tracked) and let the visible hand ease back.</summary>
    void ReturnHandToRest()
    {
        if (handTransform == null) return;
        Vector3 lastVisual = VisualPosition;
        if (!isVR)
            handTransform.localPosition = handRestLocalPos;
        handTransform.localScale = handBaseScale;
        visualReturnOffset = lastVisual - handTransform.position;
        if (visualReturnOffset.sqrMagnitude > 4f) visualReturnOffset = Vector3.zero; // e.g. first frame / teleport
    }

    void RestoreTime()
    {
        if (s_slowMoActive)
        {
            Time.timeScale = 1f;
            s_slowMoActive = false;
        }
    }

    void OnDisable()
    {
        s_hands.Remove(this);
        if (currentTarget != null) currentTarget.beingPickpocketed = false;
        if (s_owner == this) s_owner = null;
        RestoreTime();
    }

    float GetTargetVulnerability()
    {
        return currentTarget != null && currentTarget.personality != null
            ? currentTarget.personality.vulnerability : 0f;
    }

    static float EaseInOut(float t)
    {
        return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;
    }

    // ========== RESEARCH LOGGING HELPERS ==========

    void LogStateTransition(PickpocketState toState)
    {
        EventLogger.Instance?.LogPickpocketState(
            state.ToString(), toState.ToString(),
            currentTarget?.personality?.displayName ?? "Unknown",
            reachProgress, stateTimer);
    }

    /// <summary>Hand steadiness proxy: std-dev of hand speed over the withdrawal (lower = steadier).</summary>
    float SpeedStdDev(float duration)
    {
        float d = Mathf.Max(duration, 0.01f);
        float mean = withdrawSpeedIntegral / d;
        return Mathf.Sqrt(Mathf.Max(0f, withdrawSpeedSqIntegral / d - mean * mean));
    }

    /// <summary>Grip trigger value 0–1 on controllers that report it (VR only; −1 if unavailable).</summary>
    float ReadGrip()
    {
        var node = isLeftHand ? UnityEngine.XR.XRNode.LeftHand : UnityEngine.XR.XRNode.RightHand;
        var dev = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(node);
        return dev.isValid && dev.TryGetFeatureValue(UnityEngine.XR.CommonUsages.grip, out float g) ? g : -1f;
    }

    void LogHapticSnapshot()
    {
        if (PseudoHaptics.Instance == null) return;
        float vuln = GetTargetVulnerability();
        var ph = PseudoHaptics.Instance;

        float cdRatio = CurrentCDRatio();
        float tremor = ph.GetTremorOffset(vuln).magnitude;
        float withdrawProgress = state == PickpocketState.Withdrawing ? 1f - reachProgress : 0f;
        float dip = ph.GetWeightDip(lastStolenItemWeight, withdrawProgress);
        float scale = VisualScale; // read, don't advance the scale lerp

        EventLogger.Instance?.LogHapticSnapshot(cdRatio, tremor, dip, scale, vuln);
    }
}

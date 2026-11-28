using UnityEngine;

/// <summary>
/// Step-by-step pickpocket mechanic with proximity detection.
/// Flow: Approach behind NPC → See items → [G] Attempt → Hand reaches in → [G] Grab → Pull out slowly
/// </summary>
public class PickpocketHand : MonoBehaviour
{
    [Header("Proximity Detection")]
    public float detectRange = 3f;          // how close to detect NPC pockets
    public float behindAngle = 100f;        // must be behind NPC (within this cone from NPC's back)
    public float pocketReachDistance = 0.8f; // distance where hand "enters" pocket
    public LayerMask npcLayer = ~0;

    [Header("Timing")]
    public float reachDuration = 1.0f;      // seconds for hand to reach into pocket
    public float grabHoldTime = 0.3f;       // brief pause after grabbing before withdrawal
    public float safeWithdrawTime = 1.5f;   // must take at least this long to withdraw cleanly
    public float maxWithdrawTime = 4f;      // taking longer than this = pedestrian notices

    [Header("Detection Penalties")]
    public float fumbleDetection = 35f;     // detection added on fumble
    public float sloppyDetection = 15f;     // detection added on sloppy withdraw
    public float lingerDetectionRate = 8f;  // detection per second when lingering too long

    [Header("Slow-Mo")]
    public float peekSlowMo = 0.5f;

    [Header("State")]
    public PickpocketState state = PickpocketState.Idle;

    // Internal
    Pedestrian currentTarget;
    float stateTimer;
    float withdrawTimer;
    bool weOwnSlowMo;
    Vector3 handRestLocalPos;
    Vector3 handPocketWorldPos;
    Transform handTransform;
    bool isLeftHand;
    float lastStolenItemWeight; // weight of last stolen item (for withdrawal resistance)
    Vector3 handBaseScale;      // original hand scale

    // Cached
    Transform playerTransform;
    Camera playerCamera;

    public enum PickpocketState
    {
        Idle,           // scanning for nearby NPCs
        Prompted,       // NPC detected, showing items + "[G] Attempt"
        Reaching,       // hand moving toward pocket
        InPocket,       // hand in pocket, "[G] Grab"
        Withdrawing,    // pulling hand out — must go slowly
        Cooldown,       // brief cooldown after steal/fail
    }

    void Start()
    {
        playerCamera = GetComponentInParent<Camera>();
        if (playerCamera == null)
            playerCamera = Camera.main;

        playerTransform = transform.root;
        handTransform = transform;
        handRestLocalPos = handTransform.localPosition;

        // Determine if this is the left or right hand
        isLeftHand = gameObject.name.ToLower().Contains("left");
        handBaseScale = handTransform.localScale;
    }

    void Update()
    {
        if (!GameManager.Instance || !GameManager.Instance.isGameActive)
        {
            if (state != PickpocketState.Idle) ResetState();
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
    }

    /// <summary>
    /// Look for a pedestrian we're standing behind, within range.
    /// </summary>
    void ScanForTarget()
    {
        Pedestrian bestTarget = null;
        float bestDist = detectRange;

        foreach (var ped in FindObjectsByType<Pedestrian>(FindObjectsSortMode.None))
        {
            if (!ped.HasItemsLeft()) continue;

            float dist = Vector3.Distance(playerTransform.position, ped.transform.position);
            if (dist > detectRange || dist > bestDist) continue;

            // Check if player is behind the NPC
            Vector3 npcForward = ped.transform.forward;
            Vector3 toPlayer = (playerTransform.position - ped.transform.position).normalized;
            float angle = Vector3.Angle(npcForward, toPlayer);

            // angle > 90 means player is behind NPC; we use behindAngle/2 from the back direction
            if (angle > (180f - behindAngle * 0.5f))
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

            // Slow-mo + show items
            Time.timeScale = peekSlowMo;
            weOwnSlowMo = true;

            PocketPeekUI.Instance?.ShowPeek(currentTarget);
            PocketPeekUI.Instance?.ShowPrompt("APPROACH  [G] Attempt Pickpocket    [Walk Away] Skip");
        }
    }

    void HandlePrompted()
    {
        if (currentTarget == null || !currentTarget.HasItemsLeft())
        {
            ResetState();
            return;
        }

        // Check if player moved away
        float dist = Vector3.Distance(playerTransform.position, currentTarget.transform.position);
        if (dist > detectRange * 1.3f)
        {
            ResetState();
            return;
        }

        // Check if player is no longer behind NPC
        Vector3 npcForward = currentTarget.transform.forward;
        Vector3 toPlayer = (playerTransform.position - currentTarget.transform.position).normalized;
        float angle = Vector3.Angle(npcForward, toPlayer);
        if (angle < (180f - behindAngle * 0.5f))
        {
            ResetState();
            return;
        }

        // Wait for G key to commit
        if (Input.GetKeyDown(KeyCode.G))
        {
            state = PickpocketState.Reaching;
            stateTimer = 0f;

            // End slow-mo for reaching phase
            RestoreTime();

            // Calculate pocket world position (behind NPC's hip)
            handPocketWorldPos = currentTarget.transform.position
                + currentTarget.transform.right * (isLeftHand ? 0.3f : -0.3f)
                + Vector3.up * 0.9f
                - currentTarget.transform.forward * 0.15f;

            PocketPeekUI.Instance?.HidePeek();
            PickpocketTimingUI.Instance?.ShowReaching();
        }
    }

    void HandleReaching()
    {
        if (currentTarget == null)
        {
            FailGrab("Target lost");
            return;
        }

        stateTimer += Time.deltaTime;
        float t = Mathf.Clamp01(stateTimer / reachDuration);

        // Pseudo-haptic: C/D ratio makes virtual hand lag behind input
        float hapticT = PseudoHaptics.Instance != null
            ? PseudoHaptics.Instance.ApplyReachCDRatio(t)
            : t;

        // Recalculate pocket position (NPC might be moving)
        handPocketWorldPos = currentTarget.transform.position
            + currentTarget.transform.right * (isLeftHand ? 0.3f : -0.3f)
            + Vector3.up * 0.9f
            - currentTarget.transform.forward * 0.15f;

        // Smoothly move hand toward pocket (with C/D resistance)
        Vector3 restWorld = handTransform.parent.TransformPoint(handRestLocalPos);
        Vector3 handPos = Vector3.Lerp(restWorld, handPocketWorldPos, EaseInOut(hapticT));

        // Pseudo-haptic: anxiety tremor
        if (PseudoHaptics.Instance != null)
            handPos += PseudoHaptics.Instance.GetTremorOffset();

        handTransform.position = handPos;

        // UI shows raw progress (so player sees the "gap" between input and hand)
        PickpocketTimingUI.Instance?.UpdateReachProgress(t);

        if (t >= 1f)
        {
            state = PickpocketState.InPocket;
            stateTimer = 0f;
            PickpocketTimingUI.Instance?.ShowInPocket();
            PocketPeekUI.Instance?.ShowPrompt("[G] GRAB ITEM");
        }

        // Player can abort by pressing Escape or walking away
        float dist = Vector3.Distance(playerTransform.position, currentTarget.transform.position);
        if (dist > detectRange * 1.5f || Input.GetKeyDown(KeyCode.Escape))
        {
            Debug.Log("Aborted reach.");
            ResetState();
        }
    }

    void HandleInPocket()
    {
        if (currentTarget == null)
        {
            FailGrab("Target lost");
            return;
        }

        stateTimer += Time.deltaTime;

        // Keep hand at pocket position (NPC might be moving)
        handPocketWorldPos = currentTarget.transform.position
            + currentTarget.transform.right * (isLeftHand ? 0.3f : -0.3f)
            + Vector3.up * 0.9f
            - currentTarget.transform.forward * 0.15f;

        Vector3 inPocketPos = handPocketWorldPos;
        // Pseudo-haptic: anxiety tremor while hand is in pocket
        if (PseudoHaptics.Instance != null)
            inPocketPos += PseudoHaptics.Instance.GetTremorOffset();
        handTransform.position = inPocketPos;

        // Pseudo-haptic: shrink hand scale to simulate compression
        if (PseudoHaptics.Instance != null)
        {
            float scale = PseudoHaptics.Instance.GetHandScale(state, 0f);
            handTransform.localScale = handBaseScale * scale;
        }

        // Lingering too long in pocket = NPC notices
        if (stateTimer > 2f)
        {
            float amount = lingerDetectionRate * Time.deltaTime;
            currentTarget.awareness = Mathf.Min(100f, currentTarget.awareness + amount);
            DetectionManager.Instance?.AddDetection(amount * 0.5f);

            if (currentTarget.awareness >= 100f)
            {
                FailGrab("They noticed your hand!");
                return;
            }
        }

        // Press G to grab
        if (Input.GetKeyDown(KeyCode.G))
        {
            var item = currentTarget.StealNextItem();
            if (item != null)
            {
                GameManager.Instance.AddScore(item.value);
                StealNotification.Instance?.ShowSteal(item);
                // Store weight for pseudo-haptic withdrawal resistance
                lastStolenItemWeight = item.weight;
            }

            state = PickpocketState.Withdrawing;
            stateTimer = 0f;
            withdrawTimer = 0f;

            PickpocketTimingUI.Instance?.ShowWithdrawing();
            PocketPeekUI.Instance?.ShowPrompt("PULL AWAY SLOWLY... Don't rush!");
        }
    }

    void HandleWithdrawing()
    {
        withdrawTimer += Time.deltaTime;

        // Lerp hand back to rest position based on time
        float withdrawProgress = Mathf.Clamp01(withdrawTimer / safeWithdrawTime);

        // Pseudo-haptic: withdrawal resistance based on item weight
        float hapticProgress = withdrawProgress;
        if (PseudoHaptics.Instance != null)
            hapticProgress = PseudoHaptics.Instance.ApplyWithdrawResistance(withdrawProgress, lastStolenItemWeight);

        Vector3 restWorld = handTransform.parent.TransformPoint(handRestLocalPos);
        Vector3 handPos = Vector3.Lerp(handPocketWorldPos, restWorld, EaseInOut(hapticProgress));

        // Pseudo-haptic: weight dip (heavy items pull hand down)
        if (PseudoHaptics.Instance != null)
        {
            handPos.y += PseudoHaptics.Instance.GetWeightDip(lastStolenItemWeight, hapticProgress);
            // Anxiety tremor
            handPos += PseudoHaptics.Instance.GetTremorOffset();
            // Hand scale lerps back to normal
            float scale = PseudoHaptics.Instance.GetHandScale(state, hapticProgress);
            handTransform.localScale = handBaseScale * scale;
        }

        handTransform.position = handPos;

        // UI shows raw progress (player sees gap between intent and hand position)
        PickpocketTimingUI.Instance?.UpdateWithdrawProgress(withdrawProgress);

        // Check for fast movement (player moving body quickly during withdrawal)
        float playerSpeed = 0f;
        var cc = playerTransform.GetComponent<CharacterController>();
        if (cc != null) playerSpeed = cc.velocity.magnitude;

        if (playerSpeed > 4f && withdrawTimer < safeWithdrawTime * 0.7f)
        {
            // Yanked hand out too fast — caught!
            currentTarget?.OnFumble();
            DetectionManager.Instance?.AddDetection(fumbleDetection);
            Debug.Log("Pulled out too fast — caught!");
            EnterCooldown(1f);
            return;
        }

        // If player presses Shift (sprint) during withdrawal = sloppy
        if (Input.GetKey(KeyCode.LeftShift) && withdrawTimer < safeWithdrawTime * 0.5f)
        {
            DetectionManager.Instance?.AddDetection(sloppyDetection);
            Debug.Log("Sloppy withdrawal — suspicion raised.");
            EnterCooldown(0.8f);
            return;
        }

        // Taking too long = pedestrian notices
        if (withdrawTimer > maxWithdrawTime)
        {
            currentTarget?.OnFumble();
            DetectionManager.Instance?.AddDetection(fumbleDetection * 0.7f);
            Debug.Log("Took too long withdrawing — noticed!");
            EnterCooldown(1f);
            return;
        }

        // Complete withdrawal
        if (withdrawProgress >= 1f)
        {
            Debug.Log("Clean steal! Smooth withdrawal.");
            EnterCooldown(0.5f);
        }
    }

    void FailGrab(string reason)
    {
        Debug.Log($"Pickpocket failed: {reason}");
        currentTarget?.OnFumble();
        DetectionManager.Instance?.AddDetection(fumbleDetection);
        EnterCooldown(1.5f);
    }

    void EnterCooldown(float duration)
    {
        state = PickpocketState.Cooldown;
        stateTimer = duration;

        // Return hand to rest
        handTransform.localPosition = handRestLocalPos;
        handTransform.localScale = handBaseScale;

        RestoreTime();
        PocketPeekUI.Instance?.HidePeek();
        PickpocketTimingUI.Instance?.HideTiming();
    }

    void ResetState()
    {
        state = PickpocketState.Idle;
        stateTimer = 0f;
        withdrawTimer = 0f;
        currentTarget = null;

        // Return hand to rest position
        if (handTransform != null)
        {
            handTransform.localPosition = handRestLocalPos;
            handTransform.localScale = handBaseScale;
        }

        RestoreTime();
        PocketPeekUI.Instance?.HidePeek();
        PickpocketTimingUI.Instance?.HideTiming();
    }

    void RestoreTime()
    {
        if (weOwnSlowMo)
        {
            Time.timeScale = 1f;
            weOwnSlowMo = false;
        }
    }

    void OnDisable()
    {
        RestoreTime();
    }

    static float EaseInOut(float t)
    {
        return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;
    }
}

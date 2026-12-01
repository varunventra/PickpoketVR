using UnityEngine;
using System;
using System.IO;
using System.Text;

/// <summary>
/// Singleton that writes timestamped JSON-line events to Logs/session_[timestamp].jsonl.
/// Lightweight — buffers writes and flushes periodically to avoid framerate impact.
/// Every NPC reference is written as "npc":"Name","npc_id":"NPC_07" (cops: COP_0..; same for victim/cop/reporter keys).
/// Events:
///   session_start, npc_roster (one per NPC: id, persona, vulnerability, items), game_over
///   position (every 0.5 s: pos, speed, gaze direction, gaze_target = NPC id under the crosshair)
///   gaze (each look at an NPC ≥ 0.2 s: dwell, distance, is_cop)
///   eavesdrop_start (a line the player actually HEARD: within 4.5 m and the bubble on screen), dialogue
///   peek_start, target_skipped (pocket offered ≥ 0.5 s but player left: reason, already_robbed),
///   pickpocket_state, grab_timing (peek→grab, item_weight), withdraw_complete (duration, avg/peak hand speed),
///   speed_violation (too_fast / too_slow), haptic_snapshot, pickpocket_abort,
///   steal_attempt, steal_success, steal_fail
///   detection_change, detection_source, npc_reaction (incl. suspicion_warning), alert_spread,
///   cop_alert (reason theft / suspicious_person), cop_state (from, to, suspicion, reason)
/// </summary>
public class EventLogger : MonoBehaviour
{
    public static EventLogger Instance { get; private set; }

    [Header("Sampling")]
    public float positionSampleInterval = 0.5f;

    // Internal
    StreamWriter writer;
    StringBuilder buffer;
    float positionTimer;
    float flushTimer;
    string sessionId;
    string logPath;
    Transform playerTransform;
    Camera playerCamera;
    float sessionStartTime;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        sessionId = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        sessionStartTime = Time.time;

        string logsDir = Path.Combine(Application.persistentDataPath, "Logs");
        Directory.CreateDirectory(logsDir);
        logPath = Path.Combine(logsDir, $"session_{sessionId}.jsonl");

        buffer = new StringBuilder();
        writer = new StreamWriter(logPath, false, Encoding.UTF8);
        writer.AutoFlush = false;

        // Defer player lookup to first Update — XROrigin may not exist yet during staggered init

        playerCamera = Camera.main;

        LogEvent("session_start", $"\"time\":\"{DateTime.Now:O}\"");
        Debug.Log($"[EventLogger] Logging to {logPath}");
    }

    void Update()
    {
        if (playerTransform == null)
        {
            var xrOrigin = FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
            if (xrOrigin != null) playerTransform = xrOrigin.transform;
            return;
        }

        positionTimer += Time.deltaTime;
        if (positionTimer >= positionSampleInterval)
        {
            positionTimer = 0f;
            SamplePosition();
        }

        gazeTimer += Time.unscaledDeltaTime;
        if (gazeTimer >= gazeSampleInterval)
        {
            gazeTimer = 0f;
            UpdateGazeTarget();
        }

        // Flush buffer every 2 seconds
        flushTimer += Time.deltaTime;
        if (flushTimer >= 2f)
        {
            flushTimer = 0f;
            Flush();
        }
    }

    void SamplePosition()
    {
        var pos = playerTransform.position;
        string gazeDir = "null";
        if (playerCamera != null)
        {
            var fwd = playerCamera.transform.forward;
            gazeDir = $"[{fwd.x:F2},{fwd.y:F2},{fwd.z:F2}]";
        }
        var cc = playerTransform.GetComponent<CharacterController>();
        float speed = cc != null ? new Vector3(cc.velocity.x, 0f, cc.velocity.z).magnitude : 0f;
        string gazeNpc = gazeTarget != null ? $"\"{Esc(IdOf(gazeTarget))}\"" : "null";

        LogEvent("position", $"\"pos\":[{pos.x:F2},{pos.y:F2},{pos.z:F2}],\"speed\":{speed:F2}," +
            $"\"gaze\":{gazeDir},\"gaze_target\":{gazeNpc},\"gaze_region\":\"{gazeRegion}\"");
    }

    // ── Gaze target (what the player is actually looking at) ────

    [Header("Gaze")]
    public float gazeSampleInterval = 0.1f;
    public float gazeMaxDistance = 15f;
    public float gazeRadius = 0.25f;     // forgiving cone so a glance at someone's shoulder counts
    public float gazeMinDwell = 0.2f;    // shorter glances aren't logged as gaze events
    float gazeTimer;
    Pedestrian gazeTarget;
    float gazeStart;
    // Seconds of the current gaze spent on each body region (doc: "look at the NPC's face or just their pocket?")
    float gazeFace, gazeTorso, gazePocket, gazeLegs;
    string gazeRegion = "none";

    /// <summary>
    /// Which body part the player is aiming at: height of the gaze ray where it passes the NPC's
    /// vertical axis (the sphere-cast contact point sits too high), as a fraction of body height.
    /// Bands for a 1.8 m body: face ≥ 1.5 m, torso 1.08–1.5, pocket/hips 0.6–1.08, legs below.
    /// </summary>
    static string RegionOf(RaycastHit hit, Ray ray)
    {
        Bounds b = hit.collider.bounds;
        Vector3 toCenter = b.center - ray.origin;
        float along = Vector3.Dot(new Vector3(toCenter.x, 0f, toCenter.z),
                                  new Vector3(ray.direction.x, 0f, ray.direction.z).normalized);
        Vector3 flatDir = new Vector3(ray.direction.x, 0f, ray.direction.z);
        float t = flatDir.sqrMagnitude > 1e-4f ? along / flatDir.magnitude : 0f;
        float y = ray.origin.y + ray.direction.y * t;
        float f = b.size.y > 0.01f ? (y - b.min.y) / b.size.y : 0.5f;
        return f > 0.83f ? "face" : f > 0.60f ? "torso" : f > 0.33f ? "pocket" : "legs";
    }

    /// <summary>NPC currently under the player's gaze (null if none).</summary>
    public Pedestrian CurrentGazeTarget => gazeTarget;

    void UpdateGazeTarget()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        if (playerCamera == null) return;

        Pedestrian hitPed = null;
        string region = "none";
        var ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        if (Physics.SphereCast(ray, gazeRadius, out RaycastHit hit, gazeMaxDistance, ~0, QueryTriggerInteraction.Ignore))
        {
            if (!hit.transform.IsChildOf(playerTransform))
                hitPed = hit.collider.GetComponentInParent<Pedestrian>();
            if (hitPed != null) region = RegionOf(hit, ray);
        }
        gazeRegion = region;

        if (hitPed == gazeTarget)
        {
            if (hitPed != null)
            {
                switch (region)
                {
                    case "face": gazeFace += gazeSampleInterval; break;
                    case "torso": gazeTorso += gazeSampleInterval; break;
                    case "pocket": gazePocket += gazeSampleInterval; break;
                    default: gazeLegs += gazeSampleInterval; break;
                }
            }
            return;
        }

        // Gaze moved off the previous NPC: log how long it rested there
        if (gazeTarget != null)
        {
            float dwell = Time.unscaledTime - gazeStart;
            if (dwell >= gazeMinDwell)
            {
                float dist = Vector3.Distance(playerTransform.position, gazeTarget.transform.position);
                LogEvent("gaze", $"{NpcOf(gazeTarget)},\"dwell\":{dwell:F3},\"distance\":{dist:F1}," +
                    $"\"is_cop\":{(gazeTarget.isCop ? "true" : "false")},\"face_s\":{gazeFace:F1},\"torso_s\":{gazeTorso:F1}," +
                    $"\"pocket_s\":{gazePocket:F1},\"legs_s\":{gazeLegs:F1}," +
                    $"\"vulnerability\":{(gazeTarget.personality != null ? gazeTarget.personality.vulnerability : 0f):F2}");
            }
        }
        gazeTarget = hitPed;
        gazeStart = Time.unscaledTime;
        gazeFace = gazeTorso = gazePocket = gazeLegs = 0f;
    }

    // ── NPC identity ─────────────────────────────────────────────
    // Names are unique per session; the id is what analysis should join on.
    static readonly System.Collections.Generic.Dictionary<string, string> s_idByName =
        new System.Collections.Generic.Dictionary<string, string>();

    /// <summary>Called by every Pedestrian/cop on Start.</summary>
    public static void RegisterNPC(NPCPersonality p)
    {
        if (p == null || string.IsNullOrEmpty(p.displayName)) return;
        s_idByName[p.displayName] = string.IsNullOrEmpty(p.npcId) ? p.displayName : p.npcId;
    }

    static string IdFor(string name) =>
        name != null && s_idByName.TryGetValue(name, out var id) ? id : "unknown";

    static string IdOf(Pedestrian ped) => ped?.personality?.npcId ?? ped?.name ?? "unknown";

    /// <summary>"npc":"Rosa","npc_id":"NPC_23" (key prefix configurable: victim, cop…)</summary>
    static string Npc(string name, string key = "npc") =>
        $"\"{key}\":\"{Esc(name)}\",\"{key}_id\":\"{Esc(IdFor(name))}\"";

    static string NpcOf(Pedestrian ped) => Npc(ped?.personality?.displayName ?? ped?.name);

    /// <summary>One line per NPC at spawn: id, name, persona, vulnerability, carried items.</summary>
    public void LogRoster(Pedestrian[] peds)
    {
        if (peds == null) return;
        foreach (var p in peds)
        {
            if (p == null || p.personality == null) continue;
            var items = new StringBuilder();
            foreach (var it in p.carriedItems)
            {
                if (items.Length > 0) items.Append(',');
                items.Append($"\"{Esc(it.itemName)}\"");
            }
            LogEvent("npc_roster", $"{Npc(p.personality.displayName)},\"persona\":\"{Esc(p.personality.occupation)}\"," +
                $"\"temperament\":\"{Esc(p.personality.temperament)}\",\"vulnerability\":{p.personality.vulnerability:F2}," +
                $"\"is_cop\":{(p.isCop ? "true" : "false")},\"items\":[{items}]");
        }
    }

    public void LogCopState(string copName, string fromState, string toState, float suspicion, string reason)
    {
        LogEvent("cop_state", $"{Npc(copName, "cop")},\"from\":\"{Esc(fromState)}\",\"to\":\"{Esc(toState)}\"," +
            $"\"suspicion\":{suspicion:F1},\"reason\":\"{Esc(reason)}\"");
    }

    public void LogStealAttempt(string npcName, float vulnerability)
    {
        LogEvent("steal_attempt", $"{Npc(npcName)},\"vulnerability\":{vulnerability:F2}");
    }

    public void LogStealSuccess(string npcName, string itemName, int value, float weight, float vulnerability)
    {
        LogEvent("steal_success", $"{Npc(npcName)},\"item\":\"{Esc(itemName)}\",\"value\":{value},\"weight\":{weight:F2},\"vulnerability\":{vulnerability:F2}");
    }

    public void LogStealFail(string npcName, string reason)
    {
        LogEvent("steal_fail", $"{Npc(npcName)},\"reason\":\"{Esc(reason)}\"");
    }

    /// <summary>The player actually heard (was close to + looking at) this NPC's line. "dialogue" events = spoken; this = heard.</summary>
    public void LogEavesdrop(string npcName, string line, bool started)
    {
        string type = started ? "eavesdrop_start" : "eavesdrop_stop";
        LogEvent(type, $"{Npc(npcName)},\"line\":\"{Esc(line ?? "")}\"");
    }

    public void LogPeekStart(string npcName, int itemCount, float vulnerability)
    {
        LogEvent("peek_start", $"{Npc(npcName)},\"items\":{itemCount},\"vulnerability\":{vulnerability:F2}");
    }

    public void LogGrabTiming(string npcName, float peekToGrabSeconds, float itemWeight)
    {
        LogEvent("grab_timing", $"{Npc(npcName)},\"peek_to_grab\":{peekToGrabSeconds:F2},\"item_weight\":{itemWeight:F2}");
    }

    /// <summary>Withdrawal finished: how fast the player actually pulled out (progress units/sec).</summary>
    /// <param name="speedStdDev">hand steadiness: std-dev of hand speed (same units as avg/peak)</param>
    /// <param name="grip">VR grip trigger 0–1 at completion, −1 if not available (desktop)</param>
    public void LogWithdrawComplete(string npcName, float durationSeconds, float avgSpeed, float peakSpeed,
        float itemWeight, float vulnerability, string input, float speedStdDev = -1f, float grip = -1f)
    {
        LogEvent("withdraw_complete", $"{Npc(npcName)},\"duration\":{durationSeconds:F3},\"avg_speed\":{avgSpeed:F3}," +
            $"\"peak_speed\":{peakSpeed:F3},\"speed_sd\":{speedStdDev:F3},\"grip\":{grip:F2}," +
            $"\"item_weight\":{itemWeight:F2},\"vulnerability\":{vulnerability:F2},\"input\":\"{Esc(input)}\"");
    }

    /// <summary>The pocket UI was offered but the player walked off / turned away without reaching in.</summary>
    public void LogTargetSkipped(string npcName, string reason, float promptedSeconds, int itemCount, float vulnerability,
        bool alreadyRobbed = false)
    {
        LogEvent("target_skipped", $"{Npc(npcName)},\"reason\":\"{Esc(reason)}\",\"prompted_for\":{promptedSeconds:F2}," +
            $"\"items\":{itemCount},\"vulnerability\":{vulnerability:F2},\"already_robbed\":{(alreadyRobbed ? "true" : "false")}");
    }

    public void LogDetectionChange(float level, string state)
    {
        LogEvent("detection_change", $"\"level\":{level:F1},\"state\":\"{state}\"");
    }

    public void LogDetectionSource(float level, string source, float amount)
    {
        LogEvent("detection_source", $"\"level\":{level:F1},\"source\":\"{Esc(source)}\",\"amount\":{amount:F2}");
    }

    // ── Haptic layer ────────────────────────────────────────────

    public void LogHapticSnapshot(float cdRatio, float tremorAmplitude, float weightDip,
        float handScale, float vulnerability)
    {
        LogEvent("haptic_snapshot", $"\"cd_ratio\":{cdRatio:F3},\"tremor\":{tremorAmplitude:F4}," +
            $"\"weight_dip\":{weightDip:F4},\"hand_scale\":{handScale:F3},\"vulnerability\":{vulnerability:F2}");
    }

    // ── Pickpocket state machine ────────────────────────────────

    public void LogPickpocketState(string fromState, string toState, string npcName,
        float reachProgress, float elapsed)
    {
        LogEvent("pickpocket_state", $"\"from\":\"{Esc(fromState)}\",\"to\":\"{Esc(toState)}\"," +
            $"{Npc(npcName)},\"progress\":{reachProgress:F3},\"elapsed\":{elapsed:F2}");
    }

    public void LogSpeedViolation(string npcName, string type, float handSpeed, float threshold)
    {
        LogEvent("speed_violation", $"{Npc(npcName)},\"type\":\"{type}\"," +
            $"\"speed\":{handSpeed:F3},\"threshold\":{threshold:F3}");
    }

    public void LogPickpocketAbort(string npcName, string reason, float reachProgress)
    {
        LogEvent("pickpocket_abort", $"{Npc(npcName)},\"reason\":\"{Esc(reason)}\"," +
            $"\"progress\":{reachProgress:F3}");
    }

    // ── NPC reaction layer ──────────────────────────────────────

    public void LogNPCReaction(string npcName, string reactionType, bool immediate)
    {
        LogEvent("npc_reaction", $"{Npc(npcName)},\"type\":\"{Esc(reactionType)}\"," +
            $"\"immediate\":{(immediate ? "true" : "false")}");
    }

    public void LogAlertSpread(string victimName, string bystanderName, float distance)
    {
        LogEvent("alert_spread", $"{Npc(victimName, "victim")},{Npc(bystanderName, "bystander")}," +
            $"\"distance\":{distance:F1}");
    }

    /// <param name="reason">"theft" (victimName = the robbed NPC) or "suspicious_person" (victimName = the NPC who reported)</param>
    public void LogCopAlert(string copName, string victimName, float distance, bool hasLurkerMemory, string reason = "theft")
    {
        string who = reason == "theft" ? "victim" : "reporter";
        LogEvent("cop_alert", $"{Npc(copName, "cop")},{Npc(victimName, who)},\"reason\":\"{Esc(reason)}\"," +
            $"\"distance\":{distance:F1},\"lurker_memory\":{(hasLurkerMemory ? "true" : "false")}");
    }

    // ── Dialogue layer metadata ─────────────────────────────────

    public void LogDialogue(string npcName, string line, string situation, string temperament,
        float vulnerability, bool isConversation)
    {
        LogEvent("dialogue", $"{Npc(npcName)},\"line\":\"{Esc(line ?? "")}\"," +
            $"\"situation\":\"{Esc(situation)}\",\"temperament\":\"{Esc(temperament)}\"," +
            $"\"vulnerability\":{vulnerability:F2},\"conversation\":{(isConversation ? "true" : "false")}");
    }

    public void LogGameOver(int finalScore)
    {
        LogEvent("game_over", $"\"score\":{finalScore},\"duration\":{Time.time - sessionStartTime:F1}");
    }

    void LogEvent(string type, string data)
    {
        float t = Time.time - sessionStartTime;
        buffer.AppendLine($"{{\"t\":{t:F3},\"event\":\"{type}\",{data}}}"); // ms resolution (decision timing)
    }

    void Flush()
    {
        if (writer == null || buffer.Length == 0) return;
        writer.Write(buffer.ToString());
        writer.Flush();
        buffer.Clear();
    }

    void OnDestroy()
    {
        Flush();
        writer?.Close();
    }

    void OnApplicationQuit()
    {
        // Only log game_over here if game is still active (wasn't already triggered)
        if (GameManager.Instance != null && GameManager.Instance.isGameActive)
            LogGameOver(GameManager.Instance.totalScore);
        Flush();
        writer?.Close();
        writer = null;
    }

    /// <summary>Path to the current session's log file.</summary>
    public string LogFilePath => logPath;

    /// <summary>Session ID (timestamp-based).</summary>
    public string SessionId => sessionId;

    /// <summary>Session elapsed time in seconds.</summary>
    public float SessionDuration => Time.time - sessionStartTime;

    static string Esc(string s) => s?.Replace("\\", "\\\\").Replace("\"", "\\\"") ?? "";
}

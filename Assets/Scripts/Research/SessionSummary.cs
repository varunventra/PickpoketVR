using UnityEngine;
using System.IO;

/// <summary>
/// Writes an aggregated session summary JSON file at end of session (game over or quit).
/// Companion to EventLogger — provides at-a-glance stats without parsing the event log.
/// </summary>
public class SessionSummary : MonoBehaviour
{
    public static SessionSummary Instance { get; private set; }

    // Tracked stats
    int totalSteals;
    int totalAttempts;
    int totalValue;
    float totalVulnerability;
    int eavesdropCount;
    int eavesdropBeforeStealCount;
    int detectionEvents;
    int failedAttempts;
    float vulnerabilityWeightedValue;   // Σ value × vulnerability of the victim
    int vulnerableSteals;               // steals from targets with vulnerability ≥ 0.6
    float eavesdropSeconds;             // time the player was actually hearing an NPC line
    float stealingSeconds;              // time a hand was in someone's pocket (reach → withdraw)
    bool caught;
    bool hearingThisFrame;
    bool written;

    /// <summary>NPCDialogue calls this every frame the player can hear a line (counted once per frame).</summary>
    public void MarkHearingThisFrame() => hearingThisFrame = true;

    public void RecordFailedAttempt() => failedAttempts++;

    void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.isGameActive) { hearingThisFrame = false; return; }
        if (hearingThisFrame) eavesdropSeconds += Time.deltaTime;
        hearingThisFrame = false;
        if (PickpocketHand.IsAnyHandActive) stealingSeconds += Time.deltaTime;
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.onGameOver.AddListener(OnGameOver);
    }

    public void RecordAttempt()
    {
        totalAttempts++;
    }

    /// <param name="heardTargetFirst">player overheard THIS victim before the steal (not just anyone)</param>
    public void RecordSteal(float vulnerability, int value, bool heardTargetFirst)
    {
        totalSteals++;
        totalValue += value;
        totalVulnerability += vulnerability;
        vulnerabilityWeightedValue += value * vulnerability;
        if (vulnerability >= 0.6f) vulnerableSteals++;
        if (heardTargetFirst)
            eavesdropBeforeStealCount++;
    }

    public void RecordEavesdrop()
    {
        eavesdropCount++;
    }

    public void RecordDetectionEvent()
    {
        detectionEvents++;
    }

    void OnGameOver()
    {
        caught = true;
        WriteSummary();
    }

    void OnApplicationQuit()
    {
        WriteSummary();
    }

    void WriteSummary()
    {
        if (written) return;
        written = true;

        if (EventLogger.Instance == null) return;

        string logsDir = Path.Combine(Application.persistentDataPath, "Logs");
        Directory.CreateDirectory(logsDir);
        string path = Path.Combine(logsDir, $"summary_{EventLogger.Instance.SessionId}.json");

        float avgVuln = totalSteals > 0 ? totalVulnerability / totalSteals : 0f;
        float duration = EventLogger.Instance.SessionDuration;

        string json = "{\n" +
            $"  \"sessionId\": \"{EventLogger.Instance.SessionId}\",\n" +
            $"  \"duration\": {duration:F1},\n" +
            $"  \"totalAttempts\": {totalAttempts},\n" +
            $"  \"totalSteals\": {totalSteals},\n" +
            $"  \"totalValue\": {totalValue},\n" +
            $"  \"avgVulnerabilityOfTargets\": {avgVuln:F3},\n" +
            $"  \"eavesdropCount\": {eavesdropCount},\n" +
            $"  \"eavesdropBeforeStealRate\": {(totalSteals > 0 ? (float)eavesdropBeforeStealCount / totalSteals : 0f):F3},\n" +
            $"  \"detectionEvents\": {detectionEvents},\n" +
            $"  \"failedAttempts\": {failedAttempts},\n" +
            $"  \"caught\": {(caught ? "true" : "false")},\n" +
            $"  \"vulnerabilityWeightedValue\": {vulnerabilityWeightedValue:F1},\n" +
            $"  \"vulnerableTargetSteals\": {vulnerableSteals},\n" +
            $"  \"eavesdropSeconds\": {eavesdropSeconds:F1},\n" +
            $"  \"stealingSeconds\": {stealingSeconds:F1},\n" +
            $"  \"finalScore\": {(GameManager.Instance != null ? GameManager.Instance.totalScore : 0)}\n" +
            "}";

        File.WriteAllText(path, json);
        Debug.Log($"[SessionSummary] Written to {path}");
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.onGameOver.RemoveListener(OnGameOver);
    }
}

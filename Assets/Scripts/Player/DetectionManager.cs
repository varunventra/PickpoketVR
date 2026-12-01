using UnityEngine;
using UnityEngine.Events;

public class DetectionManager : MonoBehaviour
{
    public static DetectionManager Instance { get; private set; }

    [Header("Detection Settings")]
    [Range(0f, 100f)] public float detectionLevel;
    public float decayRate = 5f; // per second when not being detected
    public float gameOverThreshold = 100f;

    [Header("Thresholds")]
    public float yellowThreshold = 40f;
    public float redThreshold = 75f;

    [Header("Events")]
    public UnityEvent<float> onDetectionChanged; // 0-100
    public UnityEvent<DetectionState> onStateChanged;

    public DetectionState currentState { get; private set; }

    public enum DetectionState { Safe, Suspicious, Danger, Caught }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Update()
    {
        if (!GameManager.Instance || !GameManager.Instance.isGameActive) return;

        // Decay detection over time
        if (detectionLevel > 0)
        {
            detectionLevel -= decayRate * Time.deltaTime;
            detectionLevel = Mathf.Max(0f, detectionLevel);
            onDetectionChanged?.Invoke(detectionLevel);
        }

        UpdateState();
    }

    public void AddDetection(float amount)
    {
        if (!GameManager.Instance || !GameManager.Instance.isGameActive) return;

        detectionLevel = Mathf.Min(gameOverThreshold, detectionLevel + amount);
        onDetectionChanged?.Invoke(detectionLevel);
        UpdateState();

        if (detectionLevel >= gameOverThreshold)
        {
            GameManager.Instance.TriggerGameOver();
        }
    }

    /// <summary>
    /// Instant game over — used when a cop spots the player.
    /// </summary>
    public void InstantCatch()
    {
        detectionLevel = gameOverThreshold;
        onDetectionChanged?.Invoke(detectionLevel);
        currentState = DetectionState.Caught;
        onStateChanged?.Invoke(currentState);
        GameManager.Instance.TriggerGameOver();
    }

    void UpdateState()
    {
        DetectionState newState;
        if (detectionLevel >= redThreshold)
            newState = DetectionState.Danger;
        else if (detectionLevel >= yellowThreshold)
            newState = DetectionState.Suspicious;
        else
            newState = DetectionState.Safe;

        if (newState != currentState)
        {
            currentState = newState;
            onStateChanged?.Invoke(currentState);
            EventLogger.Instance?.LogDetectionChange(detectionLevel, currentState.ToString());
            SessionSummary.Instance?.RecordDetectionEvent();
        }
    }
}

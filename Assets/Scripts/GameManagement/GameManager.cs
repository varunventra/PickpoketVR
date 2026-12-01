using UnityEngine;
using UnityEngine.Events;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Game State")]
    public bool isGameActive;
    public int totalScore;

    [Header("Events")]
    public UnityEvent<int> onScoreChanged;
    public UnityEvent onGameOver;
    public UnityEvent onGameStart;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        // Ensure singletons exist
        if (PseudoHaptics.Instance == null)
        {
            var go = new GameObject("PseudoHaptics");
            go.AddComponent<PseudoHaptics>();
        }
        if (MoralTracker.Instance == null)
        {
            var go = new GameObject("MoralTracker");
            go.AddComponent<MoralTracker>();
        }
        if (ReflectionUI.Instance == null)
        {
            var go = new GameObject("ReflectionUI");
            go.AddComponent<ReflectionUI>();
        }
        if (OllamaClient.Instance == null)
        {
            var go = new GameObject("OllamaClient");
            go.AddComponent<OllamaClient>();
        }
        if (VisualEffects.Instance == null)
        {
            var go = new GameObject("VisualEffects");
            go.AddComponent<VisualEffects>();
        }
        if (EventLogger.Instance == null)
        {
            var go = new GameObject("EventLogger");
            go.AddComponent<EventLogger>();
        }
        if (SessionSummary.Instance == null)
        {
            var go = new GameObject("SessionSummary");
            go.AddComponent<SessionSummary>();
        }

        StartGame();
    }

    public void StartGame()
    {
        isGameActive = true;
        totalScore = 0;
        onScoreChanged?.Invoke(totalScore);
        onGameStart?.Invoke();
    }

    public void AddScore(int points)
    {
        if (!isGameActive) return;
        totalScore += points;
        onScoreChanged?.Invoke(totalScore);
    }

    public void TriggerGameOver()
    {
        if (!isGameActive) return;
        isGameActive = false;
        EventLogger.Instance?.LogGameOver(totalScore);
        onGameOver?.Invoke();
        Debug.Log($"GAME OVER! Final score: {totalScore}");
    }
}

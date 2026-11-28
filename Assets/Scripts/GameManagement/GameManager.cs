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
        onGameOver?.Invoke();
        Debug.Log($"GAME OVER! Final score: {totalScore}");
    }
}

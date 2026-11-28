using UnityEngine;
using UnityEngine.UI;

public class ScoreUI : MonoBehaviour
{
    Text scoreText;
    GameObject scorePanel;

    void Start()
    {
        BuildUI();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.onScoreChanged.AddListener(UpdateScore);
            UpdateScore(0);
        }
    }

    void BuildUI()
    {
        Canvas canvas = null;
        var uiRoot = GameObject.Find("--- UI ---");
        if (uiRoot != null) canvas = uiRoot.GetComponent<Canvas>();

        if (canvas == null)
        {
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.renderMode == RenderMode.ScreenSpaceOverlay) { canvas = c; break; }
        }
        if (canvas == null) return;

        // Create a fresh panel under the canvas (avoid conflicts with existing TMP components)
        scorePanel = new GameObject("ScorePanel");
        scorePanel.transform.SetParent(canvas.transform, false);
        var panelRT = scorePanel.AddComponent<RectTransform>();
        panelRT.anchorMin = new Vector2(0.75f, 0.92f);
        panelRT.anchorMax = new Vector2(0.98f, 0.98f);
        panelRT.offsetMin = Vector2.zero;
        panelRT.offsetMax = Vector2.zero;

        // Background
        var bg = scorePanel.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.05f, 0.08f, 0.7f);

        // Score text
        var textGO = new GameObject("ScoreLabel");
        textGO.transform.SetParent(scorePanel.transform, false);
        var textRT = textGO.AddComponent<RectTransform>();
        textRT.anchorMin = Vector2.zero;
        textRT.anchorMax = Vector2.one;
        textRT.offsetMin = new Vector2(10, 0);
        textRT.offsetMax = new Vector2(-10, 0);
        scoreText = textGO.AddComponent<Text>();
        scoreText.font = Font.CreateDynamicFontFromOSFont("Arial", 22);
        scoreText.fontSize = 22;
        scoreText.color = new Color(0.4f, 0.9f, 0.3f);
        scoreText.alignment = TextAnchor.MiddleRight;
        scoreText.fontStyle = FontStyle.Bold;
        scoreText.text = "$0";
    }

    void UpdateScore(int score)
    {
        if (scoreText != null)
            scoreText.text = $"${score}";
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.onScoreChanged.RemoveListener(UpdateScore);
        if (scorePanel != null)
            Destroy(scorePanel);
    }
}

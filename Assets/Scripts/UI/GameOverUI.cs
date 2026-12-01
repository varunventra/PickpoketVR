using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Game over screen — builds itself at runtime.
/// Shows "YOU'VE BEEN CAUGHT!", final score, and retry button.
/// </summary>
public class GameOverUI : MonoBehaviour
{
    GameObject panel;
    Text titleText;
    Text scoreText;
    Text retryText;
    CanvasGroup canvasGroup;
    bool isShowing;

    void Start()
    {
        BuildUI();

        if (GameManager.Instance != null)
            GameManager.Instance.onGameOver.AddListener(ShowGameOver);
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

        // Full-screen overlay panel
        panel = new GameObject("GameOverPanel");
        panel.transform.SetParent(canvas.transform, false);
        var rt = panel.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        canvasGroup = panel.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;

        // Dark background
        var bg = panel.AddComponent<Image>();
        bg.color = new Color(0.05f, 0f, 0f, 0.85f);

        // Red flash border
        var border = new GameObject("Border");
        border.transform.SetParent(panel.transform, false);
        var borderRT = border.AddComponent<RectTransform>();
        borderRT.anchorMin = Vector2.zero;
        borderRT.anchorMax = Vector2.one;
        borderRT.offsetMin = Vector2.zero;
        borderRT.offsetMax = Vector2.zero;
        var borderImg = border.AddComponent<Image>();
        borderImg.color = new Color(0.8f, 0.1f, 0.05f, 0.3f);
        borderImg.raycastTarget = false;

        // Title: "YOU'VE BEEN CAUGHT!"
        var titleGO = new GameObject("Title");
        titleGO.transform.SetParent(panel.transform, false);
        var titleRT = titleGO.AddComponent<RectTransform>();
        // Layout: everything sits in the upper half — ReflectionUI owns the lower half (y 0.03–0.50)
        titleRT.anchorMin = new Vector2(0.1f, 0.78f);
        titleRT.anchorMax = new Vector2(0.9f, 0.93f);
        titleRT.offsetMin = Vector2.zero;
        titleRT.offsetMax = Vector2.zero;
        titleText = titleGO.AddComponent<Text>();
        titleText.font = Font.CreateDynamicFontFromOSFont("Arial", 48);
        titleText.fontSize = 48;
        titleText.text = "YOU'VE BEEN CAUGHT!";
        titleText.color = new Color(1f, 0.2f, 0.1f);
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.fontStyle = FontStyle.Bold;

        // Score
        var scoreGO = new GameObject("Score");
        scoreGO.transform.SetParent(panel.transform, false);
        var scoreRT = scoreGO.AddComponent<RectTransform>();
        scoreRT.anchorMin = new Vector2(0.2f, 0.68f);
        scoreRT.anchorMax = new Vector2(0.8f, 0.78f);
        scoreRT.offsetMin = Vector2.zero;
        scoreRT.offsetMax = Vector2.zero;
        scoreText = scoreGO.AddComponent<Text>();
        scoreText.font = Font.CreateDynamicFontFromOSFont("Arial", 28);
        scoreText.fontSize = 28;
        scoreText.color = new Color(1f, 1f, 1f, 0.8f);
        scoreText.alignment = TextAnchor.MiddleCenter;

        // Retry prompt
        var retryGO = new GameObject("Retry");
        retryGO.transform.SetParent(panel.transform, false);
        var retryRT = retryGO.AddComponent<RectTransform>();
        retryRT.anchorMin = new Vector2(0.3f, 0.555f);
        retryRT.anchorMax = new Vector2(0.7f, 0.645f);
        retryRT.offsetMin = Vector2.zero;
        retryRT.offsetMax = Vector2.zero;

        // Retry button background
        var retryBg = retryGO.AddComponent<Image>();
        retryBg.color = new Color(0.15f, 0.15f, 0.2f, 0.9f);

        // Retry text (separate child — can't have Image + Text on same object)
        var retryLabelGO = new GameObject("RetryLabel");
        retryLabelGO.transform.SetParent(retryGO.transform, false);
        var retryLabelRT = retryLabelGO.AddComponent<RectTransform>();
        retryLabelRT.anchorMin = Vector2.zero;
        retryLabelRT.anchorMax = Vector2.one;
        retryLabelRT.offsetMin = Vector2.zero;
        retryLabelRT.offsetMax = Vector2.zero;
        retryText = retryLabelGO.AddComponent<Text>();
        retryText.font = Font.CreateDynamicFontFromOSFont("Arial", 24);
        retryText.fontSize = 24;
        retryText.text = "[R] TRY AGAIN";
        retryText.color = new Color(1f, 1f, 1f, 0.6f);
        retryText.alignment = TextAnchor.MiddleCenter;
    }

    void ShowGameOver()
    {
        isShowing = true;

        if (scoreText != null && GameManager.Instance != null)
            scoreText.text = $"Total Stolen: ${GameManager.Instance.totalScore}";

        // Unlock cursor for retry
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Slow-mo
        Time.timeScale = 0.2f;
    }

    void Update()
    {
        if (canvasGroup == null) return;

        if (isShowing)
        {
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 1f, 3f * Time.unscaledDeltaTime);
            canvasGroup.blocksRaycasts = true;

            // Press R to retry
            if (Input.GetKeyDown(KeyCode.R))
                OnRetry();
        }
    }

    void OnRetry()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
        if (GameManager.Instance != null)
            GameManager.Instance.onGameOver.RemoveListener(ShowGameOver);
    }
}

using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows step-by-step progress during pickpocketing:
/// Reaching → In Pocket → Withdrawing
/// </summary>
public class PickpocketTimingUI : MonoBehaviour
{
    public static PickpocketTimingUI Instance { get; private set; }

    GameObject panel;
    Image progressFill;
    Image progressBg;
    Text statusText;
    Text instructionText;
    CanvasGroup canvasGroup;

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
        BuildUI();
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

        panel = new GameObject("PickpocketPanel");
        panel.transform.SetParent(canvas.transform, false);
        var rt = panel.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.3f, 0.45f);
        rt.anchorMax = new Vector2(0.7f, 0.55f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        canvasGroup = panel.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;

        // Background bar
        var bgGo = new GameObject("BarBG");
        bgGo.transform.SetParent(panel.transform, false);
        var bgRT = bgGo.AddComponent<RectTransform>();
        bgRT.anchorMin = new Vector2(0.05f, 0.3f);
        bgRT.anchorMax = new Vector2(0.95f, 0.55f);
        bgRT.offsetMin = Vector2.zero;
        bgRT.offsetMax = Vector2.zero;
        progressBg = bgGo.AddComponent<Image>();
        progressBg.color = new Color(0.15f, 0.15f, 0.15f, 0.8f);

        // Fill bar
        var fillGo = new GameObject("BarFill");
        fillGo.transform.SetParent(bgGo.transform, false);
        var fillRT = fillGo.AddComponent<RectTransform>();
        fillRT.anchorMin = new Vector2(0.005f, 0.1f);
        fillRT.anchorMax = new Vector2(0.995f, 0.9f);
        fillRT.offsetMin = Vector2.zero;
        fillRT.offsetMax = Vector2.zero;
        progressFill = fillGo.AddComponent<Image>();
        progressFill.type = Image.Type.Filled;
        progressFill.fillMethod = Image.FillMethod.Horizontal;
        progressFill.fillAmount = 0f;
        progressFill.color = Color.white;

        // Status text (above bar)
        var statusGO = new GameObject("Status");
        statusGO.transform.SetParent(panel.transform, false);
        var statusRT = statusGO.AddComponent<RectTransform>();
        statusRT.anchorMin = new Vector2(0f, 0.6f);
        statusRT.anchorMax = new Vector2(1f, 1f);
        statusRT.offsetMin = Vector2.zero;
        statusRT.offsetMax = Vector2.zero;
        statusText = statusGO.AddComponent<Text>();
        statusText.font = Font.CreateDynamicFontFromOSFont("Arial", 18);
        statusText.fontSize = 18;
        statusText.alignment = TextAnchor.MiddleCenter;
        statusText.color = Color.white;
        statusText.fontStyle = FontStyle.Bold;

        // Instruction text (below bar)
        var instrGO = new GameObject("Instruction");
        instrGO.transform.SetParent(panel.transform, false);
        var instrRT = instrGO.AddComponent<RectTransform>();
        instrRT.anchorMin = new Vector2(0f, 0f);
        instrRT.anchorMax = new Vector2(1f, 0.3f);
        instrRT.offsetMin = Vector2.zero;
        instrRT.offsetMax = Vector2.zero;
        instructionText = instrGO.AddComponent<Text>();
        instructionText.font = Font.CreateDynamicFontFromOSFont("Arial", 14);
        instructionText.fontSize = 14;
        instructionText.alignment = TextAnchor.MiddleCenter;
        instructionText.color = new Color(1f, 1f, 1f, 0.5f);
    }

    public void ShowReaching()
    {
        if (canvasGroup != null) canvasGroup.alpha = 1f;
        if (statusText != null) statusText.text = "REACHING...";
        if (instructionText != null) instructionText.text = "Hand moving to pocket";
        if (progressFill != null) { progressFill.fillAmount = 0f; progressFill.color = new Color(0.4f, 0.7f, 1f); }
    }

    public void UpdateReachProgress(float progress)
    {
        if (progressFill != null)
        {
            progressFill.fillAmount = Mathf.Clamp01(progress);
            progressFill.color = Color.Lerp(new Color(0.4f, 0.7f, 1f), new Color(0.3f, 0.9f, 0.4f), progress);
        }
    }

    public void ShowInPocket()
    {
        if (statusText != null) statusText.text = "HAND IN POCKET";
        if (instructionText != null) instructionText.text = "[G] GRAB ITEM";
        if (progressFill != null) { progressFill.fillAmount = 1f; progressFill.color = new Color(0.3f, 0.9f, 0.4f); }
    }

    public void ShowWithdrawing()
    {
        if (statusText != null) statusText.text = "WITHDRAWING...";
        if (instructionText != null) instructionText.text = "Don't move too fast!";
        if (progressFill != null) { progressFill.fillAmount = 0f; progressFill.color = new Color(1f, 0.8f, 0.2f); }
    }

    public void UpdateWithdrawProgress(float progress)
    {
        if (progressFill != null)
        {
            progressFill.fillAmount = Mathf.Clamp01(progress);
            progressFill.color = Color.Lerp(new Color(1f, 0.8f, 0.2f), new Color(0.3f, 0.9f, 0.4f), progress);
        }
        if (statusText != null && progress >= 0.9f)
            statusText.text = "ALMOST THERE...";
    }

    public void HideTiming()
    {
        if (canvasGroup != null) canvasGroup.alpha = 0f;
    }

    // Legacy compatibility
    public void ShowGrabbing() => ShowReaching();
    public void ShowHolding() => ShowWithdrawing();
    public void UpdateGrabProgress(float p) => UpdateReachProgress(p);
    public void ShowTiming() => ShowReaching();
    public void UpdateTiming(float p, float s, float e) => UpdateReachProgress(p);
}

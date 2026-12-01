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

    // Desktop withdraw speed gauge:  [ too slow | SAFE | too fast ]  with a moving needle
    GameObject gaugeRoot;
    RectTransform slowZone, safeZone, fastZone, needle;
    Text gaugeLabel;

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
        // Top of the screen (under the detection bar): the world-space POCKET CONTENTS panel
        // sits mid-screen, and this used to print right over its title
        rt.anchorMin = new Vector2(0.3f, 0.70f);
        rt.anchorMax = new Vector2(0.7f, 0.90f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        canvasGroup = panel.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;

        // Background bar
        var bgGo = new GameObject("BarBG");
        bgGo.transform.SetParent(panel.transform, false);
        var bgRT = bgGo.AddComponent<RectTransform>();
        bgRT.anchorMin = new Vector2(0.05f, 0.56f);
        bgRT.anchorMax = new Vector2(0.95f, 0.70f);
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
        UISprites.EnsureFillable(progressFill); // sprite required or fillAmount is ignored
        progressFill.fillAmount = 0f;
        progressFill.color = Color.white;

        // Status text (above bar)
        var statusGO = new GameObject("Status");
        statusGO.transform.SetParent(panel.transform, false);
        var statusRT = statusGO.AddComponent<RectTransform>();
        statusRT.anchorMin = new Vector2(0f, 0.72f);
        statusRT.anchorMax = new Vector2(1f, 1f);
        statusRT.offsetMin = Vector2.zero;
        statusRT.offsetMax = Vector2.zero;
        statusText = statusGO.AddComponent<Text>();
        statusText.font = Font.CreateDynamicFontFromOSFont("Arial", 18);
        statusText.fontSize = 18;
        statusText.alignment = TextAnchor.MiddleCenter;
        statusText.color = Color.white;
        statusText.fontStyle = FontStyle.Bold;
        statusText.resizeTextForBestFit = true; statusText.resizeTextMinSize = 12; statusText.resizeTextMaxSize = 40; // scale with screen size

        // Instruction text (below bar)
        var instrGO = new GameObject("Instruction");
        instrGO.transform.SetParent(panel.transform, false);
        var instrRT = instrGO.AddComponent<RectTransform>();
        instrRT.anchorMin = new Vector2(0f, 0.38f);
        instrRT.anchorMax = new Vector2(1f, 0.55f);
        instrRT.offsetMin = Vector2.zero;
        instrRT.offsetMax = Vector2.zero;
        instructionText = instrGO.AddComponent<Text>();
        instructionText.font = Font.CreateDynamicFontFromOSFont("Arial", 14);
        instructionText.fontSize = 14;
        instructionText.alignment = TextAnchor.MiddleCenter;
        instructionText.color = new Color(1f, 1f, 1f, 0.9f);
        instructionText.resizeTextForBestFit = true; instructionText.resizeTextMinSize = 11; instructionText.resizeTextMaxSize = 30; // scale with screen size

        BuildSpeedGauge(panel.transform);
    }

    void BuildSpeedGauge(Transform parent)
    {
        gaugeRoot = new GameObject("SpeedGauge");
        gaugeRoot.transform.SetParent(parent, false);
        var rootRT = gaugeRoot.AddComponent<RectTransform>();
        rootRT.anchorMin = new Vector2(0.2f, 0f);
        rootRT.anchorMax = new Vector2(0.8f, 0.36f);
        rootRT.offsetMin = Vector2.zero;
        rootRT.offsetMax = Vector2.zero;

        var labelGO = new GameObject("GaugeLabel");
        labelGO.transform.SetParent(gaugeRoot.transform, false);
        var labelRT = labelGO.AddComponent<RectTransform>();
        labelRT.anchorMin = new Vector2(0f, 0.5f);
        labelRT.anchorMax = new Vector2(1f, 1f);
        labelRT.offsetMin = Vector2.zero;
        labelRT.offsetMax = Vector2.zero;
        gaugeLabel = labelGO.AddComponent<Text>();
        gaugeLabel.font = Font.CreateDynamicFontFromOSFont("Arial", 14);
        gaugeLabel.fontSize = 14;
        gaugeLabel.fontStyle = FontStyle.Bold;
        gaugeLabel.resizeTextForBestFit = true; gaugeLabel.resizeTextMinSize = 11; gaugeLabel.resizeTextMaxSize = 30; // scale with screen size
        gaugeLabel.alignment = TextAnchor.MiddleCenter;

        var barGO = new GameObject("GaugeBar");
        barGO.transform.SetParent(gaugeRoot.transform, false);
        var barRT = barGO.AddComponent<RectTransform>();
        barRT.anchorMin = new Vector2(0f, 0.08f);
        barRT.anchorMax = new Vector2(1f, 0.45f);
        barRT.offsetMin = Vector2.zero;
        barRT.offsetMax = Vector2.zero;

        slowZone = MakeZone(barGO.transform, "Slow", new Color(0.45f, 0.45f, 0.5f, 0.8f));
        safeZone = MakeZone(barGO.transform, "Safe", new Color(0.25f, 0.75f, 0.35f, 0.9f));
        fastZone = MakeZone(barGO.transform, "Fast", new Color(0.85f, 0.2f, 0.15f, 0.9f));

        var needleGO = new GameObject("Needle");
        needleGO.transform.SetParent(barGO.transform, false);
        needle = needleGO.AddComponent<RectTransform>();
        needle.anchorMin = new Vector2(0f, -0.35f);
        needle.anchorMax = new Vector2(0f, 1.35f);
        needle.sizeDelta = new Vector2(4f, 0f);
        needle.anchoredPosition = Vector2.zero;
        needleGO.AddComponent<Image>().color = Color.white;

        gaugeRoot.SetActive(false);
    }

    static RectTransform MakeZone(Transform parent, string name, Color c)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        go.AddComponent<Image>().color = c;
        return rt;
    }

    /// <summary>Desktop withdraw: show where the current hand speed sits relative to the safe band.</summary>
    public void UpdateSpeedGauge(float speed, float minSafe, float maxSafe, bool stalling)
    {
        if (gaugeRoot == null || !gaugeRoot.activeSelf) return;
        float range = Mathf.Max(maxSafe * 1.6f, 0.001f);
        float a = Mathf.Clamp01(minSafe / range), b = Mathf.Clamp01(maxSafe / range);
        SetZone(slowZone, 0f, a);
        SetZone(safeZone, a, b);
        SetZone(fastZone, b, 1f);

        float x = Mathf.Clamp01(speed / range);
        needle.anchorMin = new Vector2(x, needle.anchorMin.y);
        needle.anchorMax = new Vector2(x, needle.anchorMax.y);

        if (speed > maxSafe)      { gaugeLabel.text = "TOO FAST";  gaugeLabel.color = new Color(1f, 0.35f, 0.25f); }
        else if (speed >= minSafe) { gaugeLabel.text = "STEADY";    gaugeLabel.color = new Color(0.45f, 1f, 0.5f); }
        else if (stalling)         { gaugeLabel.text = "KEEP MOVING"; gaugeLabel.color = new Color(1f, 0.8f, 0.3f); }
        else                       { gaugeLabel.text = "PULL DOWN"; gaugeLabel.color = new Color(1f, 1f, 1f, 0.8f); }
    }

    static void SetZone(RectTransform rt, float from, float to)
    {
        rt.anchorMin = new Vector2(from, 0f);
        rt.anchorMax = new Vector2(to, 1f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    public void ShowReaching()
    {
        if (canvasGroup != null) canvasGroup.alpha = 1f;
        if (gaugeRoot != null) gaugeRoot.SetActive(false);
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

    public void ShowWithdrawing(bool mouseControlled = false)
    {
        if (statusText != null) statusText.text = "WITHDRAWING...";
        if (instructionText != null)
            instructionText.text = mouseControlled ? "Drag the mouse DOWN — slow and steady" : "Don't move too fast!";
        if (gaugeRoot != null)
        {
            gaugeRoot.SetActive(mouseControlled);
            if (mouseControlled) UpdateSpeedGauge(0f, 1f, 2f, false); // lay out zones before first frame
        }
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
        if (gaugeRoot != null) gaugeRoot.SetActive(false);
    }

}

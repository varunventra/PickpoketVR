using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Simple detection bar: white at zero, gradually fills and shifts
/// white → yellow → red as detection increases. Linear and gradual.
/// </summary>
public class DetectionBarUI : MonoBehaviour
{
    [Header("UI References")]
    public Image fillBar;
    public Image backgroundBar;

    [Header("Settings")]
    public float smoothSpeed = 5f;

    float displayedLevel;

    void Start()
    {
        if (DetectionManager.Instance != null)
            DetectionManager.Instance.onDetectionChanged.AddListener(OnDetectionChanged);

        if (fillBar == null)
            BuildUI();

        // Without a sprite a Filled image ignores fillAmount and always draws full width
        UISprites.EnsureFillable(fillBar);
    }

    void BuildUI()
    {
        Canvas canvas = null;
        var uiRoot = GameObject.Find("--- UI ---");
        if (uiRoot != null) canvas = uiRoot.GetComponent<Canvas>();
        if (canvas == null) return;

        // Clear old children
        foreach (Transform child in transform)
            Destroy(child.gameObject);

        var rt = GetComponent<RectTransform>();
        if (rt == null) rt = gameObject.AddComponent<RectTransform>();

        // Thin bar at top center
        rt.anchorMin = new Vector2(0.3f, 0.93f);
        rt.anchorMax = new Vector2(0.7f, 0.96f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        // Background — dark
        var bgGo = new GameObject("BG");
        bgGo.transform.SetParent(transform, false);
        var bgRT = bgGo.AddComponent<RectTransform>();
        bgRT.anchorMin = Vector2.zero;
        bgRT.anchorMax = Vector2.one;
        bgRT.offsetMin = Vector2.zero;
        bgRT.offsetMax = Vector2.zero;
        backgroundBar = bgGo.AddComponent<Image>();
        backgroundBar.color = new Color(0.1f, 0.1f, 0.1f, 0.6f);

        // Fill bar
        var fillGo = new GameObject("Fill");
        fillGo.transform.SetParent(transform, false);
        var fillRT = fillGo.AddComponent<RectTransform>();
        fillRT.anchorMin = new Vector2(0.005f, 0.1f);
        fillRT.anchorMax = new Vector2(0.995f, 0.9f);
        fillRT.offsetMin = Vector2.zero;
        fillRT.offsetMax = Vector2.zero;
        fillBar = fillGo.AddComponent<Image>();
        fillBar.type = Image.Type.Filled;
        fillBar.fillMethod = Image.FillMethod.Horizontal;
        fillBar.fillAmount = 0f;
        fillBar.color = Color.white;
    }

    void OnDetectionChanged(float level) { }

    void Update()
    {
        if (DetectionManager.Instance == null || fillBar == null) return;

        float targetLevel = DetectionManager.Instance.detectionLevel / DetectionManager.Instance.gameOverThreshold;
        displayedLevel = Mathf.Lerp(displayedLevel, targetLevel, smoothSpeed * Time.deltaTime);

        fillBar.fillAmount = displayedLevel;

        // Linear color: white (0%) → yellow (50%) → red (100%)
        Color barColor;
        if (displayedLevel < 0.5f)
        {
            float t = displayedLevel / 0.5f;
            barColor = Color.Lerp(Color.white, new Color(1f, 0.9f, 0f), t);
        }
        else
        {
            float t = (displayedLevel - 0.5f) / 0.5f;
            barColor = Color.Lerp(new Color(1f, 0.9f, 0f), new Color(0.9f, 0.1f, 0.05f), t);
        }

        fillBar.color = barColor;
    }

    void OnDestroy()
    {
        if (DetectionManager.Instance != null)
            DetectionManager.Instance.onDetectionChanged.RemoveListener(OnDetectionChanged);
    }
}

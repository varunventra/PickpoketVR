using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Popup notification when an item is stolen.
/// Shows item name, value, and funny quips for junk items.
/// </summary>
public class StealNotification : MonoBehaviour
{
    public static StealNotification Instance { get; private set; }

    GameObject panel;
    Text itemNameText;
    Text itemValueText;
    Text quipText;
    Image iconImage;
    CanvasGroup canvasGroup;

    float displayTimer;

    [Header("Settings")]
    public float displayDuration = 2.5f;
    public float fadeInSpeed = 8f;
    public float fadeOutSpeed = 3f;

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

        panel = new GameObject("StealNotifPanel");
        panel.transform.SetParent(canvas.transform, false);
        var rt = panel.AddComponent<RectTransform>();
        // Right side, clear of the withdraw panel / speed gauge (top-centre) and the pocket UI (centre)
        rt.anchorMin = new Vector2(0.73f, 0.60f);
        rt.anchorMax = new Vector2(0.98f, 0.74f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        canvasGroup = panel.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;

        // Background
        var bg = panel.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.08f, 0.05f, 0.9f);

        // Icon
        var iconGO = new GameObject("Icon");
        iconGO.transform.SetParent(panel.transform, false);
        var iconRT = iconGO.AddComponent<RectTransform>();
        iconRT.anchorMin = new Vector2(0.02f, 0.1f);
        iconRT.anchorMax = new Vector2(0.25f, 0.9f);
        iconRT.offsetMin = Vector2.zero;
        iconRT.offsetMax = Vector2.zero;
        iconImage = iconGO.AddComponent<Image>();
        iconImage.preserveAspect = true;

        // Item name
        var nameGO = new GameObject("ItemName");
        nameGO.transform.SetParent(panel.transform, false);
        var nameRT = nameGO.AddComponent<RectTransform>();
        nameRT.anchorMin = new Vector2(0.28f, 0.55f);
        nameRT.anchorMax = new Vector2(0.98f, 0.95f);
        nameRT.offsetMin = Vector2.zero;
        nameRT.offsetMax = Vector2.zero;
        itemNameText = nameGO.AddComponent<Text>();
        itemNameText.font = Font.CreateDynamicFontFromOSFont("Arial", 20);
        itemNameText.fontSize = 20;
        itemNameText.fontStyle = FontStyle.Bold;
        itemNameText.alignment = TextAnchor.MiddleLeft;
        itemNameText.resizeTextForBestFit = true; itemNameText.resizeTextMinSize = 12; itemNameText.resizeTextMaxSize = 36; // scale with screen size

        // Value / quip
        var valGO = new GameObject("Value");
        valGO.transform.SetParent(panel.transform, false);
        var valRT = valGO.AddComponent<RectTransform>();
        valRT.anchorMin = new Vector2(0.28f, 0.05f);
        valRT.anchorMax = new Vector2(0.98f, 0.5f);
        valRT.offsetMin = Vector2.zero;
        valRT.offsetMax = Vector2.zero;
        itemValueText = valGO.AddComponent<Text>();
        itemValueText.font = Font.CreateDynamicFontFromOSFont("Arial", 15);
        itemValueText.fontSize = 15;
        itemValueText.alignment = TextAnchor.UpperLeft;
        itemValueText.resizeTextForBestFit = true; itemValueText.resizeTextMinSize = 10; itemValueText.resizeTextMaxSize = 26; // scale with screen size
    }

    static readonly string[] junkQuips = {
        "Why did you take this?",
        "Seriously?",
        "Worth the risk?",
        "Congratulations, I guess.",
        "Your mom would be proud.",
        "Crime doesn't pay. Literally.",
        "That's... unfortunate.",
        "Big score right there.",
    };

    public void ShowSteal(LootItem item)
    {
        if (itemNameText == null) return;

        // Icon
        if (iconImage != null)
            iconImage.sprite = ItemIconGenerator.GetIcon(item);

        // Name
        itemNameText.text = item.itemName;
        itemNameText.color = item.itemColor;

        // Value or quip
        if (item.isJunk)
        {
            string quip = junkQuips[Random.Range(0, junkQuips.Length)];
            itemValueText.text = quip;
            itemValueText.color = new Color(0.6f, 0.6f, 0.6f);
        }
        else
        {
            itemValueText.text = $"+ ${item.value}";
            itemValueText.color = item.value >= 75 ? new Color(1f, 0.84f, 0f) :
                                  item.value >= 25 ? new Color(0.4f, 0.7f, 1f) :
                                                     new Color(0.5f, 0.9f, 0.4f);
        }

        displayTimer = displayDuration;
    }

    void Update()
    {
        if (canvasGroup == null) return;

        if (displayTimer > 0)
        {
            displayTimer -= Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 1f, fadeInSpeed * Time.unscaledDeltaTime);
        }
        else
        {
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 0f, fadeOutSpeed * Time.unscaledDeltaTime);
        }
    }
}

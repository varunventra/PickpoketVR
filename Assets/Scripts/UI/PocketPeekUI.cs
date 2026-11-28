using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// Shows all items in an NPC's pocket as a row of cartoony icons with names.
/// </summary>
public class PocketPeekUI : MonoBehaviour
{
    public static PocketPeekUI Instance { get; private set; }

    [Header("Settings")]
    public float fadeInSpeed = 10f;
    public float fadeOutSpeed = 3f;
    public float minDisplayTime = 1f;

    GameObject panel;
    CanvasGroup canvasGroup;
    List<GameObject> itemSlots = new List<GameObject>();
    Text hintText;
    bool showing;
    float showTimer;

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
        BuildPanel();
    }

    void BuildPanel()
    {
        Canvas canvas = null;
        var uiRoot = GameObject.Find("--- UI ---");
        if (uiRoot != null) canvas = uiRoot.GetComponent<Canvas>();

        if (canvas == null)
        {
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.renderMode == RenderMode.ScreenSpaceOverlay) { canvas = c; break; }
        }

        if (canvas == null)
        {
            var go = new GameObject("PeekCanvas");
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            go.AddComponent<CanvasScaler>();
        }

        // Main panel
        panel = new GameObject("PeekPanel");
        panel.transform.SetParent(canvas.transform, false);
        var rt = panel.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.15f, 0.15f);
        rt.anchorMax = new Vector2(0.85f, 0.40f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        canvasGroup = panel.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;

        // Background
        var bg = panel.AddComponent<Image>();
        bg.color = new Color(0.03f, 0.03f, 0.05f, 0.92f);

        // Title bar
        var titleGO = new GameObject("Title");
        titleGO.transform.SetParent(panel.transform, false);
        var titleRT = titleGO.AddComponent<RectTransform>();
        titleRT.anchorMin = new Vector2(0f, 0.85f);
        titleRT.anchorMax = new Vector2(1f, 1f);
        titleRT.offsetMin = Vector2.zero;
        titleRT.offsetMax = Vector2.zero;
        var titleBg = titleGO.AddComponent<Image>();
        titleBg.color = new Color(0.1f, 0.1f, 0.12f, 1f);

        var titleLabelGO = new GameObject("TitleLabel");
        titleLabelGO.transform.SetParent(titleGO.transform, false);
        var titleLabelRT = titleLabelGO.AddComponent<RectTransform>();
        titleLabelRT.anchorMin = Vector2.zero;
        titleLabelRT.anchorMax = Vector2.one;
        titleLabelRT.offsetMin = Vector2.zero;
        titleLabelRT.offsetMax = Vector2.zero;
        var titleText = titleLabelGO.AddComponent<Text>();
        titleText.font = Font.CreateDynamicFontFromOSFont("Arial", 18);
        titleText.fontSize = 18;
        titleText.text = "  POCKET CONTENTS";
        titleText.color = new Color(1f, 1f, 1f, 0.6f);
        titleText.alignment = TextAnchor.MiddleLeft;

        // Hint at bottom
        var hintGO = new GameObject("Hint");
        hintGO.transform.SetParent(panel.transform, false);
        var hintRT = hintGO.AddComponent<RectTransform>();
        hintRT.anchorMin = new Vector2(0f, 0f);
        hintRT.anchorMax = new Vector2(1f, 0.12f);
        hintRT.offsetMin = Vector2.zero;
        hintRT.offsetMax = Vector2.zero;
        hintText = hintGO.AddComponent<Text>();
        hintText.font = Font.CreateDynamicFontFromOSFont("Arial", 15);
        hintText.fontSize = 15;
        hintText.color = new Color(1f, 1f, 1f, 0.3f);
        hintText.alignment = TextAnchor.MiddleCenter;
        hintText.text = "[G] STEAL TOP ITEM          [PULL AWAY] SKIP";
    }

    /// <summary>
    /// Show all items this pedestrian is carrying.
    /// </summary>
    public void ShowPeek(Pedestrian ped)
    {
        showing = true;
        showTimer = 0f;

        // Clear old item slots
        foreach (var slot in itemSlots)
            if (slot != null) Destroy(slot);
        itemSlots.Clear();

        var items = ped.carriedItems;
        int count = items.Count;
        if (count == 0) return;

        // Create item slots in a horizontal row
        float slotWidth = 1f / Mathf.Max(count, 1);

        for (int i = 0; i < count; i++)
        {
            var item = items[i];
            var slot = CreateItemSlot(item, i, count, i == 0);
            itemSlots.Add(slot);
        }
    }

    GameObject CreateItemSlot(LootItem item, int index, int total, bool isNext)
    {
        float slotWidth = Mathf.Min(0.25f, 0.9f / total);
        float totalWidth = slotWidth * total;
        float startX = 0.5f - totalWidth * 0.5f;

        var slot = new GameObject($"ItemSlot_{index}");
        slot.transform.SetParent(panel.transform, false);
        var slotRT = slot.AddComponent<RectTransform>();
        slotRT.anchorMin = new Vector2(startX + index * slotWidth + 0.005f, 0.14f);
        slotRT.anchorMax = new Vector2(startX + (index + 1) * slotWidth - 0.005f, 0.83f);
        slotRT.offsetMin = Vector2.zero;
        slotRT.offsetMax = Vector2.zero;

        // Slot background
        var slotBg = slot.AddComponent<Image>();
        if (isNext)
            slotBg.color = new Color(0.15f, 0.15f, 0.2f, 0.9f); // highlighted — next to steal
        else
            slotBg.color = new Color(0.08f, 0.08f, 0.1f, 0.7f);

        // "NEXT" indicator on first item
        if (isNext)
        {
            var nextGO = new GameObject("NextTag");
            nextGO.transform.SetParent(slot.transform, false);
            var nextRT = nextGO.AddComponent<RectTransform>();
            nextRT.anchorMin = new Vector2(0.1f, 0.88f);
            nextRT.anchorMax = new Vector2(0.9f, 1f);
            nextRT.offsetMin = Vector2.zero;
            nextRT.offsetMax = Vector2.zero;
            var nextBg = nextGO.AddComponent<Image>();
            nextBg.color = new Color(0.3f, 0.8f, 0.3f, 0.9f);

            var nextLabelGO = new GameObject("NextLabel");
            nextLabelGO.transform.SetParent(nextGO.transform, false);
            var nextLabelRT = nextLabelGO.AddComponent<RectTransform>();
            nextLabelRT.anchorMin = Vector2.zero;
            nextLabelRT.anchorMax = Vector2.one;
            nextLabelRT.offsetMin = Vector2.zero;
            nextLabelRT.offsetMax = Vector2.zero;
            var nextText = nextLabelGO.AddComponent<Text>();
            nextText.font = Font.CreateDynamicFontFromOSFont("Arial", 11);
            nextText.fontSize = 11;
            nextText.text = "NEXT";
            nextText.color = Color.white;
            nextText.alignment = TextAnchor.MiddleCenter;
            nextText.fontStyle = FontStyle.Bold;
        }

        // Icon
        var iconGO = new GameObject("Icon");
        iconGO.transform.SetParent(slot.transform, false);
        var iconRT = iconGO.AddComponent<RectTransform>();
        iconRT.anchorMin = new Vector2(0.1f, 0.30f);
        iconRT.anchorMax = new Vector2(0.9f, 0.85f);
        iconRT.offsetMin = Vector2.zero;
        iconRT.offsetMax = Vector2.zero;
        var iconImg = iconGO.AddComponent<Image>();
        iconImg.sprite = ItemIconGenerator.GetIcon(item);
        iconImg.preserveAspect = true;

        // Item name
        var nameGO = new GameObject("Name");
        nameGO.transform.SetParent(slot.transform, false);
        var nameRT = nameGO.AddComponent<RectTransform>();
        nameRT.anchorMin = new Vector2(0f, 0.14f);
        nameRT.anchorMax = new Vector2(1f, 0.30f);
        nameRT.offsetMin = Vector2.zero;
        nameRT.offsetMax = Vector2.zero;
        var nameText = nameGO.AddComponent<Text>();
        nameText.font = Font.CreateDynamicFontFromOSFont("Arial", 13);
        nameText.fontSize = 13;
        nameText.text = item.itemName;
        nameText.color = item.isJunk ? new Color(0.6f, 0.6f, 0.6f) : Color.white;
        nameText.alignment = TextAnchor.MiddleCenter;
        nameText.fontStyle = FontStyle.Bold;
        nameText.horizontalOverflow = HorizontalWrapMode.Overflow;

        // Value
        var valGO = new GameObject("Value");
        valGO.transform.SetParent(slot.transform, false);
        var valRT = valGO.AddComponent<RectTransform>();
        valRT.anchorMin = new Vector2(0f, 0.02f);
        valRT.anchorMax = new Vector2(1f, 0.14f);
        valRT.offsetMin = Vector2.zero;
        valRT.offsetMax = Vector2.zero;
        var valText = valGO.AddComponent<Text>();
        valText.font = Font.CreateDynamicFontFromOSFont("Arial", 12);
        valText.fontSize = 12;
        valText.alignment = TextAnchor.MiddleCenter;

        if (item.isJunk)
        {
            valText.text = "JUNK";
            valText.color = new Color(0.5f, 0.5f, 0.5f);
        }
        else
        {
            valText.text = $"${item.value}";
            valText.color = item.value >= 75 ? new Color(1f, 0.84f, 0f) :
                            item.value >= 25 ? new Color(0.4f, 0.7f, 1f) :
                                               new Color(0.5f, 0.9f, 0.4f);
        }

        return slot;
    }

    /// <summary>
    /// Update the hint/prompt text at the bottom of the panel.
    /// </summary>
    public void ShowPrompt(string text)
    {
        if (hintText != null)
            hintText.text = text;

        // If panel is hidden, show it briefly for the prompt
        if (!showing)
        {
            showing = true;
            showTimer = 0f;
        }
    }

    public void HidePeek()
    {
        showing = false;
    }

    // Legacy overload for backward compatibility
    public void ShowPeek(LootItem item, Transform t)
    {
        showing = true;
        showTimer = 0f;

        foreach (var slot in itemSlots)
            if (slot != null) Destroy(slot);
        itemSlots.Clear();

        var slot2 = CreateItemSlot(item, 0, 1, true);
        itemSlots.Add(slot2);
    }

    void Update()
    {
        if (canvasGroup == null) return;

        if (showing)
        {
            showTimer += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 1f, fadeInSpeed * Time.unscaledDeltaTime);
        }
        else
        {
            if (showTimer > 0f && showTimer < minDisplayTime)
            {
                showTimer += Time.unscaledDeltaTime;
                return;
            }
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 0f, fadeOutSpeed * Time.unscaledDeltaTime);
        }
    }
}

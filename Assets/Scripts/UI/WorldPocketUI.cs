using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// World-space UI panel showing NPC pocket contents.
/// Appears at NPC's lower back, billboards toward player.
/// Highlights the item slot closest to the pickpocket hand.
/// </summary>
public class WorldPocketUI : MonoBehaviour
{
    public static WorldPocketUI Instance { get; private set; }

    [Header("Position")]
    public float behindOffset = 0.35f;
    public float heightOffset = 1.05f;

    [Header("Colors")]
    public Color bgColor = new Color(0.03f, 0.03f, 0.05f, 0.92f);
    public Color slotColor = new Color(0.08f, 0.08f, 0.1f, 0.7f);
    public Color highlightColor = new Color(0.2f, 0.6f, 0.3f, 0.9f);

    // Runtime
    GameObject canvasGO;
    Canvas worldCanvas;
    CanvasGroup canvasGroup;
    List<GameObject> itemSlots = new List<GameObject>();
    List<Image> slotBackgrounds = new List<Image>();
    Text hintText;
    int highlightedIndex = -1;
    Pedestrian currentTarget;
    Transform playerCamera;
    bool showing;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    void Start()
    {
        playerCamera = Camera.main != null ? Camera.main.transform : null;
    }

    public void Show(Pedestrian ped)
    {
        if (ped == null || ped.carriedItems.Count == 0) return;

        currentTarget = ped;
        showing = true;
        highlightedIndex = -1;

        if (canvasGO != null) Destroy(canvasGO);
        BuildCanvas(ped);
    }

    public void Hide()
    {
        showing = false;
        currentTarget = null;
        highlightedIndex = -1;
        if (canvasGO != null) canvasGO.SetActive(false);
    }

    public void SetHint(string text)
    {
        if (hintText != null) hintText.text = text;
    }

    /// <summary>
    /// Update which item slot is highlighted based on hand world position.
    /// Returns the index of the closest slot, or -1 if none.
    /// </summary>
    public int UpdateHighlight(Vector3 handWorldPos)
    {
        if (!showing || slotBackgrounds.Count == 0) return -1;

        float bestDist = float.MaxValue;
        int bestIdx = 0;

        for (int i = 0; i < itemSlots.Count; i++)
        {
            if (itemSlots[i] == null) continue;
            Vector3 slotWorldPos = itemSlots[i].transform.position;
            float dist = Vector3.Distance(handWorldPos, slotWorldPos);
            if (dist < bestDist)
            {
                bestDist = dist;
                bestIdx = i;
            }
        }

        if (bestIdx != highlightedIndex)
        {
            if (highlightedIndex >= 0 && highlightedIndex < slotBackgrounds.Count)
                slotBackgrounds[highlightedIndex].color = slotColor;

            highlightedIndex = bestIdx;
            if (highlightedIndex >= 0 && highlightedIndex < slotBackgrounds.Count)
                slotBackgrounds[highlightedIndex].color = highlightColor;
        }

        return highlightedIndex;
    }

    /// <summary>
    /// Get the world position of the pocket zone (for hand targeting).
    /// </summary>
    public Vector3 GetPocketWorldPos()
    {
        if (currentTarget == null) return Vector3.zero;
        return currentTarget.transform.position
            - currentTarget.transform.forward * behindOffset
            + Vector3.up * heightOffset;
    }

    public bool IsShowing => showing;
    public Pedestrian CurrentTarget => currentTarget;

    void Update()
    {
        if (!showing || currentTarget == null || canvasGO == null) return;
        if (!canvasGO.activeSelf) canvasGO.SetActive(true);

        PositionAtTarget();
        Billboard();

        if (canvasGroup != null)
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 1f, 5f * Time.unscaledDeltaTime);
    }

    void PositionAtTarget()
    {
        canvasGO.transform.position = GetPocketWorldPos();
    }

    void Billboard()
    {
        if (playerCamera == null)
        {
            playerCamera = Camera.main != null ? Camera.main.transform : null;
            if (playerCamera == null) return;
        }

        // Canvas renders on -Z face, so point forward AWAY from camera
        Vector3 awayDir = canvasGO.transform.position - playerCamera.position;
        awayDir.y = 0;
        if (awayDir.sqrMagnitude > 0.001f)
            canvasGO.transform.rotation = Quaternion.LookRotation(awayDir);
    }

    void BuildCanvas(Pedestrian ped)
    {
        canvasGO = new GameObject("WorldPocketCanvas");
        worldCanvas = canvasGO.AddComponent<Canvas>();
        worldCanvas.renderMode = RenderMode.WorldSpace;
        worldCanvas.sortingOrder = 100;

        canvasGO.AddComponent<CanvasScaler>();

        var rt = canvasGO.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(600f, 300f);
        rt.localScale = Vector3.one * 0.0018f;

        canvasGroup = canvasGO.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;

        // Panel background
        var panelGO = new GameObject("Panel");
        panelGO.transform.SetParent(canvasGO.transform, false);
        var panelRect = panelGO.AddComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;
        var bg = panelGO.AddComponent<Image>();
        bg.color = bgColor;

        // Title bar
        var titleGO = new GameObject("Title");
        titleGO.transform.SetParent(panelGO.transform, false);
        var titleRT = titleGO.AddComponent<RectTransform>();
        titleRT.anchorMin = new Vector2(0f, 0.82f);
        titleRT.anchorMax = new Vector2(1f, 1f);
        titleRT.offsetMin = Vector2.zero;
        titleRT.offsetMax = Vector2.zero;
        var titleBg = titleGO.AddComponent<Image>();
        titleBg.color = new Color(0.1f, 0.1f, 0.12f, 1f);

        var titleTextGO = new GameObject("TitleText");
        titleTextGO.transform.SetParent(titleGO.transform, false);
        var titleTextRT = titleTextGO.AddComponent<RectTransform>();
        titleTextRT.anchorMin = Vector2.zero;
        titleTextRT.anchorMax = Vector2.one;
        titleTextRT.offsetMin = Vector2.zero;
        titleTextRT.offsetMax = Vector2.zero;
        var titleText = titleTextGO.AddComponent<Text>();
        titleText.font = Font.CreateDynamicFontFromOSFont("Arial", 28);
        titleText.fontSize = 28;
        titleText.text = "POCKET CONTENTS";
        titleText.color = new Color(1f, 1f, 1f, 0.6f);
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.fontStyle = FontStyle.Bold;

        // Hint text at bottom
        var hintGO = new GameObject("Hint");
        hintGO.transform.SetParent(panelGO.transform, false);
        var hintRT = hintGO.AddComponent<RectTransform>();
        hintRT.anchorMin = new Vector2(0f, 0f);
        hintRT.anchorMax = new Vector2(1f, 0.12f);
        hintRT.offsetMin = Vector2.zero;
        hintRT.offsetMax = Vector2.zero;
        hintText = hintGO.AddComponent<Text>();
        hintText.font = Font.CreateDynamicFontFromOSFont("Arial", 20);
        hintText.fontSize = 20;
        hintText.color = new Color(1f, 1f, 1f, 0.4f);
        hintText.alignment = TextAnchor.MiddleCenter;
        hintText.text = "[G] Reach Into Pocket";

        // Build item slots
        itemSlots.Clear();
        slotBackgrounds.Clear();
        var items = ped.carriedItems;

        for (int i = 0; i < items.Count; i++)
        {
            var slot = BuildItemSlot(panelGO.transform, items[i], i, items.Count);
            itemSlots.Add(slot);
        }

        PositionAtTarget();
    }

    GameObject BuildItemSlot(Transform parent, LootItem item, int index, int total)
    {
        float slotWidth = Mathf.Min(0.22f, 0.9f / total);
        float totalWidth = slotWidth * total;
        float startX = 0.5f - totalWidth * 0.5f;

        var slot = new GameObject($"Slot_{index}");
        slot.transform.SetParent(parent, false);
        var slotRT = slot.AddComponent<RectTransform>();
        slotRT.anchorMin = new Vector2(startX + index * slotWidth + 0.005f, 0.14f);
        slotRT.anchorMax = new Vector2(startX + (index + 1) * slotWidth - 0.005f, 0.80f);
        slotRT.offsetMin = Vector2.zero;
        slotRT.offsetMax = Vector2.zero;

        var slotBg = slot.AddComponent<Image>();
        slotBg.color = slotColor;
        slotBackgrounds.Add(slotBg);

        // Icon
        var iconGO = new GameObject("Icon");
        iconGO.transform.SetParent(slot.transform, false);
        var iconRT = iconGO.AddComponent<RectTransform>();
        iconRT.anchorMin = new Vector2(0.1f, 0.35f);
        iconRT.anchorMax = new Vector2(0.9f, 0.90f);
        iconRT.offsetMin = Vector2.zero;
        iconRT.offsetMax = Vector2.zero;
        var iconImg = iconGO.AddComponent<Image>();
        iconImg.sprite = ItemIconGenerator.GetIcon(item);
        iconImg.preserveAspect = true;

        // Name
        var nameGO = new GameObject("Name");
        nameGO.transform.SetParent(slot.transform, false);
        var nameRT = nameGO.AddComponent<RectTransform>();
        nameRT.anchorMin = new Vector2(0f, 0.15f);
        nameRT.anchorMax = new Vector2(1f, 0.35f);
        nameRT.offsetMin = Vector2.zero;
        nameRT.offsetMax = Vector2.zero;
        var nameText = nameGO.AddComponent<Text>();
        nameText.font = Font.CreateDynamicFontFromOSFont("Arial", 22);
        nameText.fontSize = 22;
        nameText.text = item.itemName;
        nameText.color = item.isJunk ? new Color(0.6f, 0.6f, 0.6f) : Color.white;
        nameText.alignment = TextAnchor.MiddleCenter;
        nameText.fontStyle = FontStyle.Bold;
        // Long names ("Condom Packet", "Wallet ($120)") used to spill into the next slot — shrink to fit instead
        nameText.horizontalOverflow = HorizontalWrapMode.Wrap;
        nameText.verticalOverflow = VerticalWrapMode.Truncate;
        nameText.resizeTextForBestFit = true;
        nameText.resizeTextMinSize = 12;
        nameText.resizeTextMaxSize = 22;

        // Value
        var valGO = new GameObject("Value");
        valGO.transform.SetParent(slot.transform, false);
        var valRT = valGO.AddComponent<RectTransform>();
        valRT.anchorMin = new Vector2(0f, 0f);
        valRT.anchorMax = new Vector2(1f, 0.15f);
        valRT.offsetMin = Vector2.zero;
        valRT.offsetMax = Vector2.zero;
        var valText = valGO.AddComponent<Text>();
        valText.font = Font.CreateDynamicFontFromOSFont("Arial", 20);
        valText.fontSize = 20;
        valText.alignment = TextAnchor.MiddleCenter;

        if (item.isJunk)
        {
            valText.text = "JUNK";
            valText.color = new Color(0.5f, 0.5f, 0.5f);
        }
        else if (item.value == -1)
        {
            valText.text = "$???";
            valText.color = new Color(1f, 0.84f, 0f);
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
}

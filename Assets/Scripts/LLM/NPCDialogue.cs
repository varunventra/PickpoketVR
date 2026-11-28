using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Triggers NPC dialogue when the player lingers nearby.
/// Shows world-space text above the NPC's head.
/// Dialogue is pulled from the pre-generated DialogueBank based on personality.
/// </summary>
public class NPCDialogue : MonoBehaviour
{
    [Header("Trigger")]
    public float earShotRange = 5f;
    public float lingerTime = 2f;        // seconds player must stay near to trigger
    public float dialogueDuration = 4f;  // how long text stays visible
    public float cooldown = 10f;         // seconds between dialogue triggers

    [Header("UI")]
    public float textHeight = 2.2f;      // height above NPC
    public int fontSize = 14;

    // Runtime
    Canvas worldCanvas;
    Text dialogueText;
    CanvasGroup canvasGroup;
    float playerNearTimer;
    float displayTimer;
    float cooldownTimer;
    Transform playerTransform;
    Pedestrian pedestrian;
    string lastSpokenLine;

    void Start()
    {
        pedestrian = GetComponent<Pedestrian>();
        BuildWorldUI();

        var xrOrigin = FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
        if (xrOrigin != null)
            playerTransform = xrOrigin.transform;
    }

    void BuildWorldUI()
    {
        // Create a world-space canvas above the NPC
        var canvasGO = new GameObject("DialogueCanvas");
        canvasGO.transform.SetParent(transform);
        canvasGO.transform.localPosition = new Vector3(0, textHeight, 0);

        worldCanvas = canvasGO.AddComponent<Canvas>();
        worldCanvas.renderMode = RenderMode.WorldSpace;
        worldCanvas.sortingOrder = 100;

        var rt = canvasGO.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(2f, 0.5f);
        rt.localScale = Vector3.one * 0.01f; // scale down for world space

        canvasGroup = canvasGO.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;

        // Text
        var textGO = new GameObject("Text");
        textGO.transform.SetParent(canvasGO.transform, false);
        var textRT = textGO.AddComponent<RectTransform>();
        textRT.anchorMin = Vector2.zero;
        textRT.anchorMax = Vector2.one;
        textRT.offsetMin = Vector2.zero;
        textRT.offsetMax = Vector2.zero;

        // Background
        var bg = textGO.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.05f, 0.08f, 0.8f);

        // Text child (separate from Image)
        var labelGO = new GameObject("Label");
        labelGO.transform.SetParent(textGO.transform, false);
        var labelRT = labelGO.AddComponent<RectTransform>();
        labelRT.anchorMin = Vector2.zero;
        labelRT.anchorMax = Vector2.one;
        labelRT.offsetMin = new Vector2(5, 2);
        labelRT.offsetMax = new Vector2(-5, -2);

        dialogueText = labelGO.AddComponent<Text>();
        dialogueText.font = Font.CreateDynamicFontFromOSFont("Arial", fontSize);
        dialogueText.fontSize = fontSize;
        dialogueText.color = Color.white;
        dialogueText.alignment = TextAnchor.MiddleCenter;
        dialogueText.horizontalOverflow = HorizontalWrapMode.Wrap;
        dialogueText.verticalOverflow = VerticalWrapMode.Overflow;
    }

    void Update()
    {
        if (playerTransform == null || pedestrian == null) return;

        // Billboard — face the camera
        if (worldCanvas != null && Camera.main != null)
        {
            worldCanvas.transform.rotation = Quaternion.LookRotation(
                worldCanvas.transform.position - Camera.main.transform.position);
        }

        cooldownTimer -= Time.deltaTime;

        float dist = Vector3.Distance(playerTransform.position, transform.position);

        if (dist <= earShotRange && cooldownTimer <= 0f)
        {
            playerNearTimer += Time.deltaTime;
            if (playerNearTimer >= lingerTime && displayTimer <= 0f)
                TriggerDialogue();
        }
        else
        {
            playerNearTimer = Mathf.Max(0f, playerNearTimer - Time.deltaTime * 2f);
        }

        // Fade in/out
        if (displayTimer > 0f)
        {
            displayTimer -= Time.deltaTime;
            float targetAlpha = displayTimer > 0.5f ? 1f : displayTimer / 0.5f;

            // Distance-based fade
            float distFade = 1f - Mathf.Clamp01((dist - earShotRange * 0.5f) / (earShotRange * 0.5f));
            targetAlpha *= distFade;

            canvasGroup.alpha = Mathf.Lerp(canvasGroup.alpha, targetAlpha, 10f * Time.deltaTime);
        }
        else
        {
            canvasGroup.alpha = Mathf.Lerp(canvasGroup.alpha, 0f, 5f * Time.deltaTime);
        }
    }

    void TriggerDialogue()
    {
        if (pedestrian.personality == null) return;

        // Pick a random situation
        string[] situations = { "idle", "phone", "worried", "bragging", "arguing" };
        string situation = situations[Random.Range(0, situations.Length)];

        string line = DialogueBank.GetLine(pedestrian.personality.temperament, situation);
        if (line == null || line == lastSpokenLine) return;

        lastSpokenLine = line;
        dialogueText.text = $"\"{line}\"";
        displayTimer = dialogueDuration;
        cooldownTimer = cooldown;
        playerNearTimer = 0f;
    }

    /// <summary>
    /// Check if this NPC is currently speaking (for eavesdrop mechanic).
    /// </summary>
    public bool IsSpeaking => displayTimer > 0f;

    /// <summary>
    /// Get the current dialogue line (for eavesdrop logging).
    /// </summary>
    public string CurrentLine => lastSpokenLine;
}

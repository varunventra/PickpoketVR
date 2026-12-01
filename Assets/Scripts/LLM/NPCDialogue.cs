using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// NPC dialogue system: solo lines + NPC-to-NPC conversations + reaction bubbles.
/// Speech bubbles appear when the player walks within earshot (~5m).
/// Two NPCs near each other may start a back-and-forth conversation.
/// Some conversations hint at loot, vulnerability, or cop movements.
/// </summary>
public class NPCDialogue : MonoBehaviour
{
    [Header("Trigger")]
    public float earShotRange = 6f;
    public float lingerTime = 1f;
    public float dialogueDuration = 5f;
    public float cooldown = 8f;

    [Header("Conversations")]
    public float conversationRange = 3f;    // how close two NPCs must be to chat
    public float lineInterval = 2.5f;       // seconds between lines in a conversation

    [Header("Eavesdropping")]
    [Tooltip("A line only counts as overheard if the player is this close AND the bubble is on screen")]
    public float hearingRange = 4.5f;
    [Tooltip("Dot(camera forward, direction to bubble) needed to count as 'on screen' (~70°)")]
    public float hearingViewDot = 0.35f;

    [Header("UI")]
    public float textHeight = 2.4f;
    public int fontSize = 22;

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
    bool uiBuilt;
    bool currentLineOverhearable;   // dialogue/conversation line (not a shouted reaction)
    bool currentLineHeard;          // already credited to MoralTracker

    // Conversation state
    NPCDialogue conversationPartner;
    string[][] currentConvo;         // the full conversation script
    int currentLineIndex;
    float nextLineTimer;
    bool isInitiator;                // only the initiator drives the conversation

    static Transform s_cachedPlayer;

    void Start()
    {
        pedestrian = GetComponent<Pedestrian>();

        if (s_cachedPlayer == null)
        {
            var xrOrigin = FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
            if (xrOrigin != null) s_cachedPlayer = xrOrigin.transform;
        }
        playerTransform = s_cachedPlayer;
    }

    void BuildWorldUI()
    {
        var canvasGO = new GameObject("DialogueCanvas");
        canvasGO.transform.SetParent(transform);
        canvasGO.transform.localPosition = new Vector3(0, textHeight, 0);

        worldCanvas = canvasGO.AddComponent<Canvas>();
        worldCanvas.renderMode = RenderMode.WorldSpace;
        worldCanvas.sortingOrder = 100;

        var rt = canvasGO.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(400f, 100f);
        rt.localScale = Vector3.one * 0.005f;

        canvasGroup = canvasGO.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;

        var textGO = new GameObject("Text");
        textGO.transform.SetParent(canvasGO.transform, false);
        var textRT = textGO.AddComponent<RectTransform>();
        textRT.anchorMin = Vector2.zero;
        textRT.anchorMax = Vector2.one;
        textRT.offsetMin = Vector2.zero;
        textRT.offsetMax = Vector2.zero;

        var bg = textGO.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.05f, 0.08f, 0.8f);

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

        float dist = Vector3.Distance(playerTransform.position, transform.position);

        // Skip entirely if player is far away and nothing is showing
        if (dist > earShotRange * 2f && displayTimer <= 0f && !InConversation) return;

        if (!uiBuilt)
        {
            BuildWorldUI();
            uiBuilt = true;
        }

        // Billboard
        if (worldCanvas != null && Camera.main != null)
        {
            worldCanvas.transform.rotation = Quaternion.LookRotation(
                worldCanvas.transform.position - Camera.main.transform.position);
        }

        cooldownTimer -= Time.deltaTime;

        // --- Eavesdrop credit: only when the player is close and actually looking ---
        bool hearing = displayTimer > 0f && currentLineOverhearable && PlayerCanHear();
        if (hearing) SessionSummary.Instance?.MarkHearingThisFrame();
        if (hearing && !currentLineHeard)
        {
            currentLineHeard = true;
            MoralTracker.Instance?.RecordEavesdrop(pedestrian, lastSpokenLine);
        }

        // --- Conversation driving (only the initiator ticks the convo) ---
        if (InConversation && isInitiator)
        {
            DriveConversation();
        }

        // --- Solo dialogue trigger (only if not in a conversation) ---
        if (!InConversation && dist <= earShotRange && cooldownTimer <= 0f)
        {
            playerNearTimer += Time.deltaTime;
            if (playerNearTimer >= lingerTime && displayTimer <= 0f)
            {
                // Try to start a conversation with a nearby NPC first
                if (!TryStartConversation())
                    TriggerSoloDialogue();
            }
        }
        else if (!InConversation)
        {
            playerNearTimer = Mathf.Max(0f, playerNearTimer - Time.deltaTime * 2f);
        }

        // --- Fade in/out ---
        if (displayTimer > 0f)
        {
            displayTimer -= Time.deltaTime;
            float targetAlpha = displayTimer > 0.5f ? 1f : displayTimer / 0.5f;

            float distFade = 1f - Mathf.Clamp01((dist - earShotRange * 0.5f) / (earShotRange * 0.5f));
            targetAlpha *= distFade;

            canvasGroup.alpha = Mathf.Lerp(canvasGroup.alpha, targetAlpha, 10f * Time.deltaTime);
        }
        else
        {
            canvasGroup.alpha = Mathf.Lerp(canvasGroup.alpha, 0f, 5f * Time.deltaTime);
        }
    }

    // ── Solo dialogue ────────────────────────────────────────────

    [Header("Loot hints")]
    [Range(0f, 1f)] public float lootHintChance = 0.35f; // share of solo lines that hint at a real item

    void TriggerSoloDialogue()
    {
        if (pedestrian.personality == null) return;

        // Indirect hint about something this NPC really carries
        if (!pedestrian.wasPickpocketed && Random.value < lootHintChance)
        {
            string hint = LootHints.GetHint(pedestrian, out string tag);
            if (hint != null) { ShowLine(hint, "hint:" + tag, false); return; }
        }

        string situation = PickSituation(pedestrian.personality, pedestrian.wasPickpocketed,
                                         LootHints.Carries(pedestrian, "Phone"));

        if (OllamaClient.Instance != null && OllamaClient.Instance.IsAvailable)
        {
            var p = pedestrian.personality;
            cooldownTimer = cooldown;
            string possessions = LootHints.DescribeForPrompt(pedestrian);
            OllamaClient.Instance.GenerateDialogue(p.displayName, p.occupation,
                p.temperament, p.backstory, situation, (llmLine) =>
            {
                // The LLM can still invent belongings — reject lines that don't match the loot
                bool ok = llmLine != null && LootHints.IsConsistent(llmLine, ItemsFor(situation));
                ShowLine(ok ? llmLine : PickBankLine(situation), situation, false);
            }, possessions);
        }
        else
        {
            ShowLine(PickBankLine(situation), situation, false);
        }
    }

    /// <summary>Items a line is checked against: "robbed" lines talk about what was taken.</summary>
    System.Collections.Generic.List<LootItem> ItemsFor(string situation)
        => situation == "robbed" ? pedestrian.stolenItems : pedestrian.carriedItems;

    /// <summary>A bank line for this situation that only mentions items the NPC really has (falls back to idle).</summary>
    string PickBankLine(string situation)
    {
        string temperament = pedestrian.personality.temperament;
        foreach (var s in new[] { situation, "idle" })
        {
            var items = ItemsFor(s);
            var ok = System.Array.FindAll(DialogueBank.GetLines(temperament, s),
                                          l => LootHints.IsConsistent(l, items));
            if (ok.Length > 0) return ok[Random.Range(0, ok.Length)];
        }
        return null;
    }

    /// <summary>
    /// Pick a dialogue situation weighted by vulnerability.
    /// High-vulnerability NPCs lean toward "worried"/"phone" (emotionally heavy).
    /// Post-theft NPCs strongly favor "robbed" lines.
    /// Phone calls only happen if the NPC actually carries a phone.
    /// </summary>
    static string PickSituation(NPCPersonality personality, bool wasPickpocketed, bool hasPhone)
    {
        // If already robbed, 60% chance of "robbed" line (the rest are normal)
        if (wasPickpocketed && Random.value < 0.6f)
            return "robbed";

        var available = DialogueBank.GetSituations(personality.temperament);
        if (available.Length == 0) return "idle";

        // Filter out "robbed" from normal rotation (only triggered above), and phone calls without a phone
        var filtered = System.Array.FindAll(available, s => s != "robbed" && (hasPhone || s != "phone"));
        if (filtered.Length == 0) filtered = new[] { "idle" };

        float vuln = personality.vulnerability;

        // High vulnerability (>0.6): 50% worried, 30% phone, 20% idle
        // Medium (0.3-0.6): 30% worried, 30% phone, 40% idle/other
        // Low (<0.3): 15% worried, 25% phone, 60% idle/bragging/other
        float roll = Random.value;
        string preferred;

        if (vuln > 0.6f)
            preferred = roll < 0.50f ? "worried" : roll < 0.80f ? "phone" : null;
        else if (vuln > 0.3f)
            preferred = roll < 0.30f ? "worried" : roll < 0.60f ? "phone" : null;
        else
            preferred = roll < 0.15f ? "worried" : roll < 0.40f ? "phone" : null;

        // No phone → the emotionally heavy beat becomes a worried thought instead of a call
        if (preferred == "phone" && !hasPhone) preferred = "worried";

        // Use preferred if it exists for this temperament, otherwise random from available
        if (preferred != null && System.Array.IndexOf(filtered, preferred) >= 0)
            return preferred;

        return filtered[Random.Range(0, filtered.Length)];
    }

    void ShowLine(string line, string situation = "unknown", bool isConversation = false)
    {
        if (line == null || line == lastSpokenLine) return;

        if (!uiBuilt) { BuildWorldUI(); uiBuilt = true; }
        lastSpokenLine = line;
        dialogueText.text = $"\"{line}\"";
        displayTimer = dialogueDuration;
        cooldownTimer = cooldown;
        playerNearTimer = 0f;
        currentLineOverhearable = true;
        currentLineHeard = false;
        if (situation == "phone") pedestrian.SetDistracted(dialogueDuration + 8f); // on a call → distracted

        // Research: full dialogue metadata
        if (pedestrian.personality != null)
        {
            EventLogger.Instance?.LogDialogue(
                pedestrian.personality.displayName, line, situation,
                pedestrian.personality.temperament,
                pedestrian.personality.vulnerability,
                isConversation);
        }
    }

    // ── NPC-to-NPC conversations ─────────────────────────────────

    bool InConversation => conversationPartner != null && currentConvo != null;

    bool TryStartConversation()
    {
        if (InConversation) return false;
        if (pedestrian.isCop) return false; // cops don't smalltalk

        // Find a nearby NPC who is also idle and not in a conversation
        foreach (var other in FindObjectsByType<NPCDialogue>(FindObjectsSortMode.None))
        {
            if (other == this || other.InConversation) continue;
            if (other.cooldownTimer > 0f) continue;
            if (other.pedestrian == null || other.pedestrian.personality == null) continue;
            if (other.pedestrian.isCop) continue; // cops don't smalltalk

            float d = Vector3.Distance(transform.position, other.transform.position);
            if (d > conversationRange) continue;

            // Start conversation (lines only mention items each speaker really carries)
            var convo = ConversationBank.Pick(pedestrian, other.pedestrian);
            StartConversation(other, convo);
            return true;
        }
        return false;
    }

    void StartConversation(NPCDialogue partner, string[][] convo)
    {
        // "I've been on the phone for an hour" — both speakers are zoned out (easier marks)
        if (ConversationBank.IsDistracted(convo))
        {
            pedestrian.SetDistracted(20f);
            partner.pedestrian?.SetDistracted(20f);
        }
        conversationPartner = partner;
        currentConvo = convo;
        currentLineIndex = 0;
        nextLineTimer = 0f;
        isInitiator = true;

        partner.conversationPartner = this;
        partner.currentConvo = convo;
        partner.currentLineIndex = 0;
        partner.isInitiator = false;

        // Show first line immediately (initiator speaks first)
        ShowConvoLine(convo[0][0], convo[0][1]);
    }

    void DriveConversation()
    {
        if (conversationPartner == null || currentConvo == null)
        {
            EndConversation();
            return;
        }

        // Check if partner walked away
        float d = Vector3.Distance(transform.position, conversationPartner.transform.position);
        if (d > conversationRange * 2f)
        {
            EndConversation();
            return;
        }

        nextLineTimer -= Time.deltaTime;
        if (nextLineTimer <= 0f)
        {
            currentLineIndex++;
            if (currentLineIndex >= currentConvo.Length)
            {
                EndConversation();
                return;
            }

            // Each line is [speakerA_line, speakerB_line]
            // If a line is empty, that speaker stays silent this beat
            ShowConvoLine(currentConvo[currentLineIndex][0], currentConvo[currentLineIndex][1]);
        }
    }

    void ShowConvoLine(string myLine, string partnerLine)
    {
        if (!string.IsNullOrEmpty(myLine))
        {
            if (!uiBuilt) { BuildWorldUI(); uiBuilt = true; }
            dialogueText.text = $"\"{myLine}\"";
            displayTimer = lineInterval + 0.5f;
            lastSpokenLine = myLine;
            if (canvasGroup != null) canvasGroup.alpha = 1f;
            currentLineOverhearable = true;
            currentLineHeard = false;

            // Research: conversation line with metadata
            if (pedestrian.personality != null)
                EventLogger.Instance?.LogDialogue(
                    pedestrian.personality.displayName, myLine, "conversation",
                    pedestrian.personality.temperament,
                    pedestrian.personality.vulnerability, true);
        }

        if (!string.IsNullOrEmpty(partnerLine) && conversationPartner != null)
        {
            conversationPartner.ShowReaction($"\"{partnerLine}\"", lineInterval + 0.5f, true);
            if (conversationPartner.pedestrian != null)
            {
                EventLogger.Instance?.LogDialogue(
                    conversationPartner.pedestrian.personality?.displayName ?? conversationPartner.name,
                    partnerLine, "conversation",
                    conversationPartner.pedestrian.personality?.temperament ?? "unknown",
                    conversationPartner.pedestrian.personality?.vulnerability ?? 0f, true);
            }
        }

        nextLineTimer = lineInterval;

        // Face each other
        if (conversationPartner != null)
        {
            Vector3 toPartner = (conversationPartner.transform.position - transform.position).normalized;
            toPartner.y = 0;
            if (toPartner.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(toPartner);
                conversationPartner.transform.rotation = Quaternion.LookRotation(-toPartner);
            }
        }
    }

    void EndConversation()
    {
        if (conversationPartner != null)
        {
            conversationPartner.conversationPartner = null;
            conversationPartner.currentConvo = null;
            conversationPartner.cooldownTimer = cooldown;
        }
        conversationPartner = null;
        currentConvo = null;
        cooldownTimer = cooldown;
        isInitiator = false;
    }

    // ── Reactions (forced bubbles) ────────────────────────────────

    /// <summary>
    /// Force-show a speech bubble (for reactions, warnings, conversations).
    /// Bypasses proximity/linger requirements.
    /// </summary>
    public void ShowReaction(string line, float duration = 5f, bool overhearable = false)
    {
        if (string.IsNullOrEmpty(line)) return;

        if (!uiBuilt)
        {
            BuildWorldUI();
            uiBuilt = true;
        }

        dialogueText.text = line;
        displayTimer = duration;
        cooldownTimer = cooldown;
        playerNearTimer = 0f;
        lastSpokenLine = line.Trim('"');
        currentLineOverhearable = overhearable; // shouted reactions/warnings are not eavesdropping
        currentLineHeard = false;

        if (canvasGroup != null)
            canvasGroup.alpha = 1f;
    }

    /// <summary>Player is within hearing range and the speech bubble is roughly on screen.</summary>
    bool PlayerCanHear()
    {
        if (playerTransform == null) return false;
        if (Vector3.Distance(playerTransform.position, transform.position) > hearingRange) return false;
        var cam = Camera.main;
        if (cam == null) return true;
        Vector3 bubble = transform.position + Vector3.up * textHeight;
        Vector3 toBubble = (bubble - cam.transform.position).normalized;
        return Vector3.Dot(cam.transform.forward, toBubble) > hearingViewDot;
    }

    public bool IsSpeaking => displayTimer > 0f;
    public string CurrentLine => lastSpokenLine;
}

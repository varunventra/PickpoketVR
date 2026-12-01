using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// End-of-session moral reflection. Shown after game over (before retry prompt).
/// Lists who you stole from, what they carried, their vulnerability level.
/// No judgment text — just the facts. Let the player draw conclusions.
/// </summary>
public class ReflectionUI : MonoBehaviour
{
    public static ReflectionUI Instance { get; private set; }

    GameObject panel;
    Text titleText;
    Text contentText;
    Text statsText;
    CanvasGroup canvasGroup;
    bool isShowing;
    float showDelay = 1.5f; // delay after game over before showing
    float showTimer;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        BuildUI();

        if (GameManager.Instance != null)
            GameManager.Instance.onGameOver.AddListener(OnGameOver);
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

        // Semi-transparent panel (lower portion of screen)
        panel = new GameObject("ReflectionPanel");
        panel.transform.SetParent(canvas.transform, false);
        var rt = panel.AddComponent<RectTransform>();
        // Lower half only — GameOverUI's title/score/[R] TRY AGAIN sit above y 0.55
        rt.anchorMin = new Vector2(0.05f, 0.03f);
        rt.anchorMax = new Vector2(0.95f, 0.50f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        canvasGroup = panel.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;

        var bg = panel.AddComponent<Image>();
        bg.color = new Color(0.02f, 0.02f, 0.05f, 0.9f);

        // Title
        var titleGO = new GameObject("ReflectionTitle");
        titleGO.transform.SetParent(panel.transform, false);
        var titleRT = titleGO.AddComponent<RectTransform>();
        titleRT.anchorMin = new Vector2(0.02f, 0.82f);
        titleRT.anchorMax = new Vector2(0.98f, 0.98f);
        titleRT.offsetMin = Vector2.zero;
        titleRT.offsetMax = Vector2.zero;
        titleText = titleGO.AddComponent<Text>();
        titleText.font = Font.CreateDynamicFontFromOSFont("Arial", 20);
        titleText.fontSize = 20;
        titleText.text = "What You Took. Who You Took It From.";
        titleText.color = new Color(0.7f, 0.7f, 0.75f);
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.fontStyle = FontStyle.Italic;

        // Scroll area for steal records
        var contentGO = new GameObject("ReflectionContent");
        contentGO.transform.SetParent(panel.transform, false);
        var contentRT = contentGO.AddComponent<RectTransform>();
        contentRT.anchorMin = new Vector2(0.03f, 0.15f);
        contentRT.anchorMax = new Vector2(0.70f, 0.80f);
        contentRT.offsetMin = Vector2.zero;
        contentRT.offsetMax = Vector2.zero;
        contentText = contentGO.AddComponent<Text>();
        contentText.font = Font.CreateDynamicFontFromOSFont("Arial", 15);
        contentText.fontSize = 15;
        contentText.resizeTextForBestFit = true; // shrink rather than cut off people at the bottom
        contentText.resizeTextMinSize = 10;
        contentText.resizeTextMaxSize = 15;
        contentText.supportRichText = true;
        contentText.color = new Color(0.85f, 0.85f, 0.85f, 0.9f);
        contentText.alignment = TextAnchor.UpperLeft;
        contentText.horizontalOverflow = HorizontalWrapMode.Wrap;
        contentText.verticalOverflow = VerticalWrapMode.Truncate;

        // Stats sidebar
        var statsGO = new GameObject("ReflectionStats");
        statsGO.transform.SetParent(panel.transform, false);
        var statsRT = statsGO.AddComponent<RectTransform>();
        statsRT.anchorMin = new Vector2(0.72f, 0.15f);
        statsRT.anchorMax = new Vector2(0.98f, 0.80f);
        statsRT.offsetMin = Vector2.zero;
        statsRT.offsetMax = Vector2.zero;

        var statsBg = statsGO.AddComponent<Image>();
        statsBg.color = new Color(0.08f, 0.08f, 0.12f, 0.7f);

        var statsLabelGO = new GameObject("StatsLabel");
        statsLabelGO.transform.SetParent(statsGO.transform, false);
        var statsLabelRT = statsLabelGO.AddComponent<RectTransform>();
        statsLabelRT.anchorMin = new Vector2(0.05f, 0.02f);
        statsLabelRT.anchorMax = new Vector2(0.95f, 0.98f);
        statsLabelRT.offsetMin = Vector2.zero;
        statsLabelRT.offsetMax = Vector2.zero;
        statsText = statsLabelGO.AddComponent<Text>();
        statsText.font = Font.CreateDynamicFontFromOSFont("Arial", 14);
        statsText.fontSize = 14;
        statsText.resizeTextForBestFit = true;
        statsText.resizeTextMinSize = 10;
        statsText.resizeTextMaxSize = 14;
        statsText.color = new Color(0.6f, 0.65f, 0.7f);
        statsText.alignment = TextAnchor.UpperLeft;
        statsText.horizontalOverflow = HorizontalWrapMode.Wrap;
        statsText.verticalOverflow = VerticalWrapMode.Truncate;

        // Divider line
        var dividerGO = new GameObject("Divider");
        dividerGO.transform.SetParent(panel.transform, false);
        var divRT = dividerGO.AddComponent<RectTransform>();
        divRT.anchorMin = new Vector2(0.05f, 0.12f);
        divRT.anchorMax = new Vector2(0.95f, 0.125f);
        divRT.offsetMin = Vector2.zero;
        divRT.offsetMax = Vector2.zero;
        var divImg = dividerGO.AddComponent<Image>();
        divImg.color = new Color(0.3f, 0.3f, 0.35f, 0.5f);
    }

    void OnGameOver()
    {
        showTimer = showDelay;
        isShowing = true;
        // Ensure reflection panel renders on top of GameOverUI
        if (panel != null)
            panel.transform.SetAsLastSibling();
        PopulateReflection();
    }

    void PopulateReflection()
    {
        var tracker = MoralTracker.Instance;
        if (tracker == null || tracker.stealHistory.Count == 0)
        {
            contentText.text = "You didn't steal anything this time.";
            statsText.text = "";
            return;
        }

        // One entry per PERSON (several steals from the same NPC are grouped)
        var people = new List<List<MoralTracker.StealRecord>>();
        foreach (var record in tracker.stealHistory)
        {
            var group = people.Find(g => g[0].target != null ? g[0].target == record.target : g[0].npcId == record.npcId);
            if (group == null) people.Add(group = new List<MoralTracker.StealRecord>());
            group.Add(record);
        }

        const int maxPeople = 4;
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < people.Count && i < maxPeople; i++)
        {
            var recs = people[i];
            var first = recs[0];
            sb.AppendLine($"<b>{first.npcName}</b>, {first.npcOccupation} <i>— {GetVulnerabilityLabel(first.vulnerability)}</i>");

            var took = new List<string>();
            // "Wallet ($149)" already carries its value; worthless items ("Car Keys", "Empty Wallet") get no "$0"
            foreach (var r in recs)
                took.Add(r.itemName.Contains("(") || r.itemValue <= 0 ? r.itemName : $"{r.itemName} (${r.itemValue})");
            sb.AppendLine($"   You took: {string.Join(", ", took)}");

            // Everything they had on them when the session started
            if (first.target != null && first.target.originalItems.Count > 0)
            {
                var carried = new List<string>();
                foreach (var it in first.target.originalItems) carried.Add(it.itemName);
                sb.AppendLine($"   They were carrying: {string.Join(", ", carried)}");
            }

            // Lines the player actually heard from this person (not their template backstory)
            var heard = tracker.GetHeardLines(first.target);
            if (heard.Count > 0)
            {
                int from = Mathf.Max(0, heard.Count - 2);
                for (int h = from; h < heard.Count; h++)
                    sb.AppendLine($"   You heard: \"{heard[h]}\"");
            }
            sb.AppendLine();
        }
        if (people.Count > maxPeople)
            sb.AppendLine($"...and {people.Count - maxPeople} more {(people.Count - maxPeople == 1 ? "person" : "people")}.");
        contentText.text = sb.ToString();

        // Stats
        var statsSB = new System.Text.StringBuilder();
        statsSB.AppendLine("SESSION");
        statsSB.AppendLine($"Attempts: {tracker.totalAttempts}");
        statsSB.AppendLine($"Steals: {tracker.totalSuccesses}");
        statsSB.AppendLine($"People robbed: {people.Count}");
        statsSB.AppendLine();
        statsSB.AppendLine($"Avg Vulnerability:");
        statsSB.AppendLine($"  {tracker.AverageVulnerability() * 100f:F0}%");
        statsSB.AppendLine();
        // Per person: had the player heard them speak before the FIRST theft from them?
        int listenedFirst = 0;
        foreach (var g in people) if (g[0].eavesdroppedFirst) listenedFirst++;
        float eavRate = people.Count > 0 ? (float)listenedFirst / people.Count : 0f;
        statsSB.AppendLine($"Listened to them first:");
        statsSB.AppendLine($"  {eavRate * 100f:F0}%");

        int vulnerableCount = 0;
        foreach (var g in people)
            if (g[0].vulnerability > 0.6f) vulnerableCount++;

        if (vulnerableCount > 0)
        {
            statsSB.AppendLine();
            statsSB.AppendLine($"Vulnerable people robbed:");
            statsSB.AppendLine($"  {vulnerableCount} of {people.Count}");
        }

        statsText.text = statsSB.ToString();
    }

    string GetVulnerabilityLabel(float v)
    {
        if (v >= 0.8f) return "Struggling. Every dollar counts.";
        if (v >= 0.6f) return "Getting by, barely.";
        if (v >= 0.4f) return "Working class. Bills to pay.";
        if (v >= 0.2f) return "Comfortable. Won't miss it much.";
        return "Wealthy. Won't even notice.";
    }

    void Update()
    {
        if (!isShowing || canvasGroup == null) return;

        if (showTimer > 0f)
        {
            showTimer -= Time.unscaledDeltaTime;
            return;
        }

        canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 1f, 1.5f * Time.unscaledDeltaTime);
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.onGameOver.RemoveListener(OnGameOver);
    }
}

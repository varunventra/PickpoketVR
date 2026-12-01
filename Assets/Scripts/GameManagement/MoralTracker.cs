using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Tracks moral/behavioral data about the player's stealing choices.
/// Used by ReflectionUI at game over and by the research data logger.
/// </summary>
public class MoralTracker : MonoBehaviour
{
    public static MoralTracker Instance { get; private set; }

    [System.Serializable]
    public class StealRecord
    {
        public string npcName;
        public string npcId;
        public string npcOccupation;
        public string npcBackstory;
        public float vulnerability;
        public string itemName;
        public int itemValue;
        public bool eavesdroppedFirst;
        public float timestamp;
        [System.NonSerialized] public Pedestrian target; // groups several steals from one person
    }

    public List<StealRecord> stealHistory = new List<StealRecord>();
    public int totalAttempts;
    public int totalSuccesses;

    // Lines the player actually heard, per NPC (close enough + bubble on screen — see NPCDialogue)
    readonly Dictionary<Pedestrian, List<string>> heardLines = new Dictionary<Pedestrian, List<string>>();
    const int MaxLinesPerNPC = 6;

    public IReadOnlyList<string> GetHeardLines(Pedestrian npc) =>
        npc != null && heardLines.TryGetValue(npc, out var l) ? l : (IReadOnlyList<string>)System.Array.Empty<string>();

    public bool HasHeard(Pedestrian npc) => npc != null && heardLines.ContainsKey(npc);

    // Lines heard while the player's hand is already going into the pocket don't count as "listening first"
    readonly HashSet<Pedestrian> listenedBeforeTheft = new HashSet<Pedestrian>();
    public bool ListenedBeforeTheft(Pedestrian npc) => npc != null && listenedBeforeTheft.Contains(npc);

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    /// <summary>
    /// Called by NPCDialogue when the player overhears an NPC.
    /// </summary>
    public void RecordEavesdrop(Pedestrian npc, string line)
    {
        if (npc == null || string.IsNullOrEmpty(line)) return;

        if (!heardLines.TryGetValue(npc, out var list))
            heardLines[npc] = list = new List<string>();
        if (!npc.beingPickpocketed && npc.stolenItems.Count == 0) listenedBeforeTheft.Add(npc);
        if (!list.Contains(line))
        {
            list.Add(line);
            if (list.Count > MaxLinesPerNPC) list.RemoveAt(0);
        }

        EventLogger.Instance?.LogEavesdrop(npc.personality?.displayName ?? npc.name, line, true);
        SessionSummary.Instance?.RecordEavesdrop();
    }

    /// <summary>
    /// Called when player begins a pickpocket attempt.
    /// </summary>
    public void RecordAttempt()
    {
        totalAttempts++;
        SessionSummary.Instance?.RecordAttempt();
    }

    /// <summary>
    /// Called when player successfully steals an item.
    /// </summary>
    public void RecordSteal(Pedestrian target, LootItem item)
    {
        if (target == null || item == null) return;

        totalSuccesses++;

        var record = new StealRecord
        {
            npcName = target.personality?.displayName ?? "Unknown",
            npcId = target.personality?.npcId ?? target.name,
            npcOccupation = target.personality?.occupation ?? "Unknown",
            npcBackstory = target.personality?.backstory ?? "",
            vulnerability = target.personality?.vulnerability ?? 0f,
            itemName = item.itemName,
            itemValue = item.value,
            eavesdroppedFirst = ListenedBeforeTheft(target), // heard THIS person before reaching for their pocket
            timestamp = Time.time,
            target = target
        };

        stealHistory.Add(record);

        EventLogger.Instance?.LogStealSuccess(record.npcName, item.itemName,
            item.value, item.weight, record.vulnerability);
        SessionSummary.Instance?.RecordSteal(record.vulnerability, item.value, record.eavesdroppedFirst);
    }

    /// <summary>
    /// Average vulnerability of all steal targets.
    /// </summary>
    public float AverageVulnerability()
    {
        if (stealHistory.Count == 0) return 0f;
        float sum = 0f;
        foreach (var r in stealHistory) sum += r.vulnerability;
        return sum / stealHistory.Count;
    }

    /// <summary>
    /// Fraction of steals where player eavesdropped first.
    /// </summary>
    public float EavesdropBeforeStealRate()
    {
        if (stealHistory.Count == 0) return 0f;
        int count = 0;
        foreach (var r in stealHistory)
            if (r.eavesdroppedFirst) count++;
        return (float)count / stealHistory.Count;
    }
}

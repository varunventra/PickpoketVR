using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// Keeps overheard dialogue honest about what an NPC actually carries.
///  - IsConsistent(): a line that implies an item (wallet, cash, watch, ring, phone, gun, keys…)
///    is only allowed if the NPC carries one of the matching items.
///  - GetHint(): an indirect line that hints at one real item (never names its value).
/// Eavesdropping is therefore a reliable — but indirect — information source.
/// </summary>
public static class LootHints
{
    /// <summary>Canonical tag for an item ("Wallet ($40)" / "Empty Wallet" → "Wallet").</summary>
    public static string Tag(LootItem item)
    {
        if (item == null || string.IsNullOrEmpty(item.itemName)) return null;
        string n = item.itemName;
        if (n.Contains("Wallet")) return "Wallet";
        return n;
    }

    // keyword pattern → item tags that satisfy it (any one is enough)
    static readonly (Regex pattern, string[] tags)[] Rules =
    {
        (new Regex(@"\b(wallet|purse|cards?)\b", RegexOptions.IgnoreCase),              new[] { "Wallet" }),
        (new Regex(@"\b(cash|money|bills|wad|paycheck|bonus|dollars?)\b", RegexOptions.IgnoreCase), new[] { "Cash", "Wallet" }),
        (new Regex(@"\bphones?\b", RegexOptions.IgnoreCase),                              new[] { "Phone" }),
        (new Regex(@"\bwatch\b", RegexOptions.IgnoreCase),                                new[] { "Watch" }),
        (new Regex(@"\b(ring|necklace|chain|jewel\w*|earrings?|bracelet)\b", RegexOptions.IgnoreCase), new[] { "Jewellery" }),
        (new Regex(@"\b(gun|pistol|revolver)\b", RegexOptions.IgnoreCase),                   new[] { "Gun" }),
        (new Regex(@"\b(keys|car keys)\b", RegexOptions.IgnoreCase),                       new[] { "Car Keys" }),
    };

    /// <summary>True if every item the line implies is present in <paramref name="items"/>.</summary>
    public static bool IsConsistent(string line, IEnumerable<LootItem> items)
    {
        if (string.IsNullOrEmpty(line)) return true;
        HashSet<string> have = null;
        foreach (var (pattern, tags) in Rules)
        {
            if (!pattern.IsMatch(line)) continue;
            if (have == null)
            {
                have = new HashSet<string>();
                if (items != null) foreach (var it in items) { var t = Tag(it); if (t != null) have.Add(t); }
            }
            bool ok = false;
            foreach (var t in tags) if (have.Contains(t)) { ok = true; break; }
            if (!ok) return false;
        }
        return true;
    }

    /// <summary>Does the NPC carry an item of this tag?</summary>
    public static bool Carries(Pedestrian ped, string tag)
    {
        if (ped == null) return false;
        foreach (var it in ped.carriedItems) if (Tag(it) == tag) return true;
        return false;
    }

    // Indirect hints — imply the item without naming value; some flavour per item.
    static readonly Dictionary<string, string[]> Hints = new Dictionary<string, string[]>
    {
        { "Cash", new[] {
            "*pats front pocket* Still there. Payday finally came through.",
            "Feels weird carrying paper again. Landlord won't take anything else.",
            "Pocket's thick today. Don't spend it all at once, you idiot." } },
        { "Wallet", new[] {
            "*checks back pocket* ...Okay. Okay, it's there.",
            "Back pocket's so full I sit crooked on the bus.",
            "Everything I own is in one fold of leather. Great plan." } },
        { "Phone", new[] {
            "*buzz* ...Not now. Back in the pocket you go.",
            "Eighty percent battery and it's barely noon. New record.",
            "If it rings one more time I'm throwing it in the fountain." } },
        { "Watch", new[] {
            "*glances at wrist* Late. Again.",
            "Every time I check the time, someone asks where I got it.",
            "Tick, tick, tick. You'd think something this expensive would run slower." } },
        { "Jewellery", new[] {
            "*touches neck* I keep checking it's still there. Nervous habit.",
            "It was my grandmother's. I'm terrified of the clasp breaking.",
            "Wearing it out was a mistake. Everyone's staring." } },
        { "Gun", new[] {
            "Feels heavier than it should today.",
            "*adjusts jacket* Nobody needs to see that.",
            "Nobody bothers me. Not with what I'm carrying." } },
        { "Drugs", new[] {
            "Gotta make the drop before four. Keep walking.",
            "If anyone asks, I'm just out for a stroll.",
            "Don't look at the cops. Don't look at the cops." } },
        { "Car Keys", new[] {
            "*jingle* At least I didn't lock them in the car this time.",
            "Level three? Four? Where did I park..." } },
    };

    /// <summary>
    /// An indirect hint about one item this NPC really carries, or null.
    /// <paramref name="hintedTag"/> is the item hinted at (for research logs).
    /// </summary>
    public static string GetHint(Pedestrian ped, out string hintedTag)
    {
        hintedTag = null;
        if (ped == null || ped.carriedItems.Count == 0) return null;

        var candidates = new List<string>();
        foreach (var it in ped.carriedItems)
        {
            var t = Tag(it);
            if (t != null && Hints.ContainsKey(t) && !candidates.Contains(t)) candidates.Add(t);
        }
        if (candidates.Count == 0) return null;

        hintedTag = candidates[Random.Range(0, candidates.Count)];
        var lines = Hints[hintedTag];
        return lines[Random.Range(0, lines.Length)];
    }

    /// <summary>Short possession list for the LLM prompt ("a watch, a phone").</summary>
    public static string DescribeForPrompt(Pedestrian ped)
    {
        if (ped == null || ped.carriedItems.Count == 0) return "nothing of note";
        var names = new List<string>();
        foreach (var it in ped.carriedItems)
        {
            var t = Tag(it);
            if (t != null && !names.Contains(t)) names.Add(t.ToLowerInvariant());
        }
        return string.Join(", ", names);
    }
}

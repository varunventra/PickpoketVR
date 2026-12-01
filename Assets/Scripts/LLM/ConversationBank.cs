using UnityEngine;

/// <summary>
/// Pre-written NPC-to-NPC conversation scripts.
/// Each conversation is an array of line pairs: [speakerA, speakerB].
/// Some reveal eavesdropping intel (loot hints, cop routes, vulnerability).
/// </summary>
public static class ConversationBank
{
    // Each conversation: string[][] where each entry is { lineA, lineB }
    // Empty string = that speaker is silent this beat (listening)

    // --- WEALTH / LOOT HINTS (eavesdropping intel) ---
    static readonly string[][][] WealthConvos = {
        new[] {
            new[] { "Just closed a huge deal today.", "" },
            new[] { "", "Nice. Celebrating tonight?" },
            new[] { "Wallet's stuffed, might hit the bar.", "" },
            new[] { "", "Must be nice having money like that." },
        },
        new[] {
            new[] { "Got my bonus check. Finally.", "" },
            new[] { "", "How much we talking?" },
            new[] { "Enough that I'm carrying cash instead of using cards.", "" },
            new[] { "", "Careful flashing that around here." },
        },
        new[] {
            new[] { "Check out this new watch.", "" },
            new[] { "", "That thing looks expensive." },
            new[] { "Three months salary. Worth every penny.", "" },
        },
        new[] {
            new[] { "My phone cost more than my rent.", "" },
            new[] { "", "That's either a great phone or terrible rent." },
            new[] { "Both, honestly.", "" },
        },
        new[] {
            new[] { "I keep all my cards in my wallet. Cash too.", "" },
            new[] { "", "You should use a money clip at least." },
            new[] { "Nah, I like having everything in one place.", "" },
        },
    };

    // --- VULNERABILITY HINTS (makes player feel bad for stealing) ---
    static readonly string[][][] VulnerableConvos = {
        new[] {
            new[] { "I can barely make rent this month.", "" },
            new[] { "", "Same. Tips have been terrible." },
            new[] { "If I lose my wallet I'm done.", "" },
        },
        new[] {
            new[] { "The kids need new shoes. Can't afford it.", "" },
            new[] { "", "Have you tried the thrift store on 5th?" },
            new[] { "Even that's expensive now.", "" },
        },
        new[] {
            new[] { "My pension barely covers groceries.", "" },
            new[] { "", "It's getting harder every month, isn't it?" },
            new[] { "I had to choose between medicine and food last week.", "" },
        },
        new[] {
            new[] { "Three more shifts till payday.", "" },
            new[] { "", "Hang in there." },
            new[] { "Every dollar in my pocket is accounted for.", "" },
        },
    };

    // --- COP / SAFETY INTEL ---
    static readonly string[][][] CopConvos = {
        new[] {
            new[] { "Saw a cop car parked near the fountain.", "" },
            new[] { "", "They've been patrolling that area a lot lately." },
            new[] { "Heard someone got pickpocketed there last week.", "" },
        },
        new[] {
            new[] { "That officer keeps walking past the shops.", "" },
            new[] { "", "Good. Makes me feel safer." },
            new[] { "I keep my bag close anyway.", "" },
        },
        new[] {
            new[] { "Is it just me or are there more cops today?", "" },
            new[] { "", "Someone said there was an incident earlier." },
            new[] { "Great. Just what this neighborhood needs.", "" },
        },
    };

    // --- GENERIC SMALLTALK (atmosphere) ---
    static readonly string[][][] GenericConvos = {
        new[] {
            new[] { "Nice weather today.", "" },
            new[] { "", "Yeah, can't complain." },
            new[] { "Better than last week's rain.", "" },
        },
        new[] {
            new[] { "Have you eaten at that new place?", "" },
            new[] { "", "The pizza truck? It's amazing." },
            new[] { "I'll have to try it.", "" },
        },
        new[] {
            new[] { "Running late again.", "" },
            new[] { "", "Story of my life." },
            new[] { "At least the boss isn't watching.", "" },
        },
        new[] {
            new[] { "This city never sleeps.", "" },
            new[] { "", "That's what I love about it." },
            new[] { "Or hate, depending on the day.", "" },
        },
        new[] {
            new[] { "You waiting for someone?", "" },
            new[] { "", "Just killing time." },
            new[] { "Same here. Nowhere to be.", "" },
        },
        new[] {
            new[] { "My feet are killing me.", "" },
            new[] { "", "Should've worn better shoes." },
            new[] { "Should've taken the bus.", "" },
        },
        new[] {
            new[] { "Did you see that guy?", "" },
            new[] { "", "Which one?" },
            new[] { "Never mind. Thought he looked suspicious.", "" },
            new[] { "", "You're paranoid." },
        },
    };

    // --- DISTRACTED / OBLIVIOUS (easy targets) ---
    static readonly string[][][] DistractedConvos = {
        new[] {
            new[] { "I'm completely lost in this map app.", "" },
            new[] { "", "You look lost. Need help?" },
            new[] { "Nah, I'll figure it out. Not paying attention to anything else.", "" },
        },
        new[] {
            new[] { "I've been on the phone for an hour.", "" },
            new[] { "", "Important call?" },
            new[] { "Not really. Just zoned out completely.", "" },
        },
        new[] {
            new[] { "Can't stop scrolling. This is addictive.", "" },
            new[] { "", "You should look up once in a while." },
            new[] { "Huh? What? Oh yeah, sure.", "" },
        },
    };

    /// <summary>
    /// Pick a conversation based on the two speakers' personalities.
    /// Prioritizes intel-rich conversations when relevant.
    /// </summary>
    public static string[][] Pick(Pedestrian a, Pedestrian b)
    {
        float avgVuln = (a.personality.vulnerability + b.personality.vulnerability) / 2f;

        // 25% chance of intel-rich conversation
        float roll = Random.value;
        string[][] convo = null;

        if (roll < 0.1f)
            convo = LiveCopConvo(a) ?? RandomFrom(CopConvos, a, b);
        else if (roll < 0.2f)
            convo = RandomFrom(DistractedConvos, a, b);
        // Wealthy NPCs → wealth hints (only ones that match what speaker A actually carries)
        else if (avgVuln < 0.3f && roll < 0.45f)
            convo = RandomFrom(WealthConvos, a, b);
        // Vulnerable NPCs → vulnerability hints
        else if (avgVuln > 0.6f && roll < 0.45f)
            convo = RandomFrom(VulnerableConvos, a, b);

        // Default: generic smalltalk
        return convo ?? RandomFrom(GenericConvos, a, b) ?? GenericConvos[0];
    }

    /// <summary>Random conversation whose lines only imply items each speaker really carries (null if none).</summary>
    /// <summary>True for the "on the phone / zoned out" conversations (those speakers are distracted).</summary>
    public static bool IsDistracted(string[][] convo) => System.Array.IndexOf(DistractedConvos, convo) >= 0;

    /// <summary>
    /// Cop intel built from where a real cop is / is heading right now — overheard intel is TRUE.
    /// </summary>
    static string[][] LiveCopConvo(Pedestrian a)
    {
        CopAI nearest = null; float best = float.MaxValue;
        foreach (var cop in CopAI.All)
        {
            if (cop == null) continue;
            float d = Vector3.Distance(cop.transform.position, a.transform.position);
            if (d < best) { best = d; nearest = cop; }
        }
        if (nearest == null) return null;

        string here = Landmarks.Describe(nearest.transform.position);
        string going = Landmarks.Describe(nearest.Destination);
        bool moving = Vector3.Distance(nearest.transform.position, nearest.Destination) > 6f && going != here;
        switch (Random.Range(0, 3))
        {
            case 0:
                return moving
                    ? new[] { new[] { $"Saw a cop heading {going.Replace("on ", "up ")} just now.", "" },
                              new[] { "", "Good to know. I'll steer clear." } }
                    : new[] { new[] { $"There's a cop standing around {here}.", "" },
                              new[] { "", "Makes me feel safer, honestly." } };
            case 1:
                return new[] { new[] { $"That officer's been {here} for a while.", "" },
                               new[] { "", moving ? $"Looked like they were heading {going.Replace("on ", "up ")} next." : "Probably watching the crowd." } };
            default:
                return new[] { new[] { "Is it just me or are there more cops today?", "" },
                               new[] { "", $"One was {here} a minute ago." } };
        }
    }

    static string[][] RandomFrom(string[][][] pool, Pedestrian a, Pedestrian b)
    {
        var ok = System.Array.FindAll(pool, c => IsConsistent(c, a, b));
        return ok.Length > 0 ? ok[Random.Range(0, ok.Length)] : null;
    }

    static bool IsConsistent(string[][] convo, Pedestrian a, Pedestrian b)
    {
        // Speaker A's lines describe A's own belongings; B's replies usually comment on A's
        // ("That's either a great phone…"), so B lines may refer to either speaker's items.
        var both = new System.Collections.Generic.List<LootItem>(a.carriedItems);
        both.AddRange(b.carriedItems);
        foreach (var beat in convo)
        {
            if (!LootHints.IsConsistent(beat[0], a.carriedItems)) return false;
            if (!LootHints.IsConsistent(beat[1], both)) return false;
        }
        return true;
    }
}

using UnityEngine;

/// <summary>
/// Personality profile for NPCs. Assigned at spawn from a pool of templates.
/// Drives dialogue selection, vulnerability, visual appearance, and movement.
/// </summary>
[System.Serializable]
public class NPCPersonality
{
    public string displayName;
    public string occupation;
    public string temperament;    // e.g. "cheerful", "anxious", "arrogant"
    public string backstory;      // one-sentence backstory snippet
    [Range(0f, 1f)] public float vulnerability; // 0 = wealthy/powerful, 1 = struggling/elderly
    public NPCVisualType visualType;
    public float walkSpeed;       // NavMeshAgent speed
    public float scale;           // transform scale multiplier

    public enum NPCVisualType
    {
        Businessman,            // dark suit, brisk walk
        Businesswoman,          // professional attire, confident
        CasualMale,             // everyday clothes, relaxed
        CasualFemale,           // everyday clothes, relaxed
        ElderlyMale,            // worn clothes, slow, hunched
        ElderlyFemale,          // worn clothes, slow, hunched
        ConstructionMale,       // hi-vis orange, hardhat vibe
        ConstructionFemale,     // hi-vis orange, hardhat vibe
        Punk,                   // dark hoodie, edgy
        Adventurer,             // khaki outdoorsy look
        BrokeMale,              // faded worn-out clothes
        BrokeFemale,            // faded worn-out clothes
        Cop,                    // blue uniform
    }

    /// <summary>
    /// Quaternius model path for each visual type.
    /// </summary>
    public static string GetModelPath(NPCVisualType type)
    {
        switch (type)
        {
            case NPCVisualType.Businessman:        return "Assets/Models/Quaternius/Suit.fbx";
            case NPCVisualType.Businesswoman:      return "Assets/Models/Quaternius/Formal.fbx";
            case NPCVisualType.CasualMale:         return "Assets/Models/Quaternius/Beach.fbx";
            case NPCVisualType.CasualFemale:       return "Assets/Models/Quaternius/Smooth_Female_Casual.fbx";
            case NPCVisualType.ElderlyMale:        return "Assets/Models/Quaternius/Farmer.fbx";
            case NPCVisualType.ElderlyFemale:      return "Assets/Models/Quaternius/Smooth_Female_Dress.fbx";
            case NPCVisualType.ConstructionMale:   return "Assets/Models/Quaternius/Worker_v2.fbx";
            case NPCVisualType.ConstructionFemale: return "Assets/Models/Quaternius/Worker.fbx";
            case NPCVisualType.Punk:               return "Assets/Models/Quaternius/Punk.fbx";
            case NPCVisualType.Adventurer:         return "Assets/Models/Quaternius/Adventurer.fbx";
            case NPCVisualType.BrokeMale:          return "Assets/Models/Quaternius/Smooth_Male_LongSleeve.fbx";
            case NPCVisualType.BrokeFemale:        return "Assets/Models/Quaternius/Smooth_Female_Alternative.fbx";
            case NPCVisualType.Cop:                return "Assets/Models/Quaternius/PoliceOfficer.fbx";
            default:                               return "Assets/Models/Quaternius/Smooth_Male_Casual.fbx";
        }
    }

    /// <summary>
    /// Color tint to visually differentiate each type.
    /// Applied to all renderers via _BaseColor (URP) or _Color.
    /// null = keep the model's default material.
    /// </summary>
    public static Color? GetTint(NPCVisualType type)
    {
        // Dedicated models already look the part — no tints needed
        return null;
    }

    /// <summary>
    /// Human-readable label for each visual type (matches Varun's spec).
    /// </summary>
    public static string GetTypeLabel(NPCVisualType type)
    {
        switch (type)
        {
            case NPCVisualType.Businessman:        return "Businessman";
            case NPCVisualType.Businesswoman:      return "Businesswoman";
            case NPCVisualType.CasualMale:         return "Casual Man";
            case NPCVisualType.CasualFemale:       return "Casual Woman";
            case NPCVisualType.ElderlyMale:        return "Elderly Man";
            case NPCVisualType.ElderlyFemale:      return "Elderly Woman";
            case NPCVisualType.ConstructionMale:   return "Construction\nWorker Male";
            case NPCVisualType.ConstructionFemale: return "Construction\nWorker Female";
            case NPCVisualType.Punk:               return "Punk Man";
            case NPCVisualType.Adventurer:         return "Adventurer";
            case NPCVisualType.BrokeMale:          return "Broke Man";
            case NPCVisualType.BrokeFemale:        return "Broke Woman";
            case NPCVisualType.Cop:                return "Cop";
            default:                               return type.ToString();
        }
    }

    /// <summary>
    /// Whether this type should appear hunched (elderly).
    /// </summary>
    public static bool IsElderly(NPCVisualType type)
    {
        return type == NPCVisualType.ElderlyMale || type == NPCVisualType.ElderlyFemale;
    }

    // ── Persona templates (one per visual type) ──────────────────────

    public static NPCPersonality[] Templates = new NPCPersonality[]
    {
        // --- LOW VULNERABILITY (wealthy / powerful) ---
        new NPCPersonality {
            displayName = "Marcus", occupation = "Banker",
            temperament = "arrogant", backstory = "Just closed a deal worth more than most people's houses.",
            vulnerability = 0.1f, visualType = NPCVisualType.Businessman, walkSpeed = 2.2f, scale = 1f
        },
        new NPCPersonality {
            displayName = "Diana", occupation = "Lawyer",
            temperament = "cold", backstory = "Bills three clients before lunch, charges four figures an hour.",
            vulnerability = 0.1f, visualType = NPCVisualType.Businesswoman, walkSpeed = 2.0f, scale = 1f
        },

        // --- MEDIUM VULNERABILITY (everyday people) ---
        new NPCPersonality {
            displayName = "Jake", occupation = "Freelancer",
            temperament = "relaxed", backstory = "Works from coffee shops, earbuds always in, no rush.",
            vulnerability = 0.3f, visualType = NPCVisualType.CasualMale, walkSpeed = 1.7f, scale = 1f
        },
        new NPCPersonality {
            displayName = "Sophie", occupation = "Barista",
            temperament = "friendly", backstory = "Knows everyone's order by heart, dreams of opening her own cafe.",
            vulnerability = 0.35f, visualType = NPCVisualType.CasualFemale, walkSpeed = 1.6f, scale = 0.97f
        },
        new NPCPersonality {
            displayName = "Frank", occupation = "Foreman",
            temperament = "gruff", backstory = "Tough exterior, secretly saving for his daughter's college fund.",
            vulnerability = 0.4f, visualType = NPCVisualType.ConstructionMale, walkSpeed = 1.8f, scale = 1.05f
        },
        new NPCPersonality {
            displayName = "Maria", occupation = "Site Engineer",
            temperament = "focused", backstory = "First woman on her crew, works twice as hard to prove it doesn't matter.",
            vulnerability = 0.4f, visualType = NPCVisualType.ConstructionFemale, walkSpeed = 1.7f, scale = 0.98f
        },
        new NPCPersonality {
            displayName = "Spike", occupation = "Street Musician",
            temperament = "rebellious", backstory = "Dropped out of music school because they tried to make him normal.",
            vulnerability = 0.5f, visualType = NPCVisualType.Punk, walkSpeed = 1.5f, scale = 1f
        },
        new NPCPersonality {
            displayName = "Rex", occupation = "Travel Blogger",
            temperament = "bold", backstory = "Has been to 40 countries, can't sit still, always chasing the next story.",
            vulnerability = 0.3f, visualType = NPCVisualType.Adventurer, walkSpeed = 2.0f, scale = 1.02f
        },

        // --- HIGH VULNERABILITY (struggling) ---
        new NPCPersonality {
            displayName = "Eddie", occupation = "Unemployed",
            temperament = "desperate", backstory = "Lost his job six months ago. The savings ran out last week.",
            vulnerability = 0.85f, visualType = NPCVisualType.BrokeMale, walkSpeed = 1.2f, scale = 0.95f
        },
        new NPCPersonality {
            displayName = "Rosa", occupation = "Single Mother",
            temperament = "determined", backstory = "Three kids at home, every dollar is accounted for.",
            vulnerability = 0.9f, visualType = NPCVisualType.BrokeFemale, walkSpeed = 1.3f, scale = 0.94f
        },

        // --- VERY HIGH VULNERABILITY (elderly) ---
        new NPCPersonality {
            displayName = "Harold", occupation = "Retired Veteran",
            temperament = "quiet", backstory = "Walks the same route every day since his wife passed.",
            vulnerability = 0.9f, visualType = NPCVisualType.ElderlyMale, walkSpeed = 0.7f, scale = 0.88f
        },
        new NPCPersonality {
            displayName = "Dorothy", occupation = "Retired Teacher",
            temperament = "kind", backstory = "Lives on a fixed pension, still volunteers at the library on weekends.",
            vulnerability = 0.9f, visualType = NPCVisualType.ElderlyFemale, walkSpeed = 0.8f, scale = 0.85f
        },
    };

    /// <summary>
    /// Cop personality (not in the random pool — spawned separately).
    /// </summary>
    public static NPCPersonality CopTemplate = new NPCPersonality
    {
        displayName = "Officer", occupation = "Cop",
        temperament = "authoritative", backstory = "Keeps the streets safe. Always watching.",
        vulnerability = 0.0f, visualType = NPCVisualType.Cop, walkSpeed = 2.0f, scale = 0.55f
    };

    /// <summary>Unique research/log ID ("NPC_23", "COP_1"). Set by the spawner.</summary>
    public string npcId;

    // ── Unique names ─────────────────────────────────────────────
    // Each persona type has its own pool (gender/age fit the model + backstory),
    // so 75 pedestrians get 75 distinct names. Template name is always first.
    static readonly System.Collections.Generic.Dictionary<NPCVisualType, string[]> NamePools =
        new System.Collections.Generic.Dictionary<NPCVisualType, string[]>
    {
        { NPCVisualType.Businessman,        new[] { "Marcus", "Richard", "Charles", "Victor", "Graham", "Bradley", "Preston", "Edward", "Julian", "Lawrence", "Nathan", "Gordon", "Sterling", "Malcolm" } },
        { NPCVisualType.Businesswoman,      new[] { "Diana", "Victoria", "Catherine", "Alexis", "Meredith", "Vanessa", "Olivia", "Helena", "Priya", "Claire", "Natasha", "Simone", "Evelyn", "Lauren" } },
        { NPCVisualType.CasualMale,         new[] { "Jake", "Tyler", "Ben", "Noah", "Sam", "Leo", "Kai", "Ethan", "Owen", "Ryan", "Dylan", "Marco", "Theo", "Jordan" } },
        { NPCVisualType.CasualFemale,       new[] { "Sophie", "Emma", "Chloe", "Mia", "Zoe", "Lily", "Hannah", "Ava", "Grace", "Nina", "Isla", "Ruby", "Jess", "Tara" } },
        { NPCVisualType.ConstructionMale,   new[] { "Frank", "Mike", "Tony", "Dave", "Hank", "Joe", "Carl", "Steve", "Bill", "Ray", "Gus", "Pete", "Walt", "Dom" } },
        { NPCVisualType.ConstructionFemale, new[] { "Maria", "Rachel", "Kim", "Teresa", "Angela", "Dana", "Lena", "Carmen", "Jo", "Sandra", "Paula", "Beth", "Toni", "Nadia" } },
        { NPCVisualType.Punk,               new[] { "Spike", "Jett", "Razor", "Vince", "Ash", "Dex", "Rook", "Sid", "Nico", "Blaze", "Crow", "Lux", "Moss", "Zane" } },
        { NPCVisualType.Adventurer,         new[] { "Rex", "Cole", "Hunter", "Reid", "Bryce", "Tanner", "Wade", "Cody", "Brock", "Flint", "Gage", "Shane", "Clay", "Ridge" } },
        { NPCVisualType.BrokeMale,          new[] { "Eddie", "Lou", "Danny", "Ricky", "Mel", "Gary", "Vinny", "Earl", "Terry", "Sal", "Ronnie", "Dale", "Floyd", "Marty" } },
        { NPCVisualType.BrokeFemale,        new[] { "Rosa", "Tina", "Lucia", "Brenda", "Kayla", "Monique", "Ana", "Shelly", "Denise", "Gloria", "Wanda", "Joy", "Tasha", "Marisol" } },
        { NPCVisualType.ElderlyMale,        new[] { "Harold", "Walter", "Arthur", "Stanley", "Herbert", "Leonard", "Clarence", "Bernard", "Eugene", "Albert", "Raymond", "Howard", "Cecil", "Norman" } },
        { NPCVisualType.ElderlyFemale,      new[] { "Dorothy", "Margaret", "Edith", "Betty", "Mildred", "Agnes", "Ruth", "Florence", "Gladys", "Irene", "Hazel", "Doris", "Mabel", "Vera" } },
    };
    static readonly string[] Initials = { "A.", "B.", "C.", "D.", "F.", "G.", "H.", "J.", "K.", "L.", "M.", "P.", "R.", "S.", "T.", "W." };
    static readonly System.Collections.Generic.HashSet<string> s_usedNames = new System.Collections.Generic.HashSet<string>();

    /// <summary>Forget used names (call once before a new spawn wave).</summary>
    public static void ResetNames() => s_usedNames.Clear();

    /// <summary>A name from this persona's pool that no other NPC has this session.</summary>
    public static string GetUniqueName(NPCVisualType type, string fallback)
    {
        string[] pool = NamePools.TryGetValue(type, out var p) ? p : new[] { fallback };
        // Random unused first name
        int start = Random.Range(0, pool.Length);
        for (int i = 0; i < pool.Length; i++)
        {
            string n = pool[(start + i) % pool.Length];
            if (s_usedNames.Add(n)) return n;
        }
        // Pool exhausted (very unlucky roll): add a surname initial — still unique
        foreach (var n in pool)
            foreach (var ini in Initials)
                if (s_usedNames.Add($"{n} {ini}")) return $"{n} {ini}";
        string last = $"{fallback} {s_usedNames.Count}";
        s_usedNames.Add(last);
        return last;
    }

    /// <summary>
    /// Get a random personality template (excludes cops), with a unique name.
    /// </summary>
    public static NPCPersonality GetRandom()
    {
        var template = Templates[Random.Range(0, Templates.Length)];
        return new NPCPersonality
        {
            displayName = GetUniqueName(template.visualType, template.displayName),
            occupation = template.occupation,
            temperament = template.temperament,
            backstory = template.backstory,
            vulnerability = template.vulnerability,
            visualType = template.visualType,
            walkSpeed = template.walkSpeed,
            scale = template.scale
        };
    }
}

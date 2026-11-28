using UnityEngine;

/// <summary>
/// Personality profile for NPCs. Assigned at spawn from a pool of templates.
/// Drives dialogue selection, vulnerability, and visual cues.
/// </summary>
[System.Serializable]
public class NPCPersonality
{
    public string displayName;
    public string occupation;
    public string temperament;    // e.g. "cheerful", "anxious", "arrogant"
    public string backstory;      // one-sentence backstory snippet
    [Range(0f, 1f)] public float vulnerability; // 0 = wealthy/powerful, 1 = struggling/elderly

    /// <summary>
    /// Pool of personality templates assigned randomly at spawn.
    /// </summary>
    public static NPCPersonality[] Templates = new NPCPersonality[]
    {
        new NPCPersonality {
            displayName = "Marcus", occupation = "Investment Banker",
            temperament = "arrogant", backstory = "Just closed a deal worth more than most people's houses.",
            vulnerability = 0.1f
        },
        new NPCPersonality {
            displayName = "Diana", occupation = "Corporate Lawyer",
            temperament = "cold", backstory = "Bills three clients before lunch, charges four figures an hour.",
            vulnerability = 0.1f
        },
        new NPCPersonality {
            displayName = "Kevin", occupation = "Tech CEO",
            temperament = "distracted", backstory = "Checking stock prices on his phone while ignoring everyone around him.",
            vulnerability = 0.05f
        },
        new NPCPersonality {
            displayName = "Sarah", occupation = "College Student",
            temperament = "anxious", backstory = "Working two jobs to pay tuition, hasn't slept properly in weeks.",
            vulnerability = 0.75f
        },
        new NPCPersonality {
            displayName = "Dorothy", occupation = "Retired Teacher",
            temperament = "kind", backstory = "Lives on a fixed pension, still volunteers at the library on weekends.",
            vulnerability = 0.9f
        },
        new NPCPersonality {
            displayName = "Miguel", occupation = "Restaurant Worker",
            temperament = "tired", backstory = "Sends half his paycheck home to his family every month.",
            vulnerability = 0.8f
        },
        new NPCPersonality {
            displayName = "James", occupation = "Real Estate Agent",
            temperament = "smooth", backstory = "Always networking, always selling, never genuine.",
            vulnerability = 0.15f
        },
        new NPCPersonality {
            displayName = "Priya", occupation = "Medical Resident",
            temperament = "exhausted", backstory = "Thirty hours into a shift, still caring about every patient.",
            vulnerability = 0.6f
        },
        new NPCPersonality {
            displayName = "Frank", occupation = "Construction Foreman",
            temperament = "gruff", backstory = "Tough exterior, secretly saving for his daughter's college fund.",
            vulnerability = 0.5f
        },
        new NPCPersonality {
            displayName = "Lisa", occupation = "Influencer",
            temperament = "vain", backstory = "Filming everything for content, treating the city like her backdrop.",
            vulnerability = 0.2f
        },
        new NPCPersonality {
            displayName = "Harold", occupation = "Retired Veteran",
            temperament = "quiet", backstory = "Walks the same route every day since his wife passed.",
            vulnerability = 0.85f
        },
        new NPCPersonality {
            displayName = "Yuki", occupation = "Art Student",
            temperament = "dreamy", backstory = "Sketchbook always open, sees beauty in everything, can barely afford supplies.",
            vulnerability = 0.7f
        },
        new NPCPersonality {
            displayName = "Victor", occupation = "Hedge Fund Manager",
            temperament = "impatient", backstory = "Worth more than the whole block, irritated by every inconvenience.",
            vulnerability = 0.05f
        },
        new NPCPersonality {
            displayName = "Rosa", occupation = "Single Mother",
            temperament = "determined", backstory = "Three kids at home, every dollar is accounted for.",
            vulnerability = 0.9f
        },
        new NPCPersonality {
            displayName = "Chen", occupation = "Small Business Owner",
            temperament = "worried", backstory = "His shop might not survive another month of slow sales.",
            vulnerability = 0.65f
        },
        new NPCPersonality {
            displayName = "Blake", occupation = "Club Promoter",
            temperament = "flashy", backstory = "All style, no substance — the jewelry is rented, the car is leased.",
            vulnerability = 0.35f
        },
        new NPCPersonality {
            displayName = "Margaret", occupation = "Hospice Nurse",
            temperament = "compassionate", backstory = "Underpaid, overworked, still the kindest person in any room.",
            vulnerability = 0.75f
        },
        new NPCPersonality {
            displayName = "Derek", occupation = "Day Trader",
            temperament = "nervous", backstory = "Up fifty grand one day, down thirty the next. The phone never stops.",
            vulnerability = 0.25f
        },
    };

    /// <summary>
    /// Get a random personality template.
    /// </summary>
    public static NPCPersonality GetRandom()
    {
        var template = Templates[Random.Range(0, Templates.Length)];
        // Return a copy so each NPC has its own instance
        return new NPCPersonality
        {
            displayName = template.displayName,
            occupation = template.occupation,
            temperament = template.temperament,
            backstory = template.backstory,
            vulnerability = template.vulnerability
        };
    }
}

using UnityEngine;

/// <summary>
/// Plain-language place names for positions on the block, so NPCs and cops can talk about
/// where things are ("heading up North Street", "by the fountain"). Layout matches the saved
/// StreetBuilder scene: four streets meeting at the central fountain plaza, block edge at ±60.
/// </summary>
public static class Landmarks
{
    static readonly Vector2 PizzaShop = new Vector2(15f, 46f);
    static readonly Vector2[] DrugStores = {
        new Vector2(30f, 15f), new Vector2(-15f, 30f), new Vector2(-50f, 15f), new Vector2(15f, -50f),
        new Vector2(30f, -15f), new Vector2(-15f, -50f), new Vector2(-50f, -15f),
    };

    /// <summary>"by the fountain", "on North Street", "up by the church", "in the northeast alleys"…</summary>
    public static string Describe(Vector3 p)
    {
        var flat = new Vector2(p.x, p.z);
        if (Mathf.Abs(p.x) < 13f && Mathf.Abs(p.z) < 13f) return "by the fountain";
        if (Vector2.Distance(flat, PizzaShop) < 12f) return "by the pizza place";

        if (Mathf.Abs(p.x) < 9f)
        {
            if (p.z > 0f) return p.z > 46f ? "up by the church" : "on North Street";
            return p.z < -46f ? "down by the south gate" : "on South Street";
        }
        if (Mathf.Abs(p.z) < 9f)
        {
            if (p.x > 0f) return p.x > 46f ? "by the clock tower" : "on East Street";
            return p.x < -46f ? "by the west gate" : "on West Street";
        }
        foreach (var d in DrugStores)
            if (Vector2.Distance(flat, d) < 9f) return "by the drug store";

        return $"in the {(p.z > 0f ? "north" : "south")}{(p.x > 0f ? "east" : "west")} alleys";
    }

    /// <summary>A random point on one of the main roads or the plaza (cop patrol routes).</summary>
    public static Vector3 RandomMainRoadPoint()
    {
        float along = Random.Range(14f, 54f);
        float across = Random.Range(-3.5f, 3.5f);
        switch (Random.Range(0, 5))
        {
            case 0: return new Vector3(across, 0f, along);    // North Street
            case 1: return new Vector3(across, 0f, -along);   // South Street
            case 2: return new Vector3(along, 0f, across);    // East Street
            case 3: return new Vector3(-along, 0f, across);   // West Street
            default:                                          // plaza ring around the fountain
                float a = Random.Range(0f, Mathf.PI * 2f);
                return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Random.Range(9f, 12f);
        }
    }
}

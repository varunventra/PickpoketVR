using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

/// <summary>
/// Manages attraction points in the scene that NPCs navigate toward.
/// Each point has a type, density weight, and linger time.
/// NPCs pick destinations based on personality affinity to point types.
/// </summary>
public class WaypointManager : MonoBehaviour
{
    public static WaypointManager Instance { get; private set; }

    public enum PointType
    {
        Landmark,    // Fountain, church, clock tower — tourists, idle wanderers
        ShopFront,   // Outside shops — business types, shoppers
        BenchArea,   // Near benches — elderly, students, parents
        Sidewalk,    // General walking paths — everyone
        FoodArea,    // Near pizza truck, food stalls — workers, students
    }

    [System.Serializable]
    public class AttractionPoint
    {
        public Vector3 position;
        public PointType type;
        [Range(0.1f, 3f)] public float densityWeight; // higher = more NPCs attracted
        public float lingerMin;  // seconds to stay
        public float lingerMax;
        public float radius;    // NPCs pick random spot within this radius

        public AttractionPoint(Vector3 pos, PointType type, float weight, float lingerMin, float lingerMax, float radius = 3f)
        {
            this.position = pos;
            this.type = type;
            this.densityWeight = weight;
            this.lingerMin = lingerMin;
            this.lingerMax = lingerMax;
            this.radius = radius;
        }
    }

    public List<AttractionPoint> points = new List<AttractionPoint>();

    void Awake()
    {
        Instance = this;
        if (points.Count == 0)
            BuildDefaultPoints();
    }

    // City boundary — NPCs must stay within this distance from center
    public const float BOUNDARY = 55f;

    void BuildDefaultPoints()
    {
        // === LANDMARKS (high density, long linger) ===
        points.Add(new AttractionPoint(new Vector3(0, 0, 0), PointType.Landmark, 2.5f, 5f, 15f, 6f));       // Fountain — center hub
        points.Add(new AttractionPoint(new Vector3(0, 0, 50), PointType.Landmark, 1.5f, 4f, 10f, 5f));      // Church
        points.Add(new AttractionPoint(new Vector3(50, 0, 0), PointType.Landmark, 1.5f, 4f, 10f, 5f));      // Clock Tower

        // === SHOP FRONTS (medium density, medium linger) ===
        // North side shops
        points.Add(new AttractionPoint(new Vector3(15, 0, 27), PointType.ShopFront, 1.2f, 3f, 8f, 3f));
        points.Add(new AttractionPoint(new Vector3(15, 0, 45), PointType.ShopFront, 1.0f, 3f, 8f, 3f));
        // East side shops
        points.Add(new AttractionPoint(new Vector3(30, 0, 15), PointType.ShopFront, 1.2f, 3f, 8f, 3f));
        points.Add(new AttractionPoint(new Vector3(43, 0, 15), PointType.ShopFront, 1.0f, 3f, 8f, 3f));
        // South side shops
        points.Add(new AttractionPoint(new Vector3(15, 0, -39), PointType.ShopFront, 1.0f, 3f, 8f, 3f));
        points.Add(new AttractionPoint(new Vector3(15, 0, -48), PointType.ShopFront, 1.0f, 3f, 8f, 3f));
        points.Add(new AttractionPoint(new Vector3(30, 0, -15), PointType.ShopFront, 1.2f, 3f, 8f, 3f));
        points.Add(new AttractionPoint(new Vector3(43, 0, -15), PointType.ShopFront, 1.0f, 3f, 8f, 3f));
        // West side shops
        points.Add(new AttractionPoint(new Vector3(-15, 0, 30), PointType.ShopFront, 1.2f, 3f, 8f, 3f));
        points.Add(new AttractionPoint(new Vector3(-15, 0, 43), PointType.ShopFront, 1.0f, 3f, 8f, 3f));
        points.Add(new AttractionPoint(new Vector3(-39, 0, 15), PointType.ShopFront, 1.0f, 3f, 8f, 3f));
        points.Add(new AttractionPoint(new Vector3(-48, 0, 15), PointType.ShopFront, 1.0f, 3f, 8f, 3f));
        points.Add(new AttractionPoint(new Vector3(-15, 0, -39), PointType.ShopFront, 1.0f, 3f, 8f, 3f));
        points.Add(new AttractionPoint(new Vector3(-15, 0, -48), PointType.ShopFront, 1.0f, 3f, 8f, 3f));
        points.Add(new AttractionPoint(new Vector3(-39, 0, -15), PointType.ShopFront, 1.0f, 3f, 8f, 3f));
        points.Add(new AttractionPoint(new Vector3(-48, 0, -15), PointType.ShopFront, 1.0f, 3f, 8f, 3f));

        // === BENCH AREAS (low density, long linger — elderly, students sit) ===
        points.Add(new AttractionPoint(new Vector3(8.5f, 0, 0), PointType.BenchArea, 0.8f, 8f, 20f, 2f));
        points.Add(new AttractionPoint(new Vector3(0, 0, 8.5f), PointType.BenchArea, 0.8f, 8f, 20f, 2f));
        points.Add(new AttractionPoint(new Vector3(-8.5f, 0, 0), PointType.BenchArea, 0.8f, 8f, 20f, 2f));
        points.Add(new AttractionPoint(new Vector3(0, 0, -8.5f), PointType.BenchArea, 0.8f, 8f, 20f, 2f));
        points.Add(new AttractionPoint(new Vector3(14, 0, 13), PointType.BenchArea, 0.7f, 8f, 20f, 2f));
        points.Add(new AttractionPoint(new Vector3(-14, 0, 13), PointType.BenchArea, 0.7f, 8f, 20f, 2f));
        points.Add(new AttractionPoint(new Vector3(14, 0, -15), PointType.BenchArea, 0.7f, 8f, 20f, 2f));
        points.Add(new AttractionPoint(new Vector3(-14, 0, -15), PointType.BenchArea, 0.7f, 8f, 20f, 2f));

        // === FOOD AREAS (medium-high density, medium linger) ===
        // Near shop clusters that could be food spots
        points.Add(new AttractionPoint(new Vector3(15, 0, 36), PointType.FoodArea, 1.8f, 4f, 12f, 4f));
        points.Add(new AttractionPoint(new Vector3(-15, 0, 36), PointType.FoodArea, 1.5f, 4f, 12f, 4f));

        // === SIDEWALK WAYPOINTS (everyone walks through these) ===
        // Inner ring around fountain
        points.Add(new AttractionPoint(new Vector3(12, 0, 0), PointType.Sidewalk, 0.5f, 0f, 2f, 2f));
        points.Add(new AttractionPoint(new Vector3(-12, 0, 0), PointType.Sidewalk, 0.5f, 0f, 2f, 2f));
        points.Add(new AttractionPoint(new Vector3(0, 0, 12), PointType.Sidewalk, 0.5f, 0f, 2f, 2f));
        points.Add(new AttractionPoint(new Vector3(0, 0, -12), PointType.Sidewalk, 0.5f, 0f, 2f, 2f));
        // Mid ring
        points.Add(new AttractionPoint(new Vector3(25, 0, 25), PointType.Sidewalk, 0.4f, 0f, 1f, 3f));
        points.Add(new AttractionPoint(new Vector3(-25, 0, 25), PointType.Sidewalk, 0.4f, 0f, 1f, 3f));
        points.Add(new AttractionPoint(new Vector3(25, 0, -25), PointType.Sidewalk, 0.4f, 0f, 1f, 3f));
        points.Add(new AttractionPoint(new Vector3(-25, 0, -25), PointType.Sidewalk, 0.4f, 0f, 1f, 3f));
        // Outer ring
        points.Add(new AttractionPoint(new Vector3(40, 0, 0), PointType.Sidewalk, 0.3f, 0f, 1f, 3f));
        points.Add(new AttractionPoint(new Vector3(-40, 0, 0), PointType.Sidewalk, 0.3f, 0f, 1f, 3f));
        points.Add(new AttractionPoint(new Vector3(0, 0, 40), PointType.Sidewalk, 0.3f, 0f, 1f, 3f));
        points.Add(new AttractionPoint(new Vector3(0, 0, -40), PointType.Sidewalk, 0.3f, 0f, 1f, 3f));
    }

    /// <summary>
    /// Pick a destination for an NPC based on personality affinity.
    /// Returns the chosen point and a NavMesh-valid position within its radius.
    /// </summary>
    public AttractionPoint PickDestination(NPCPersonality personality, Vector3 currentPos)
    {
        float totalWeight = 0f;
        var weights = new float[points.Count];

        for (int i = 0; i < points.Count; i++)
        {
            var p = points[i];
            float w = p.densityWeight;

            // Personality affinity multiplier
            w *= GetAffinity(personality.visualType, p.type);

            // Distance bias — slightly prefer closer points (don't walk across entire map every time)
            float dist = Vector3.Distance(currentPos, p.position);
            if (dist < 10f) w *= 0.3f;  // avoid picking the spot you're already at
            else if (dist < 30f) w *= 1.2f;  // prefer medium-distance
            else w *= 0.8f;  // slight penalty for far away

            weights[i] = w;
            totalWeight += w;
        }

        // Weighted random selection
        float roll = Random.value * totalWeight;
        float cumulative = 0f;
        for (int i = 0; i < points.Count; i++)
        {
            cumulative += weights[i];
            if (roll <= cumulative)
                return points[i];
        }

        return points[points.Count - 1];
    }

    /// <summary>
    /// Get a NavMesh-valid position near an attraction point.
    /// </summary>
    public bool GetNavMeshPosition(AttractionPoint point, out Vector3 result)
    {
        Vector3 randomOffset = Random.insideUnitSphere * point.radius;
        randomOffset.y = 0;
        Vector3 target = point.position + randomOffset;

        // Clamp to city boundary
        target.x = Mathf.Clamp(target.x, -BOUNDARY, BOUNDARY);
        target.z = Mathf.Clamp(target.z, -BOUNDARY, BOUNDARY);

        if (NavMesh.SamplePosition(target, out NavMeshHit hit, point.radius + 2f, NavMesh.AllAreas))
        {
            result = hit.position;
            // Double-check boundary after NavMesh sampling
            result.x = Mathf.Clamp(result.x, -BOUNDARY, BOUNDARY);
            result.z = Mathf.Clamp(result.z, -BOUNDARY, BOUNDARY);
            return true;
        }
        result = point.position;
        return false;
    }

    float GetAffinity(NPCPersonality.NPCVisualType type, PointType pointType)
    {
        switch (type)
        {
            case NPCPersonality.NPCVisualType.Businessman:
            case NPCPersonality.NPCVisualType.Businesswoman:
                if (pointType == PointType.ShopFront) return 2f;
                if (pointType == PointType.Sidewalk) return 1.5f;
                if (pointType == PointType.BenchArea) return 0.3f;
                return 1f;

            case NPCPersonality.NPCVisualType.Adventurer:
                if (pointType == PointType.Landmark) return 3f;
                if (pointType == PointType.ShopFront) return 1.5f;
                if (pointType == PointType.FoodArea) return 1.5f;
                return 1f;

            case NPCPersonality.NPCVisualType.Punk:
                if (pointType == PointType.FoodArea) return 2.5f;
                if (pointType == PointType.BenchArea) return 2f;
                if (pointType == PointType.Landmark) return 1.5f;
                return 1f;

            case NPCPersonality.NPCVisualType.ConstructionMale:
            case NPCPersonality.NPCVisualType.ConstructionFemale:
                if (pointType == PointType.FoodArea) return 2f;
                if (pointType == PointType.Sidewalk) return 1.5f;
                if (pointType == PointType.BenchArea) return 0.5f;
                return 1f;

            case NPCPersonality.NPCVisualType.ElderlyMale:
            case NPCPersonality.NPCVisualType.ElderlyFemale:
                if (pointType == PointType.BenchArea) return 3f;
                if (pointType == PointType.Landmark) return 1.5f;
                if (pointType == PointType.Sidewalk) return 0.5f;
                return 0.8f;

            case NPCPersonality.NPCVisualType.BrokeMale:
            case NPCPersonality.NPCVisualType.BrokeFemale:
                if (pointType == PointType.BenchArea) return 2f;
                if (pointType == PointType.FoodArea) return 1.5f;
                if (pointType == PointType.ShopFront) return 1.5f;
                return 1f;

            case NPCPersonality.NPCVisualType.Cop:
                if (pointType == PointType.Sidewalk) return 2f;
                if (pointType == PointType.Landmark) return 1.5f;
                return 1f;

            default: // CasualMale, CasualFemale
                return 1f;
        }
    }
}

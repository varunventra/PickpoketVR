using UnityEngine;

/// <summary>
/// Pseudo-haptic feedback system: creates the illusion of physical resistance
/// through visual manipulation of the virtual hand.
///
/// Techniques:
/// 1. C/D Ratio — during Reaching, virtual hand moves slower than input (ratio < 1)
/// 2. Withdrawal Resistance — during Withdrawing, hand speed scales with item weight
/// 3. Hand Scale Distortion — hand shrinks in pocket, lerps back during withdrawal
/// 4. Anxiety Tremor — Perlin noise shake scaled by detection level
/// 5. Weight Dip — heavy items cause downward hand offset during withdrawal
/// </summary>
public class PseudoHaptics : MonoBehaviour
{
    public static PseudoHaptics Instance { get; private set; }

    [Header("C/D Ratio (< 1 = resistance)")]
    [Range(0.2f, 1f)] public float reachCDRatio = 0.6f;
    [Range(0.2f, 1f)] public float withdrawBaseCDRatio = 0.7f;

    [Header("Hand Scale Distortion")]
    [Range(0.7f, 1f)] public float inPocketScale = 0.85f;
    public float scaleTransitionSpeed = 3f;

    [Header("Anxiety Tremor")]
    public float maxTremorAmplitude = 0.02f;
    public float tremorFrequency = 8f;
    [Tooltip("Detection level (0-1) below which tremor is zero")]
    public float tremorThreshold = 0.3f;

    [Header("Weight Dip")]
    public float maxWeightDip = 0.06f;

    // Runtime state
    float currentHandScale = 1f;
    float targetHandScale = 1f;
    float tremorTime;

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
    /// Apply C/D ratio to a lerp parameter during the Reaching phase.
    /// Input: raw progress (0-1). Output: modified progress (slower).
    /// </summary>
    public float ApplyReachCDRatio(float rawProgress)
    {
        return rawProgress * reachCDRatio;
    }

    /// <summary>
    /// Apply withdrawal resistance based on item weight.
    /// weight: 0 (light) to 1 (heavy). Returns modified progress.
    /// </summary>
    public float ApplyWithdrawResistance(float rawProgress, float itemWeight)
    {
        float weightedRatio = Mathf.Lerp(1f, withdrawBaseCDRatio, itemWeight);
        return rawProgress * weightedRatio;
    }

    /// <summary>
    /// Get the target hand scale for the current pickpocket state.
    /// </summary>
    public float GetHandScale(PickpocketHand.PickpocketState state, float withdrawProgress)
    {
        switch (state)
        {
            case PickpocketHand.PickpocketState.InPocket:
                targetHandScale = inPocketScale;
                break;
            case PickpocketHand.PickpocketState.Withdrawing:
                targetHandScale = Mathf.Lerp(inPocketScale, 1f, withdrawProgress);
                break;
            default:
                targetHandScale = 1f;
                break;
        }

        currentHandScale = Mathf.Lerp(currentHandScale, targetHandScale, scaleTransitionSpeed * Time.deltaTime);
        return currentHandScale;
    }

    /// <summary>
    /// Get tremor offset based on current detection level.
    /// Returns a small world-space offset to add to hand position.
    /// </summary>
    public Vector3 GetTremorOffset()
    {
        if (DetectionManager.Instance == null) return Vector3.zero;

        float detectionNorm = DetectionManager.Instance.detectionLevel / DetectionManager.Instance.gameOverThreshold;
        if (detectionNorm < tremorThreshold) return Vector3.zero;

        // Remap detection from threshold..1 to 0..1
        float tremorIntensity = (detectionNorm - tremorThreshold) / (1f - tremorThreshold);
        float amplitude = tremorIntensity * maxTremorAmplitude;

        tremorTime += Time.deltaTime * tremorFrequency;

        // Use Perlin noise for organic feel (3 axes, offset seeds)
        float x = (Mathf.PerlinNoise(tremorTime, 0f) - 0.5f) * 2f * amplitude;
        float y = (Mathf.PerlinNoise(0f, tremorTime + 100f) - 0.5f) * 2f * amplitude;
        float z = (Mathf.PerlinNoise(tremorTime + 200f, tremorTime) - 0.5f) * 2f * amplitude;

        return new Vector3(x, y, z);
    }

    /// <summary>
    /// Get Y-axis dip for heavy items during withdrawal.
    /// weight: 0-1, withdrawProgress: 0-1
    /// </summary>
    public float GetWeightDip(float itemWeight, float withdrawProgress)
    {
        // Dip is strongest at start of withdrawal, fades as hand comes out
        float dipCurve = 1f - withdrawProgress;
        dipCurve *= dipCurve; // quadratic falloff
        return -itemWeight * maxWeightDip * dipCurve;
    }

    /// <summary>
    /// Apply vulnerability-based resistance modifier.
    /// Higher vulnerability = more resistance, more tremor.
    /// </summary>
    public float GetVulnerabilityModifier(float vulnerability)
    {
        // 0 vulnerability = 1.0 (no extra resistance)
        // 1 vulnerability = 0.5 (much harder to steal)
        return Mathf.Lerp(1f, 0.5f, vulnerability);
    }
}

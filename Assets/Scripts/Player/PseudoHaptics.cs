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

    [Header("Vulnerability (moral coupling) — felt, never shown")]
    [Tooltip("C/D ratios (reach, in-pocket, withdraw) drop by this fraction at vulnerability 1 → more resistance, longer pull")]
    [Range(0f, 0.6f)] public float vulnerabilityResistance = 0.3f;
    [Tooltip("Fraction of max tremor present even at zero detection, at vulnerability 1")]
    [Range(0f, 1f)] public float vulnerabilityBaseTremor = 0.35f;
    [Tooltip("Extra in-pocket hand shrink at vulnerability 1")]
    [Range(0f, 0.15f)] public float vulnerabilityExtraShrink = 0.07f;

    // Runtime state
    float currentHandScale = 1f;
    float targetHandScale = 1f;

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
    public float GetHandScale(PickpocketHand.PickpocketState state, float withdrawProgress, float vulnerability = 0f)
    {
        float pocketScale = inPocketScale - vulnerabilityExtraShrink * Mathf.Clamp01(vulnerability);
        switch (state)
        {
            case PickpocketHand.PickpocketState.InPocket:
                targetHandScale = pocketScale;
                break;
            case PickpocketHand.PickpocketState.Withdrawing:
                targetHandScale = Mathf.Lerp(pocketScale, 1f, withdrawProgress);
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
    public Vector3 GetTremorOffset(float vulnerabilityBoost = 0f)
    {
        if (DetectionManager.Instance == null) return Vector3.zero;

        float v = Mathf.Clamp01(vulnerabilityBoost);
        float detectionNorm = DetectionManager.Instance.detectionLevel / DetectionManager.Instance.gameOverThreshold;
        // Moral coupling: vulnerability lowers the tremor threshold and boosts amplitude
        float effectiveThreshold = Mathf.Lerp(tremorThreshold, tremorThreshold * 0.5f, v);

        float detectionAmplitude = 0f;
        if (detectionNorm >= effectiveThreshold)
        {
            // Remap detection from threshold..1 to 0..1; vulnerability adds up to 50% more
            float tremorIntensity = (detectionNorm - effectiveThreshold) / (1f - effectiveThreshold);
            detectionAmplitude = tremorIntensity * maxTremorAmplitude * (1f + v * 0.5f);
        }
        // Robbing someone vulnerable: a faint unsteadiness even when nobody is watching
        float baselineAmplitude = v * vulnerabilityBaseTremor * maxTremorAmplitude;

        float amplitude = Mathf.Max(detectionAmplitude, baselineAmplitude);
        if (amplitude <= 0f) return Vector3.zero;

        // Time-based (not accumulated) so extra calls, e.g. logging, don't speed the tremor up
        float tremorTime = Time.time * tremorFrequency;

        // Use Perlin noise for organic feel (3 axes, offset seeds)
        float x = (Mathf.PerlinNoise(tremorTime, 0f) - 0.5f) * 2f * amplitude;
        float y = (Mathf.PerlinNoise(0f, tremorTime + 100f) - 0.5f) * 2f * amplitude;
        float z = (Mathf.PerlinNoise(tremorTime + 200f, tremorTime) - 0.5f) * 2f * amplitude;

        return new Vector3(x, y, z);
    }

    [Header("Item Feel")]
    [Tooltip("Car keys: amplitude (m) of the jingle stutter during withdrawal")]
    public float keyStutterAmplitude = 0.007f;
    public float keyStutterFrequency = 11f;

    /// <summary>
    /// Per-item haptic personality on top of the weight dip. Car keys "jingle": short irregular
    /// hitches while you pull them out. Returns a world-space offset for the visible hand.
    /// </summary>
    public Vector3 GetItemFeel(string itemName, float withdrawProgress, Vector3 right)
    {
        if (string.IsNullOrEmpty(itemName) || !itemName.Contains("Keys")) return Vector3.zero;
        // Jingle rhythm: a short burst of fast hitches every ~0.55 s, quiet in between
        float cycle = Mathf.Repeat(Time.time, 0.55f);
        if (cycle > 0.22f) return Vector3.zero;
        float jig = Mathf.Sin(cycle * keyStutterFrequency * Mathf.PI * 4f);
        float fade = 1f - withdrawProgress * 0.6f;
        return (Vector3.down * Mathf.Abs(jig) + right * jig * 0.5f) * keyStutterAmplitude * fade;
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
    /// Vulnerability C/D multiplier: 1 at vulnerability 0, (1 - vulnerabilityResistance) at 1.
    /// Multiplies every C/D ratio during a steal — the hand feels heavier on vulnerable targets.
    /// </summary>
    public float GetVulnerabilityModifier(float vulnerability)
    {
        return Mathf.Lerp(1f, 1f - vulnerabilityResistance, Mathf.Clamp01(vulnerability));
    }
}

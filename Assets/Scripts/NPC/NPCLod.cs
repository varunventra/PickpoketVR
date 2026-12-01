using UnityEngine;

/// <summary>
/// LOD system for NPCs. Reduces animation/behavior cost based on distance to player.
/// Full: <15m — animator always animates
/// Simplified: 15-30m — animator culls transform updates when off-screen
/// Frozen: >30m — animator disabled
/// </summary>
public class NPCLod : MonoBehaviour
{
    public enum LodLevel { Full, Simplified, Frozen }
    public LodLevel currentLod = LodLevel.Full;

    static Transform playerTransform;
    static float nextPlayerLookup;

    Animator anim;
    float checkInterval;
    float nextCheck;

    void Start()
    {
        anim = GetComponentInChildren<Animator>();

        // Stagger LOD checks across NPCs so they don't all check on the same frame
        checkInterval = Random.Range(0.3f, 0.5f);
        nextCheck = Random.Range(0f, checkInterval);
    }

    void Update()
    {
        if (Time.time < nextCheck) return;
        nextCheck = Time.time + checkInterval;

        // Cache player transform lookup
        if (playerTransform == null && Time.time > nextPlayerLookup)
        {
            var xr = FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
            if (xr != null) playerTransform = xr.transform;
            nextPlayerLookup = Time.time + 2f;
        }

        if (playerTransform == null) return;

        float dist = Vector3.Distance(transform.position, playerTransform.position);
        LodLevel newLod;

        if (dist < 15f)
            newLod = LodLevel.Full;
        else if (dist < 30f)
            newLod = LodLevel.Simplified;
        else
            newLod = LodLevel.Frozen;

        if (newLod != currentLod)
            ApplyLod(newLod);
    }

    void ApplyLod(LodLevel lod)
    {
        currentLod = lod;

        switch (lod)
        {
            case LodLevel.Full:
                if (anim) { anim.enabled = true; anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; }
                break;

            case LodLevel.Simplified:
                if (anim) { anim.enabled = true; anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms; }
                break;

            case LodLevel.Frozen:
                if (anim) anim.enabled = false;
                break;
        }
    }
}

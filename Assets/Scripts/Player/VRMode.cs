using UnityEngine;

/// <summary>
/// Single source of truth for "are we running on a headset?".
/// IsDeviceActive = a real XR display is running (OpenXR initialised + headset present).
/// IsActive       = gameplay should use the VR code path (real headset, or ForceSimulate for testing).
/// </summary>
public static class VRMode
{
    /// <summary>Testing hook: run the VR gameplay path (tracked-hand pseudo-haptics) without a headset.</summary>
    public static bool ForceSimulate;

    public static bool IsDeviceActive => UnityEngine.XR.XRSettings.isDeviceActive;

    public static bool IsActive => ForceSimulate || IsDeviceActive;
}

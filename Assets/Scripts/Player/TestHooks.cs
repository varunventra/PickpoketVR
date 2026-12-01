using UnityEngine;

/// <summary>
/// Automated-test input overrides (used by editor test scripts via MCP). All null/false by default,
/// so normal play is unaffected. They feed the SAME code paths as real input — nothing is skipped.
/// Reset on every scene load.
/// </summary>
public static class TestHooks
{
    /// <summary>Replaces WASD (x = strafe, y = forward) when set.</summary>
    public static Vector2? MoveInput;
    /// <summary>Acts as holding Shift.</summary>
    public static bool Sprint;
    /// <summary>Replaces mouse Y during the desktop withdraw, in "Mouse Y" units per second (negative = pull down).</summary>
    public static float? MouseYPerSecond;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Reset()
    {
        MoveInput = null;
        Sprint = false;
        MouseYPerSecond = null;
    }
}

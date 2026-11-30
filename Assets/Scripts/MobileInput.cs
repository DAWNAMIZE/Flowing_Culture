using UnityEngine;

/// <summary>
/// Central place where on-screen controls write their values.
/// Gameplay scripts read from here so the same code path works for touch and keyboard.
/// </summary>
public static class MobileInput
{
    /// <summary>Normalized movement / steering input from the left joystick.</summary>
    public static Vector2 Move;

    /// <summary>Boat throttle in the range -1 (reverse) to 1 (forward).</summary>
    public static float Throttle;

    /// <summary>Set by the jump button. Consumed by the player movement script.</summary>
    public static bool JumpRequested;

    /// <summary>Set by the interact button. Consumed by the player interactor.</summary>
    public static bool InteractRequested;

    public static void ResetAll()
    {
        Move = Vector2.zero;
        Throttle = 0f;
        JumpRequested = false;
        InteractRequested = false;
    }
}

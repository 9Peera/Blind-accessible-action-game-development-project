namespace SilentCity.Core;

/// <summary>
/// Turns raw mouse counts into a heading change. Smooth: every count turns a little.
/// Stepped: counts build up and the heading moves in whole 15° steps, so each step can be heard.
/// Platform-free so it can be tested and reused by the server in Phase 2.
/// </summary>
public sealed class MouseTurner
{
    public const float StepDegrees = 15f;

    /// <summary>Degrees per mouse count at sensitivity 1; sensitivity 1-10 multiplies it.</summary>
    public const float BaseDegreesPerCount = 0.02f;

    private float _pending;

    /// <summary>1 (slow) to 10 (fast).</summary>
    public int Sensitivity { get; set; } = 5;
    public bool Stepped { get; set; }

    /// <summary>Steps taken by the last Feed (stepped mode), for the click sound.</summary>
    public int LastSteps { get; private set; }

    public float DegreesPerCount => BaseDegreesPerCount * Math.Clamp(Sensitivity, 1, 10);

    /// <summary>Horizontal mouse counts since the last frame (positive = right) → degrees to turn now.</summary>
    public float Feed(int dx)
    {
        LastSteps = 0;
        var degrees = dx * DegreesPerCount;
        if (!Stepped) return degrees;

        _pending += degrees;
        // Truncate toward zero, with a little tolerance so 14.9999… still counts as a full step.
        var steps = (int)(_pending / StepDegrees + (_pending >= 0 ? 1e-4f : -1e-4f));
        if (steps == 0) return 0;
        _pending -= steps * StepDegrees;
        LastSteps = Math.Abs(steps);
        return steps * StepDegrees;
    }

    public void Reset() => _pending = 0;

    /// <summary>
    /// 45° compass sector (0 = north … 7 = north west) crossed when turning from one heading to another,
    /// or -1 if none. Used for the compass click.
    /// </summary>
    public static int CompassCrossed(float from, float to)
    {
        var a = Angles.Sector8(from);
        var b = Angles.Sector8(to);
        return a == b ? -1 : b;
    }
}

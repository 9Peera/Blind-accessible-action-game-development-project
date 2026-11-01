namespace SilentCity.Core;

/// <summary>
/// 2D position in map space. 1 unit = 1 metre = 1 map tile.
/// X grows east, Y grows south (row 0 of the map file is the north edge).
/// </summary>
public readonly record struct Vec2(float X, float Y)
{
    public static Vec2 operator +(Vec2 a, Vec2 b) => new(a.X + b.X, a.Y + b.Y);
    public static Vec2 operator -(Vec2 a, Vec2 b) => new(a.X - b.X, a.Y - b.Y);
    public static Vec2 operator *(Vec2 a, float s) => new(a.X * s, a.Y * s);

    public float Length => MathF.Sqrt(X * X + Y * Y);

    public Vec2 Normalized()
    {
        var l = Length;
        return l < 1e-6f ? new Vec2(0, 0) : new Vec2(X / l, Y / l);
    }

    public static float Distance(Vec2 a, Vec2 b) => (a - b).Length;

    /// <summary>Unit vector for a heading: 0 = north, 90 = east (clockwise degrees).</summary>
    public static Vec2 FromHeading(float degrees)
    {
        var r = degrees * MathF.PI / 180f;
        return new Vec2(MathF.Sin(r), -MathF.Cos(r));
    }
}

public static class Angles
{
    public static float Normalize360(float a)
    {
        a %= 360f;
        return a < 0 ? a + 360f : a;
    }

    public static float Normalize180(float a)
    {
        a = Normalize360(a);
        return a > 180f ? a - 360f : a;
    }

    /// <summary>Compass bearing from one point to another (0 = north, clockwise).</summary>
    public static float Bearing(Vec2 from, Vec2 to)
    {
        var d = to - from;
        return Normalize360(MathF.Atan2(d.X, -d.Y) * 180f / MathF.PI);
    }

    /// <summary>0..7 sector of a relative angle: 0 front, 1 front-right, 2 right … 7 front-left.</summary>
    public static int Sector8(float relativeDegrees) =>
        (int)MathF.Floor(Normalize360(relativeDegrees + 22.5f) / 45f) % 8;
}

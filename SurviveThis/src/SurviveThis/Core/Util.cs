using Microsoft.Xna.Framework;

namespace SurviveThis;

/// <summary>Shared random helpers (visual and gameplay randomness are not seeded).</summary>
public static class Rand
{
    private static readonly Random R = new();

    public static float Range(float a, float b) => a + (float)R.NextDouble() * (b - a);
    public static int Int(int minInclusive, int maxExclusive) => R.Next(minInclusive, maxExclusive);
    public static bool Chance(float p) => R.NextDouble() < p;
    public static Vector2 OnCircle(float radius)
    {
        float a = Range(0f, MathHelper.TwoPi);
        return new Vector2(MathF.Cos(a), MathF.Sin(a)) * radius;
    }

    public static void Shuffle<T>(IList<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = R.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}

public static class Vec
{
    public static Vector2 Dir(Vector2 v)
    {
        float l = v.LengthSquared();
        return l > 1e-6f ? v / MathF.Sqrt(l) : Vector2.Zero;
    }

    public static Vector2 FromAngle(float a) => new(MathF.Cos(a), MathF.Sin(a));
}

using Footballs.Config;
using Microsoft.Xna.Framework;

namespace Footballs.Sim;

/// <summary>
/// Position names and alignments. Spots are given as (depth, lateral): depth is yards behind the ball
/// toward the team's own end (negative is ahead of it).
/// </summary>
internal static class Formations
{
    // 4-3-3, index 0 is the goalkeeper. X is a fraction of the pitch from own goal (0) to theirs (1).
    public static readonly (string Role, float Up, float Z, int Number)[] Soccer =
    [
        ("GK", 0.03f, 0f, 1), ("RB", 0.24f, 24f, 2), ("CB", 0.19f, 9f, 4), ("CB", 0.19f, -9f, 5),
        ("LB", 0.24f, -24f, 3), ("CDM", 0.36f, 0f, 6), ("CM", 0.46f, 13f, 8), ("CM", 0.46f, -13f, 10),
        ("RW", 0.66f, 26f, 7), ("ST", 0.70f, 0f, 9), ("LW", 0.66f, -26f, 11),
    ];

    public static readonly int[] AmericanNumbers = [12, 28, 80, 84, 11, 87, 72, 66, 55, 63, 77];

    // Offense: QB, RB, WR, WR, WR, TE, LT, LG, C, RG, RT.
    public static readonly (string Role, float Depth, float Z)[] Offense =
    [
        ("QB", 4.5f, 0f), ("RB", 7f, 2.5f), ("WR", 1f, -27f), ("WR", 1f, 27f), ("WR", 1.5f, 17f),
        ("TE", 1f, -7.5f), ("LT", 1f, -5f), ("LG", 1f, -2.5f), ("C", 0.8f, 0f), ("RG", 1f, 2.5f), ("RT", 1f, 5f),
    ];

    // Defense uses the same eleven players going both ways; index matches Offense.
    public static readonly (string Role, float Up, float Z)[] Defense =
    [
        ("FS", 0.10f, 4f), ("SS", 0.22f, -6f), ("CB", 0.34f, -25f), ("CB", 0.34f, 25f), ("OLB", 0.44f, 14f),
        ("OLB", 0.44f, -14f), ("DE", 0.56f, -18f), ("DT", 0.58f, -6f), ("MLB", 0.42f, 0f), ("DT", 0.58f, 6f),
        ("DE", 0.56f, 18f),
    ];

    public static readonly (string Role, float Depth, float Z)[] Kicking =
    [
        ("H", 7f, 0.7f), ("K", 9f, -2f), ("WG", 1.5f, -10f), ("WG", 1.5f, 10f), ("TE", 1f, -7.5f),
        ("TE", 1f, 7.5f), ("LT", 1f, -5f), ("LG", 1f, -2.5f), ("LS", 0.8f, 0f), ("RG", 1f, 2.5f), ("RT", 1f, 5f),
    ];

    public static readonly (string Role, float Depth, float Z)[] Punting =
    [
        ("P", 13f, 0f), ("PP", 6f, 2.5f), ("GN", 1f, -27f), ("GN", 1f, 27f), ("WG", 1.5f, -10f),
        ("WG", 1.5f, 10f), ("LT", 1f, -5f), ("LG", 1f, -2.5f), ("LS", 0.8f, 0f), ("RG", 1f, 2.5f), ("RT", 1f, 5f),
    ];

    /// <summary>Open-play spot for a player given where the ball is.</summary>
    public static Vector2 OpenPlaySpot(Side side, int index, Vector2 ball, bool attacking)
    {
        var (up, z) = side == Side.Soccer ? (Soccer[index].Up, Soccer[index].Z) : (Defense[index].Up, Defense[index].Z);
        float attack = side.Attack();
        float x = attack * (-FieldLayout.HalfLength + up * FieldLayout.HalfLength * 2f);
        if (side == Side.Soccer && index == 0)
        {
            return new Vector2(x, MathHelper.Clamp(ball.Y * 0.1f, -3f, 3f));
        }

        // The whole block slides with the ball, pushing higher when attacking.
        x += ball.X * 0.6f + attack * (attacking ? 9f : -5f);
        if (side == Side.American && index == 0)
        {
            // The safety is the last line in front of the uprights.
            x = MathHelper.Min(x, ball.X - 6f);
        }

        float limit = FieldLayout.HalfLength - 3f;
        return new Vector2(
            MathHelper.Clamp(x, -limit, limit),
            MathHelper.Clamp(z * (attacking ? 1f : 0.8f) + ball.Y * 0.3f, -33f, 33f));
    }
}

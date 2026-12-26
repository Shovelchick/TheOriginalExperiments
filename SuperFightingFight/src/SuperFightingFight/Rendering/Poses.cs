using Microsoft.Xna.Framework;
using SuperFightingFight.Core;

namespace SuperFightingFight.Rendering;

/// <summary>
/// Key joint positions for one instant, facing right with Y up and the feet at the origin.
/// Elbows and knees are solved from these.
/// </summary>
public readonly record struct Pose(Vector2 Hip, float Lean, Vector2 HandFront, Vector2 HandBack, Vector2 FootFront, Vector2 FootBack, float Spin = 0)
{
    public static Pose Lerp(Pose a, Pose b, float t)
    {
        t = MathHelper.Clamp(t, 0, 1);
        return new(
            Vector2.Lerp(a.Hip, b.Hip, t),
            MathHelper.Lerp(a.Lean, b.Lean, t),
            Vector2.Lerp(a.HandFront, b.HandFront, t),
            Vector2.Lerp(a.HandBack, b.HandBack, t),
            Vector2.Lerp(a.FootFront, b.FootFront, t),
            Vector2.Lerp(a.FootBack, b.FootBack, t),
            MathHelper.Lerp(a.Spin, b.Spin, t));
    }
}

/// <summary>Turns fighter state into a pose.</summary>
public static class Poses
{
    private static Pose P(float hx, float hy, float lean, float ax, float ay, float bx, float by, float fx, float fy, float gx, float gy, float spin = 0) =>
        new(new(hx, hy), lean, new(ax, ay), new(bx, by), new(fx, fy), new(gx, gy), spin);

    public static readonly Pose Stance = P(0, 88, 8, 46, 132, 22, 140, 36, 0, -34, 0);
    private static readonly Pose Crouch = P(-4, 48, 16, 42, 92, 20, 100, 40, 0, -36, 0);
    private static readonly Pose Rise = P(0, 92, 10, 38, 124, 8, 120, 26, 44, -22, 30);
    private static readonly Pose Guard = P(-8, 86, -4, 28, 154, 22, 138, 30, 0, -38, 0);
    private static readonly Pose LowGuard = P(-8, 48, 6, 30, 108, 24, 92, 36, 0, -40, 0);
    private static readonly Pose Reel = P(-14, 84, -28, 6, 118, -30, 112, 22, 0, -40, 0);
    private static readonly Pose Flung = P(0, 80, -20, 20, 170, -40, 150, 40, 40, 4, 20, 55);
    private static readonly Pose Prone = P(0, 20, 0, 30, 40, -10, 60, 16, -70, -16, -74, 88);
    private static readonly Pose Cheer = P(0, 90, -4, 26, 222, -22, 100, 26, 0, -28, 0);
    private static readonly Pose Slump = P(-6, 76, 30, 34, 66, 4, 62, 28, 0, -30, 0);
    private static readonly Pose Charging = P(0, 70, 0, 40, 92, -40, 92, 48, 0, -48, 0);
    private static readonly Pose Beckon = P(0, 90, -10, 56, 140, -14, 96, 30, 0, -28, 0);

    // Each attack is a wind-up and a strike.
    private static (Pose Windup, Pose Strike) Attack(MoveAnimation animation) => animation switch
    {
        MoveAnimation.Jab => (P(0, 88, 8, 28, 136, 20, 138, 36, 0, -34, 0), P(8, 86, 14, 92, 148, 16, 134, 42, 0, -34, 0)),
        MoveAnimation.Straight => (P(-8, 86, -2, 40, 140, -6, 132, 32, 0, -36, 0), P(16, 82, 20, 40, 130, 102, 144, 52, 0, -34, 0)),
        MoveAnimation.Haymaker => (P(-18, 82, -16, 26, 138, -40, 150, 30, 0, -40, 0), P(26, 76, 32, 112, 136, 6, 108, 66, 0, -36, 0)),
        MoveAnimation.ShortKick => (P(-4, 90, 0, 34, 134, 8, 130, 30, 40, -20, 0), P(-6, 90, -10, 34, 134, 0, 128, 86, 70, -18, 0)),
        MoveAnimation.SideKick => (P(-8, 92, -12, 30, 136, -10, 130, 20, 72, -20, 0), P(-4, 96, -34, 16, 140, -38, 124, 104, 108, -18, 0)),
        MoveAnimation.Roundhouse => (P(-10, 92, -18, 20, 136, -30, 130, 0, 60, -16, 0), P(2, 100, -42, -6, 130, -52, 120, 92, 154, -10, 0)),
        MoveAnimation.CrouchPunch => (P(-4, 48, 14, 22, 96, 18, 98, 40, 0, -36, 0), P(8, 50, 22, 92, 100, 14, 94, 46, 0, -36, 0)),
        MoveAnimation.CrouchKick => (P(-10, 44, 4, 30, 90, 4, 88, 30, 6, -40, 0), P(-12, 36, -14, 30, 78, -30, 66, 106, 10, -38, 0)),
        MoveAnimation.Sweep => (P(-6, 40, 16, 30, 72, -20, 40, 10, 10, -44, 0), P(-6, 28, -20, 20, 56, -44, 14, 126, 8, -40, 0)),
        MoveAnimation.JumpPunch => (P(0, 92, 6, 14, 170, -10, 140, 26, 44, -22, 30), P(2, 94, 28, 82, 92, 0, 128, 24, 46, -30, 38)),
        MoveAnimation.JumpKick => (P(0, 94, -6, 30, 140, -10, 130, 20, 60, -18, 40), P(-2, 96, -24, 20, 146, -36, 120, 100, 48, -14, 52)),
        MoveAnimation.CastBolt => (P(-10, 80, -6, -26, 100, -34, 108, 40, 0, -40, 0), P(10, 78, 18, 88, 120, 78, 108, 54, 0, -40, 0)),
        MoveAnimation.RushStrike => (P(-14, 76, -8, 8, 116, -30, 118, 30, 0, -44, 0), P(30, 74, 40, 110, 122, -6, 100, 80, 20, -42, 0)),
        MoveAnimation.Uppercut => (P(-4, 60, 22, 20, 70, 26, 110, 36, 0, -34, 0), P(6, 100, -8, 34, 226, -10, 110, 22, 40, -16, 6)),
        MoveAnimation.DiveKick => (P(0, 96, 0, 20, 160, -30, 140, 20, 60, -10, 50), P(-8, 92, -34, -10, 150, -60, 120, 76, 8, -16, 56)),
        MoveAnimation.Teleport => (P(0, 60, 24, 16, 120, -8, 120, 20, 0, -20, 0), P(0, 70, 0, 40, 150, -40, 150, 24, 0, -24, 0)),
        MoveAnimation.Grab => (P(-6, 84, 0, 34, 150, 10, 154, 34, 0, -36, 0), P(18, 80, 24, 96, 136, 82, 118, 56, 0, -34, 0)),
        MoveAnimation.Spin => (P(0, 90, 0, 30, 140, -30, 140, 10, 40, -20, 0), P(0, 96, -18, 60, 130, -66, 130, 92, 96, -16, 10)),
        MoveAnimation.Slam => (P(-6, 94, -12, 10, 208, -14, 204, 34, 0, -34, 0), P(8, 52, 40, 70, 20, 50, 16, 46, 0, -36, 0)),
        MoveAnimation.Beam => (P(-12, 74, -10, -34, 96, -40, 108, 46, 0, -48, 0), P(8, 72, 16, 92, 132, 86, 112, 62, 0, -50, 0)),
        MoveAnimation.Throw => (P(8, 84, 16, 74, 136, 60, 120, 48, 0, -34, 0), P(-6, 82, -30, -10, 196, -30, 180, 40, 0, -36, 0)),
        _ => (Stance, Stance),
    };

    /// <summary>A spread of poses covering every animation, used to pre-render sprite sets.</summary>
    public static IReadOnlyList<Pose> Samples()
    {
        List<Pose> samples =
        [
            Stance, Crouch, Rise, Guard, LowGuard, Reel, Flung, Flung with { Spin = 80 }, Prone, Cheer, Slump, Charging, Beckon,
            Pose.Lerp(Stance, Crouch, 0.5f), Pose.Lerp(Reel, Stance, 0.5f), Pose.Lerp(Prone, Crouch, 0.5f), Pose.Lerp(Stance, Cheer, 0.5f),
            Slump with { Lean = 4 }, Slump with { Lean = 36 }, Pose.Lerp(Stance, Reel, 0.5f) with { FootFront = new(30, 14), FootBack = new(-30, 22) },
        ];
        for (var i = 0; i < 8; i++)
        {
            samples.Add(Walk(i * MathF.Tau / 8));
        }

        foreach (var animation in Enum.GetValues<MoveAnimation>())
        {
            var (windup, strike) = Attack(animation);
            var rest = animation switch
            {
                MoveAnimation.CrouchPunch or MoveAnimation.CrouchKick or MoveAnimation.Sweep => Crouch,
                MoveAnimation.JumpPunch or MoveAnimation.JumpKick => Rise,
                _ => Stance,
            };
            samples.AddRange([windup, strike, Pose.Lerp(windup, strike, 0.5f), Pose.Lerp(strike, rest, 0.5f)]);
            if (animation == MoveAnimation.Spin)
            {
                samples.Add(Whirl(strike));
            }
        }

        return samples;
    }

    private static Pose Walk(float cycle) => Stance with
    {
        Hip = Stance.Hip + new Vector2(0, MathF.Abs(MathF.Sin(cycle)) * 4),
        FootFront = new(14 + (MathF.Cos(cycle) * 30), MathF.Max(0, MathF.Sin(cycle)) * 18),
        FootBack = new(-14 - (MathF.Cos(cycle) * 30), MathF.Max(0, -MathF.Sin(cycle)) * 18),
    };

    private static Pose Whirl(Pose pose) => pose with { FootFront = pose.FootBack with { Y = 40 }, FootBack = new(-92, 96), HandFront = pose.HandBack, HandBack = pose.HandFront };

    public static Pose For(Fighter fighter, int time)
    {
        ArgumentNullException.ThrowIfNull(fighter);
        var frame = fighter.StateFrame;
        var breathe = MathF.Sin((time + (fighter.Side * 20)) * 0.08f);

        switch (fighter.State)
        {
            case FighterState.Attack or FighterState.Special when fighter.Move is { } move:
                var rest = fighter.Airborne ? Rise : fighter.Crouching ? Crouch : Stance;
                var pose = During(move, frame, rest);
                if (move.Animation == MoveAnimation.Spin && frame >= move.Startup && frame < move.Startup + move.Active)
                {
                    // Alternate legs to read as a whirl.
                    if (frame / 4 % 2 == 1)
                    {
                        pose = Whirl(pose);
                    }
                }

                return pose;
            case FighterState.WalkForward or FighterState.WalkBack:
                var cycle = time * 0.22f * (fighter.State == FighterState.WalkForward ? 1 : -1);
                return Walk(cycle);
            case FighterState.Crouch:
                return Crouch;
            case FighterState.PreJump:
                return Pose.Lerp(Stance, Crouch, 0.6f);
            case FighterState.Jump:
                return Rise;
            case FighterState.Dash:
                return Pose.Lerp(Stance, Attack(MoveAnimation.RushStrike).Windup, 0.4f) with { Lean = 30 };
            case FighterState.BackDash:
                return Pose.Lerp(Stance, Reel, 0.5f) with { FootFront = new(30, 14), FootBack = new(-30, 22) };
            case FighterState.Blockstun:
                return fighter.Crouching ? LowGuard : Guard;
            case FighterState.Hitstun:
                return Pose.Lerp(Reel, fighter.Crouching ? Crouch : Stance, (frame - 8) / 12f);
            case FighterState.Juggled:
                return Pose.Lerp(Flung, Flung with { Spin = 80 }, frame / 30f);
            case FighterState.Thrown:
                return Flung;
            case FighterState.Knockdown or FighterState.Defeat:
                return Prone;
            case FighterState.GetUp:
                return frame < 11 ? Pose.Lerp(Prone, Crouch, frame / 11f) : Pose.Lerp(Crouch, Stance, (frame - 11) / 11f);
            case FighterState.Dizzy:
                return Slump with { Lean = 20 + (MathF.Sin(time * 0.1f) * 16), Hip = new(MathF.Sin(time * 0.1f) * 8, 76) };
            case FighterState.ChargeSpirit:
                return Charging with { Hip = new(0, 70 + (breathe * 3)) };
            case FighterState.Taunt:
                return Pose.Lerp(Stance, Beckon, frame / 10f) with { HandFront = new(52 + (MathF.Sin(frame * 0.5f) * 10), 142) };
            case FighterState.Victory:
                return Pose.Lerp(Stance, Cheer, frame / 20f);
            default:
                return Stance with
                {
                    Hip = Stance.Hip + new Vector2(0, breathe * 2.5f),
                    HandFront = Stance.HandFront + new Vector2(0, breathe * 4),
                    HandBack = Stance.HandBack + new Vector2(0, breathe * 3),
                };
        }
    }

    private static Pose During(Move move, int frame, Pose rest)
    {
        var (windup, strike) = Attack(move.Animation);
        var half = Math.Max(1, move.Startup * 0.6f);
        if (frame < half)
        {
            return Pose.Lerp(rest, windup, frame / half);
        }

        if (frame < move.Startup)
        {
            return Pose.Lerp(windup, strike, (frame - half) / Math.Max(1, move.Startup - half));
        }

        var hold = move.Startup + move.Active + (move.Recovery / 3);
        return frame < hold ? strike : Pose.Lerp(strike, rest, (frame - hold) / (float)Math.Max(1, move.Total - hold));
    }
}

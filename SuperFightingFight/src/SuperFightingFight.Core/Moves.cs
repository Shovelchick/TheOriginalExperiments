namespace SuperFightingFight.Core;

/// <summary>How a hit must be guarded.</summary>
public enum GuardHeight
{
    Mid,
    Low,
    Overhead,
    Unblockable,
}

public enum Strength
{
    Light,
    Medium,
    Heavy,
}

/// <summary>The animation a move plays; the renderer maps each value to keyframes.</summary>
public enum MoveAnimation
{
    Jab, Straight, Haymaker,
    ShortKick, SideKick, Roundhouse,
    CrouchPunch, CrouchKick, Sweep,
    JumpPunch, JumpKick,
    CastBolt, RushStrike, Uppercut, DiveKick, Teleport, Grab, Spin, Slam, Beam, Throw,
}

/// <summary>Area of a hit, relative to the fighter's feet; positive X is forward and positive Y is up.</summary>
public readonly record struct HitBox(float X, float Y, float Width, float Height);

/// <summary>Frame data for one attack. All durations are 60 Hz simulation frames.</summary>
public sealed record Move
{
    public required string Name { get; init; }
    public required MoveAnimation Animation { get; init; }
    public required int Startup { get; init; }
    public required int Active { get; init; }
    public required int Recovery { get; init; }
    public int Damage { get; init; }
    public HitBox Box { get; init; }
    public GuardHeight Guard { get; init; } = GuardHeight.Mid;
    public Strength Strength { get; init; } = Strength.Light;
    public bool Knockdown { get; init; }

    /// <summary>Upward speed given to a victim; zero keeps them grounded.</summary>
    public float Launch { get; init; }

    public int Hits { get; init; } = 1;
    public int Invulnerable { get; init; }

    public int Total => Startup + Active + Recovery;
}

/// <summary>A travelling energy attack.</summary>
public sealed record Projectile(float Speed, float Radius, int Damage, float Height, float Gravity = 0, float Lift = 0, int Count = 1, int Hits = 1);

public sealed record Rush(float Speed);

public sealed record Rising(float SpeedX, float SpeedY);

public sealed record Dive(float SpeedX, float SpeedY);

public sealed record Teleport(bool BehindOpponent);

public sealed record Grab(float Range);

/// <summary>An eruption that appears under the opponent, or at a fixed distance ahead.</summary>
public sealed record Pillar(float Distance, float Width, float Height, bool Tracks);

public sealed record Beam(float Height, float Thickness);

/// <summary>What makes a special move special.</summary>
public union SpecialAction(Projectile, Rush, Rising, Dive, Teleport, Grab, Pillar, Beam);

/// <summary>A command move: motion plus punch or kick.</summary>
public sealed record Special(Motion Motion, Buttons Button, Move Move, SpecialAction Action, int SpiritCost = 25)
{
    public string Command => (Motion switch
    {
        Motion.QuarterForward => "Down, Down-Fwd, Fwd",
        Motion.QuarterBack => "Down, Down-Back, Back",
        Motion.DragonPunch => "Fwd, Down, Down-Fwd",
        Motion.HalfForward => "Back, Down, Fwd",
        Motion.ChargeBackForward => "Charge Back, Fwd",
        Motion.ChargeDownUp => "Charge Down, Up",
        Motion.DoubleQuarter => "Down, Fwd, Down, Fwd",
        _ => "",
    }) + (Button == Buttons.Punches ? " + Punch" : " + Kick");
}

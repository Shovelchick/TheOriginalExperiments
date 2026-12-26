namespace SuperFightingFight.Core;

public readonly record struct Rgb(byte R, byte G, byte B);

public sealed record Palette(Rgb Skin, Rgb Top, Rgb Bottom, Rgb Hair, Rgb Accent, Rgb Energy);

/// <summary>Everything that distinguishes one fighter from another.</summary>
public sealed record Character
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Title { get; init; }
    public required string Bio { get; init; }
    public required Palette Palette { get; init; }
    public float Height { get; init; } = 1f;
    public float Bulk { get; init; } = 1f;
    public float WalkSpeed { get; init; } = 4.2f;
    public float JumpSpeed { get; init; } = 17f;
    public float Power { get; init; } = 1f;
    public int Health { get; init; } = 1000;
    public bool AirDash { get; init; }
    public required IReadOnlyList<Special> Specials { get; init; }
    public required Special Super { get; init; }
}

/// <summary>Normal attacks shared by every fighter, scaled by their reach and power.</summary>
public static class Normals
{
    private static Move Make(string name, MoveAnimation animation, Strength strength, int startup, int active, int recovery, int damage, HitBox box, GuardHeight guard = GuardHeight.Mid, bool knockdown = false) => new()
    {
        Name = name,
        Animation = animation,
        Strength = strength,
        Startup = startup,
        Active = active,
        Recovery = recovery,
        Damage = damage,
        Box = box,
        Guard = guard,
        Knockdown = knockdown,
    };

    private static readonly Move[] Standing =
    [
        Make("Jab", MoveAnimation.Jab, Strength.Light, 4, 3, 7, 32, new(30, 150, 75, 30)),
        Make("Straight", MoveAnimation.Straight, Strength.Medium, 7, 4, 13, 62, new(35, 145, 95, 34)),
        Make("Haymaker", MoveAnimation.Haymaker, Strength.Heavy, 12, 5, 21, 105, new(35, 135, 105, 45)),
        Make("Snap Kick", MoveAnimation.ShortKick, Strength.Light, 5, 4, 9, 36, new(30, 75, 85, 36)),
        Make("Side Kick", MoveAnimation.SideKick, Strength.Medium, 9, 4, 15, 68, new(35, 105, 115, 36)),
        Make("Roundhouse", MoveAnimation.Roundhouse, Strength.Heavy, 13, 5, 23, 115, new(35, 140, 125, 45)),
    ];

    private static readonly Move[] Crouching =
    [
        Make("Low Jab", MoveAnimation.CrouchPunch, Strength.Light, 4, 3, 7, 28, new(30, 80, 70, 28)),
        Make("Low Straight", MoveAnimation.CrouchPunch, Strength.Medium, 7, 4, 12, 55, new(35, 80, 90, 30)),
        Make("Rising Elbow", MoveAnimation.CrouchPunch, Strength.Heavy, 10, 5, 22, 100, new(20, 120, 75, 100)),
        Make("Ankle Tap", MoveAnimation.CrouchKick, Strength.Light, 5, 3, 8, 30, new(30, 5, 90, 30), GuardHeight.Low),
        Make("Shin Kick", MoveAnimation.CrouchKick, Strength.Medium, 8, 4, 13, 58, new(35, 5, 110, 32), GuardHeight.Low),
        Make("Leg Sweep", MoveAnimation.Sweep, Strength.Heavy, 11, 5, 26, 90, new(35, 0, 135, 35), GuardHeight.Low, knockdown: true),
    ];

    private static readonly Move[] Jumping =
    [
        Make("Air Jab", MoveAnimation.JumpPunch, Strength.Light, 4, 14, 6, 40, new(20, 90, 70, 50), GuardHeight.Overhead),
        Make("Air Chop", MoveAnimation.JumpPunch, Strength.Medium, 6, 10, 8, 68, new(20, 75, 85, 65), GuardHeight.Overhead),
        Make("Hammer Fist", MoveAnimation.JumpPunch, Strength.Heavy, 9, 8, 10, 100, new(20, 60, 90, 90), GuardHeight.Overhead),
        Make("Air Knee", MoveAnimation.JumpKick, Strength.Light, 4, 16, 6, 42, new(15, 40, 80, 50), GuardHeight.Overhead),
        Make("Flying Kick", MoveAnimation.JumpKick, Strength.Medium, 7, 12, 8, 70, new(20, 35, 105, 55), GuardHeight.Overhead),
        Make("Comet Heel", MoveAnimation.JumpKick, Strength.Heavy, 10, 9, 10, 105, new(20, 25, 115, 65), GuardHeight.Overhead),
    ];

    /// <summary>Returns the normal attack for an attack button in the given posture.</summary>
    public static Move Get(Buttons button, bool airborne, bool crouching)
    {
        var index = button switch
        {
            Buttons.LightPunch => 0,
            Buttons.MediumPunch => 1,
            Buttons.HeavyPunch => 2,
            Buttons.LightKick => 3,
            Buttons.MediumKick => 4,
            Buttons.HeavyKick => 5,
            _ => throw new ArgumentOutOfRangeException(nameof(button), button, "Not a single attack button."),
        };
        return (airborne ? Jumping : crouching ? Crouching : Standing)[index];
    }
}

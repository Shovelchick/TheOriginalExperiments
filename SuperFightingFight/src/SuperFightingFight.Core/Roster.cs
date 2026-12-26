namespace SuperFightingFight.Core;

/// <summary>The ten playable fighters.</summary>
public static class Roster
{
    private const Buttons P = Buttons.Punches;
    private const Buttons K = Buttons.Kicks;

    private static Special Bolt(string name, Motion motion, Projectile projectile, Buttons button = P, int startup = 13, int recovery = 28) =>
        new(motion, button, new Move { Name = name, Animation = MoveAnimation.CastBolt, Startup = startup, Active = 4, Recovery = recovery, Strength = Strength.Medium }, projectile);

    private static Special Charge(string name, Motion motion, Buttons button, float speed, int damage, int hits = 1, MoveAnimation animation = MoveAnimation.RushStrike) =>
        new(motion, button, new Move
        {
            Name = name, Animation = animation, Startup = 9, Active = 20, Recovery = 20, Damage = damage, Hits = hits,
            Box = new(10, 50, 95, 100), Strength = Strength.Heavy, Knockdown = hits == 1,
        }, new Rush(speed));

    private static Special Ascend(string name, Motion motion, Buttons button, int damage, float speedX = 4f, float speedY = 17f) =>
        new(motion, button, new Move
        {
            Name = name, Animation = MoveAnimation.Uppercut, Startup = 4, Active = 14, Recovery = 24, Damage = damage,
            Box = new(5, 80, 90, 150), Strength = Strength.Heavy, Knockdown = true, Launch = 13, Invulnerable = 8,
        }, new Rising(speedX, speedY));

    private static Special Swoop(string name, Motion motion, int damage) =>
        new(motion, K, new Move
        {
            Name = name, Animation = MoveAnimation.DiveKick, Startup = 12, Active = 30, Recovery = 14, Damage = damage,
            Box = new(10, 10, 80, 80), Guard = GuardHeight.Overhead, Strength = Strength.Heavy, Knockdown = true,
        }, new Dive(10, 13));

    private static Special Blink(string name, Motion motion, bool behind, Buttons button = K) =>
        new(motion, button, new Move { Name = name, Animation = MoveAnimation.Teleport, Startup = 14, Active = 2, Recovery = 12, Invulnerable = 20 }, new Teleport(behind), 15);

    private static Special Seize(string name, Motion motion, int damage, float range, Buttons button = P) =>
        new(motion, button, new Move
        {
            Name = name, Animation = MoveAnimation.Grab, Startup = 5, Active = 3, Recovery = 32, Damage = damage,
            Guard = GuardHeight.Unblockable, Strength = Strength.Heavy, Knockdown = true,
        }, new Grab(range));

    private static Special Erupt(string name, Motion motion, Buttons button, Pillar pillar, int damage, GuardHeight guard = GuardHeight.Mid) =>
        new(motion, button, new Move
        {
            Name = name, Animation = MoveAnimation.Slam, Startup = 18, Active = 8, Recovery = 24, Damage = damage,
            Guard = guard, Strength = Strength.Heavy, Knockdown = true, Launch = 10,
        }, pillar);

    private static Special SuperBeam(string name, float thickness = 80) =>
        new(Motion.DoubleQuarter, P, new Move
        {
            Name = name, Animation = MoveAnimation.Beam, Startup = 20, Active = 40, Recovery = 26, Damage = 62, Hits = 6,
            Strength = Strength.Heavy, Invulnerable = 24,
        }, new Beam(130, thickness), 0);

    private static Special SuperRush(string name, float speed = 15) =>
        new(Motion.DoubleQuarter, K, new Move
        {
            Name = name, Animation = MoveAnimation.Spin, Startup = 8, Active = 48, Recovery = 24, Damage = 55, Hits = 7,
            Box = new(0, 40, 110, 130), Strength = Strength.Heavy, Invulnerable = 20,
        }, new Rush(speed), 0);

    private static Special SuperVolley(string name, Projectile projectile) =>
        new(Motion.DoubleQuarter, P, new Move
        {
            Name = name, Animation = MoveAnimation.CastBolt, Startup = 14, Active = 4, Recovery = 30, Strength = Strength.Heavy, Invulnerable = 18,
        }, projectile, 0);

    private static Special SuperSeize(string name, float range) =>
        Seize(name, Motion.DoubleQuarter, 380, range) with { SpiritCost = 0 };

    public static IReadOnlyList<Character> All { get; } =
    [
        new()
        {
            Id = "kaito", Name = "KAITO", Title = "THE WANDERING FIST",
            Bio = "A dojo orphan who walks the coast looking for a worthy rival.",
            Palette = new(new(232, 184, 140), new(228, 228, 232), new(56, 66, 104), new(48, 32, 28), new(214, 52, 52), new(90, 180, 255)),
            Specials =
            [
                Ascend("RISING SQUALL", Motion.DragonPunch, P, 130),
                Bolt("GALE PALM", Motion.QuarterForward, new(10, 26, 80, 125)),
                Charge("WHIRL KICK", Motion.QuarterBack, K, 8, 48, 3, MoveAnimation.Spin),
            ],
            Super = SuperBeam("TEMPEST BURST"),
        },
        new()
        {
            Id = "marisol", Name = "MARISOL", Title = "THE DANCING BLADE",
            Bio = "A capoeira champion who fights to the rhythm of her own drum.",
            Palette = new(new(176, 118, 80), new(248, 186, 40), new(30, 150, 110), new(36, 24, 22), new(240, 80, 130), new(255, 190, 60)),
            Height = 0.97f, Bulk = 0.85f, WalkSpeed = 5.1f, JumpSpeed = 18f, Power = 0.92f, Health = 940,
            Specials =
            [
                Ascend("SUN WHEEL", Motion.DragonPunch, K, 120, 5),
                Charge("SAMBA RUSH", Motion.QuarterForward, P, 11, 45, 3),
                Swoop("FALLING MACAW", Motion.QuarterBack, 100),
            ],
            Super = SuperRush("CARNIVAL STORM", 16),
        },
        new()
        {
            Id = "bruno", Name = "BRUNO", Title = "THE IRON MOUNTAIN",
            Bio = "A retired circus strongman who misses the roar of the crowd.",
            Palette = new(new(224, 164, 128), new(170, 40, 46), new(170, 40, 46), new(96, 56, 32), new(240, 204, 80), new(255, 120, 60)),
            Height = 1.14f, Bulk = 1.55f, WalkSpeed = 3.1f, JumpSpeed = 15.5f, Power = 1.22f, Health = 1150,
            Specials =
            [
                Seize("ANVIL DROP", Motion.HalfForward, 230, 135),
                Charge("BOULDER CHARGE", Motion.ChargeBackForward, P, 10, 135),
                Erupt("FAULT LINE", Motion.ChargeDownUp, K, new(170, 130, 120, false), 120, GuardHeight.Low),
            ],
            Super = SuperSeize("MOUNTAIN BREAKER", 190),
        },
        new()
        {
            Id = "meilin", Name = "MEI LIN", Title = "THE IRON FAN",
            Bio = "Keeper of a mountain school whose fans are sharper than they look.",
            Palette = new(new(240, 198, 162), new(40, 120, 190), new(236, 236, 240), new(24, 20, 30), new(232, 60, 70), new(150, 250, 190)),
            Height = 0.95f, Bulk = 0.85f, WalkSpeed = 4.8f, JumpSpeed = 18.5f, Power = 0.93f, Health = 930, AirDash = true,
            Specials =
            [
                Ascend("CRANE ASCENT", Motion.DragonPunch, P, 115, 3, 18),
                Bolt("FAN TOSS", Motion.QuarterForward, new(9, 24, 70, 140, 0.28f, 4f)),
                Swoop("SWALLOW DIVE", Motion.QuarterBack, 105),
            ],
            Super = SuperVolley("THOUSAND FANS", new(12, 24, 58, 120, Count: 7)),
        },
        new()
        {
            Id = "dmitri", Name = "DMITRI", Title = "THE COLD SOLDIER",
            Bio = "A border guard who holds his ground until the enemy makes a mistake.",
            Palette = new(new(228, 186, 156), new(76, 104, 62), new(70, 82, 56), new(214, 190, 120), new(40, 44, 40), new(230, 240, 90)),
            Height = 1.05f, Bulk = 1.15f, WalkSpeed = 3.7f, Power = 1.05f, Health = 1020,
            Specials =
            [
                Ascend("FLASH SCYTHE", Motion.ChargeDownUp, K, 140, 2, 16),
                Bolt("SHOCK RING", Motion.ChargeBackForward, new(11, 28, 78, 120), startup: 9, recovery: 18),
                Charge("BAYONET KNEE", Motion.QuarterForward, K, 10, 105),
            ],
            Super = SuperVolley("ARTILLERY LINE", new(14, 30, 64, 120, Count: 6)),
        },
        new()
        {
            Id = "nyx", Name = "NYX", Title = "THE LAST COUNTESS",
            Bio = "A vampire noble who woke after three centuries, bored and hungry.",
            Palette = new(new(236, 222, 228), new(96, 30, 70), new(44, 24, 52), new(196, 200, 232), new(200, 36, 60), new(230, 70, 160)),
            Height = 1.02f, Bulk = 0.9f, WalkSpeed = 4.4f, Power = 0.97f, Health = 950, AirDash = true,
            Specials =
            [
                Bolt("BLOOD BATS", Motion.QuarterForward, new(7, 30, 40, 130, Hits: 2)),
                Blink("MIST STEP", Motion.QuarterBack, true),
                Swoop("NIGHT TALON", Motion.DragonPunch, 115),
            ],
            Super = SuperRush("CRIMSON WALTZ", 17),
        },
        new()
        {
            Id = "fenris", Name = "FENRIS", Title = "THE MOON HOUND",
            Bio = "A forest ranger cursed to wear the wolf, and learning to like it.",
            Palette = new(new(132, 122, 128), new(132, 122, 128), new(74, 60, 48), new(200, 196, 200), new(250, 200, 40), new(255, 150, 40)),
            Height = 1.08f, Bulk = 1.25f, WalkSpeed = 4.9f, JumpSpeed = 18f, Power = 1.08f, Health = 1040, AirDash = true,
            Specials =
            [
                Ascend("MOON CLAW", Motion.DragonPunch, P, 135, 5),
                Charge("FERAL POUNCE", Motion.QuarterForward, P, 13, 110),
                Erupt("HOWL", Motion.QuarterBack, K, new(90, 200, 210, false), 100),
            ],
            Super = SuperRush("FULL MOON FRENZY", 18),
        },
        new()
        {
            Id = "khepri", Name = "KHEPRI", Title = "THE SAND KING",
            Bio = "A mummified ruler searching for the heirs of those who robbed him.",
            Palette = new(new(214, 196, 150), new(208, 190, 146), new(190, 170, 126), new(34, 120, 150), new(232, 180, 40), new(245, 200, 80)),
            Height = 1.1f, Bulk = 1.05f, WalkSpeed = 3.4f, JumpSpeed = 16f, Power = 1.04f, Health = 1060,
            Specials =
            [
                Erupt("SAND SPIKE", Motion.QuarterForward, P, new(0, 90, 190, true), 105),
                Bolt("SCARAB SWARM", Motion.QuarterBack, new(4.5f, 34, 30, 110, Hits: 3)),
                Seize("LINEN SNARE", Motion.DragonPunch, 160, 230),
            ],
            Super = SuperBeam("TOMB SIROCCO", 120),
        },
        new()
        {
            Id = "volt", Name = "VOLT-9", Title = "THE RUNAWAY FRAME",
            Bio = "A sparring android that escaped its lab to find out what winning feels like.",
            Palette = new(new(176, 190, 208), new(228, 232, 240), new(60, 70, 96), new(40, 220, 230), new(255, 110, 30), new(60, 240, 240)),
            Height = 1.03f, Bulk = 1.1f, WalkSpeed = 4f, Health = 1000, AirDash = true,
            Specials =
            [
                Bolt("ARC BOLT", Motion.QuarterForward, new(15, 20, 70, 130), startup: 11),
                Charge("JET RAM", Motion.ChargeBackForward, K, 16, 115),
                Blink("PHASE SHIFT", Motion.QuarterBack, false),
            ],
            Super = SuperBeam("OVERLOAD CANNON", 100),
        },
        new()
        {
            Id = "shira", Name = "SHIRAHIME", Title = "THE SNOW BRIDE",
            Bio = "A winter spirit who came down the mountain to see what warmth is.",
            Palette = new(new(226, 236, 246), new(236, 244, 255), new(130, 176, 232), new(30, 40, 70), new(100, 140, 230), new(170, 230, 255)),
            Height = 0.98f, Bulk = 0.9f, WalkSpeed = 4f, Power = 0.96f, Health = 960, AirDash = true,
            Specials =
            [
                Bolt("FROST SHARD", Motion.QuarterForward, new(9, 22, 75, 125)),
                Erupt("GLACIER THORN", Motion.DragonPunch, P, new(150, 90, 230, false), 120),
                Blink("SNOW VEIL", Motion.QuarterBack, true),
            ],
            Super = SuperVolley("WHITEOUT", new(8, 46, 75, 110, Count: 4, Hits: 2)),
        },
    ];
}

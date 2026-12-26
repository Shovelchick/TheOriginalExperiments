using Microsoft.Xna.Framework;

namespace SurviveThis;

public enum Behaviour { Chase, Ranged, Boss }

public sealed record EnemyDef(
    string Name, float Hp, float Speed, float Radius, float Damage, float Xp,
    Color Body, Color Accent, Behaviour Behaviour = Behaviour.Chase);

public static class EnemyDefs
{
    public static readonly EnemyDef Crawler = new("Gloomcrawler", 10, 56, 12, 5, 1, new Color(124, 78, 156), new Color(255, 224, 120));
    public static readonly EnemyDef Moth = new("Dusk Moth", 4, 105, 8, 3, 1, new Color(70, 150, 170), new Color(220, 255, 255));
    public static readonly EnemyDef Spitter = new("Rot Spitter", 22, 46, 13, 6, 2, new Color(96, 150, 70), new Color(255, 120, 90), Behaviour.Ranged);
    public static readonly EnemyDef Wraith = new("Hollow Wraith", 38, 88, 14, 9, 3, new Color(150, 170, 220), new Color(120, 255, 230));
    public static readonly EnemyDef Brute = new("Stone Brute", 110, 40, 22, 15, 8, new Color(130, 96, 96), new Color(255, 90, 70));
    public static readonly EnemyDef Boss = new("The Hollow King", 650, 50, 40, 18, 60, new Color(110, 28, 60), new Color(255, 200, 70), Behaviour.Boss);
}

public sealed class Enemy
{
    public required EnemyDef Def;
    public Vector2 Pos, Knock;
    public float Hp, MaxHp, DamageMul = 1f;
    public float Slow, SlowFactor = 1f;
    public float Flash, WispCd, AuraCd, ShotCd, AbilityCd;
    public float Anim = Rand.Range(0f, 6.28f);
    public bool Dead;
    public bool IsBoss => Def.Behaviour == Behaviour.Boss;
    public float Radius => Def.Radius;
}

public sealed class Projectile
{
    public Vector2 Pos, Vel;
    public float Damage, Radius = 6f, Life = 1.4f, Knock = 90f;
    public int Pierce;
    public bool Hostile, Dead;
    public Color Color = new(255, 150, 60);
    public List<Enemy>? Hit;
    public readonly List<Vector2> Trail = [];
}

public enum GemKind { Xp, Heart, Cache }

public sealed class Gem
{
    public Vector2 Pos;
    public GemKind Kind;
    public float Value, Speed, Bob = Rand.Range(0f, 6.28f);
    public bool Attracted, Dead;
}

public enum ParticleKind { Glow, Spark, Smoke }

public sealed class Shockwave
{
    public Vector2 Pos;
    public float Age, Life, MaxRadius;
    public Color Color;
}

public sealed class Particle
{
    public Vector2 Pos, Vel;
    public float Life, MaxLife, Size, Drag = 3f;
    public ParticleKind Kind;
    public Color Color;
}

public sealed class FloatText
{
    public Vector2 Pos;
    public string Text = "";
    public float Life, MaxLife = 0.7f;
    public Color Color;
    public int Scale = 2;
}

public sealed class Player
{
    public const int MaxWeapons = 4;
    public const int MaxPassives = 5;

    public Vector2 Pos, Face = Vector2.UnitX;
    public float Hp = 120f, MaxHp = 120f, Invuln, Radius = 12f, Anim;
    public float BaseSpeed = 185f;
    public bool Moving;

    // Multipliers modified by passives.
    public float Might = 1f, Cooldown = 1f, SpeedMul = 1f, Area = 1f, Pickup = 1f, XpGain = 1f, Regen;

    public int Level = 1;
    public float Xp, XpNext = XpFor(1);

    public readonly List<Weapon> Weapons = [];
    public readonly Dictionary<Passive, int> Passives = [];

    public float Speed => BaseSpeed * SpeedMul;
    public float PickupRadius => 75f * Pickup;

    public static float XpFor(int level) => MathF.Floor(4f + (level - 1) * 3f + (level - 1) * (level - 1) * 0.4f);
}

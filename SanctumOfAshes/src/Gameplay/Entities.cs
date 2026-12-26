using Microsoft.Xna.Framework;
using SanctumOfAshes.Core;

namespace SanctumOfAshes.Gameplay;

public enum EnemyKind
{
    SkeletonWarrior,
    CultistWarlock,
    AbyssalBrute,
    CryptWardenBoss
}

public sealed class PlayerEntity
{
    public Vector3 Position;
    public Vector3 Velocity;
    public float FacingYaw;
    public float Health;
    public float Mana;

    public float WalkCycle;
    public float MoveBlend;
    public float SwingTimer;
    public float SwingDuration = 0.28f;
    public int SwingCombo;
    public bool IsCleaveSwing;
    public float CastAnimTimer;
    public float CastAnimDuration = 0.36f;
    public float HitFlashTimer;
    public float HitRecoilTimer;
    public float InvulnTimer;

    public bool IsWhirlwinding;
    public float WhirlwindAngle;
    public float WhirlwindTickTimer;

    public float DashTimer;
    public Vector3 DashDirection;
    public int DashCharges = GameConfig.MaxDashCharges;
    public float DashRechargeTimer;

    public int PotionCharges = GameConfig.MaxPotionCharges;
    public float PotionCooldownTimer;
    public int KillsTowardPotion;

    public float BasicCooldown;
    public float CleaveCooldown;
    public float MeteorCooldown;
    public float FrostNovaCooldown;

    public Vector3? MoveDestination;
    public EnemyEntity? AttackTarget;
    public LootDropEntity? LootTarget;

    public HeroStats Stats { get; } = new();
    public List<LootItem> Backpack { get; } = [];
}

public sealed class EnemyEntity
{
    public int Id { get; init; }
    public EnemyKind Kind { get; init; }
    public string DisplayName { get; init; } = string.Empty;
    public bool IsElite { get; init; }

    public Vector3 Position;
    public Vector3 HomePosition;
    public Vector3 KnockbackVelocity;
    public float FacingYaw;
    public float Radius;
    public float Scale = 1f;
    public bool IsAggroed;
    public int ThreatLevel = 1;

    public float Health;
    public float MaxHealth;
    public float MoveSpeed;
    public float Damage;
    public float AttackRange;
    public float AttackCooldown;
    public float AttackTimer;
    public float SpecialTimer;

    public float WalkCycle;
    public float MoveBlend;
    public float AttackAnimTimer;
    public float AttackAnimDuration = 0.35f;
    public bool IsSpecialAttack;
    public float HitFlashTimer;
    public float HitRecoilTimer;
    public float ChillTimer;
    public float SpawnRiseTimer = 0.45f;
    public bool IsDead;
    public float DeathTimer;
    public float DeathRollSign = 1f;
}

public sealed class ProjectileEntity
{
    public Vector3 Position;
    public Vector3 Velocity;
    public float Radius = 0.42f;
    public float Damage;
    public float Lifetime;
    public Color Color;
    public bool FromPlayer;
}

public sealed class TelegraphZone
{
    public Vector3 Position;
    public float Radius;
    public float Duration;
    public float Elapsed;
    public float Damage;
    public Color Color;
    public bool FromPlayer;
    public bool Detonated;
}

public sealed class MeteorStrike
{
    public Vector3 TargetPosition;
    public Vector3 CurrentPosition;
    public float Elapsed;
    public float Duration;
    public float Radius;
    public float Damage;
    public bool Impacted;
}

public sealed class SlashArcEffect
{
    public Vector3 Position;
    public float Yaw;
    public float Scale;
    public float Elapsed;
    public float Duration;
    public Color Color;
}

public sealed class FrostRingEffect
{
    public Vector3 Position;
    public float MaxRadius;
    public float Elapsed;
    public float Duration;
}

public sealed class ClickRippleEffect
{
    public Vector3 Position;
    public float Elapsed;
    public float Duration = 0.38f;
    public Color Color = new(120, 220, 255);
}

public sealed class LootDropEntity
{
    public LootItem Item { get; init; } = null!;
    public Vector3 Position;
    public Vector3 Velocity;
    public float GroundY;
    public float Age;
    public bool Landed;
}

public sealed class HealthGlobeEntity
{
    public Vector3 Position;
    public Vector3 Velocity;
    public float GroundY;
    public float HealAmount;
    public float Age;
    public bool Landed;
}

public sealed class Particle3D
{
    public Vector3 Position;
    public Vector3 Velocity;
    public Color Color;
    public float Size;
    public float Age;
    public float Lifetime;
    public float Gravity;
    public bool Additive;
}

public sealed class FloatingText
{
    public Vector3 WorldPosition;
    public string Text = string.Empty;
    public Color Color;
    public float Scale;
    public float Age;
    public float Lifetime;
}

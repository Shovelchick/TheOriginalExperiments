using Microsoft.Xna.Framework;

namespace SanctumOfAshesII.Core;

public static class GameConfig
{
    public const string Title = "SANCTUM OF ASHES";
    /// <summary>Working subtitle; change it here and the window, title and victory screens follow.</summary>
    public const string Subtitle = "THE CINDER CROWN";
    public const string WindowTitle = Title + ": " + Subtitle;
    public const int DefaultWidth = 1440;
    public const int DefaultHeight = 900;

    // Open-world dimensions (world units, Y is up)
    public const float WorldHalfSize = 170f;
    public const float ArenaHalfSize = WorldHalfSize;

    // Ashehaven safe town hub (centered at origin)
    public const float TownRadius = 24f;
    public const float TownPlazaRadius = 11.5f;
    public const float WaypointRadius = 4.6f;

    // Northern Ruined Cathedral boss sanctum
    public const float CathedralCenterZ = -84f;
    public const float CathedralRadius = 21f;
    public const float SanctuaryRadius = 8.4f;
    public const float SanctuaryHeight = 0.45f;

    // Outlying realms of the sequel
    public static readonly Vector3 FrostfellCenter = new(-108f, 0f, -108f);
    public static readonly Vector3 CinderWastesCenter = new(108f, 0f, -108f);
    public static readonly Vector3 DrownedFenCenter = new(0f, 0f, 112f);
    public static readonly Vector3 ThroneCenter = new(0f, 0f, -144f);
    public const float ThroneRadius = 22f;
    public const int ShardsRequired = 3;

    // Sequel skills
    public const float LightningCooldown = 3.2f;
    public const float LightningManaCost = 22f;
    public const int LightningChains = 6;
    public const float AegisCooldown = 14f;
    public const float AegisManaCost = 30f;
    public const float AegisDuration = 6f;
    public const float WrathDuration = 3.2f;
    public const float FuryMax = 100f;
    public const int LightningUnlockLevel = 2;
    public const int AegisUnlockLevel = 3;
    public const int WrathUnlockLevel = 4;

    // World encounter & town services tuning
    public const float EnemyAggroRange = 17.5f;
    public const float EnemyLeashRange = 30f;
    public const float NpcInteractRange = 3.8f;
    public const int BlacksmithForgeCost = 100;

    // Camera settings (Diablo 3/4 / PoE perspective)
    public const float DefaultCameraDistance = 24f;
    public const float MinCameraDistance = 14f;
    public const float MaxCameraDistance = 36f;
    public const float CameraPitchDegrees = 48f;
    public const float CameraYawDegrees = 45f;
    public const float CameraFieldOfViewDegrees = 38f;

    // Player tuning
    public const float PlayerRadius = 0.62f;
    public const float BaseMoveSpeed = 8.8f;
    public const float DashSpeed = 24f;
    public const float DashDuration = 0.19f;
    public const float DashCooldown = 2.4f;
    public const int MaxDashCharges = 2;

    // Skill costs and cooldowns
    public const float BasicAttackCooldown = 0.36f;
    public const float BasicAttackRange = 3.1f;

    public const float CleaveCooldown = 1.4f;
    public const float CleaveManaCost = 14f;
    public const float CleaveRange = 4.5f;

    public const float WhirlwindManaPerSecond = 26f;
    public const float WhirlwindRadius = 3.6f;
    public const float WhirlwindTickInterval = 0.14f;

    public const float MeteorCooldown = 4.2f;
    public const float MeteorManaCost = 32f;
    public const float MeteorRadius = 4.6f;
    public const float MeteorDelay = 0.72f;

    public const float FrostNovaCooldown = 5.0f;
    public const float FrostNovaManaCost = 24f;
    public const float FrostNovaRadius = 6.2f;
    public const float FrostChillDuration = 4.5f;

    public const int MaxPotionCharges = 4;
    public const float PotionHealFraction = 0.48f;
    public const float PotionCooldown = 1.0f;

    // Atmospheric palette
    public static readonly Color FogColor = new(24, 28, 40);
    public static readonly Color AmbientLightColor = new(106, 108, 130);
}

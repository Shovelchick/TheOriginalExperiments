using GloomAndGlitter.Art;

namespace GloomAndGlitter.Entities;

public enum BossAttack { Charge, Leap, Volley, Rain, Summon, Teleport, Swoop, Ring }

/// <summary>Data describing a mini-boss or boss. Behaviour is assembled from <see cref="BossAttack"/>s.</summary>
public sealed record BossDef(
    string Id,
    string Name,
    string Title,
    int Hp,
    int Width,
    int Height,
    bool Flying,
    float Speed,
    int ContactDamage,
    int ProjectileDamage,
    int ProjectileLook,
    BossAttack[] Attacks,
    EnemyKind Minion,
    string[] Rewards,
    bool IsMiniBoss,
    string Music = "boss");

public static class BossDefs
{
    public static readonly IReadOnlyDictionary<string, BossDef> All = new Dictionary<string, BossDef>
    {
        ["vesper"] = new("vesper", "Vesper", "Gargoyle of the Bell Tower", 100, 44, 40, true, 70, 3, 3, 9,
            [BossAttack.Swoop, BossAttack.Volley, BossAttack.Rain], EnemyKind.Bat, ["heels", "heart"], true),
        ["morrowgrave"] = new("morrowgrave", "Archdeacon Morrowgrave", "Keeper of the Ashen Vigil", 180, 26, 54, false, 40, 3, 3, 2,
            [BossAttack.Teleport, BossAttack.Volley, BossAttack.Rain, BossAttack.Summon, BossAttack.Ring], EnemyKind.Bat, ["sashay", "blaster"], false),
        ["warden"] = new("warden", "The Ossuary Warden", "Lantern of the Drowned Crypt", 190, 36, 50, false, 55, 4, 3, 1,
            [BossAttack.Charge, BossAttack.Leap, BossAttack.Volley], EnemyKind.Skeleton, ["heart", "lipstick"], true),
        ["marrow"] = new("marrow", "Mother Marrow", "Queen of Ten Thousand Bones", 270, 52, 50, false, 45, 4, 4, 1,
            [BossAttack.Leap, BossAttack.Rain, BossAttack.Summon, BossAttack.Volley, BossAttack.Ring], EnemyKind.Skeleton, ["strut", "disco_boots"], false),
        ["blackfang"] = new("blackfang", "Blackfang", "Hound of the Thornwood Graves", 240, 54, 32, false, 80, 4, 4, 9,
            [BossAttack.Charge, BossAttack.Leap, BossAttack.Charge, BossAttack.Volley], EnemyKind.Hound, ["earrings", "heart"], true),
        ["selenne"] = new("selenne", "Selenne", "Widow of the Moon", 320, 32, 54, true, 60, 4, 4, 4,
            [BossAttack.Volley, BossAttack.Swoop, BossAttack.Rain, BossAttack.Summon, BossAttack.Ring, BossAttack.Teleport], EnemyKind.Crow, ["bomb", "fascinator", "microphone"], false),
        ["hollowmere"] = new("hollowmere", "Sir Hollowmere", "The Count's Last Knight", 360, 32, 56, false, 60, 5, 5, 7,
            [BossAttack.Charge, BossAttack.Leap, BossAttack.Teleport, BossAttack.Leap], EnemyKind.Knight, ["heart", "scythe"], true),
        ["vauclair"] = new("vauclair", "Count Vauclair", "Lord of Eternal Night", 520, 28, 56, false, 55, 5, 5, 3,
            [BossAttack.Teleport, BossAttack.Volley, BossAttack.Summon, BossAttack.Ring, BossAttack.Rain, BossAttack.Swoop], EnemyKind.Bat, ["diary", "crown", "gown", "ruby"], false, "final"),
    };
}

using GloomAndGlitter2.Art;
using Microsoft.Xna.Framework;

namespace GloomAndGlitter2.Entities;

public enum BossAttack { Charge, Leap, Volley, Rain, Summon, Teleport, Swoop, Ring, Beam, Spiral }

/// <summary>Data describing a mini-boss or boss. Behaviour is assembled from <see cref="BossAttack"/>s.</summary>
/// <param name="Sprite">Which painted sprite to start from.</param>
/// <param name="Shadow">Colour the sprite's darks are regraded toward.</param>
/// <param name="Light">Colour the sprite's highlights are regraded toward.</param>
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
    string Sprite,
    Color Shadow,
    Color Light,
    string Music = "boss");

public static class BossDefs
{
    private static Color H(uint c) => Core.ColorUtil.Hex(c);

    public static readonly IReadOnlyDictionary<string, BossDef> All = new Dictionary<string, BossDef>
    {
        ["swatch"] = new("swatch", "Sir Swatch", "Gargoyle of Fifty Beiges", 130, 44, 40, true, 75, 3, 3, 9,
            [BossAttack.Swoop, BossAttack.Volley, BossAttack.Rain], EnemyKind.Bat, ["heart", "blaster"], true,
            "vesper", H(0x4A3F30), H(0xF0DDB8)),
        ["eggshell"] = new("eggshell", "Reverend Eggshell", "Preacher of the Neutral Palette", 240, 26, 54, false, 45, 3, 3, 4,
            [BossAttack.Teleport, BossAttack.Volley, BossAttack.Beam, BossAttack.Summon, BossAttack.Ring], EnemyKind.Moth, ["strut", "heels"], false,
            "morrowgrave", H(0x5A5048), H(0xFFF6E0)),
        ["bouncer"] = new("bouncer", "The Velvet Bouncer", "You Are Not On The List", 260, 36, 50, false, 60, 4, 3, 2,
            [BossAttack.Charge, BossAttack.Leap, BossAttack.Volley, BossAttack.Beam], EnemyKind.Paparazzo, ["heart", "disco_boots"], true,
            "warden", H(0x2A0820), H(0xFF3A7A)),
        ["dirge"] = new("dirge", "DJ Dirge", "She Only Plays The Sad Ones", 360, 32, 54, true, 65, 4, 4, 6,
            [BossAttack.Spiral, BossAttack.Volley, BossAttack.Rain, BossAttack.Teleport, BossAttack.Ring], EnemyKind.Bat, ["bomb", "microphone"], false,
            "selenne", H(0x10084A), H(0x40F0FF)),
        ["chrome"] = new("chrome", "Chrome Hound", "The Mirrorball's Guard Dog", 330, 54, 32, false, 90, 4, 4, 0,
            [BossAttack.Charge, BossAttack.Leap, BossAttack.Charge, BossAttack.Spiral], EnemyKind.Hound, ["earrings", "heart"], true,
            "blackfang", H(0x203848), H(0xE8FFFF)),
        ["tidepool"] = new("tidepool", "Mother Tidepool", "Queen of the Last Call", 440, 52, 50, false, 50, 4, 4, 4,
            [BossAttack.Leap, BossAttack.Rain, BossAttack.Summon, BossAttack.Spiral, BossAttack.Ring], EnemyKind.Skeleton, ["deathdrop", "heart"], false,
            "marrow", H(0x062A38), H(0x70FFD8)),
        ["critic"] = new("critic", "The Critic", "Two Stars, At Most", 420, 32, 56, false, 65, 5, 4, 9,
            [BossAttack.Charge, BossAttack.Leap, BossAttack.Teleport, BossAttack.Beam, BossAttack.Volley], EnemyKind.Knight, ["heart", "crown"], true,
            "hollowmere", H(0x16202A), H(0xC8D8B0)),
        ["beigelux"] = new("beigelux", "Beige Lux", "Your Most Sensible Self", 500, 26, 48, false, 85, 5, 5, 0,
            [BossAttack.Charge, BossAttack.Leap, BossAttack.Volley, BossAttack.Spiral, BossAttack.Teleport, BossAttack.Beam], EnemyKind.Mannequin,
            ["diary", "gown", "heart"], false, "lux", H(0x4A4032), H(0xEAD9BC)),
        ["chancellor"] = new("chancellor", "The Chancellor", "Minister of Good Taste", 560, 28, 56, false, 60, 5, 5, 3,
            [BossAttack.Teleport, BossAttack.Volley, BossAttack.Summon, BossAttack.Ring, BossAttack.Beam, BossAttack.Rain], EnemyKind.Paparazzo,
            ["ruby", "heart"], false, "vauclair", H(0x202020), H(0xD8D4CC)),
        ["baroness"] = new("baroness", "The Beige Baroness", "Devourer of Colour", 820, 34, 62, true, 65, 5, 5, 4,
            [BossAttack.Teleport, BossAttack.Volley, BossAttack.Summon, BossAttack.Ring, BossAttack.Beam, BossAttack.Rain, BossAttack.Swoop, BossAttack.Spiral],
            EnemyKind.Moth, [], false, "selenne", H(0x3A3026), H(0xF6E6C4), "final"),
    };
}

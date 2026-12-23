using GloomAndGlitter.Core;
using Microsoft.Xna.Framework;

namespace GloomAndGlitter.World;

/// <summary>Look, sound and mood of a setting.</summary>
public sealed record AreaDef(
    string Id,
    string Name,
    string Epithet,
    Color Stone,
    Color StoneDark,
    Color Mortar,
    Color Moss,
    Color SkyTop,
    Color SkyBottom,
    Color Ambient,
    Color Fog,
    Color TorchLight,
    int MusicSeed,
    bool Rain = false,
    bool Embers = false);

/// <summary>The authored world: four settings, twelve levels, their links, chests and bosses.</summary>
public static class WorldData
{
    private static Color H(uint c) => ColorUtil.Hex(c);

    public static readonly IReadOnlyList<AreaDef> Areas =
    [
        new("cathedral", "The Ashen Cathedral", "Where hymns went to die",
            H(0x4A4452), H(0x2A2530), H(0x1A161E), H(0x5C4B3A), H(0x0B0812), H(0x2A1830),
            new Color(58, 50, 72), H(0x4A3A5A), H(0xFFB060), 11, Embers: true),
        new("catacombs", "The Weeping Catacombs", "Beneath the floors, the bones keep count",
            H(0x5A5040), H(0x2E281E), H(0x1A150F), H(0x3E5A3A), H(0x050806), H(0x18201A),
            new Color(44, 50, 46), H(0x3A4A3A), H(0x9AFF9A), 23),
        new("cemetery", "Thornwood Cemetery", "The moon remembers every grave",
            H(0x3E4A5A), H(0x222A36), H(0x12161E), H(0x3A5A4A), H(0x0A1020), H(0x2A3A5A),
            new Color(52, 62, 88), H(0x50607A), H(0xB0C8FF), 37, Rain: true),
        new("spire", "The Crimson Spire", "Home of Count Vauclair, eternal and alone",
            H(0x5A3A42), H(0x301A22), H(0x1A0A10), H(0x6A2030), H(0x12040A), H(0x3A0A18),
            new Color(66, 40, 52), H(0x5A2A3A), H(0xFF5050), 53, Embers: true),
    ];

    public static AreaDef Area(string id) => Areas.First(a => a.Id == id);

    private static Dictionary<char, DoorLink> Doors(params (char from, string level, char to)[] links) =>
        links.ToDictionary(l => l.from, l => new DoorLink(l.level, l.to));

    public static readonly IReadOnlyList<LevelDef> Levels =
    [
        new("cath1", "cathedral", "Nave of Ash", LevelMaps.Cath1, West: "cem1", East: "cath2",
            Doors: Doors(('1', "cata1", '1'), ('2', "spire1", '1')), Chests: ["boa"], MapX: 3, MapY: 1, Shop: "hemlock"),
        new("cath2", "cathedral", "Bell Tower Stair", LevelMaps.Cath2, West: "cath1", East: "cath3",
            Chests: ["holo_cape", "scarf"], Boss: "vesper", MapX: 4, MapY: 1),
        new("cath3", "cathedral", "Reliquary of Saint Morrow", LevelMaps.Cath3, West: "cath2",
            Chests: ["sabre", "heart"], Boss: "morrowgrave", MapX: 5, MapY: 1),

        new("cata1", "catacombs", "Ossuary Steps", LevelMaps.Cata1, East: "cata2",
            Doors: Doors(('1', "cath1", '1')), Chests: ["rapier", "corset"], MapX: 3, MapY: 2, Shop: "hemlock2"),
        new("cata2", "catacombs", "Drowned Crypt", LevelMaps.Cata2, West: "cata1", East: "cata3",
            Chests: ["boa_whip", "heart"], Boss: "warden", MapX: 4, MapY: 2),
        new("cata3", "catacombs", "Marrow Throne", LevelMaps.Cata3, West: "cata2",
            Chests: ["cape"], Boss: "marrow", MapX: 5, MapY: 2),

        new("cem1", "cemetery", "Thornwood Gate", LevelMaps.Cem1, West: "cem2", East: "cath1",
            Chests: ["fan", "longbow", "heart"], MapX: 2, MapY: 1),
        new("cem2", "cemetery", "Mausoleum Row", LevelMaps.Cem2, West: "cem3", East: "cem1",
            Chests: ["wig", "flail"], Boss: "blackfang", MapX: 1, MapY: 1),
        new("cem3", "cemetery", "Chapel of the Widow Moon", LevelMaps.Cem3, East: "cem2",
            Chests: ["bodysuit"], Boss: "selenne", MapX: 0, MapY: 1),

        new("spire1", "spire", "Crimson Gallery", LevelMaps.Spire1, East: "spire2",
            Doors: Doors(('1', "cath1", '2')), Chests: ["halberd"], MapX: 3, MapY: 0),
        new("spire2", "spire", "Hall of Bleeding Portraits", LevelMaps.Spire2, West: "spire1", East: "spire3",
            Chests: ["catsuit"], Boss: "hollowmere", MapX: 4, MapY: 0),
        new("spire3", "spire", "Throne of Eternal Night", LevelMaps.Spire3, West: "spire2",
            Boss: "vauclair", MapX: 5, MapY: 0),
    ];

    public static LevelDef Level(string id) => Levels.First(l => l.Id == id);

    public const string StartLevel = "cath1";

    /// <summary>Shop inventories: item id and price override (0 = item's own price).</summary>
    public static readonly IReadOnlyDictionary<string, string[]> Shops = new Dictionary<string, string[]>
    {
        ["hemlock"] = ["rose", "tonic", "latte", "daggers", "beret", "choker"],
        ["hemlock2"] = ["rose", "tonic", "cosmo", "latte", "sunglasses", "harness", "skates", "earrings"],
    };
}

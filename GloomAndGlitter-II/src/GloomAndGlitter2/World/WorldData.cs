using GloomAndGlitter2.Core;
using Microsoft.Xna.Framework;

namespace GloomAndGlitter2.World;

/// <summary>The live scenery drawn on top of an area's painted backdrop.</summary>
public enum SceneryKind { Manor, Neon, Disco, Ballroom, Citadel }

/// <summary>Look, sound and mood of a setting.</summary>
/// <param name="Backdrop">Index of the painted background to regrade.</param>
/// <param name="Grade">Tint applied to that painting.</param>
public sealed record AreaDef(
    string Id,
    string Name,
    string Epithet,
    Color Stone,
    Color Ambient,
    Color Fog,
    Color TorchLight,
    int Backdrop,
    Color Grade,
    SceneryKind Scenery,
    bool Rain = false,
    bool Embers = false);

/// <summary>The authored world: five settings, seventeen rooms, their links, chests and bosses.</summary>
public static class WorldData
{
    private static Color H(uint c) => ColorUtil.Hex(c);

    public static readonly IReadOnlyList<AreaDef> Areas =
    [
        new("manor", "The Greige Manor", "Every wall is eggshell. Every hope is too",
            H(0x9A8F7C), new Color(96, 88, 80), H(0x8A8070), H(0xFFD8A0), 0, new Color(235, 215, 180), SceneryKind.Manor, Embers: true),
        new("neon", "Neon Necropolis", "The dead never stopped going out",
            H(0x3A2A66), new Color(70, 52, 108), H(0x6A2A9A), H(0x40F0FF), 2, new Color(200, 130, 255), SceneryKind.Neon, Rain: true),
        new("disco", "The Drowned Discotheque", "Last call was a century ago",
            H(0x1F5560), new Color(44, 78, 96), H(0x1A6A80), H(0x60FFD0), 1, new Color(120, 225, 240), SceneryKind.Disco),
        new("ballroom", "The Moonlit Ballroom", "Nobody has asked anyone to dance",
            H(0x5A3A70), new Color(76, 58, 100), H(0x7A5AB0), H(0xFFB0F0), 3, new Color(235, 170, 255), SceneryKind.Ballroom),
        new("citadel", "The Colorless Citadel", "Where good taste goes to die",
            H(0x6A6670), new Color(72, 68, 74), H(0x77737A), H(0xF0E8D8), 3, new Color(190, 186, 180), SceneryKind.Citadel, Embers: true),
    ];

    public static AreaDef Area(string id) => Areas.First(a => a.Id == id);

    private static Dictionary<char, DoorLink> Doors(params (char from, string level, char to)[] links) =>
        links.ToDictionary(l => l.from, l => new DoorLink(l.level, l.to));

    public static readonly IReadOnlyList<LevelDef> Levels =
    [
        new("manor1", "manor", "Taupe Foyer", LevelMaps.Manor1, East: "manor2",
            Doors: Doors(('1', "neon1", '1'), ('2', "disco1", '2'), ('3', "ball1", '3')), Chests: ["boa"], MapX: 0, MapY: 1, Shop: "hemlock"),
        new("manor2", "manor", "Gallery of Swatches", LevelMaps.Manor2, West: "manor1", East: "manor3",
            Chests: ["scarf"], Boss: "swatch", MapX: 1, MapY: 1),
        new("manor3", "manor", "Eggshell Stairwell", LevelMaps.Manor3, West: "manor2", East: "manor4",
            Chests: ["holo_cape", "heart"], MapX: 2, MapY: 1),
        new("manor4", "manor", "Chapel of Beige", LevelMaps.Manor4, West: "manor3",
            Chests: ["sabre", "rapier"], Boss: "eggshell", MapX: 3, MapY: 1),

        new("neon1", "neon", "Flickering Gate", LevelMaps.Neon1, East: "neon2",
            Doors: Doors(('1', "manor1", '1')), Chests: ["daggers", "corset"], MapX: 0, MapY: 2, Shop: "hemlock2"),
        new("neon2", "neon", "Velvet Rope Row", LevelMaps.Neon2, West: "neon1", East: "neon3",
            Chests: ["boa_whip", "heart"], Boss: "bouncer", MapX: 1, MapY: 2),
        new("neon3", "neon", "Afterhours Ossuary", LevelMaps.Neon3, West: "neon2", East: "neon4",
            Chests: ["wig", "longbow"], MapX: 2, MapY: 2),
        new("neon4", "neon", "Dirge's DJ Booth", LevelMaps.Neon4, West: "neon3",
            Chests: ["cape"], Boss: "dirge", MapX: 3, MapY: 2),

        new("disco1", "disco", "Flooded Coat Check", LevelMaps.Disco1, East: "disco2",
            Doors: Doors(('2', "manor1", '2')), Chests: ["fan", "heart"], MapX: 0, MapY: 3, Shop: "hemlock2"),
        new("disco2", "disco", "The Sunken Floor", LevelMaps.Disco2, West: "disco1", East: "disco3",
            Chests: ["flail", "bodysuit"], Boss: "chrome", MapX: 1, MapY: 3),
        new("disco3", "disco", "Tidepool Lounge", LevelMaps.Disco3, West: "disco2",
            Chests: ["lipstick"], Boss: "tidepool", MapX: 2, MapY: 3),

        new("ball1", "ballroom", "Cloakroom of Echoes", LevelMaps.Ball1, East: "ball2",
            Doors: Doors(('3', "manor1", '3')), Chests: ["halberd", "heart"], MapX: 0, MapY: 0),
        new("ball2", "ballroom", "The Critics' Box", LevelMaps.Ball2, West: "ball1", East: "ball3",
            Chests: ["catsuit"], Boss: "critic", MapX: 1, MapY: 0),
        new("ball3", "ballroom", "Hall of Mirrors", LevelMaps.Ball3, West: "ball2", East: "cit1",
            Chests: ["microphone"], Boss: "beigelux", MapX: 2, MapY: 0),

        new("cit1", "citadel", "Ash-Gray Approach", LevelMaps.Cit1, West: "ball3", East: "cit2",
            Chests: ["heart", "heart"], MapX: 3, MapY: 0),
        new("cit2", "citadel", "Office of Good Taste", LevelMaps.Cit2, West: "cit1", East: "cit3",
            Chests: ["scythe"], Boss: "chancellor", MapX: 4, MapY: 0),
        new("cit3", "citadel", "Throne of Beige", LevelMaps.Cit3, West: "cit2",
            Boss: "baroness", MapX: 5, MapY: 0),
    ];

    public static LevelDef Level(string id) => Levels.First(l => l.Id == id);

    public const string StartLevel = "manor1";

    /// <summary>Shop inventories: item ids sold at each counter.</summary>
    public static readonly IReadOnlyDictionary<string, string[]> Shops = new Dictionary<string, string[]>
    {
        ["hemlock"] = ["rose", "tonic", "latte", "beret", "choker", "heels", "confetti"],
        ["hemlock2"] = ["rose", "tonic", "cosmo", "latte", "sunglasses", "harness", "skates", "earrings", "ribbon", "tiara"],
    };
}

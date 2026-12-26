namespace SuperFightingFight.Core;

public enum StageTheme
{
    NeonHarbor,
    MapleTemple,
    FrozenShrine,
    MoonCathedral,
    SunkenDunes,
}

/// <summary>A fighting arena. Scenery and music are generated from the theme.</summary>
public sealed record Stage(StageTheme Theme, string Name, string Location, int Tempo, int RootNote)
{
    public static IReadOnlyList<Stage> All { get; } =
    [
        new(StageTheme.NeonHarbor, "NEON HARBOR", "MIDNIGHT DOCKS", 132, 45),
        new(StageTheme.MapleTemple, "MAPLE TEMPLE", "AUTUMN DUSK", 112, 50),
        new(StageTheme.FrozenShrine, "FROZEN SHRINE", "NORTHERN PEAKS", 96, 52),
        new(StageTheme.MoonCathedral, "MOON CATHEDRAL", "THE OLD GRAVEYARD", 104, 43),
        new(StageTheme.SunkenDunes, "SUNKEN DUNES", "BURIED CAPITAL", 120, 47),
    ];
}

// 261206_code
// 261206_documentation

using TheVampireAndHisDog.Data;
using TheVampireAndHisDog.Rules;
using Xunit;

namespace TheVampireAndHisDog.Tests;

/// <summary>Tests the list of mobs a combat square picks from.</summary>
public class MobChoicesTests
{
    private static readonly string AppData = Path.Combine(AppContext.BaseDirectory, "AppData");

    /// <summary>Every folder of mobs is listed with its name, in order of name, and the editor's settings point at them.</summary>
    [Fact]
    public void EveryMobIsListedByName()
    {
        using var data = new GameData(AppData);
        MapEditorSettings settings = data.Load<MapEditorSettings>("DungeonCrawler/MapEditor/DungeonCrawlerMapEditor.json").Validate("editor");
        List<MobChoice> mobs = MobChoices.List(data, settings.MobsFolder);

        string[] folders = [.. Directory.GetDirectories(Path.Combine(AppData, settings.MobsFolder)).Select(Path.GetFileName).OfType<string>()];
        Assert.Equal(folders.Order(), mobs.Select(mob => mob.Id).Order());
        Assert.Contains(new MobChoice("SlimeBlue", "Blue Slime"), mobs);
        Assert.Contains(mobs, mob => mob.Id == "Bats");
        Assert.Equal(mobs.Select(mob => mob.Name).Order(StringComparer.OrdinalIgnoreCase), mobs.Select(mob => mob.Name));
        Assert.DoesNotContain(mobs, mob => mob.Id == FloorOptions.RandomMob);
        Assert.False(string.IsNullOrWhiteSpace(settings.Text.Panel.Random));
    }

    /// <summary>A folder that is not there gives no mobs.</summary>
    [Fact]
    public void ANoSuchFolderGivesNoMobs()
    {
        using var data = new GameData(AppData);

        Assert.Empty(MobChoices.List(data, "No/Such/Folder"));
    }
}

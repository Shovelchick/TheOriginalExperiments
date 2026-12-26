// 261207_code
// 261207_documentation

using Dungine.Data;
using Dungine.Rules;
using Xunit;

namespace Dungine.Tests;

/// <summary>Floors are saved in the source tree's AppData where the game runs from a build inside it.</summary>
public sealed class SourceFloorsTests : IDisposable
{
    private const string Folder = "DungeonCrawler/DungeonMap";
    private const string First = Folder + "/Floor01.json";
    private static readonly BlankFloorSettings BlankFloor = new("Level 1", 24, 24);
    private readonly string _tree = Path.Combine(Path.GetTempPath(), "TvhdSource-" + Guid.NewGuid().ToString("N"));

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Directory.Exists(_tree))
            Directory.Delete(_tree, recursive: true);
    }

    // A project folder with its AppData, and the AppData of a build under its bin folder.
    private (string Source, string Built) Tree(params string[] output)
    {
        string project = Path.Combine(_tree, "src");
        string source = Path.Combine(project, "AppData");
        string built = Path.Combine([project, "bin", .. output, "AppData"]);
        Directory.CreateDirectory(source);
        Directory.CreateDirectory(Path.Combine(built, Folder));
        File.WriteAllText(Path.Combine(project, "Dungine.csproj"), "<Project />");
        return (source, built);
    }

    /// <summary>A debug build and a publish inside the project both write, insert and remove floors in the source only.</summary>
    [Theory]
    [InlineData("Debug", "net11.0")]
    [InlineData("Release", "net11.0", "osx-arm64", "publish")]
    public void FloorsAreKeptInTheSource(params string[] output)
    {
        (string source, string built) = Tree(output);
        File.WriteAllText(Path.Combine(built, First), "stale");
        using var data = new GameData(built);
        data.KeepInSource(Folder);

        // The source has no floors folder yet, as in a fresh clone, so the blank floor makes it.
        FloorLibrary.EnsureFirst(data, First, BlankFloor);
        Assert.Equal(24, data.Load<DungeonFloorFile>(First).Width);
        Assert.True(File.Exists(Path.Combine(source, First)));
        FloorLibrary.Insert(data, Folder, 1);
        Assert.Equal(2, FloorLibrary.List(data, Folder).Count);
        FloorLibrary.Remove(data, Folder, 1);
        Assert.Equal([First], FloorLibrary.List(data, Folder).Select(floor => floor.File));
        Assert.Single(Directory.GetFiles(Path.Combine(source, Folder)));
        Assert.Equal("stale", File.ReadAllText(Path.Combine(built, First)));
        // Everything else is still read from the build's own copy.
        Assert.StartsWith(built, data.AssetPath("DungeonCrawler/Dungeon.json"));
    }

    /// <summary>A floor already in the source is not replaced by the blank one.</summary>
    [Fact]
    public void ASourceFloorIsNotOverwritten()
    {
        (string source, string built) = Tree("Debug", "net11.0");
        Directory.CreateDirectory(Path.Combine(source, Folder));
        File.WriteAllText(Path.Combine(source, First), "mine");
        using var data = new GameData(built);
        data.KeepInSource(Folder);

        FloorLibrary.EnsureFirst(data, First, BlankFloor);

        Assert.Equal("mine", File.ReadAllText(Path.Combine(source, First)));
    }

    /// <summary>A copy of the game with no source tree around it saves in its own files.</summary>
    [Fact]
    public void WithoutASourceTheGamesOwnFilesAreUsed()
    {
        string built = Path.Combine(_tree, "game", "AppData");
        Directory.CreateDirectory(built);
        using var data = new GameData(built);
        data.KeepInSource(Folder);

        FloorLibrary.EnsureFirst(data, First, BlankFloor);

        Assert.Null(data.SourceRoot);
        Assert.False(data.IsKeptInSource(First));
        Assert.True(File.Exists(Path.Combine(built, First)));
    }
}

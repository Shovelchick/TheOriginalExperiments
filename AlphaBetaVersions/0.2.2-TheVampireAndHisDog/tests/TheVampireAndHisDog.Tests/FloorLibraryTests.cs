// 261206_code
// 261206_documentation

using TheVampireAndHisDog.Data;
using TheVampireAndHisDog.Rules;
using Xunit;

namespace TheVampireAndHisDog.Tests;

/// <summary>Tests the floor list's files: listing, a blank floor, inserting below a floor and removing one.</summary>
public class FloorLibraryTests
{
    private const string Folder = "Floors";

    // A temporary AppData with copies of the shipped floors 1 and 2.
    private static (string Root, GameData Data) Shipped()
    {
        string root = Directory.CreateTempSubdirectory().FullName;
        string folder = Directory.CreateDirectory(Path.Combine(root, Folder)).FullName;
        string source = Path.Combine(AppContext.BaseDirectory, "AppData", "DungeonCrawler", "DungeonMap");
        foreach (string name in new[] { "Floor01.json", "Floor02.json" })
            File.Copy(Path.Combine(source, name), Path.Combine(folder, name));

        return (root, new GameData(root));
    }

    /// <summary>A blank floor is valid, open inside a wall, and writes and loads back as itself.</summary>
    [Fact]
    public void BlankFloorIsValidAndRoundTrips()
    {
        DungeonFloorFile blank = FloorLibrary.Blank(3, "Level 3");
        blank.Validate("blank");
        FloorEditor floor = FloorEditor.From(blank);
        string root = Directory.CreateTempSubdirectory().FullName;
        try
        {
            File.WriteAllText(Path.Combine(root, "b.json"), blank.ToJson());
            using var data = new GameData(root);

            Assert.Equal(blank.ToJson(), data.Load<DungeonFloorFile>("b.json").ToJson());
            Assert.Equal(blank.ToJson(), FloorEditor.From(blank).ToFile().ToJson());
            Assert.Equal((20, 20), (blank.Width, blank.Height));
            Assert.Equal(DungeonCell.Floor, floor.CellAt(0, 0));
            Assert.Equal(DungeonEdge.Wall, floor.EdgeAt(0, 0, Facing.North));
            Assert.Equal(DungeonEdge.Wall, floor.EdgeAt(19, 19, Facing.East));
            Assert.Equal(DungeonEdge.Open, floor.EdgeAt(5, 5, Facing.North));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    /// <summary>The list is in order of floor number, with the names from the files.</summary>
    [Fact]
    public void ListIsInOrderOfNumber()
    {
        (string root, GameData data) = Shipped();
        try
        {
            using (data)
            {
                List<FloorEntry> floors = FloorLibrary.List(data, Folder);

                Assert.Equal([1, 2], floors.Select(floor => floor.Number));
                Assert.Equal(["Floors/Floor01.json", "Floors/Floor02.json"], floors.Select(floor => floor.File));
                Assert.Equal("Level 2", floors[1].Name);
            }
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    /// <summary>Inserting below floor 1 makes a blank floor 2 and moves the old floor 2 to 3, with its default name following; removing it puts everything back.</summary>
    [Fact]
    public void InsertingAndRemovingRenumbersTheFloorsAfter()
    {
        (string root, GameData data) = Shipped();
        try
        {
            using (data)
            {
                string first = File.ReadAllText(Path.Combine(root, Folder, "Floor01.json"));
                string second = File.ReadAllText(Path.Combine(root, Folder, "Floor02.json"));

                FloorEntry added = FloorLibrary.Insert(data, Folder, 1);

                Assert.Equal(2, added.Number);
                Assert.Equal(first, File.ReadAllText(Path.Combine(root, Folder, "Floor01.json")));
                Assert.Equal(FloorLibrary.Blank(2, "Level 2").ToJson(), File.ReadAllText(Path.Combine(root, Folder, "Floor02.json")));
                DungeonFloorFile moved = data.Load<DungeonFloorFile>("Floors/Floor03.json");
                Assert.Equal((3, "Level 3"), (moved.Floor, moved.Name));
                Assert.Equal(second.Replace("\"floor\": 2", "\"floor\": 3").Replace("Level 2", "Level 3"), File.ReadAllText(Path.Combine(root, Folder, "Floor03.json")));
                Assert.Equal(3, FloorLibrary.List(data, Folder).Count);

                FloorLibrary.Remove(data, Folder, 2);

                Assert.Equal(2, Directory.GetFiles(Path.Combine(root, Folder), "*.json").Length);
                Assert.Equal(first, File.ReadAllText(Path.Combine(root, Folder, "Floor01.json")));
                Assert.Equal(second, File.ReadAllText(Path.Combine(root, Folder, "Floor02.json")));
                Assert.Empty(Directory.GetFiles(Path.Combine(root, Folder), "*.saving"));
            }
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    /// <summary>Inserting below the last floor adds one at the end, and removing a floor that is not there is refused.</summary>
    [Fact]
    public void InsertAtTheEndAndRemoveMissingFloor()
    {
        (string root, GameData data) = Shipped();
        try
        {
            using (data)
            {
                Assert.Equal("Floors/Floor03.json", FloorLibrary.Insert(data, Folder, 2).File);
                Assert.Throws<InvalidDataException>(() => FloorLibrary.Remove(data, Folder, 9));
                Assert.Equal(3, FloorLibrary.List(data, Folder).Count);
            }
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    /// <summary>The floor that was on the grid keeps its place: its number moves with an insert or a remove, or is gone.</summary>
    [Theory]
    [InlineData(1, 1, 1)]
    [InlineData(2, 1, 3)]
    [InlineData(5, 1, 6)]
    public void NumberAfterInsert(int number, int after, int expected) => Assert.Equal(expected, FloorLibrary.AfterInsert(number, after));

    /// <summary>The floor that was on the grid keeps its place when a floor is removed, unless it is the one removed.</summary>
    [Fact]
    public void NumberAfterRemove()
    {
        Assert.Equal(1, FloorLibrary.AfterRemove(1, 2));
        Assert.Null(FloorLibrary.AfterRemove(2, 2));
        Assert.Equal(2, FloorLibrary.AfterRemove(3, 2));
    }
}

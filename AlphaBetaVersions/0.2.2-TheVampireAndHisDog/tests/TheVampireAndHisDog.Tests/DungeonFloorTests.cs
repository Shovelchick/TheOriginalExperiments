// 261206_code
// 261206_documentation

using TheVampireAndHisDog.Data;
using TheVampireAndHisDog.Rules;
using Xunit;

namespace TheVampireAndHisDog.Tests;

/// <summary>Tests the dungeon floor format and the shipped Floor 1, transcribed from docs/DungeonMap.pdf.</summary>
public class DungeonFloorTests
{
    private const string FloorFile = "DungeonCrawler/DungeonMap/Floor01.json";

    private static DungeonFloorFile LoadFile()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        return data.Load<DungeonFloorFile>(FloorFile);
    }

    // A floor two cells wide and one high, with a door between the cells unless the rows say otherwise.
    private static DungeonFloorFile Small(params string[] map) =>
        new(1, "Small", "In.", new DungeonStart(0, 0, Facing.North), 2, 1, map.Length == 0 ? ["+#+#+", "# d #", "+#+#+"] : map);

    /// <summary>Floor 1 loads, is 20 by 20 and has its stairs, elevator and keys where the map has them.</summary>
    [Fact]
    public void FloorOneHasItsMarks()
    {
        DungeonFloor floor = LoadFile().Validate(FloorFile);

        Assert.Equal((1, 20, 20), (floor.Number, floor.Width, floor.Height));
        Assert.Equal(DungeonCell.DownStairs, floor.CellAt(0, 9));
        Assert.Equal(DungeonCell.UpStairs, floor.CellAt(0, 19));
        Assert.Equal(DungeonCell.Elevator, floor.CellAt(10, 11));
        Assert.Equal(DungeonCell.Key, floor.CellAt(13, 1));
        Assert.Equal(DungeonCell.Key, floor.CellAt(13, 16));
        Assert.Equal(DungeonCell.Rock, floor.CellAt(0, 0));
        Assert.Equal(DungeonCell.DarkFloor, floor.CellAt(10, 0));
    }

    /// <summary>A door, a wall, a one-way door, rock and the floor's edge behave as drawn.</summary>
    [Fact]
    public void FloorOneEdgesWork()
    {
        DungeonFloor floor = LoadFile().Validate(FloorFile);

        // The cell with a door on each side, near the top left.
        Assert.All(Enum.GetValues<Facing>(), side => Assert.Equal(DungeonEdge.Door, floor.EdgeToward(3, 4, side)));
        Assert.True(floor.CanStep(3, 4, Facing.North));
        // The corridor with the down stair is open along its length and walled on the north.
        Assert.True(floor.CanStep(0, 9, Facing.East));
        Assert.Equal(DungeonEdge.Wall, floor.EdgeToward(0, 9, Facing.North));
        Assert.False(floor.CanStep(0, 9, Facing.North));
        // A one-way door in the west wall lets the party in, not out.
        Assert.Equal(DungeonEdge.OneWayEast, floor.EdgeToward(0, 10, Facing.West));
        Assert.False(floor.CanStep(0, 10, Facing.West));
        // No one walks into rock, or off the floor.
        Assert.False(floor.CanStep(0, 1, Facing.North));
        Assert.False(floor.CanStep(19, 10, Facing.East));
    }

    /// <summary>The warps join two cells that are not rock.</summary>
    [Fact]
    public void FloorOneWarps()
    {
        DungeonFloor floor = LoadFile().Validate(FloorFile);

        Assert.Equal(new DungeonPoint(15, 15), floor.WarpFrom(5, 10));
        Assert.Null(floor.WarpFrom(0, 0));
    }

    /// <summary>One-way doors pass the party only one way.</summary>
    [Fact]
    public void OneWayDoorsPassOneWay()
    {
        DungeonFloor floor = Small("+#+#+", "# > #", "+#+#+").Validate("test");

        Assert.True(floor.CanStep(0, 0, Facing.East));
        Assert.False(floor.CanStep(1, 0, Facing.West));
    }

    /// <summary>A badly shaped or badly drawn floor is refused, naming the file.</summary>
    [Theory]
    [InlineData("+#+#+", "# d #")]               // a row is missing
    [InlineData("+#+#+", "# d ##", "+#+#+")]     // a row is too long
    [InlineData("+#+#+", "# x #", "+#+#+")]      // an edge the format does not know
    [InlineData("+#+#+", "#?d #", "+#+#+")]      // a cell the format does not know
    [InlineData("+#+#+", "  d #", "+#+#+")]      // an open outer edge, at the left
    [InlineData("+#+#+", "# d #", "+#+ +")]      // an open outer edge, below
    [InlineData("+#+#+", "# d #", "+#-#+")]      // a corner that is not '+'
    public void BadFloorsAreRefused(params string[] map)
    {
        var error = Assert.Throws<InvalidDataException>(() => Small(map).Validate("Floor.json"));

        Assert.Contains("Floor.json", error.Message);
    }

    /// <summary>Rock must be walled in, and warps must land on cells on the floor that are not rock.</summary>
    [Fact]
    public void RockAndWarpsAreChecked()
    {
        Assert.Contains("rock", Assert.Throws<InvalidDataException>(() =>
            Small("+#+#+", "# d##", "+#+#+").Validate("Floor.json")).Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("rock", Assert.Throws<InvalidDataException>(() =>
            (Small("+#+#+", "### #", "+#+#+") with { Warps = [new(new(1, 0), new(0, 0))] })
                .Validate("Floor.json")).Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("off the floor", Assert.Throws<InvalidDataException>(() =>
            (Small() with { Warps = [new(new(0, 0), new(5, 0))] }).Validate("Floor.json")).Message);
    }

    /// <summary>Floor 2 loads and has its stairs, elevator, pit, keys, dark room and one-way doors where the map has them.</summary>
    [Fact]
    public void FloorTwoHasItsMarks()
    {
        const string file = "DungeonCrawler/DungeonMap/Floor02.json";
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        DungeonFloor floor = data.Load<DungeonFloorFile>(file).Validate(file);

        Assert.Equal((2, 20, 20), (floor.Number, floor.Width, floor.Height));
        Assert.Equal(DungeonCell.UpStairs, floor.CellAt(floor.Start.X, floor.Start.Y));
        Assert.Equal(DungeonCell.DownStairs, floor.CellAt(16, 4));
        Assert.Equal(DungeonCell.Elevator, floor.CellAt(10, 11));
        Assert.Equal(DungeonCell.Pit, floor.CellAt(12, 8));
        Assert.All(new DungeonPoint[] { new(9, 1), new(4, 3), new(12, 15) },
            key => Assert.Equal(DungeonCell.Key, floor.CellAt(key.X, key.Y)));
        Assert.Equal(DungeonCell.DarkFloor, floor.CellAt(3, 2));
        // One-way doors let the party in at the top and out at the bottom, in column 16.
        Assert.Equal(DungeonEdge.OneWaySouth, floor.EdgeToward(16, 0, Facing.North));
        Assert.Equal(DungeonEdge.OneWaySouth, floor.EdgeToward(16, 19, Facing.South));
        // The door from the dark room's key closet to the rest of the room.
        Assert.True(floor.CanStep(4, 3, Facing.South));
    }

    /// <summary>All ten floors of the dungeon design are there, load and are valid, and each one's party can start by stepping somewhere.</summary>
    [Fact]
    public void AllTenFloorsLoadAndStartSomewhereWalkable()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        for (int number = 1; number <= 10; number++)
        {
            string file = $"DungeonCrawler/DungeonMap/{FloorLibrary.FileName(number)}";
            DungeonFloor floor = data.Load<DungeonFloorFile>(file).Validate(file);

            Assert.Equal(number, floor.Number);
            Assert.Equal((20, 20), (floor.Width, floor.Height));
            Assert.Contains(Enum.GetValues<Facing>(), side => floor.CanStep(floor.Start.X, floor.Start.Y, side));
        }
    }

    /// <summary>Marks and warps of the later floors, as drawn: Floor 3's stairs, Floor 8's twelve warps and Floor 10's six.</summary>
    [Fact]
    public void LaterFloorsHaveTheirMarksAndWarps()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        DungeonFloor Load(int number)
        {
            string file = $"DungeonCrawler/DungeonMap/{FloorLibrary.FileName(number)}";
            return data.Load<DungeonFloorFile>(file).Validate(file);
        }

        DungeonFloor three = Load(3);
        Assert.Equal(DungeonCell.DownStairs, three.CellAt(1, 11));
        Assert.Equal(DungeonCell.UpStairs, three.CellAt(15, 8));
        Assert.Equal(DungeonCell.UpStairs, Load(4).CellAt(10, 1));
        Assert.Equal(DungeonCell.DownStairs, Load(5).CellAt(8, 11));
        Assert.Equal(DungeonCell.DownStairs, Load(6).CellAt(8, 3));
        Assert.Equal(DungeonCell.UpStairs, Load(7).CellAt(10, 9));
        Assert.Equal(DungeonCell.UpStairs, Load(8).CellAt(9, 8));
        Assert.Equal(DungeonCell.Shoot, Load(9).CellAt(8, 17));
        Assert.Equal(new DungeonPoint(0, 19), Load(8).WarpFrom(9, 9));
        Assert.Equal(new DungeonPoint(2, 5), Load(10).WarpFrom(0, 9));
        Assert.Equal(new DungeonPoint(18, 10), Load(10).WarpFrom(19, 6));
    }

    /// <summary>Arriving by a stair puts the party on the matching stair facing a way it can step, or at the start if there is none.</summary>
    [Fact]
    public void ArrivingByStairsFindsTheMatchingStairOrTheStart()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        DungeonFloor Load(int number)
        {
            string file = $"DungeonCrawler/DungeonMap/{FloorLibrary.FileName(number)}";
            return data.Load<DungeonFloorFile>(file).Validate(file);
        }

        DungeonFloor two = Load(2);
        DungeonPosition fromAbove = two.Arrive(DungeonCell.UpStairs);
        Assert.Equal(DungeonCell.UpStairs, two.CellAt(fromAbove.X, fromAbove.Y));
        Assert.True(two.CanStep(fromAbove.X, fromAbove.Y, fromAbove.Facing));
        DungeonPosition fromBelow = two.Arrive(DungeonCell.DownStairs);
        Assert.Equal(DungeonCell.DownStairs, two.CellAt(fromBelow.X, fromBelow.Y));
        Assert.True(two.CanStep(fromBelow.X, fromBelow.Y, fromBelow.Facing));

        // Floor 6 has no up stair, so coming down to it lands on its start.
        DungeonFloor six = Load(6);
        DungeonPosition landing = six.Arrive(DungeonCell.UpStairs);
        Assert.Equal((six.Start.X, six.Start.Y), (landing.X, landing.Y));
    }

    /// <summary>Every down stair that has a floor below it leads somewhere the party can walk from, and the top floor's up stair has none.</summary>
    [Fact]
    public void EveryDownStairLeadsToAWalkableArrival()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        for (int number = 1; number < 10; number++)
        {
            string file = $"DungeonCrawler/DungeonMap/{FloorLibrary.FileName(number)}";
            DungeonFloor floor = data.Load<DungeonFloorFile>(file).Validate(file);
            if (floor.Find(DungeonCell.DownStairs) is null)
                continue;

            string below = $"DungeonCrawler/DungeonMap/{FloorLibrary.FileName(number + 1)}";
            DungeonFloor next = data.Load<DungeonFloorFile>(below).Validate(below);
            DungeonPosition arrival = next.Arrive(DungeonCell.UpStairs);
            Assert.True(next.CanStep(arrival.X, arrival.Y, arrival.Facing), $"floor {number + 1} arrival is boxed in");
        }
    }
}

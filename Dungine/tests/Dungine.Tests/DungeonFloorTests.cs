// 261207_code
// 261207_documentation

using Dungine.Rules;
using Xunit;

namespace Dungine.Tests;

/// <summary>Tests the dungeon floor format.</summary>
public class DungeonFloorTests
{
    // A floor two cells wide and one high, with a door between the cells unless the rows say otherwise.
    private static DungeonFloorFile Small(params string[] map) =>
        new(1, "Small", "In.", new DungeonStart(0, 0, Facing.North), 2, 1, map.Length == 0 ? ["+#+#+", "# d #", "+#+#+"] : map);

    /// <summary>A floor over the largest size, either way, is refused, naming the file; one at that size is not.</summary>
    [Theory]
    [InlineData(24, 24, true)]
    [InlineData(25, 24, false)]
    [InlineData(24, 25, false)]
    public void FloorsOverTheLargestSizeAreRefused(int width, int height, bool allowed)
    {
        DungeonFloorFile floor = FloorLibrary.Blank(1, "Big", width, height);

        if (allowed)
            floor.Validate("Floor.json", 24);
        else
            Assert.Contains("Floor.json", Assert.Throws<InvalidDataException>(() => floor.Validate("Floor.json", 24)).Message);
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

    /// <summary>Arriving by a stair puts the party on the matching stair facing a way it can step, or at the start if there is none.</summary>
    [Fact]
    public void ArrivingByStairsFindsTheMatchingStairOrTheStart()
    {
        DungeonFloor stairs = Small("+#+#+", "#U D#", "+#+#+").Validate("test");

        foreach (DungeonCell stair in new[] { DungeonCell.UpStairs, DungeonCell.DownStairs })
        {
            DungeonPosition arrival = stairs.Arrive(stair);
            Assert.Equal(stair, stairs.CellAt(arrival.X, arrival.Y));
            Assert.True(stairs.CanStep(arrival.X, arrival.Y, arrival.Facing));
        }

        DungeonFloor none = Small("+#+#+", "#   #", "+#+#+").Validate("test");
        DungeonPosition landing = none.Arrive(DungeonCell.UpStairs);
        Assert.Equal((none.Start.X, none.Start.Y), (landing.X, landing.Y));
    }
}

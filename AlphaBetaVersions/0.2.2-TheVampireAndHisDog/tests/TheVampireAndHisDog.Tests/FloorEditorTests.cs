// 261206_code
// 261206_documentation

using TheVampireAndHisDog.Data;
using TheVampireAndHisDog.Rules;
using Xunit;

namespace TheVampireAndHisDog.Tests;

/// <summary>Tests changing the options of a dungeon floor's cells and writing the floor back.</summary>
public class FloorEditorTests
{
    // Three cells across and two down, every edge between them open, the party starting at the top left.
    private static FloorEditor Open() => FloorEditor.From(new DungeonFloorFile(
        1, "Test", "In.", new DungeonStart(0, 0, Facing.North), 3, 2,
        ["+#+#+#+", "#     #", "+ + + +", "#     #", "+#+#+#+"]));

    /// <summary>A door set on one side of a cell is on the neighbour's facing side too, and turning it off leaves a wall.</summary>
    [Fact]
    public void DoorsAreSharedByBothCellsAndTurnBackIntoWalls()
    {
        FloorEditor editor = Open();

        Assert.True(editor.Toggle(FloorOptions.ForSide(FloorOptions.VisibleDoor, Facing.East), 0, 0));
        Assert.Equal(DungeonEdge.Door, editor.EdgeAt(0, 0, Facing.East));
        Assert.Equal(DungeonEdge.Door, editor.EdgeAt(1, 0, Facing.West));
        Assert.True(editor.IsOn("door:W", 1, 0));
        Assert.False(editor.IsOn("hdoor:E", 0, 0));

        Assert.True(editor.Toggle("door:E", 0, 0));
        Assert.Equal(DungeonEdge.Wall, editor.EdgeAt(1, 0, Facing.West));
    }

    /// <summary>A hidden door is a door that is listed as hidden once, whichever of its two cells set it, and switching kinds replaces the old one.</summary>
    [Fact]
    public void HiddenDoorsAreListedOnce()
    {
        FloorEditor editor = Open();

        Assert.True(editor.Toggle("hdoor:S", 1, 0));
        Assert.True(editor.IsHidden(1, 1, Facing.North));
        Assert.Equal(new DungeonEdgeMark(1, 1, Facing.North), Assert.Single(editor.ToFile().Hidden!));
        editor.ToFile().Validate("test.json");

        Assert.True(editor.Toggle("door:N", 1, 1));
        Assert.False(editor.IsHidden(1, 0, Facing.South));
        Assert.Null(editor.ToFile().Hidden);
        Assert.True(editor.Toggle("hdoor:E", 0, 1));
        Assert.True(editor.Toggle("honeway:E", 0, 1));
        Assert.Equal(DungeonEdge.OneWayEast, editor.EdgeAt(0, 1, Facing.East));
        Assert.Single(editor.ToFile().Hidden!);
    }

    /// <summary>A one-way door opens the way of the side it was set on, and the other cell does not show it as its own.</summary>
    [Fact]
    public void OneWayDoorsOpenTheWayOfTheirSide()
    {
        FloorEditor editor = Open();

        Assert.True(editor.Toggle("oneway:N", 1, 1));
        Assert.Equal(DungeonEdge.OneWayNorth, editor.EdgeAt(1, 1, Facing.North));
        Assert.Equal(DungeonEdge.OneWayNorth, editor.EdgeAt(1, 0, Facing.South));
        Assert.False(editor.IsOn("oneway:S", 1, 0));
        Assert.True(new DungeonFloor(editor.ToFile()).CanStep(1, 1, Facing.North));
    }

    /// <summary>Rock gets four walls and loses its notes; nothing joins it with a door, and the party's start cannot become rock.</summary>
    [Fact]
    public void InaccessibleCellsAreWalledAndRefuseDoors()
    {
        FloorEditor editor = Open();
        Assert.True(editor.Toggle("door:E", 1, 0));
        Assert.True(editor.Toggle("seal", 2, 0));

        Assert.True(editor.Toggle("rock", 2, 0));
        Assert.Equal(DungeonCell.Rock, editor.CellAt(2, 0));
        Assert.All(Enum.GetValues<Facing>(), side => Assert.Equal(DungeonEdge.Wall, editor.EdgeAt(2, 0, side)));
        Assert.Null(editor.MarksAt(2, 0));
        Assert.False(editor.Toggle("door:E", 1, 0));
        Assert.False(editor.Toggle("seal", 2, 0));
        Assert.False(editor.Toggle("rock", 0, 0));
        editor.ToFile().Validate("test.json");

        Assert.True(editor.Toggle("rock", 2, 0));
        Assert.Equal(DungeonCell.Floor, editor.CellAt(2, 0));
        Assert.False(editor.Toggle("pit", 5, 5));
    }

    /// <summary>A cell is one kind at a time; a turn table keeps its direction and a key its name, and both are dropped with the kind.</summary>
    [Fact]
    public void CellKindsReplaceEachOther()
    {
        FloorEditor editor = Open();

        Assert.True(editor.Toggle("pit", 1, 0));
        Assert.True(editor.Toggle("stairs:up", 1, 0));
        Assert.Equal(DungeonCell.UpStairs, editor.CellAt(1, 0));
        Assert.False(editor.IsOn("pit", 1, 0));

        Assert.True(editor.Toggle("rot:cw", 1, 1));
        Assert.True(editor.IsOn("rot:cw", 1, 1));
        Assert.True(editor.Toggle("rot:ccw", 1, 1));
        Assert.False(editor.IsOn("rot:cw", 1, 1));
        Assert.Equal(new DungeonCellNotes(1, 1, Rotator: "CCW"), Assert.Single(editor.ToFile().Notes!));
        Assert.True(editor.Toggle("rot:ccw", 1, 1));
        Assert.Equal(DungeonCell.Floor, editor.CellAt(1, 1));
        Assert.Null(editor.ToFile().Notes);

        Assert.True(editor.Toggle("key", 2, 1));
        editor.SetText("key", 2, 1, "Silver");
        Assert.Equal("Silver", editor.TextOf("key", 2, 1));
        Assert.Equal(new DungeonCellNotes(2, 1, Key: "Silver"), Assert.Single(editor.ToFile().Notes!));
        Assert.True(editor.Toggle("elevator", 2, 1));
        Assert.Equal("", editor.TextOf("key", 2, 1));
        Assert.Null(editor.ToFile().Notes);
    }

    /// <summary>Light-source sides can be ticked together, are saved as letters in the order N, E, S, W and read back.</summary>
    [Fact]
    public void LightSourceSidesAreTickedTogetherAndSaved()
    {
        FloorEditor editor = Open();

        Assert.True(editor.Toggle("light:W", 1, 0));
        Assert.True(editor.Toggle("light:N", 1, 0));
        Assert.True(editor.IsOn("light:N", 1, 0));
        Assert.True(editor.IsOn("light:W", 1, 0));
        Assert.False(editor.IsOn("light:E", 1, 0));
        Assert.False(editor.IsOn("light:N", 0, 0));
        DungeonCellNotes note = Assert.Single(editor.ToFile().Notes!);
        Assert.Equal(new DungeonCellNotes(1, 0, Torches: "NW"), note);
        Assert.Contains("\"torches\": \"NW\"", editor.ToFile().ToJson());

        FloorEditor again = FloorEditor.From(editor.ToFile());
        Assert.True(again.IsOn("light:N", 1, 0) && again.IsOn("light:W", 1, 0));

        Assert.True(editor.Toggle("light:N", 1, 0));
        Assert.True(editor.Toggle("light:W", 1, 0));
        Assert.Null(editor.ToFile().Notes);
        Assert.Equal(Facing.South, FloorOptions.TorchSide("light:S"));
        Assert.Null(FloorOptions.TorchSide("light:X"));
        Assert.Null(FloorOptions.TorchSide("door:N"));
    }

    /// <summary>Message, comment and combat each have a text that is saved while the option is on, and nothing once it is off.</summary>
    [Fact]
    public void TextOptionsKeepTheirTextOnlyWhileOn()
    {
        FloorEditor editor = Open();

        editor.SetText("message", 1, 0, "ignored: not on yet");
        Assert.Equal("", editor.TextOf("message", 1, 0));
        Assert.True(editor.Toggle("message", 1, 0));
        editor.SetText("message", 1, 0, "A cold draught.");
        Assert.True(editor.Toggle("combat", 1, 0));
        editor.SetText("combat", 1, 0, "Rats");
        Assert.True(editor.Toggle("comment", 1, 0));
        Assert.True(editor.Toggle("event", 1, 0));
        Assert.Equal(new DungeonCellNotes(1, 0, Message: "A cold draught.", Comment: "", Combat: "Rats", SpecialEvent: true),
            Assert.Single(editor.ToFile().Notes!));

        Assert.True(editor.Toggle("message", 1, 0));
        Assert.True(editor.Toggle("combat", 1, 0));
        Assert.True(editor.Toggle("comment", 1, 0));
        Assert.True(editor.Toggle("event", 1, 0));
        Assert.Null(editor.ToFile().Notes);
    }

    /// <summary>A combat starts on Random, can be changed to a mob, and is written with what was picked.</summary>
    [Fact]
    public void ACombatStartsOnRandomAndKeepsTheMobPicked()
    {
        FloorEditor editor = Open();

        editor.SetText("combat", 1, 0, "Bats");
        Assert.Equal("", editor.TextOf("combat", 1, 0));
        Assert.True(editor.Toggle("combat", 1, 0));
        Assert.Equal(FloorOptions.RandomMob, editor.TextOf("combat", 1, 0));
        Assert.Equal(FloorOptions.RandomMob, Assert.Single(editor.ToFile().Notes!).Combat);
        editor.SetText("combat", 1, 0, "Bats");
        Assert.Equal("Bats", Assert.Single(editor.ToFile().Notes!).Combat);
        Assert.True(editor.Toggle("combat", 1, 0));
        Assert.True(editor.Toggle("combat", 1, 0));
        Assert.Equal(FloorOptions.RandomMob, editor.TextOf("combat", 1, 0));
    }

    /// <summary>A teleporter's Start cells send the party to the End cell of the same number, and an End is the only one for its number.</summary>
    [Fact]
    public void TeleportersJoinStartsToTheEndWithTheirNumber()
    {
        FloorEditor editor = Open();

        Assert.True(editor.Toggle("tp:start", 0, 1));
        Assert.True(editor.Toggle("tp:start", 1, 0));
        Assert.True(editor.Toggle("tp:end", 2, 1));
        DungeonWarp[] expected = [new DungeonWarp(new(1, 0), new(2, 1)), new DungeonWarp(new(0, 1), new(2, 1))];
        Assert.Equal(expected, editor.ToFile().Warps!);

        // A second End with the same number takes the number over.
        Assert.True(editor.Toggle("tp:end", 1, 1));
        Assert.False(editor.IsOn("tp:end", 2, 1));
        Assert.All(editor.ToFile().Warps!, warp => Assert.Equal(new DungeonPoint(1, 1), warp.To));

        // A Start whose number has no End is left out of the file; giving the End the number brings it back.
        editor.SetText("tp:start", 0, 1, "2");
        Assert.Single(editor.ToFile().Warps!);
        editor.SetText("tp:end", 1, 1, "2");
        Assert.Single(editor.ToFile().Warps!);
        editor.SetText("tp:start", 1, 0, "2");
        Assert.Equal(2, editor.ToFile().Warps!.Length);
        editor.ToFile().Validate("test.json");

        Assert.True(editor.Toggle("tp:end", 1, 1));
        Assert.True(editor.Toggle("tp:start", 1, 1));
        Assert.Equal(TeleporterRole.Start, editor.MarksAt(1, 1)!.Teleporter);
    }

    /// <summary>A start finds its end, an end finds every start with its number, and anything else finds nothing.</summary>
    [Fact]
    public void TeleporterPartnersAreTheOtherEndsOfTheLink()
    {
        FloorEditor editor = Open();
        editor.Toggle("tp:start", 0, 1);
        editor.Toggle("tp:start", 1, 0);
        editor.Toggle("tp:end", 2, 1);

        Assert.Equal([(2, 1)], editor.TeleporterPartners(0, 1));
        Assert.Equal([(2, 1)], editor.TeleporterPartners(1, 0));
        Assert.Equal([(1, 0), (0, 1)], editor.TeleporterPartners(2, 1));
        Assert.Empty(editor.TeleporterPartners(0, 0));
        editor.SetText("tp:start", 0, 1, "2");
        Assert.Empty(editor.TeleporterPartners(0, 1));
        Assert.Equal([(1, 0)], editor.TeleporterPartners(2, 1));
    }

    /// <summary>A floor with every kind of edit is written, loads again and is the same floor.</summary>
    [Fact]
    public void EditedFloorLoadsBackAsTheSameFloor()
    {
        FloorEditor editor = Open();
        editor.Toggle("hdoor:E", 0, 0);
        editor.Toggle("oneway:S", 1, 0);
        editor.Toggle("message", 2, 1);
        editor.SetText("message", 2, 1, "He said \"hello\" + <left>.");
        editor.Toggle("seal", 0, 1);
        editor.Toggle("tp:start", 0, 1);
        editor.Toggle("tp:end", 2, 0);
        string json = editor.ToFile().ToJson();

        string folder = Path.Combine(Path.GetTempPath(), "TvhdEdit-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            using var data = new GameData(folder);
            data.WriteText("Floor.json", json);
            DungeonFloorFile loaded = data.Load<DungeonFloorFile>("Floor.json");
            loaded.Validate("Floor.json");

            Assert.Equal(json, FloorEditor.From(loaded).ToFile().ToJson());
            Assert.Equal("He said \"hello\" + <left>.", loaded.Notes!.Single(note => note.Message is not null).Message);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    /// <summary>A floor file's hidden doors and notes are checked: they must name a door on the floor and a turn direction that exists.</summary>
    [Fact]
    public void BadHiddenDoorsAndNotesAreRefused()
    {
        DungeonFloorFile floor = Open().ToFile();

        Assert.Contains("not a door", Assert.Throws<InvalidDataException>(
            () => (floor with { Hidden = [new DungeonEdgeMark(1, 1, Facing.North)] }).Validate("f.json")).Message);
        Assert.Contains("off the floor", Assert.Throws<InvalidDataException>(
            () => (floor with { Hidden = [new DungeonEdgeMark(9, 1, Facing.West)] }).Validate("f.json")).Message);
        Assert.Contains("North or West", Assert.Throws<InvalidDataException>(
            () => (floor with { Hidden = [new DungeonEdgeMark(1, 1, Facing.East)] }).Validate("f.json")).Message);
        Assert.Contains("off the floor", Assert.Throws<InvalidDataException>(
            () => (floor with { Notes = [new DungeonCellNotes(3, 0, MagicSeal: true)] }).Validate("f.json")).Message);
        Assert.Contains("CW", Assert.Throws<InvalidDataException>(
            () => (floor with { Notes = [new DungeonCellNotes(0, 0, Rotator: "left")] }).Validate("f.json")).Message);
    }
}

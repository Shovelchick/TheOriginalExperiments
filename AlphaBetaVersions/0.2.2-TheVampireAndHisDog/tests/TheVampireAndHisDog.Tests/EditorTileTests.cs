// 261206_code
// 261206_documentation

using Microsoft.Xna.Framework;
using TheVampireAndHisDog.Data;
using TheVampireAndHisDog.Rules;
using TheVampireAndHisDog.Scenes;
using Xunit;

namespace TheVampireAndHisDog.Tests;

/// <summary>Tests which tile and chips the Dungeon Crawler Map Editor shows for a cell, and that its art settings are sound.</summary>
public class EditorTileTests
{
    private static readonly CellLook Plain = new(DungeonCell.Floor, null, false, false, false, false, false, false, null);

    /// <summary>A plain floor stays black; a cell's kind picks its tile, with the turn direction for a rotator.</summary>
    [Theory]
    [InlineData("Floor", null, "Empty")]
    [InlineData("UpStairs", null, "StairsUp")]
    [InlineData("DownStairs", null, "StairsDown")]
    [InlineData("Elevator", null, "Elevator")]
    [InlineData("Pit", null, "Pit")]
    [InlineData("Shoot", null, "Chute")]
    [InlineData("TurnTable", "CW", "RotatorClockwise")]
    [InlineData("TurnTable", "CCW", "RotatorCounterClockwise")]
    [InlineData("TurnTable", null, "RotatorClockwise")]
    [InlineData("Key", null, "Key")]
    [InlineData("DarkFloor", null, "Darkness")]
    [InlineData("Rock", null, "Inaccessible")]
    public void KindPicksTheTile(string kind, string? rotator, string expected)
    {
        (EditorTile tile, EditorTile[] chips) = (Plain with { Kind = Enum.Parse<DungeonCell>(kind), Rotator = rotator }).Layers();

        Assert.Equal(Enum.Parse<EditorTile>(expected), tile);
        Assert.Empty(chips);
    }

    /// <summary>Each thing noted on a plain floor is a tile of its own when it is the only one.</summary>
    [Theory]
    [InlineData("teleporter", "Teleporter")]
    [InlineData("combat", "Combat")]
    [InlineData("seal", "MagicSeal")]
    [InlineData("event", "SpecialEvent")]
    [InlineData("message", "MessagePost")]
    [InlineData("comment", "Comment")]
    public void ANoteAloneIsATile(string note, string expected)
    {
        CellLook look = note switch
        {
            "teleporter" => Plain with { Teleporter = true },
            "combat" => Plain with { Combat = true },
            "seal" => Plain with { Seal = true },
            "event" => Plain with { Event = true },
            "message" => Plain with { Message = true },
            _ => Plain with { Comment = true },
        };

        Assert.Equal((Enum.Parse<EditorTile>(expected), Array.Empty<EditorTile>()), look.Layers());
    }

    /// <summary>When a cell has several things, its kind is the tile; on a plain floor the first note is, and the rest are chips in order.</summary>
    [Fact]
    public void SeveralThingsLayerKindFirstThenNotesInOrder()
    {
        (EditorTile tile, EditorTile[] chips) = (Plain with { Kind = DungeonCell.DarkFloor, Comment = true, Message = true }).Layers();
        Assert.Equal(EditorTile.Darkness, tile);
        Assert.Equal([EditorTile.MessagePost, EditorTile.Comment], chips);

        (tile, chips) = (Plain with { Teleporter = true, Combat = true, Comment = true }).Layers();
        Assert.Equal(EditorTile.Teleporter, tile);
        Assert.Equal([EditorTile.Combat, EditorTile.Comment], chips);
    }

    /// <summary>An elevator's door is on the first side with a door; the look reads the floor's kinds and notes.</summary>
    [Fact]
    public void LookReadsTheFloor()
    {
        var editor = FloorEditor.From(new DungeonFloorFile(1, "T", "In.", new DungeonStart(0, 0, Facing.North), 3, 2,
            ["+#+#+#+", "#     #", "+ + + +", "#     #", "+#+#+#+"]));
        editor.Toggle("elevator", 1, 0);
        editor.Toggle("oneway:E", 1, 0);
        editor.Toggle("door:S", 1, 0);
        editor.Toggle("combat", 2, 0);
        editor.Toggle("rot:ccw", 0, 1);

        Assert.Equal(Facing.East, CellLook.Of(editor, 1, 0).ElevatorDoor);
        Assert.Equal(EditorTile.Elevator, CellLook.Of(editor, 1, 0).Layers().Tile);
        Assert.Null(CellLook.Of(editor, 2, 0).ElevatorDoor);
        Assert.Equal(EditorTile.Combat, CellLook.Of(editor, 2, 0).Layers().Tile);
        Assert.Equal(EditorTile.RotatorCounterClockwise, CellLook.Of(editor, 0, 1).Layers().Tile);
    }

    /// <summary>The shipped art settings give lines and arrows that fit in a cell, and the symbols are not empty.</summary>
    [Fact]
    public void ShippedArtSettingsAreSound()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        MapEditorArtSettings art = data.Load<MapEditorSettings>("DungeonCrawler/MapEditor/DungeonCrawlerMapEditor.json").Art;
        float cell = art.ReferenceHeight / 32f;

        Assert.Equal(1, art.LineWidth);
        Assert.Equal(25, art.DoorWhiteFraction * 100, 3);
        // The door arrows are 50% larger than the first spec's 9 and 4 pixels, and 3 by 2 for the arrowheads.
        Assert.Equal(13.5f, art.TwoWayLength);
        Assert.Equal(6f, art.OneWayLength);
        Assert.Equal(4.5f, art.ArrowheadLength);
        Assert.Equal(3f, art.ArrowheadHalfWidth);
        Assert.Equal(Color.Black, art.InaccessibleColor);
        Assert.True(art.TwoWayLength < cell && art.ArrowheadLength * 2 <= art.TwoWayLength);
        Assert.All(new[] { art.PitSymbol, art.ChuteSymbol, art.CommentLetter, art.EventSymbol },
            symbol => Assert.False(string.IsNullOrWhiteSpace(symbol)));
        Assert.Equal(("^^^", "| |", "C", "!"), (art.PitSymbol, art.ChuteSymbol, art.CommentLetter, art.EventSymbol));
        Assert.Equal(2f, art.LinkWidth);
    }

    /// <summary>A message is a sign bolted to the first wall of its cell, or a signpost when the cell has no wall.</summary>
    [Fact]
    public void AMessageIsASignOnAWallOrASignpost()
    {
        Assert.Equal(EditorTile.Message, (Plain with { Message = true, MessageWall = Facing.East }).Layers().Tile);
        Assert.Equal(EditorTile.MessagePost, (Plain with { Message = true }).Layers().Tile);

        // A row of cells walled on every side, and an open room: the sign is on the first wall, the north one.
        var enclosed = FloorEditor.From(new DungeonFloorFile(
            1, "T", "In.", new DungeonStart(0, 0, Facing.North), 3, 1, ["+#+#+#+", "# # # #", "+#+#+#+"]));
        var open = FloorEditor.From(new DungeonFloorFile(
            1, "T", "In.", new DungeonStart(0, 0, Facing.North), 3, 3,
            ["+#+#+#+", "#     #", "+ + + +", "#     #", "+ + + +", "#     #", "+#+#+#+"]));
        enclosed.Toggle("message", 0, 0);
        enclosed.Toggle("message", 1, 0);
        open.Toggle("message", 1, 1);
        open.Toggle("message", 0, 0);

        Assert.Equal(Facing.North, CellLook.Of(enclosed, 0, 0).MessageWall);
        Assert.Equal(Facing.North, CellLook.Of(enclosed, 1, 0).MessageWall);
        Assert.Null(CellLook.Of(open, 1, 1).MessageWall);
        Assert.Equal(Facing.North, CellLook.Of(open, 0, 0).MessageWall);
        Assert.Equal(EditorTile.MessagePost, CellLook.Of(open, 1, 1).Layers().Tile);
        Assert.Equal(EditorTile.Message, CellLook.Of(open, 0, 0).Layers().Tile);
    }

    /// <summary>The empty grid is off-white, not black.</summary>
    [Fact]
    public void ShippedGridIsOffWhite()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        MapEditorSettings settings = data.Load<MapEditorSettings>("DungeonCrawler/MapEditor/DungeonCrawlerMapEditor.json");

        Assert.True(settings.GridColor.R > 220 && settings.GridColor.G > 220 && settings.GridColor.B > 200);
    }

    /// <summary>Every tile of the legend has a look that draws as that tile, and an inaccessible cell is a tile without a cross.</summary>
    [Fact]
    public void EveryLegendTileHasALookThatDrawsAsItself()
    {
        foreach (EditorTile tile in Enum.GetValues<EditorTile>().Where(tile => tile is not (EditorTile.Empty or EditorTile.LightSource)))
        {
            (EditorTile shown, EditorTile[] chips) = CellLook.ForTile(tile).Layers();
            Assert.Equal(tile, shown);
            Assert.Empty(chips);
        }

        // A light source is not a tile: it is torches on the cell's sides, drawn over whatever the cell shows.
        CellLook light = CellLook.ForTile(EditorTile.LightSource);
        Assert.Equal("N", light.Torches);
        Assert.Equal(EditorTile.Empty, light.Layers().Tile);
    }
}

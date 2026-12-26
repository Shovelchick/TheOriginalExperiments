// 261207_code
// 261207_documentation

using Dungine.Data;
using Dungine.Rules;
using Dungine.Scenes;
using Microsoft.Xna.Framework;
using Xunit;

namespace Dungine.Tests;

/// <summary>Tests the Dungeon Crawler Map Editor's settings and the arithmetic of its layout.</summary>
public class MapEditorTests
{
    private static readonly string AppData = Path.Combine(AppContext.BaseDirectory, "AppData");

    /// <summary>The shipped settings load, name a real question, and the blank floor fits the grid.</summary>
    [Fact]
    public void ShippedEditorSettingsLoadAndTheBlankFloorFitsTheGrid()
    {
        using var data = new GameData(AppData);
        MapEditorSettings settings = data.Load<MapEditorSettings>("DungeonCrawler/MapEditor/DungeonCrawlerMapEditor.json").Validate("DungeonCrawler/MapEditor/DungeonCrawlerMapEditor.json");

        int most = DungeonLimits.Load(data).MaxFloorSize;
        Assert.Equal(24, most);
        Assert.True(File.Exists(Path.Combine(AppData, settings.Font)));
        Assert.Contains(settings.Question, data.Load<DialogSettings>("Game/Dialog.json").Dialogs.Keys);
        BlankFloorSettings blank = data.Load<DungeonSettings>("DungeonCrawler/UI/DungeonCrawlerUI.json").BlankFloor;
        Assert.Equal((24, 24), (blank.Width, blank.Height));
        Assert.True(blank.Width <= most && blank.Height <= most, "the blank floor does not fit the grid");
    }

    /// <summary>The editor's window is 1440 by 920, cut down only on a desktop too small for it.</summary>
    [Fact]
    public void EditorWindowIsItsSizeWhereTheDesktopHasRoom()
    {
        using var data = new GameData(AppData);
        MapEditorSettings settings = data.Load<MapEditorSettings>("DungeonCrawler/MapEditor/DungeonCrawlerMapEditor.json");
        var wanted = new Point(settings.WindowWidth, settings.WindowHeight);

        Assert.Equal(new Point(1440, 920), wanted);
        Assert.Equal(wanted, WindowShape.Within(wanted, 1453, 920));
        Assert.Equal(new Point(1280, 700), WindowShape.Within(wanted, 1280, 700));
        Assert.Throws<InvalidDataException>(() => (settings with { WindowWidth = 100 }).Validate("editor.json"));
    }

    /// <summary>The grid is as tall as the window allows with a border round it for the outside walls to show against, and centred.</summary>
    [Theory]
    [InlineData(1280, 720)]
    [InlineData(1000, 700)]
    [InlineData(1440, 920)]
    [InlineData(1921, 1080)]
    public void GridIsAsTallAsTheWindowAndCentred(int width, int height)
    {
        Rectangle grid = MapEditorLayout.Grid(width, height);

        Assert.Equal(height - 2 * MapEditorLayout.GridMargin, grid.Height);
        Assert.Equal(grid.Height, grid.Width);
        Assert.Equal(MapEditorLayout.GridMargin, grid.Y);
        Assert.InRange(grid.X - (width - grid.Right), -1, 1);
    }

    /// <summary>The cells tile the grid exactly, with no gaps or overlaps, even when the grid is not a multiple of 32.</summary>
    [Fact]
    public void CellsTileTheGridExactly()
    {
        var grid = new Rectangle(100, 0, 721, 721);

        Assert.Equal(grid.Location, MapEditorLayout.Cell(grid, 32, 0, 0).Location);
        Assert.Equal(grid.Right, MapEditorLayout.Cell(grid, 32, 31, 31).Right);
        Assert.Equal(grid.Bottom, MapEditorLayout.Cell(grid, 32, 31, 31).Bottom);
        for (int i = 0; i < 31; i++)
        {
            Assert.Equal(MapEditorLayout.Cell(grid, 32, i, 0).Right, MapEditorLayout.Cell(grid, 32, i + 1, 0).X);
            Assert.Equal(MapEditorLayout.Cell(grid, 32, 0, i).Bottom, MapEditorLayout.Cell(grid, 32, 0, i + 1).Y);
        }
    }

    /// <summary>A floor is centred in the grid, whatever its size, and the two mappings undo each other.</summary>
    [Fact]
    public void FloorIsCentredInTheGrid()
    {
        Assert.Equal((6, 6), MapEditorLayout.GridCell(32, 20, 20, 0, 0));
        Assert.Equal((25, 25), MapEditorLayout.GridCell(32, 20, 20, 19, 19));
        Assert.Equal((13, 13), MapEditorLayout.GridCell(32, 5, 5, 0, 0));
        Assert.Equal((0, 0), MapEditorLayout.GridCell(32, 32, 32, 0, 0));
        Assert.Equal((31, 31), MapEditorLayout.GridCell(32, 32, 32, 31, 31));
        Assert.Equal((6, 11), MapEditorLayout.GridCell(32, 20, 14, 0, 2));
        foreach ((int width, int height) in new[] { (20, 20), (7, 12), (32, 1), (1, 1) })
        {
            (int column, int row) = MapEditorLayout.GridCell(32, width, height, width - 1, height - 1);
            Assert.Equal((width - 1, height - 1), MapEditorLayout.FloorCell(32, width, height, column, row));
        }
    }

    /// <summary>The Save button sits left of the grid, above the legend's line, inside the window.</summary>
    [Fact]
    public void SaveButtonSitsLeftOfTheGridAboveTheLegend()
    {
        Rectangle grid = MapEditorLayout.Grid(1280, 720);
        Rectangle button = MapEditorLayout.SaveButton(1280, 720, 0.5f, 0.045f, 21, 0.031f);
        (Rectangle area, Rectangle line, _, _) = MapEditorLayout.Legend(1280, 720, 21, 0.031f);

        Assert.True(button.Right <= grid.X);
        Assert.True(button.X >= 0 && button.Y >= 0 && button.Bottom < line.Y);
        Assert.True(button.Width > 0 && button.Height > 0 && button.Height < 720 * 0.08f);
        Assert.Equal(2, line.Height);
        Assert.Equal(area.Y, line.Y);
    }

    /// <summary>The Close button sits in the top of the right column, inside the window and above the cell information.</summary>
    [Fact]
    public void CloseButtonSitsAtTheTopOfTheRightColumn()
    {
        Rectangle grid = MapEditorLayout.Grid(1280, 720);
        Rectangle info = MapEditorLayout.InfoArea(1280, 720);
        Rectangle button = MapEditorLayout.CloseButton(1280, 720, 0.5f, 0.045f);

        Assert.True(button.X >= grid.Right && button.Right <= 1280);
        Assert.True(button.Y >= 0 && button.Bottom <= info.Y);
        Assert.True(button.Width > 0 && button.Height > 0);
    }

    /// <summary>The square in the view's upper-left corner starts at the view's corner.</summary>
    [Fact]
    public void EditorCornerIsTheViewsUpperLeft()
    {
        Rectangle corner = DungeonScene.EditorCorner(new Rectangle(30, 20, 600, 400), 40);

        Assert.Equal(new Rectangle(30, 20, 40, 40), corner);
        Assert.True(corner.Contains(new Point(31, 21)));
        Assert.False(corner.Contains(new Point(70, 60)));
    }

    /// <summary>The cell under a point is found from the grid's own size, and points outside the grid have none.</summary>
    [Fact]
    public void CellUnderAPointIsFoundFromTheGrid()
    {
        Rectangle grid = MapEditorLayout.Grid(1280, 720);

        Assert.Equal((0, 0), MapEditorLayout.CellAt(grid, 32, grid.Location));
        Assert.Equal((31, 31), MapEditorLayout.CellAt(grid, 32, new Point(grid.Right - 1, grid.Bottom - 1)));
        Assert.Null(MapEditorLayout.CellAt(grid, 32, new Point(grid.X - 1, 10)));
        Assert.Null(MapEditorLayout.CellAt(grid, 32, new Point(grid.Right, 10)));
        // The middle of every cell is found as that cell.
        for (int column = 0; column < 32; column += 5)
            for (int row = 0; row < 32; row += 7)
                Assert.Equal((column, row), MapEditorLayout.CellAt(grid, 32, MapEditorLayout.Cell(grid, 32, column, row).Center));
    }

    /// <summary>The cell information goes in the space to the right of the grid, inside the window.</summary>
    [Fact]
    public void CellInformationSitsRightOfTheGrid()
    {
        Rectangle grid = MapEditorLayout.Grid(1280, 720);
        Rectangle info = MapEditorLayout.InfoArea(1280, 720);

        Assert.True(info.X > grid.Right);
        Assert.True(info.Right <= 1280 && info.Bottom <= 720 && info.Width > 100);
    }

    /// <summary>The floor list is two columns of lines along each row, above the Save button, each with a "+" at the left and a "-" at the right.</summary>
    [Fact]
    public void FloorListIsTwoColumnsAboveTheSaveButton()
    {
        Rectangle[] rows = Floors(5).Rows;
        Rectangle save = MapEditorLayout.SaveButton(1280, 720, 0.5f, 0.045f, 21, 0.031f);

        Assert.Equal(5, rows.Length);
        Assert.Equal(rows[0].Y, rows[1].Y);
        Assert.True(rows[1].X > rows[0].Right - 1);
        Assert.Equal(rows[0].X, rows[2].X);
        Assert.True(rows[2].Y > rows[0].Y);
        Assert.All(rows, row => Assert.True(row.Bottom < save.Y));
        for (int i = 0; i < rows.Length; i++)
            for (int j = i + 1; j < rows.Length; j++)
                Assert.False(rows[i].Intersects(rows[j]));
        Assert.Equal(Rectangle.Empty, Floors(5).Track);
        (Rectangle plus, Rectangle name, Rectangle minus) = MapEditorLayout.FloorRow(rows[0]);
        Assert.True(plus.Right <= name.X && name.Right <= minus.X);
        Assert.True(rows[0].Contains(plus) && rows[0].Contains(name) && rows[0].Contains(minus));
    }

    private static FloorListLayout Floors(int floors, int firstLine = 0) =>
        MapEditorLayout.FloorList(1280, 720, floors, firstLine, 0.04f, 0.01f, 21, 0.031f, 0.5f, 0.045f);

    /// <summary>When the floors do not all fit, the list scrolls to the last of them and has a scroll bar beside them.</summary>
    [Fact]
    public void FloorListScrollsWhenTheFloorsDoNotFit()
    {
        FloorListLayout top = Floors(41);
        FloorListLayout bottom = Floors(41, 1000);

        Assert.True(top.LastFirstLine > 0);
        Assert.Equal(2 * top.LinesInView, top.Rows.Length);
        Assert.Equal(0, top.FirstFloor);
        Assert.False(top.Shows(40));
        Assert.True(bottom.Shows(40));
        Assert.Equal(top.LastFirstLine, bottom.FirstLine);
        Assert.Equal(0, Floors(41, -3).FirstLine);
        Assert.All(top.Rows, row => Assert.False(row.Intersects(top.Track)));
        Assert.True(top.Area.Contains(top.Track) && top.Track.Contains(top.Thumb) && bottom.Track.Contains(bottom.Thumb));
        Assert.Equal(top.Track.Y, top.Thumb.Y);
        Assert.InRange(bottom.Thumb.Bottom, bottom.Track.Bottom - 1, bottom.Track.Bottom);
        Assert.Equal(0, top.LineAt(top.Track.Y));
        Assert.Equal(top.LastFirstLine, top.LineAt(top.Track.Bottom));
    }

    /// <summary>The list moves only as far as it must to bring a floor into view.</summary>
    [Fact]
    public void FloorListMovesJustFarEnoughToShowAFloor()
    {
        FloorListLayout list = Floors(41, 3);

        Assert.Equal(3, list.FirstLineShowing(list.FirstFloor + 2));
        Assert.Equal(1, list.FirstLineShowing(2));
        Assert.True(Floors(41, list.FirstLineShowing(40)).Shows(40));
        Assert.Equal(4, list.FirstLineShowing(list.FirstFloor + list.Rows.Length));
    }

    /// <summary>The legend has a line, a heading and an area for every entry, inside the window and the space left of the grid, and none overlap.</summary>
    [Fact]
    public void LegendHasALineAHeadingAndRoomForEveryEntry()
    {
        (Rectangle area, Rectangle line, Rectangle title, Rectangle[] cells) = MapEditorLayout.Legend(1280, 720, 21, 0.031f);

        Assert.Equal(21, cells.Length);
        Assert.True(new Rectangle(0, 0, MapEditorLayout.Grid(1280, 720).X, 720).Contains(area));
        Assert.True(line.Bottom <= title.Y && title.Bottom <= cells[0].Y);
        Assert.Equal(area.Width, line.Width);
        Assert.All(cells, cell => Assert.True(area.Contains(cell)));
        for (int i = 0; i < cells.Length; i++)
            for (int j = i + 1; j < cells.Length; j++)
                Assert.False(cells[i].Intersects(cells[j]));
    }

    /// <summary>The question box is in the window, with a button for each answer inside it.</summary>
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void QuestionBoxHoldsItsButtons(int answers)
    {
        (Rectangle panel, Rectangle message, Rectangle[] buttons) = MapEditorLayout.Prompt(1280, 720, 0.5f, answers);

        Assert.True(new Rectangle(0, 0, 1280, 720).Contains(panel));
        Assert.True(panel.Contains(message));
        Assert.Equal(answers, buttons.Length);
        Assert.All(buttons, button => Assert.True(panel.Contains(button) && !button.Intersects(message)));
        Assert.False(buttons[0].Intersects(buttons[1]));
    }

    /// <summary>The cell information names the floor cell, its kind, edges, teleporter and start, and says when a cell is off the floor.</summary>
    [Fact]
    public void CellInformationDescribesTheCell()
    {
        using var data = new GameData(AppData);
        MapEditorText text = data.Load<MapEditorSettings>("DungeonCrawler/MapEditor/DungeonCrawlerMapEditor.json").Text;
        MapEditorInfoText words = text.Info;
        DungeonFloorFile file = FloorLibrary.Blank(1, "Level 1") with { Warps = [new(new(2, 3), new(7, 8))] };
        var editor = FloorEditor.From(file);
        int offset = (24 - editor.Height) / 2, across = (24 - editor.Width) / 2;

        List<string> start = MapEditorInfo.Describe(text, editor, 24, across + file.Start.X, offset + file.Start.Y);
        Assert.StartsWith($"{words.Cell} {file.Start.X}, {file.Start.Y}", start[0]);
        Assert.Contains($"{words.Start} {file.Start.Facing.ToString().ToUpperInvariant()}", start);
        Assert.Contains(start, line => line.StartsWith(words.North));
        Assert.Contains(start, line => line.StartsWith(words.South));

        DungeonWarp warp = file.Warps![0];
        List<string> warps = MapEditorInfo.Describe(text, editor, 24, across + warp.From.X, offset + warp.From.Y);
        Assert.Contains($"{words.Teleporter} {text.Panel.Start} 1", warps);
        Assert.Contains($"{words.Teleporter} {text.Panel.End} 1",
            MapEditorInfo.Describe(text, editor, 24, across + warp.To.X, offset + warp.To.Y));

        Assert.Equal([$"{words.Grid} 23, 0", words.Outside], MapEditorInfo.Describe(text, editor, 24, 23, 0));
        Assert.Single(MapEditorInfo.Describe(text, null, 24, 3, 4));
        Assert.True(MapEditorInfo.Describe(text, editor, 24, across, offset).Count <= data.Load<MapEditorSettings>("DungeonCrawler/MapEditor/DungeonCrawlerMapEditor.json").InfoLines);
    }

    /// <summary>The options for a cell fit the area given them, do not overlap, and give each text box a tick box of its own.</summary>
    [Theory]
    [InlineData(1280, 720)]
    [InlineData(1440, 920)]
    public void OptionsPanelFitsItsAreaAndPairsTextBoxesWithTickBoxes(int width, int height)
    {
        using var data = new GameData(AppData);
        MapEditorSettings settings = data.Load<MapEditorSettings>("DungeonCrawler/MapEditor/DungeonCrawlerMapEditor.json");
        Rectangle area = MapEditorLayout.OptionsArea(width, height, settings.InfoLines * height * settings.InfoTextFraction * 1.3f);
        (List<PanelWidget> widgets, int rowHeight) = MapEditorLayout.PanelWidgets(area, settings.Text.Panel);

        Assert.True(rowHeight >= 12, $"a line of the options is only {rowHeight} pixels high");
        Assert.True(area.Right <= width && area.Bottom <= height && area.Width > 200);
        Assert.All(widgets, widget => Assert.True(area.Contains(widget.Area), $"{widget.Label} {widget.Area} is outside {area}"));
        for (int i = 0; i < widgets.Count; i++)
            for (int j = i + 1; j < widgets.Count; j++)
                Assert.False(widgets[i].Area.Intersects(widgets[j].Area), $"{widgets[i].Label} overlaps {widgets[j].Label}");
        Assert.All(FloorOptions.WithText, option =>
        {
            Assert.Contains(widgets, widget => widget.Kind == PanelWidgetKind.Text && widget.Option == option);
            Assert.Contains(widgets, widget => widget.Kind == PanelWidgetKind.Check && widget.Option == option);
        });
        Assert.All(FloorOptions.WithChoice, option =>
        {
            Assert.Contains(widgets, widget => widget.Kind == PanelWidgetKind.Choice && widget.Option == option);
            Assert.Contains(widgets, widget => widget.Kind == PanelWidgetKind.Check && widget.Option == option);
        });
        // Each side of a light source has room beside its box for its letter, as the doors' sides do.
        PanelWidget[] lights = [.. widgets.Where(widget => widget.Option.StartsWith(FloorOptions.LightSource + ":"))];
        Assert.Equal(4, lights.Length);
        Assert.All(lights, widget => Assert.True(widget.Area.Width >= 2 * rowHeight));
        // Every door option is offered for each of the four sides.
        Assert.Equal(16, widgets.Count(widget => widget.Option.Contains(':') && widget.Option.Split(':')[0] is "door" or "hdoor" or "oneway" or "honeway"));
    }

    /// <summary>A floor written with ToJson and saved is loaded again as the same floor.</summary>
    [Fact]
    public void SavedFloorsLoadBackTheSame()
    {
        const string name = "DungeonCrawler/DungeonMap/Floor01.json";
        DungeonFloorFile floor = FloorLibrary.Blank(1, "Level 1") with { Warps = [new(new(2, 3), new(7, 8))] };
        string json = floor.ToJson();

        // Opening the floor in the editor and writing it back changes nothing, teleporters included.
        Assert.Equal(json, FloorEditor.From(floor).ToFile().ToJson());
        string folder = Path.Combine(Path.GetTempPath(), "TvhdSave-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(folder, "DungeonCrawler", "DungeonMap"));
        try
        {
            using var temporary = new GameData(folder);
            temporary.WriteText(name, json);
            temporary.WriteText(name, json);

            Assert.Equal(json, temporary.Load<DungeonFloorFile>(name).ToJson());
            Assert.Empty(Directory.GetFiles(Path.Combine(folder, "DungeonCrawler", "DungeonMap"), "*.saving"));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }
}

// 261207_code
// 261207_documentation

using Dungine.Data;
using Dungine.Rules;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Dungine.Scenes;

/// <summary>
/// The Dungeon Crawler Map Editor, shown in Design Mode where the town's well would start the dungeon crawler: a square grid as
/// tall as the window and centred across it. To its left, every floor in the floors folder is listed in two columns as
/// "Level #", read when the editor opens (the first is shown at once), each with a "+" to the left of its name that
/// inserts a blank floor below it and a "-" to the right that removes it (each asks first); clicking a name shows that
/// floor in the middle of the grid, after asking whether to save or discard the changes to the floor that was there.
/// Under the list a Save button writes the floor, with its edits, back to the file it came from, replacing it, and under
/// that, below a line, is a legend of the colours and icons on the map. To the right, the cell under
/// the pointer is described, and clicking a cell selects it and lists below that the options for what the cell is
/// (doors on its sides, stairs, pit, teleporter and so on) with tick boxes and text boxes. Everything it shows is set in
/// AppData/DungeonCrawler/MapEditor/DungeonCrawlerMapEditor.json.
/// </summary>
internal sealed class MapEditorScene : IScene
{
    private const string SettingsFile = "DungeonCrawler/MapEditor/DungeonCrawlerMapEditor.json";

    // A held Backspace deletes once, waits this long, then deletes this often.
    private const double BackspaceDelay = 0.4;
    private const double BackspaceRepeat = 0.04;
    private const int MaxTextLength = 120;

    private readonly GraphicsDevice _device;
    private readonly GameData _data;
    private readonly MapEditorSettings _settings;
    // The grid is as many cells across and down as the largest floor can be.
    private readonly int _gridCells;
    private readonly SpriteBatch _sprites;
    private readonly RoundedShapes _rounded;
    private readonly UiFont _font;
    private readonly MapEditorArt _art;
    private readonly LegendEntry[] _legend;
    private List<FloorEntry> _floors = [];
    private Prompt? _prompt;
    private string? _savedJson;
    private string? _loadedFile;
    private FloorEditor? _editor;
    private (int X, int Y)? _selected;
    private string? _focus;
    private readonly List<MobChoice> _mobs;
    private bool _dropdownOpen;
    private string _buffer = "";
    private KeyboardState _keyboardBefore = Keyboard.GetState();
    private double _backHeld;
    private double _nextBackspace;
    private string _label;
    private Point _pointer;
    private int _floorScrollLine;
    private int _wheelTurned;
    private bool _draggingFloorScroll;
    private readonly Func<IScene> _close;
    private bool _closing;

    /// <summary>Loads the editor's settings.</summary>
    /// <param name="device">The graphics device to draw with.</param>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="close">Makes the screen the Close button leads to, the game.</param>
    /// <exception cref="InvalidDataException">The settings are not valid.</exception>
    public MapEditorScene(GraphicsDevice device, GameData data, Func<IScene> close)
    {
        _close = close;
        _device = device;
        _data = data;
        _settings = data.Load<MapEditorSettings>(SettingsFile).Validate(SettingsFile);
        _gridCells = DungeonLimits.Load(data).MaxFloorSize;
        _label = "";
        _sprites = new SpriteBatch(device);
        _rounded = new RoundedShapes(device);
        _font = new UiFont(device, data, _settings.Font);
        _art = new MapEditorArt(device, _font, _settings.Art);
        _legend = LegendEntry.All(_settings.Text.Legend);
        data.KeepInSource(_settings.FloorsFolder);
        _floors = FloorLibrary.List(data, _settings.FloorsFolder);
        _mobs = MobChoices.List(data, _settings.MobsFolder);
        if (_floors.FirstOrDefault(floor => floor.Number > 0) is { } first)
            LoadFile(first.File);
        // Without a source tree, as in a copy of the published game, say at once that saves go no further than this game.
        if (_label.Length == 0 && !data.IsKeptInSource(_settings.FloorsFolder))
            _label = _settings.Text.NoSource;
    }

    /// <summary>The question Esc and the window's Close button ask here, a name in Game/Dialog.json.</summary>
    public string Question => _settings.Question;

    /// <inheritdoc/>
    public bool ResizableWindow => true;

    /// <inheritdoc/>
    public Point? OwnWindowSize => new Point(_settings.WindowWidth, _settings.WindowHeight);

    /// <inheritdoc/>
    public bool ClosesOnQuit => _prompt is not null || _dropdownOpen || _focus is not null || _selected is not null;

    private int WindowWidth => _device.Viewport.Width;

    private int WindowHeight => _device.Viewport.Height;

    private Rectangle GridArea => MapEditorLayout.Grid(WindowWidth, WindowHeight);

    private Rectangle SaveButton => MapEditorLayout.SaveButton(
        WindowWidth, WindowHeight, _settings.ButtonWidthFraction, _settings.ButtonHeightFraction, _legend.Length, _settings.LegendRowFraction);

    /// <summary>The Close button, at the top of the right column.</summary>
    private Rectangle CloseButton => MapEditorLayout.CloseButton(
        WindowWidth, WindowHeight, _settings.ButtonWidthFraction, _settings.ButtonHeightFraction);

    /// <summary>The floor list as it is scrolled: a place for each floor in view, and the scroll bar if they do not all fit.</summary>
    private FloorListLayout FloorList => MapEditorLayout.FloorList(WindowWidth, WindowHeight, _floors.Count, _floorScrollLine,
        _settings.FloorRowFraction, _settings.FloorScrollBarFraction, _legend.Length, _settings.LegendRowFraction,
        _settings.ButtonWidthFraction, _settings.ButtonHeightFraction);

    /// <summary>The legend's area and the area of each of its entries.</summary>
    private (Rectangle Area, Rectangle Line, Rectangle Title, Rectangle[] Cells) LegendLayout => MapEditorLayout.Legend(
        WindowWidth, WindowHeight, _legend.Length, _settings.LegendRowFraction);

    /// <summary>The question box, its message and its buttons, while one is asked.</summary>
    private (Rectangle Panel, Rectangle Message, Rectangle[] Buttons) PromptLayout => MapEditorLayout.Prompt(
        WindowWidth, WindowHeight, _settings.PromptWidthFraction, _prompt?.Buttons.Length ?? 0);

    private float InfoTextSize => WindowHeight * _settings.InfoTextFraction;

    private float InfoLineHeight => InfoTextSize * 1.3f;

    /// <summary>The widgets of the options for the selected cell, and the height of one line of them.</summary>
    private (List<PanelWidget> Widgets, int RowHeight) Options => MapEditorLayout.PanelWidgets(
        MapEditorLayout.OptionsArea(WindowWidth, WindowHeight, _settings.InfoLines * InfoLineHeight), _settings.Text.Panel);

    /// <inheritdoc/>
    public IScene Update(TimeSpan elapsed, SceneInput input)
    {
        IScene stay = UpdateHere(elapsed, input);
        return _closing ? _close() : stay;
    }

    private IScene UpdateHere(TimeSpan elapsed, SceneInput input)
    {
        _pointer = input.Pointer;
        KeyboardState keyboard = Keyboard.GetState();
        try
        {
            if (_prompt is not null)
            {
                if (input.QuitPressed)
                    _prompt = null;
                else if (input.Clicked)
                    ClickPrompt();

                return this;
            }

            if (input.QuitPressed)
            {
                if (_dropdownOpen)
                    _dropdownOpen = false;
                else if (_focus is not null)
                    _focus = null;
                else
                    _selected = null;

                return this;
            }

            if (_focus is not null)
                Type(elapsed, input, keyboard);
            ScrollFloors(input);
            if (input.Clicked)
                Click();
        }
        finally
        {
            _keyboardBefore = keyboard;
        }

        return this;
    }

    /// <summary>Acts on a click outside the file chooser: a button, an option of the selected cell, or a grid cell.</summary>
    private void Click()
    {
        if (_dropdownOpen)
        {
            ClickDropdown();
            return;
        }

        if (SaveButton.Contains(_pointer))
        {
            _focus = null;
            Save();
        }
        else if (CloseButton.Contains(_pointer))
        {
            _focus = null;
            GuardUnsaved(() => _closing = true);
        }
        else if (ClickFloorList())
        {
            _focus = null;
        }
        else if (_selected is not null && ClickOption())
        {
            return;
        }
        else if (MapEditorLayout.CellAt(GridArea, _gridCells, _pointer) is { } at)
        {
            _focus = null;
            _selected = null;
            if (_editor is { } editor)
            {
                (int x, int y) = MapEditorLayout.FloorCell(_gridCells, editor.Width, editor.Height, at.Column, at.Row);
                if (editor.InFloor(x, y))
                    _selected = (x, y);
            }
        }
        else
        {
            _focus = null;
        }
    }

    /// <summary>Acts on a click on one of the selected cell's options.</summary>
    /// <returns><see langword="true"/> if the click was on an option, whether or not it changed anything.</returns>
    private bool ClickOption()
    {
        if (_editor is null || _selected is not { } cell)
            return false;

        PanelWidget? hit = Options.Widgets.FirstOrDefault(widget => widget.Kind != PanelWidgetKind.Heading && widget.Area.Contains(_pointer));
        if (hit is null)
            return false;

        if (hit.Kind == PanelWidgetKind.Check)
        {
            if (!_editor.Toggle(hit.Option, cell.X, cell.Y))
            {
                _label = _settings.Text.Refused;
                _focus = null;
                return true;
            }

            if (FloorOptions.WithText.Contains(hit.Option) && _editor.IsOn(hit.Option, cell.X, cell.Y))
                Focus(hit.Option, cell);
            else
                _focus = null;
        }
        else if (hit.Kind == PanelWidgetKind.Choice)
        {
            _focus = null;
            _dropdownOpen = _editor.IsOn(hit.Option, cell.X, cell.Y);
        }
        else if (_editor.IsOn(hit.Option, cell.X, cell.Y))
        {
            Focus(hit.Option, cell);
        }

        return true;
    }

    /// <summary>The list under a combat's box: a row for Random and one for each mob, kept inside the window.</summary>
    /// <returns>The list's area and the area of each row, or <see langword="null"/> if the options show no combat box.</returns>
    private (Rectangle Panel, Rectangle[] Rows)? DropdownLayout()
    {
        (List<PanelWidget> widgets, int rowHeight) = Options;
        if (widgets.FirstOrDefault(widget => widget.Kind == PanelWidgetKind.Choice && widget.Option == FloorOptions.Combat) is not { } box)
            return null;

        int count = _mobs.Count + 1;
        int height = count * rowHeight;
        int top = box.Area.Bottom + height > WindowHeight ? Math.Max(0, WindowHeight - height) : box.Area.Bottom;
        var panel = new Rectangle(box.Area.X, top, box.Area.Width, height);
        return (panel, [.. Enumerable.Range(0, count).Select(i => new Rectangle(panel.X, panel.Y + i * rowHeight, panel.Width, rowHeight))]);
    }

    /// <summary>The words for a mob choice: <c>Random</c>, a mob's name, or the saved id itself if no mob has it.</summary>
    /// <param name="id">The saved choice.</param>
    /// <returns>The words to show.</returns>
    private string MobLabel(string id) => id == FloorOptions.RandomMob
        ? _settings.Text.Panel.Random
        : _mobs.FirstOrDefault(mob => mob.Id == id)?.Name.ToUpperInvariant() ?? id;

    /// <summary>Acts on a click while the list of mobs is open: a row picks that mob, a click anywhere else closes the list.</summary>
    private void ClickDropdown()
    {
        _dropdownOpen = false;
        if (_editor is null || _selected is not { } cell || DropdownLayout() is not { } layout)
            return;

        int index = Array.FindIndex(layout.Rows, row => row.Contains(_pointer));
        if (index >= 0)
            _editor.SetText(FloorOptions.Combat, cell.X, cell.Y, index == 0 ? FloorOptions.RandomMob : _mobs[index - 1].Id);
    }

    /// <summary>Starts typing in an option's text box.</summary>
    /// <param name="option">The option.</param>
    /// <param name="cell">The selected cell.</param>
    private void Focus(string option, (int X, int Y) cell)
    {
        _focus = option;
        _buffer = _editor!.TextOf(option, cell.X, cell.Y);
    }

    /// <summary>Takes the typed characters, Backspace and Enter into the text box being typed in.</summary>
    /// <param name="elapsed">Time since the previous update.</param>
    /// <param name="input">What was typed.</param>
    /// <param name="keyboard">The keyboard now.</param>
    private void Type(TimeSpan elapsed, SceneInput input, KeyboardState keyboard)
    {
        if (_focus is null || _editor is null || _selected is not { } cell)
            return;

        bool number = _focus is FloorOptions.TeleporterStart or FloorOptions.TeleporterEnd;
        bool changed = false;
        foreach (char typed in input.Typed ?? "")
        {
            if (number ? char.IsAsciiDigit(typed) && _buffer.Length < 3 : _buffer.Length < MaxTextLength)
            {
                _buffer += typed;
                changed = true;
            }
        }

        if (keyboard.IsKeyDown(Keys.Back))
        {
            bool delete;
            if (!_keyboardBefore.IsKeyDown(Keys.Back))
            {
                _backHeld = 0;
                _nextBackspace = BackspaceDelay;
                delete = true;
            }
            else
            {
                _backHeld += elapsed.TotalSeconds;
                delete = _backHeld >= _nextBackspace;
                if (delete)
                    _nextBackspace += BackspaceRepeat;
            }

            if (delete && _buffer.Length > 0)
            {
                _buffer = _buffer[..^1];
                changed = true;
            }
        }
        else
        {
            _backHeld = 0;
        }

        if (changed)
            _editor.SetText(_focus, cell.X, cell.Y, _buffer);
        if (keyboard.IsKeyDown(Keys.Enter) && !_keyboardBefore.IsKeyDown(Keys.Enter))
            _focus = null;
    }

    /// <summary>Scrolls the floor list: a line for each notch of the wheel over it, or with the scroll bar's drag.</summary>
    /// <param name="input">The player's input.</param>
    private void ScrollFloors(SceneInput input)
    {
        FloorListLayout list = FloorList;
        _draggingFloorScroll &= input.Held;
        if (_draggingFloorScroll)
            _floorScrollLine = list.LineAt(_pointer.Y);

        // A trackpad turns the wheel a little at a time, so what is short of a notch is kept for the next update.
        _wheelTurned = list.Area.Contains(_pointer) ? _wheelTurned + input.ScrollDelta : 0;
        int notches = _wheelTurned / SceneInput.WheelNotch;
        _wheelTurned -= notches * SceneInput.WheelNotch;
        if (notches != 0)
            _floorScrollLine = Math.Clamp(list.FirstLine - notches, 0, list.LastFirstLine);
    }

    /// <summary>Does something that changes the floors, and if the floor on the grid was in view in the list, keeps it there.</summary>
    /// <param name="change">The change.</param>
    private void KeepingLoadedFloorInView(Action change)
    {
        bool wasInView = FloorList.Shows(LoadedFloorIndex);
        change();
        if (wasInView && LoadedFloorIndex >= 0)
            _floorScrollLine = FloorList.FirstLineShowing(LoadedFloorIndex);
    }

    /// <summary>Where the floor on the grid is in the list, or -1.</summary>
    private int LoadedFloorIndex => _floors.FindIndex(floor => floor.File == _loadedFile);

    /// <summary>Acts on a click in the floor list: a name loads the floor, a "+" inserts below it, a "-" removes it and the scroll bar scrolls.</summary>
    /// <returns><see langword="true"/> if the click was on a line of the list or its scroll bar.</returns>
    private bool ClickFloorList()
    {
        FloorListLayout list = FloorList;
        if (list.Track.Contains(_pointer))
        {
            _draggingFloorScroll = true;
            _floorScrollLine = list.LineAt(_pointer.Y);
            return true;
        }

        Rectangle[] rows = list.Rows;
        for (int i = 0; i < rows.Length; i++)
        {
            if (!rows[i].Contains(_pointer))
                continue;

            FloorEntry entry = _floors[list.FirstFloor + i];
            (Rectangle plus, Rectangle name, Rectangle minus) = MapEditorLayout.FloorRow(rows[i]);
            MapEditorPromptText words = _settings.Text.Prompt;
            if (entry.Number > 0 && plus.Contains(_pointer))
            {
                _prompt = new Prompt(words.Insert.Replace("{0}", entry.Name),
                [(words.Yes, () => GuardUnsaved(() => KeepingLoadedFloorInView(() => Insert(entry)))), (words.No, () => { })]);
            }
            else if (entry.Number > 0 && minus.Contains(_pointer))
            {
                _prompt = new Prompt(words.Remove.Replace("{0}", entry.Name),
                [(words.Yes, () => GuardUnsaved(() => KeepingLoadedFloorInView(() => Remove(entry)))), (words.No, () => { })]);
            }
            else if (name.Contains(_pointer) && entry.File != _loadedFile)
            {
                GuardUnsaved(() => LoadFile(entry.File));
            }

            return true;
        }

        return false;
    }

    /// <summary>Acts on a click while a question is asked: an answer does it, a click outside the box cancels.</summary>
    private void ClickPrompt()
    {
        if (_prompt is null)
            return;

        (Rectangle panel, _, Rectangle[] buttons) = PromptLayout;
        int index = Array.FindIndex(buttons, button => button.Contains(_pointer));
        if (index >= 0)
        {
            Action answer = _prompt.Buttons[index].Answer;
            _prompt = null;
            answer();
        }
        else if (!panel.Contains(_pointer))
        {
            _prompt = null;
        }
    }

    /// <summary>
    /// Does something that would lose the edits to the floor on the grid, but first, if there are unsaved edits, asks whether to
    /// save them, discard them or cancel.
    /// </summary>
    /// <param name="next">What to do once the edits are saved or discarded, or at once if there are none.</param>
    private void GuardUnsaved(Action next)
    {
        if (!HasUnsavedChanges)
        {
            next();
            return;
        }

        MapEditorPromptText words = _settings.Text.Prompt;
        _prompt = new Prompt(words.Unsaved,
        [(words.Save, () => { if (Save()) next(); }), (words.Discard, next), (words.Cancel, () => { })]);
    }

    /// <summary>Whether the floor on the grid differs from what was last loaded or saved.</summary>
    private bool HasUnsavedChanges => _editor is not null && _savedJson is not null && _editor.ToFile().ToJson() != _savedJson;

    /// <summary>Shows the floor with a number from the floors folder, or an empty grid if there is none.</summary>
    /// <param name="number">The floor's number.</param>
    private void Reopen(int? number)
    {
        FloorEntry? entry = number is { } wanted ? _floors.FirstOrDefault(floor => floor.Number == wanted) : null;
        if (entry is not null)
        {
            LoadFile(entry.File);
            return;
        }

        _editor = null;
        _loadedFile = null;
        _savedJson = null;
        _selected = null;
        _focus = null;
        _label = "";
    }

    /// <summary>Inserts a blank floor below a floor, then shows again the floor that was on the grid.</summary>
    /// <param name="entry">The floor to insert below.</param>
    private void Insert(FloorEntry entry)
    {
        int? shown = _editor?.Number;
        try
        {
            FloorLibrary.Insert(_data, _settings.FloorsFolder, entry.Number);
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            _label = $"{_settings.Text.Prompt.Failed} {problem.Message}";
        }

        _floors = FloorLibrary.List(_data, _settings.FloorsFolder);
        if (shown is { } number)
            Reopen(FloorLibrary.AfterInsert(number, entry.Number));
    }

    /// <summary>Removes a floor, then shows again the floor that was on the grid, if it is still there.</summary>
    /// <param name="entry">The floor to remove.</param>
    private void Remove(FloorEntry entry)
    {
        int? shown = _editor?.Number;
        try
        {
            FloorLibrary.Remove(_data, _settings.FloorsFolder, entry.Number);
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            _label = $"{_settings.Text.Prompt.Failed} {problem.Message}";
        }

        _floors = FloorLibrary.List(_data, _settings.FloorsFolder);
        if (shown is { } number)
            Reopen(_floors.Any(floor => floor.Number == FloorLibrary.AfterRemove(number, entry.Number)) ? FloorLibrary.AfterRemove(number, entry.Number) : null);
    }

    /// <summary>Loads a floor file onto the grid, or shows what is wrong with it.</summary>
    /// <param name="file">The file's path inside AppData.</param>
    private void LoadFile(string file)
    {
        _selected = null;
        _focus = null;
        try
        {
            DungeonFloorFile floorFile = _data.Load<DungeonFloorFile>(file);
            floorFile.Validate(file, _gridCells);
            _editor = FloorEditor.From(floorFile);
            _loadedFile = file;
            _savedJson = _editor.ToFile().ToJson();
            _label = "";
        }
        catch (InvalidDataException problem)
        {
            _editor = null;
            _loadedFile = null;
            _savedJson = null;
            _label = problem.Message;
        }
    }

    /// <summary>Checks the edited floor and writes it back to its file, replacing what is there.</summary>
    /// <returns>Whether the floor was saved.</returns>
    private bool Save()
    {
        if (_editor is null || _loadedFile is null)
        {
            _label = _settings.Text.NothingToSave;
            return false;
        }

        try
        {
            DungeonFloorFile file = _editor.ToFile();
            file.Validate(_loadedFile);
            string json = file.ToJson();
            _data.WriteText(_loadedFile, json);
            _savedJson = json;
            string where = _data.IsKeptInSource(_loadedFile) ? _settings.Text.ToSource : _settings.Text.ToGameOnly;
            _label = $"{_settings.Text.Saved} {Path.GetFileName(_loadedFile)} {where}";
            return true;
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            _label = $"{_settings.Text.SaveFailed} {problem.Message}";
            return false;
        }
    }

    /// <inheritdoc/>
    public void Draw()
    {
        _device.Clear(_settings.BackgroundColor);
        _font.SetTransform(Matrix.Identity);
        _rounded.SetTransform(Matrix.Identity);
        _sprites.Begin(samplerState: SamplerState.LinearClamp);
        Rectangle grid = GridArea;
        int cells = _gridCells;
        _art.SetGridHeight(grid.Height);
        DrawGrid(grid);
        if (_editor is not null)
            DrawFloor(grid, _editor);
        if (_selected is { } link && _editor is not null)
            DrawTeleporterLink(grid, _editor, link);

        (int column, int row)? hovered = _prompt is not null ? null : MapEditorLayout.CellAt(grid, cells, _pointer);
        if (hovered is { } at)
            _rounded.Outline(_sprites, MapEditorLayout.Cell(grid, cells, at.column, at.row), 0, 2, _settings.HoverColor);
        if (_selected is { } cell && _editor is not null)
        {
            (int selectedColumn, int selectedRow) = MapEditorLayout.GridCell(cells, _editor.Width, _editor.Height, cell.X, cell.Y);
            _rounded.Outline(_sprites, MapEditorLayout.Cell(grid, cells, selectedColumn, selectedRow), 0, 3, _settings.SelectedColor);
        }

        DrawButton(SaveButton, _settings.Text.Save);
        DrawButton(CloseButton, _settings.Text.Close);
        DrawLabel();
        DrawFloors();
        DrawLegend();
        DrawInfo(hovered);
        if (_selected is not null)
            DrawOptions();
        if (_dropdownOpen)
            DrawDropdown();
        if (_prompt is not null)
            DrawPrompt();

        _sprites.End();
    }

    /// <summary>Draws the empty grid: off-white squares with a thin grey line between them.</summary>
    /// <param name="grid">The grid's area.</param>
    private void DrawGrid(Rectangle grid)
    {
        int cells = _gridCells;
        int line = _art.LineWidth;
        // The off-white goes on a little past the grid, so a floor's black outside walls show against the black window.
        var paper = grid;
        paper.Inflate(MapEditorLayout.GridMargin, MapEditorLayout.GridMargin);
        _art.Rect(_sprites, paper, _settings.GridColor);
        for (int i = 0; i <= cells; i++)
        {
            int x = i == cells ? grid.Right - line : MapEditorLayout.Cell(grid, cells, i, 0).X;
            int y = i == cells ? grid.Bottom - line : MapEditorLayout.Cell(grid, cells, 0, i).Y;
            _art.Rect(_sprites, new Rectangle(grid.X, y, grid.Width, line), _settings.GridLineColor);
            _art.Rect(_sprites, new Rectangle(x, grid.Y, line, grid.Height), _settings.GridLineColor);
        }
    }

    /// <summary>Draws a floor on the grid with its lower left cell in the grid's lower left: the cells, then the walls and doors between them.</summary>
    /// <param name="grid">The grid's area.</param>
    /// <param name="editor">The floor.</param>
    private void DrawFloor(Rectangle grid, FloorEditor editor)
    {
        int cells = _gridCells;
        int line = _art.LineWidth;
        for (int y = 0; y < editor.Height; y++)
        {
            for (int x = 0; x < editor.Width; x++)
            {
                (int column, int row) = MapEditorLayout.GridCell(cells, editor.Width, editor.Height, x, y);
                if (column >= 0 && column < cells && row >= 0 && row < cells)
                    _art.DrawCell(_sprites, MapEditorLayout.Cell(grid, cells, column, row), CellLook.Of(editor, x, y));
            }
        }

        // Each edge is drawn from the cell it belongs to, and the far edges of the floor from the last column and row.
        for (int y = 0; y < editor.Height; y++)
        {
            for (int x = 0; x < editor.Width; x++)
            {
                (int column, int row) = MapEditorLayout.GridCell(cells, editor.Width, editor.Height, x, y);
                if (column < 0 || column >= cells || row < 0 || row >= cells)
                    continue;

                Rectangle cell = MapEditorLayout.Cell(grid, cells, column, row);
                DrawEdge(editor, x, y, Facing.North, new Point(cell.X, cell.Y), true, cell.Width);
                DrawEdge(editor, x, y, Facing.West, new Point(cell.X, cell.Y), false, cell.Height);
                // The floor's outside walls are twice as thick: the far ones are moved back by a line so they stay inside the floor.
                if (x == editor.Width - 1)
                    DrawEdge(editor, x, y, Facing.East, new Point(Math.Min(cell.Right, grid.Right - line) - line, cell.Y), false, cell.Height);
                if (y == editor.Height - 1)
                    DrawEdge(editor, x, y, Facing.South, new Point(cell.X, Math.Min(cell.Bottom, grid.Bottom - line) - line), true, cell.Width);
            }
        }
    }

    /// <summary>Draws a line from the selected cell to the other end of its teleporter, if it is one.</summary>
    /// <param name="grid">The grid's area.</param>
    /// <param name="editor">The floor.</param>
    /// <param name="selected">The selected cell.</param>
    private void DrawTeleporterLink(Rectangle grid, FloorEditor editor, (int X, int Y) selected)
    {
        int cells = _gridCells;
        Vector2 Middle((int X, int Y) cell)
        {
            (int column, int row) = MapEditorLayout.GridCell(cells, editor.Width, editor.Height, cell.X, cell.Y);
            return MapEditorLayout.Cell(grid, cells, column, row).Center.ToVector2();
        }

        foreach ((int X, int Y) partner in editor.TeleporterPartners(selected.X, selected.Y))
            _art.DrawLink(_sprites, Middle(selected), Middle(partner));
    }

    /// <summary>Draws one side of a cell.</summary>
    /// <param name="editor">The floor.</param>
    /// <param name="x">The cell's column.</param>
    /// <param name="y">The cell's row.</param>
    /// <param name="side">The side.</param>
    /// <param name="start">The top left end of the edge's line.</param>
    /// <param name="horizontal">Whether the line runs across the grid.</param>
    /// <param name="length">The line's length.</param>
    private void DrawEdge(FloorEditor editor, int x, int y, Facing side, Point start, bool horizontal, int length)
    {
        bool outside = side switch
        {
            Facing.North => y == 0,
            Facing.West => x == 0,
            Facing.East => x == editor.Width - 1,
            _ => y == editor.Height - 1,
        };
        DungeonEdge edge = editor.EdgeAt(x, y, side);
        _art.DrawEdge(_sprites, start, horizontal, length, edge, editor.IsHidden(x, y, side),
            outside && edge == DungeonEdge.Wall ? 2 * _art.LineWidth : 0);
    }

    /// <summary>Draws a button, lighter under the pointer unless a question is asked.</summary>
    /// <param name="button">The button's area.</param>
    /// <param name="words">The words on it.</param>
    private void DrawButton(Rectangle button, string words)
    {
        int radius = Math.Max(2, button.Height / 8);
        _rounded.Fill(_sprites, button, radius, _prompt is null && button.Contains(_pointer) ? _settings.HoverColor : _settings.ButtonColor);
        _rounded.Outline(_sprites, button, radius, 2, _settings.ButtonBorderColor);
        _font.DrawMiddle(_sprites, words, button.Center.ToVector2(), button.Height * _settings.ButtonTextFraction,
            _settings.TextColor, button.Width - 12);
    }

    /// <summary>Draws the last message, if there is one, in a line above the Save button.</summary>
    private void DrawLabel()
    {
        if (_label.Length == 0)
            return;

        Rectangle column = MapEditorLayout.LeftColumn(WindowWidth, WindowHeight);
        float size = WindowHeight * _settings.LabelTextFraction;
        _font.DrawMiddle(_sprites, _label, new Vector2(column.Center.X, SaveButton.Y - size * 1.2f), size,
            _settings.DimTextColor, column.Width);
    }

    /// <summary>Draws what is known about the cell under the pointer, one fact to a line, to the right of the grid.</summary>
    /// <param name="hovered">The grid cell under the pointer, if there is one.</param>
    private void DrawInfo((int Column, int Row)? hovered)
    {
        if (hovered is not { } at)
            return;

        Rectangle area = MapEditorLayout.InfoArea(WindowWidth, WindowHeight);
        float top = area.Y;
        foreach (string line in MapEditorInfo.Describe(_settings.Text, _editor, _gridCells, at.Column, at.Row).Take(_settings.InfoLines))
        {
            _font.DrawLeft(_sprites, line, new Vector2(area.X, top), InfoTextSize, _settings.DimTextColor, area.Width);
            top += InfoLineHeight;
        }
    }

    /// <summary>Draws the options for the selected cell under the cell information.</summary>
    private void DrawOptions()
    {
        if (_editor is null || _selected is not { } cell)
            return;

        (List<PanelWidget> widgets, int rowHeight) = Options;
        float size = rowHeight * _settings.PanelTextFraction;
        foreach (PanelWidget widget in widgets)
        {
            float textTop = widget.Area.Center.Y - size * _font.LineHeightFraction / 2;
            switch (widget.Kind)
            {
                case PanelWidgetKind.Heading:
                    _font.DrawLeft(_sprites, widget.Label, new Vector2(widget.Area.X, textTop), size, _settings.DimTextColor, widget.Area.Width);
                    break;
                case PanelWidgetKind.Check:
                    int side = Math.Max(4, (int)(rowHeight * 0.66f));
                    var box = new Rectangle(widget.Area.X, widget.Area.Center.Y - side / 2, side, side);
                    if (_editor.IsOn(widget.Option, cell.X, cell.Y))
                        _rounded.Fill(_sprites, box, 0, _settings.CheckColor);
                    _rounded.Outline(_sprites, box, 0, 1, _settings.ButtonBorderColor);
                    _font.DrawLeft(_sprites, widget.Label, new Vector2(box.Right + 4, textTop), size, _settings.TextColor,
                        widget.Area.Right - box.Right - 6);
                    break;
                case PanelWidgetKind.Choice:
                    bool choosable = _editor.IsOn(widget.Option, cell.X, cell.Y);
                    var choice = new Rectangle(widget.Area.X + 1, widget.Area.Y + 2, widget.Area.Width - 2, widget.Area.Height - 4);
                    _rounded.Fill(_sprites, choice, 0, _dropdownOpen && choosable ? _settings.FocusColor : _settings.TextBoxColor);
                    _rounded.Outline(_sprites, choice, 0, 1, choosable ? _settings.ButtonBorderColor : _settings.GridLineColor);
                    if (choosable)
                    {
                        _font.DrawLeft(_sprites, MobLabel(_editor.TextOf(widget.Option, cell.X, cell.Y)), new Vector2(choice.X + 3, textTop), size,
                            _settings.TextColor, choice.Width - 6 - size);
                        _font.DrawMiddle(_sprites, "v", new Vector2(choice.Right - size * 0.7f, choice.Center.Y), size, _settings.DimTextColor);
                    }

                    break;
                default:
                    bool enabled = _editor.IsOn(widget.Option, cell.X, cell.Y);
                    bool focused = enabled && _focus == widget.Option;
                    var field = new Rectangle(widget.Area.X + 1, widget.Area.Y + 2, widget.Area.Width - 2, widget.Area.Height - 4);
                    _rounded.Fill(_sprites, field, 0, focused ? _settings.FocusColor : _settings.TextBoxColor);
                    _rounded.Outline(_sprites, field, 0, 1, enabled ? _settings.ButtonBorderColor : _settings.GridLineColor);
                    string text = focused ? _buffer + "_" : enabled ? _editor.TextOf(widget.Option, cell.X, cell.Y) : "";
                    _font.DrawLeft(_sprites, text, new Vector2(field.X + 3, textTop), size, _settings.TextColor, field.Width - 6);
                    break;
            }
        }
    }

    /// <summary>Draws the list of mobs under a combat's box, the one picked marked and the row under the pointer lighter.</summary>
    private void DrawDropdown()
    {
        if (_editor is null || _selected is not { } cell || DropdownLayout() is not { } layout)
            return;

        _rounded.Fill(_sprites, layout.Panel, 0, _settings.PanelColor);
        string picked = _editor.TextOf(FloorOptions.Combat, cell.X, cell.Y);
        for (int i = 0; i < layout.Rows.Length; i++)
        {
            Rectangle row = layout.Rows[i];
            string id = i == 0 ? FloorOptions.RandomMob : _mobs[i - 1].Id;
            if (id == picked)
                _rounded.Fill(_sprites, row, 0, _settings.ButtonColor);
            else if (row.Contains(_pointer))
                _rounded.Fill(_sprites, row, 0, _settings.HoverColor);

            float size = row.Height * _settings.PanelTextFraction;
            _font.DrawLeft(_sprites, MobLabel(id), new Vector2(row.X + 4, row.Center.Y - size * _font.LineHeightFraction / 2), size,
                _settings.TextColor, row.Width - 8);
        }

        _rounded.Outline(_sprites, layout.Panel, 0, 1, _settings.ButtonBorderColor);
    }

    /// <summary>Draws the floor list: in two columns, a "+" box, "Level #" and a "-" box for each floor.</summary>
    private void DrawFloors()
    {
        FloorListLayout list = FloorList;
        if (_floors.Count == 0)
        {
            Rectangle column = MapEditorLayout.LeftColumn(WindowWidth, WindowHeight);
            _font.DrawMiddle(_sprites, _settings.Text.NoFloorFiles, new Vector2(column.Center.X, WindowHeight * 0.05f),
                WindowHeight * _settings.LabelTextFraction, _settings.DimTextColor, column.Width);
            return;
        }

        if (list.LastFirstLine > 0)
        {
            _rounded.Fill(_sprites, list.Track, list.Track.Width / 2, _settings.ButtonColor);
            _rounded.Fill(_sprites, list.Thumb, list.Thumb.Width / 2, _settings.ButtonBorderColor);
        }

        Rectangle[] rows = list.Rows;
        for (int i = 0; i < rows.Length; i++)
        {
            FloorEntry entry = _floors[list.FirstFloor + i];
            (Rectangle plus, Rectangle name, Rectangle minus) = MapEditorLayout.FloorRow(rows[i]);
            float size = rows[i].Height * 0.55f;
            bool loaded = entry.File == _loadedFile;
            if (loaded)
                _rounded.Fill(_sprites, name, 3, _settings.ButtonColor);
            else if (_prompt is null && name.Contains(_pointer))
                _rounded.Fill(_sprites, name, 3, _settings.HoverColor);

            _font.DrawLeft(_sprites, entry.Number > 0 ? _settings.Text.Level.Replace("{0}", entry.Number.ToString()) : entry.Name,
                new Vector2(name.X + 6, name.Center.Y - size * _font.LineHeightFraction / 2), size,
                loaded ? _settings.TextColor : _settings.DimTextColor, name.Width - 8);
            if (entry.Number > 0)
            {
                DrawSmallButton(plus, _settings.Text.Insert);
                DrawSmallButton(minus, _settings.Text.Remove);
            }
        }
    }

    /// <summary>Draws a square button with one symbol on it, lighter under the pointer unless a question is asked.</summary>
    /// <param name="button">The button's area.</param>
    /// <param name="symbol">The symbol.</param>
    private void DrawSmallButton(Rectangle button, string symbol)
    {
        Rectangle box = new Rectangle(button.X + 1, button.Y + 1, button.Width - 2, button.Height - 2);
        _rounded.Fill(_sprites, box, 3, _prompt is null && button.Contains(_pointer) ? _settings.HoverColor : _settings.ButtonColor);
        _rounded.Outline(_sprites, box, 3, 1, _settings.ButtonBorderColor);
        _font.DrawMiddle(_sprites, symbol, box.Center.ToVector2(), box.Height * 0.7f, _settings.TextColor, box.Width);
    }

    /// <summary>Draws the legend: a 2-pixel line, the centred heading, then a swatch and its words for each colour and icon.</summary>
    private void DrawLegend()
    {
        (Rectangle area, Rectangle line, Rectangle title, Rectangle[] cells) = LegendLayout;
        float size = title.Height * 0.62f;
        _art.Rect(_sprites, line, _settings.TextColor);
        _font.DrawMiddle(_sprites, _settings.Text.Legend.Title, title.Center.ToVector2(), title.Height * 0.72f, _settings.DimTextColor, area.Width);
        for (int i = 0; i < _legend.Length; i++)
        {
            Rectangle cell = cells[i];
            int side = Math.Max(2, (int)(cell.Height * 0.8f));
            var swatch = new Rectangle(cell.X + 2, cell.Y + (cell.Height - side) / 2, side, side);
            _art.Rect(_sprites, swatch, _settings.GridColor);
            if (_legend[i].Tile != EditorTile.Empty)
                _art.DrawSwatchTile(_sprites, swatch, _legend[i].Tile);
            else
                _art.DrawSwatchEdge(_sprites, swatch, _legend[i].Edge, _legend[i].Hidden);

            _font.DrawLeft(_sprites, _legend[i].Label, new Vector2(swatch.Right + 5, cell.Center.Y - size * _font.LineHeightFraction / 2),
                size, _settings.TextColor, cell.Right - swatch.Right - 7);
        }
    }

    /// <summary>Draws the question over everything: its words, and a button for each answer.</summary>
    private void DrawPrompt()
    {
        if (_prompt is null)
            return;

        (Rectangle panel, Rectangle message, Rectangle[] buttons) = PromptLayout;
        _rounded.Fill(_sprites, panel, 8, _settings.PanelColor);
        _rounded.Outline(_sprites, panel, 8, 2, _settings.ButtonBorderColor);
        _font.DrawMiddle(_sprites, _prompt.Message, message.Center.ToVector2(), message.Height * 0.4f, _settings.TextColor, message.Width);
        for (int i = 0; i < buttons.Length; i++)
            DrawButton(buttons[i], _prompt.Buttons[i].Label);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _sprites.Dispose();
        _rounded.Dispose();
        _art.Dispose();
        _font.Dispose();
    }
}

/// <summary>A question being asked: its words and what each answer does.</summary>
/// <param name="Message">The question.</param>
/// <param name="Buttons">The answers, each with the words on its button.</param>
internal sealed record Prompt(string Message, (string Label, Action Answer)[] Buttons);

/// <summary>One line of the legend: a swatch of a tile or an edge, and its words.</summary>
/// <param name="Label">Its words.</param>
/// <param name="Tile">The tile it shows, or <see cref="EditorTile.Empty"/> if it shows an edge.</param>
/// <param name="Edge">The edge it shows, if it shows one.</param>
/// <param name="Hidden">Whether the edge is a hidden door.</param>
internal sealed record LegendEntry(string Label, EditorTile Tile, DungeonEdge Edge = DungeonEdge.Open, bool Hidden = false)
{
    /// <summary>Lists the legend's lines in the order they are drawn, edges first.</summary>
    /// <param name="text">The words.</param>
    /// <returns>The lines.</returns>
    public static LegendEntry[] All(MapEditorLegendText text) =>
    [
        new(text.Wall, EditorTile.Empty, DungeonEdge.Wall),
        new(text.Door, EditorTile.Empty, DungeonEdge.Door),
        new(text.HiddenDoor, EditorTile.Empty, DungeonEdge.Door, true),
        new(text.OneWay, EditorTile.Empty, DungeonEdge.OneWayNorth),
        new(text.HiddenOneWay, EditorTile.Empty, DungeonEdge.OneWayNorth, true),
        new(text.StairsUp, EditorTile.StairsUp),
        new(text.StairsDown, EditorTile.StairsDown),
        new(text.LightSource, EditorTile.LightSource),
        new(text.Darkness, EditorTile.Darkness),
        new(text.MagicSeal, EditorTile.MagicSeal),
        new(text.Inaccessible, EditorTile.Inaccessible),
        new(text.Pit, EditorTile.Pit),
        new(text.Chute, EditorTile.Chute),
        new(text.RotatorClockwise, EditorTile.RotatorClockwise),
        new(text.RotatorCounterClockwise, EditorTile.RotatorCounterClockwise),
        new(text.Message, EditorTile.Message),
        new(text.MessagePost, EditorTile.MessagePost),
        new(text.Comment, EditorTile.Comment),
        new(text.Key, EditorTile.Key),
        new(text.Combat, EditorTile.Combat),
        new(text.Teleporter, EditorTile.Teleporter),
        new(text.SpecialEvent, EditorTile.SpecialEvent),
    ];
}

/// <summary>Says in words what a grid cell holds.</summary>
internal static class MapEditorInfo
{
    /// <summary>Lists the facts about a grid cell, one to a line.</summary>
    /// <param name="text">The words to use.</param>
    /// <param name="editor">The floor, if one is loaded.</param>
    /// <param name="cells">The number of cells across and down the grid.</param>
    /// <param name="column">The grid column.</param>
    /// <param name="row">The grid row from the top.</param>
    /// <returns>
    /// The lines: the cell's places on the floor and the grid, its kind, its four edges, its teleporter, whether the party
    /// starts there, and what is noted on it.
    /// </returns>
    public static List<string> Describe(MapEditorText text, FloorEditor? editor, int cells, int column, int row)
    {
        MapEditorInfoText words = text.Info;
        if (editor is null)
            return [$"{words.Grid} {column}, {row}"];

        (int x, int y) = MapEditorLayout.FloorCell(cells, editor.Width, editor.Height, column, row);
        if (!editor.InFloor(x, y))
            return [$"{words.Grid} {column}, {row}", words.Outside];

        CellMarks? marks = editor.MarksAt(x, y);
        string kind = editor.CellAt(x, y).ToString().ToUpperInvariant();
        if (marks?.Rotator is { } rotator)
            kind += $" {rotator}";
        if (editor.CellAt(x, y) == DungeonCell.Key && !string.IsNullOrEmpty(marks?.Key))
            kind += $" {marks.Key}";

        string Edge(Facing side) =>
            (editor.IsHidden(x, y, side) ? $"{words.Hidden} " : "") + editor.EdgeAt(x, y, side).ToString().ToUpperInvariant();
        var lines = new List<string>
        {
            $"{words.Cell} {x}, {y}   {words.Grid} {column}, {row}",
            $"{words.Type} {kind}",
            $"{words.North} {Edge(Facing.North)}   {words.East} {Edge(Facing.East)}",
            $"{words.South} {Edge(Facing.South)}   {words.West} {Edge(Facing.West)}",
            $"{words.Teleporter} {(marks?.Teleporter is { } role ? $"{(role == TeleporterRole.Start ? text.Panel.Start : text.Panel.End)} {marks.Number}" : words.None)}",
        };
        if (editor.Start.X == x && editor.Start.Y == y)
            lines.Add($"{words.Start} {editor.Start.Facing.ToString().ToUpperInvariant()}");

        var noted = new List<string>();
        if (marks?.MagicSeal == true)
            noted.Add(text.Panel.MagicSeal);
        if (marks?.Message is not null)
            noted.Add(text.Panel.Message);
        if (marks?.Comment is not null)
            noted.Add(text.Panel.Comment);
        if (marks?.Combat is not null)
            noted.Add(text.Panel.Combat);
        if (marks?.SpecialEvent == true)
            noted.Add(text.Panel.SpecialEvent);
        if (noted.Count > 0)
            lines.Add($"{words.Notes} {string.Join(", ", noted)}");

        return lines;
    }
}

/// <summary>What a widget in the options for a cell is.</summary>
internal enum PanelWidgetKind
{
    /// <summary>Words only.</summary>
    Heading,
    /// <summary>A tick box with its words.</summary>
    Check,
    /// <summary>A box to type in.</summary>
    Text,
    /// <summary>A box that opens a list to pick one from.</summary>
    Choice,
}

/// <summary>One widget in the options for a cell.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Option">The option it belongs to; see <see cref="FloorOptions"/>. Empty for a heading.</param>
/// <param name="Label">Its words.</param>
/// <param name="Area">Where it is, in the window.</param>
internal sealed record PanelWidget(PanelWidgetKind Kind, string Option, string Label, Rectangle Area);

/// <summary>Layout arithmetic for the Dungeon Crawler Map Editor that needs nothing but numbers.</summary>
internal static class MapEditorLayout
{
    /// <summary>The square grid: as tall as the window less a <see cref="GridMargin"/> border, centred across it (or as wide as a window that is narrower than tall).</summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <returns>The grid's area in the window.</returns>
    public static Rectangle Grid(int width, int height)
    {
        int side = Math.Max(1, Math.Min(width, height) - 2 * GridMargin);
        return new Rectangle((width - side) / 2, (height - side) / 2, side, side);
    }

    /// <summary>The space left of the grid, with a small gap from the window's edge and the grid, where the buttons, floor list and legend go.</summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <returns>The area, as tall as the window.</returns>
    public static Rectangle LeftColumn(int width, int height)
    {
        int gap = Math.Max(4, height / 60);
        return new Rectangle(gap, 0, Math.Max(1, Grid(width, height).X - 2 * gap), height);
    }

    /// <summary>The Save button: above the legend's line, centred in the space left of the grid.</summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <param name="widthFraction">The button's width as a part of the space left of the grid.</param>
    /// <param name="heightFraction">The button's height as a part of the window's height.</param>
    /// <param name="legendEntries">The number of entries in the legend.</param>
    /// <param name="legendRowFraction">A legend line's height as a part of the window's height.</param>
    /// <returns>The button's area.</returns>
    public static Rectangle SaveButton(int width, int height, float widthFraction, float heightFraction, int legendEntries, float legendRowFraction)
    {
        int margin = Grid(width, height).X;
        int buttonWidth = Math.Max(1, (int)(margin * widthFraction));
        int buttonHeight = Math.Max(1, (int)(height * heightFraction));
        int bottom = Legend(width, height, legendEntries, legendRowFraction).Area.Y - Math.Max(4, height / 60);
        return new Rectangle((margin - buttonWidth) / 2, bottom - buttonHeight, buttonWidth, buttonHeight);
    }

    /// <summary>The Close button: at the top of the space right of the grid, above the cell information.</summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <param name="widthFraction">The button's width as a part of the space left of the grid.</param>
    /// <param name="heightFraction">The button's height as a part of the window's height.</param>
    /// <returns>The button's area.</returns>
    public static Rectangle CloseButton(int width, int height, float widthFraction, float heightFraction)
    {
        Rectangle info = InfoArea(width, height);
        int buttonWidth = Math.Max(1, (int)(Grid(width, height).X * widthFraction));
        int buttonHeight = Math.Max(1, (int)(height * heightFraction));
        return new Rectangle(info.X, Math.Max(1, (int)(height * 0.005f)), Math.Min(buttonWidth, info.Width), Math.Min(buttonHeight, info.Y - 1));
    }

    /// <summary>The legend: at the bottom of the window, a 2-pixel line, a heading line, then the entries in two columns, top to bottom.</summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <param name="entries">The number of entries.</param>
    /// <param name="rowFraction">A line's height as a part of the window's height.</param>
    /// <returns>The legend's whole area, the line, the heading's area and the area of each entry.</returns>
    public static (Rectangle Area, Rectangle Line, Rectangle Title, Rectangle[] Cells) Legend(int width, int height, int entries, float rowFraction)
    {
        Rectangle column = LeftColumn(width, height);
        int rowHeight = Math.Max(1, (int)(height * rowFraction));
        int rows = Math.Max(1, (entries + 1) / 2);
        int bottom = height - (int)(height * 0.02f);
        int top = bottom - (rows + 1) * rowHeight - LineThickness;
        int cellWidth = column.Width / 2;
        Rectangle[] cells = [.. Enumerable.Range(0, entries).Select(i =>
            new Rectangle(column.X + i / rows * cellWidth, top + LineThickness + rowHeight * (1 + i % rows), cellWidth, rowHeight))];
        return (new Rectangle(column.X, top, column.Width, bottom - top), new Rectangle(column.X, top, column.Width, LineThickness),
            new Rectangle(column.X, top + LineThickness, column.Width, rowHeight), cells);
    }

    /// <summary>The off-white border round the grid, in pixels.</summary>
    public const int GridMargin = 6;

    /// <summary>The thickness of the line above the legend, in pixels.</summary>
    public const int LineThickness = 2;

    /// <summary>
    /// The floor list: two columns from the top of the window down to just above the Save button. When the floors do not all
    /// fit, it scrolls a line at a time and has a scroll bar at its right.
    /// </summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <param name="floors">The number of floors.</param>
    /// <param name="firstLine">The line asked to be at the top; kept within what the list can scroll to.</param>
    /// <param name="rowFraction">A line's height as a part of the window's height.</param>
    /// <param name="scrollBarFraction">The scroll bar's width as a part of the window's height.</param>
    /// <param name="legendEntries">The number of entries in the legend.</param>
    /// <param name="legendRowFraction">A legend line's height as a part of the window's height.</param>
    /// <param name="buttonWidthFraction">The Save button's width as a part of the space left of the grid.</param>
    /// <param name="buttonHeightFraction">The button's height as a part of the window's height.</param>
    /// <returns>The places of the floors in view, filling the left column first, then the right, along each line, and the scroll bar.</returns>
    public static FloorListLayout FloorList(int width, int height, int floors, int firstLine, float rowFraction, float scrollBarFraction,
        int legendEntries, float legendRowFraction, float buttonWidthFraction, float buttonHeightFraction)
    {
        Rectangle column = LeftColumn(width, height);
        int rowHeight = Math.Max(1, (int)(height * rowFraction));
        int top = (int)(height * 0.02f);
        int bottom = SaveButton(width, height, buttonWidthFraction, buttonHeightFraction, legendEntries, legendRowFraction).Y - (int)(height * 0.04f);
        int gap = Math.Max(2, height / 180);
        int linesThatFit = Math.Max(0, (bottom - top) / rowHeight);
        int lines = (floors + 1) / 2;
        int lastFirstLine = linesThatFit == 0 ? 0 : Math.Max(0, lines - linesThatFit);
        int first = Math.Clamp(firstLine, 0, lastFirstLine);
        var area = new Rectangle(column.X, top, column.Width, linesThatFit * rowHeight);

        int barWidth = lastFirstLine > 0 ? Math.Max(4, (int)(height * scrollBarFraction)) : 0;
        Rectangle track = Rectangle.Empty;
        Rectangle thumb = Rectangle.Empty;
        if (barWidth > 0)
        {
            track = new Rectangle(column.Right - barWidth, top, barWidth, area.Height);
            int thumbHeight = Math.Max(barWidth, track.Height * linesThatFit / lines);
            thumb = new Rectangle(track.X, track.Y + (track.Height - thumbHeight) * first / lastFirstLine, barWidth, thumbHeight);
        }

        int cellWidth = Math.Max(1, (column.Width - (barWidth > 0 ? barWidth + gap : 0) - gap) / 2);
        int shown = Math.Clamp(floors - 2 * first, 0, 2 * linesThatFit);
        Rectangle[] rows = [.. Enumerable.Range(0, shown).Select(i =>
            new Rectangle(column.X + i % 2 * (cellWidth + gap), top + i / 2 * rowHeight, cellWidth, rowHeight))];
        return new FloorListLayout(area, rows, first, lastFirstLine, linesThatFit, track, thumb);
    }

    /// <summary>Divides a line of the floor list: a narrow "+" at the left, the name, and a narrow "-" at the right.</summary>
    /// <param name="row">The line.</param>
    /// <returns>The three areas.</returns>
    public static (Rectangle Plus, Rectangle Name, Rectangle Minus) FloorRow(Rectangle row)
    {
        // Narrower than they are tall, to leave the name room to be read.
        int box = Math.Max(1, row.Height * 3 / 5);
        var plus = new Rectangle(row.X, row.Y, box, row.Height);
        var minus = new Rectangle(row.Right - box, row.Y, box, row.Height);
        return (plus, new Rectangle(plus.Right + 3, row.Y, Math.Max(1, minus.X - plus.Right - 6), row.Height), minus);
    }

    /// <summary>The question box: a panel in the middle of the window with the question above a row of answer buttons.</summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <param name="widthFraction">The panel's width as a part of the window's width.</param>
    /// <param name="buttons">The number of answers.</param>
    /// <returns>The panel, the area for the question and the area of each answer.</returns>
    public static (Rectangle Panel, Rectangle Message, Rectangle[] Buttons) Prompt(int width, int height, float widthFraction, int buttons)
    {
        int panelWidth = Math.Max(1, (int)(width * widthFraction));
        int panelHeight = Math.Max(1, (int)(height * 0.24f));
        var panel = new Rectangle((width - panelWidth) / 2, (height - panelHeight) / 2, panelWidth, panelHeight);
        int pad = Math.Max(4, height / 60);
        int buttonHeight = (int)(panelHeight * 0.3f);
        var message = new Rectangle(panel.X + pad, panel.Y + pad, Math.Max(1, panel.Width - 2 * pad), Math.Max(1, panelHeight - buttonHeight - 3 * pad));
        int count = Math.Max(1, buttons);
        int buttonWidth = Math.Max(1, (panel.Width - pad * (count + 1)) / count);
        Rectangle[] answers = [.. Enumerable.Range(0, buttons).Select(i =>
            new Rectangle(panel.X + pad + i * (buttonWidth + pad), panel.Bottom - pad - buttonHeight, buttonWidth, buttonHeight))];
        return (panel, message, answers);
    }

    /// <summary>The space to the right of the grid, with a small gap from it and from the window's edge, where the cell information goes.</summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <returns>The area, starting level with the Load button's top.</returns>
    public static Rectangle InfoArea(int width, int height)
    {
        Rectangle grid = Grid(width, height);
        int gap = Math.Max(4, height / 60);
        return new Rectangle(grid.Right + gap, (int)(height * 0.05f), Math.Max(1, width - grid.Right - 2 * gap), Math.Max(1, height - (int)(height * 0.1f)));
    }

    /// <summary>The space for the options of the selected cell: the right column under the cell information.</summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <param name="infoHeight">The height the cell information may take.</param>
    /// <returns>The area, as wide as the information.</returns>
    public static Rectangle OptionsArea(int width, int height, float infoHeight)
    {
        Rectangle info = InfoArea(width, height);
        int gap = Math.Max(4, height / 80);
        int top = info.Y + (int)MathF.Ceiling(infoHeight) + gap;
        return new Rectangle(info.X, top, info.Width, Math.Max(1, info.Bottom - top));
    }

    /// <summary>The number of lines the options for a cell take.</summary>
    public const int OptionRows = 24;

    /// <summary>
    /// Lays out the options for a cell, in the order the owner listed them: four kinds of door with a tick box for each
    /// side, then stairs, light source, darkness, magic seal, inaccessible, pit, chute, rotator, message, comment, key, combat,
    /// special event and teleporter. The lines share the height of the area equally.
    /// </summary>
    /// <param name="area">The area for the options.</param>
    /// <param name="words">The words on them.</param>
    /// <returns>The widgets, and the height of one line.</returns>
    public static (List<PanelWidget> Widgets, int RowHeight) PanelWidgets(Rectangle area, MapEditorPanelText words)
    {
        var widgets = new List<PanelWidget>();
        int rowHeight = Math.Max(1, area.Height / OptionRows);
        int row = 0;

        void Row(params (PanelWidgetKind Kind, string Option, string Label, float Weight)[] parts)
        {
            float total = parts.Sum(part => part.Weight);
            float used = 0;
            int y = area.Y + row * rowHeight;
            foreach ((PanelWidgetKind kind, string option, string label, float weight) in parts)
            {
                int left = area.X + (int)(area.Width * used / total);
                int right = area.X + (int)(area.Width * (used + weight) / total);
                widgets.Add(new PanelWidget(kind, option, label, new Rectangle(left, y, right - left, rowHeight)));
                used += weight;
            }

            row++;
        }

        void Doors(string title, string kind)
        {
            Row((PanelWidgetKind.Heading, "", title, 1));
            Row(Enum.GetValues<Facing>().Select(side =>
                (PanelWidgetKind.Check, FloorOptions.ForSide(kind, side), words.SideOf(side), 1f)).ToArray());
        }

        (PanelWidgetKind, string, string, float) Check(string option, string label, float weight = 1) =>
            (PanelWidgetKind.Check, option, label, weight);

        Doors(words.VisibleDoor, FloorOptions.VisibleDoor);
        Doors(words.HiddenDoor, FloorOptions.HiddenDoor);
        Doors(words.VisibleOneWay, FloorOptions.VisibleOneWay);
        Doors(words.HiddenOneWay, FloorOptions.HiddenOneWay);
        Row((PanelWidgetKind.Heading, "", words.Stairs, 2), Check(FloorOptions.StairsUp, words.Up, 1.5f), Check(FloorOptions.StairsDown, words.Down, 2.5f));
        // Laid out like the doors: on one line the sides had no room for their letters.
        Doors(words.LightSource, FloorOptions.LightSource);
        Row(Check(FloorOptions.Darkness, words.Darkness));
        Row(Check(FloorOptions.MagicSeal, words.MagicSeal));
        Row(Check(FloorOptions.Inaccessible, words.Inaccessible));
        Row(Check(FloorOptions.Pit, words.Pit));
        Row(Check(FloorOptions.Chute, words.Chute));
        Row((PanelWidgetKind.Heading, "", words.Rotator, 2), Check(FloorOptions.RotatorClockwise, words.Clockwise, 1.5f),
            Check(FloorOptions.RotatorCounterClockwise, words.CounterClockwise, 2.5f));
        Row(Check(FloorOptions.Message, words.Message, 3), (PanelWidgetKind.Text, FloorOptions.Message, "", 5));
        Row(Check(FloorOptions.Comment, words.Comment, 3), (PanelWidgetKind.Text, FloorOptions.Comment, "", 5));
        Row(Check(FloorOptions.Key, words.Key, 3), (PanelWidgetKind.Text, FloorOptions.Key, "", 5));
        Row(Check(FloorOptions.Combat, words.Combat, 3), (PanelWidgetKind.Choice, FloorOptions.Combat, "", 5));
        Row(Check(FloorOptions.SpecialEvent, words.SpecialEvent));
        Row((PanelWidgetKind.Heading, "", words.Teleporter, 1));
        Row(Check(FloorOptions.TeleporterStart, words.Start, 2.2f), (PanelWidgetKind.Text, FloorOptions.TeleporterStart, "", 1),
            Check(FloorOptions.TeleporterEnd, words.End, 1.8f), (PanelWidgetKind.Text, FloorOptions.TeleporterEnd, "", 1));
        return (widgets, rowHeight);
    }

    /// <summary>The area of a grid cell. Cell edges are rounded from the grid's own size, so the cells fill it exactly.</summary>
    /// <param name="grid">The grid's area.</param>
    /// <param name="cells">The number of cells across and down.</param>
    /// <param name="column">The column, from 0 at the left.</param>
    /// <param name="row">The row, from 0 at the top.</param>
    /// <returns>The cell's area.</returns>
    public static Rectangle Cell(Rectangle grid, int cells, int column, int row)
    {
        int left = grid.X + (int)MathF.Round(column * (float)grid.Width / cells);
        int right = grid.X + (int)MathF.Round((column + 1) * (float)grid.Width / cells);
        int top = grid.Y + (int)MathF.Round(row * (float)grid.Height / cells);
        int bottom = grid.Y + (int)MathF.Round((row + 1) * (float)grid.Height / cells);
        return new Rectangle(left, top, right - left, bottom - top);
    }

    /// <summary>Finds the grid cell under a point.</summary>
    /// <param name="grid">The grid's area.</param>
    /// <param name="cells">The number of cells across and down.</param>
    /// <param name="point">The point in the window.</param>
    /// <returns>The cell's column and row, or <see langword="null"/> if the point is outside the grid.</returns>
    public static (int Column, int Row)? CellAt(Rectangle grid, int cells, Point point)
    {
        if (!grid.Contains(point))
            return null;

        int column = Math.Min(cells - 1, (point.X - grid.X) * cells / grid.Width);
        int row = Math.Min(cells - 1, (point.Y - grid.Y) * cells / grid.Height);
        return (column, row);
    }

    /// <summary>Finds the grid cell for a floor's cell, with the floor in the middle of the grid (a floor of an odd size is half a cell nearer the top left).</summary>
    /// <param name="cells">The number of cells across and down the grid.</param>
    /// <param name="floorWidth">The floor's width in cells.</param>
    /// <param name="floorHeight">The floor's height in cells.</param>
    /// <param name="x">The floor cell's column, from 0 at the left.</param>
    /// <param name="y">The floor cell's row, from 0 at the top.</param>
    /// <returns>The grid column and row (negative or past the grid if the floor is bigger than the grid).</returns>
    public static (int Column, int Row) GridCell(int cells, int floorWidth, int floorHeight, int x, int y) =>
        (x + (cells - floorWidth) / 2, y + (cells - floorHeight) / 2);

    /// <summary>Finds the floor's cell under a grid cell, the other way round from <see cref="GridCell"/>.</summary>
    /// <param name="cells">The number of cells across and down the grid.</param>
    /// <param name="floorWidth">The floor's width in cells.</param>
    /// <param name="floorHeight">The floor's height in cells.</param>
    /// <param name="column">The grid column.</param>
    /// <param name="row">The grid row from the top.</param>
    /// <returns>The floor cell's column and row; they are outside the floor if the grid cell is.</returns>
    public static (int X, int Y) FloorCell(int cells, int floorWidth, int floorHeight, int column, int row) =>
        (column - (cells - floorWidth) / 2, row - (cells - floorHeight) / 2);
}

/// <summary>Where the floor list and its scroll bar are.</summary>
/// <param name="Area">The space the list takes, scroll bar included; the mouse wheel scrolls the list when over it.</param>
/// <param name="Rows">A place for each floor in view; the first is for floor <see cref="FirstFloor"/> of the list.</param>
/// <param name="FirstLine">The line at the top.</param>
/// <param name="LastFirstLine">The furthest line that can be at the top; 0 when every floor fits.</param>
/// <param name="LinesInView">How many lines of two floors fit.</param>
/// <param name="Track">The scroll bar, or an empty area when every floor fits.</param>
/// <param name="Thumb">The part of the scroll bar showing which lines are in view.</param>
internal readonly record struct FloorListLayout(
    Rectangle Area, Rectangle[] Rows, int FirstLine, int LastFirstLine, int LinesInView, Rectangle Track, Rectangle Thumb)
{
    /// <summary>The place in the list of the first floor in view.</summary>
    public int FirstFloor => 2 * FirstLine;

    /// <summary>Whether a floor is in view.</summary>
    /// <param name="floor">The floor's place in the list.</param>
    /// <returns><see langword="true"/> if it has a place on screen.</returns>
    public bool Shows(int floor) => floor >= FirstFloor && floor < FirstFloor + Rows.Length;

    /// <summary>The line to have at the top so a floor is in view, moving the list no further than it must.</summary>
    /// <param name="floor">The floor's place in the list.</param>
    /// <returns>The line.</returns>
    public int FirstLineShowing(int floor)
    {
        int line = floor / 2;
        return Math.Clamp(Math.Max(Math.Min(FirstLine, line), line - LinesInView + 1), 0, LastFirstLine);
    }

    /// <summary>The line at the top when the middle of the thumb is at a height on the scroll bar.</summary>
    /// <param name="y">The height in the window.</param>
    /// <returns>The line.</returns>
    public int LineAt(int y)
    {
        int travel = Track.Height - Thumb.Height;
        return travel <= 0 ? 0 : Math.Clamp((int)MathF.Round((y - Track.Y - Thumb.Height / 2f) * LastFirstLine / travel), 0, LastFirstLine);
    }
}

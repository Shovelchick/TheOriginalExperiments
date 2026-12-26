// 261206_code
// 261206_documentation

namespace TheVampireAndHisDog.Rules;

/// <summary>An edge between two cells, or at the floor's outer rim, named by the cell it lies north or west of.</summary>
/// <param name="X">The column of the cell the edge is north or west of; a floor's width counts the rim to the east.</param>
/// <param name="Y">The row of that cell; a floor's height counts the rim to the south.</param>
/// <param name="Side">Either <see cref="Facing.North"/> or <see cref="Facing.West"/>.</param>
internal readonly record struct DungeonEdgeMark(int X, int Y, Facing Side);

/// <summary>What a designer has noted about one cell of a dungeon floor, besides its kind: only the things that are set are written.</summary>
/// <param name="X">The column, counted from 0 at the left.</param>
/// <param name="Y">The row, counted from 0 at the top.</param>
/// <param name="MagicSeal">Whether the cell has a magic seal.</param>
/// <param name="Message">The words shown when the party arrives, or <see langword="null"/> for none.</param>
/// <param name="Comment">A note for the designer, never shown to the player, or <see langword="null"/>.</param>
/// <param name="Key">The name or number of the key of a key cell, or <see langword="null"/>.</param>
/// <param name="Rotator">Which way a turn table spins, <c>CW</c> or <c>CCW</c>, or <see langword="null"/>.</param>
/// <param name="Combat">The mob the party meets here, a mob's folder name or <c>Random</c>, or <see langword="null"/> for no combat.</param>
/// <param name="SpecialEvent">Whether a special event happens here.</param>
/// <param name="Torches">The sides of the cell that have a torch on the wall, as letters in the order <c>NESW</c> (such as <c>NE</c>), or <see langword="null"/> for none.</param>
internal sealed record DungeonCellNotes(
    int X, int Y, bool MagicSeal = false, string? Message = null, string? Comment = null, string? Key = null,
    string? Rotator = null, string? Combat = null, bool SpecialEvent = false, string? Torches = null);

/// <summary>The part a cell plays in a teleporter.</summary>
internal enum TeleporterRole
{
    /// <summary>The party that enters the cell is sent to the End cell with the same number.</summary>
    Start,
    /// <summary>The cell the party is sent to; there is one for each number.</summary>
    End,
}

/// <summary>What a designer has set on one cell, kept while the floor is edited.</summary>
internal sealed class CellMarks
{
    /// <summary>Whether the cell has a magic seal.</summary>
    public bool MagicSeal { get; set; }

    /// <summary>The words shown on arrival, or <see langword="null"/> for none; an empty string is a message not yet typed.</summary>
    public string? Message { get; set; }

    /// <summary>The designer's note, or <see langword="null"/>.</summary>
    public string? Comment { get; set; }

    /// <summary>The key's name or number, or <see langword="null"/>.</summary>
    public string? Key { get; set; }

    /// <summary><c>CW</c> or <c>CCW</c> on a turn table, or <see langword="null"/>.</summary>
    public string? Rotator { get; set; }

    /// <summary>The mob's folder name or <c>Random</c>, or <see langword="null"/> for no combat.</summary>
    public string? Combat { get; set; }

    /// <summary>Whether a special event happens.</summary>
    public bool SpecialEvent { get; set; }

    /// <summary>The cell's part in a teleporter, or <see langword="null"/> for none.</summary>
    public TeleporterRole? Teleporter { get; set; }

    /// <summary>The teleporter's number, from 1, when <see cref="Teleporter"/> is set.</summary>
    public int Number { get; set; } = 1;

    /// <summary>The sides that have a torch on the wall, as letters in the order <c>NESW</c>; empty for none.</summary>
    public string Torches { get; set; } = "";

    /// <summary>Whether nothing is set, so the cell needs no entry.</summary>
    public bool IsEmpty => !MagicSeal && Message is null && Comment is null && Key is null && Rotator is null
        && Combat is null && !SpecialEvent && Teleporter is null && Torches.Length == 0;
}

/// <summary>The names of the options the Dungeon Crawler Map Editor offers for a cell, as <see cref="FloorEditor"/> knows them.</summary>
internal static class FloorOptions
{
    /// <summary>A visible two-way door; add <c>:N</c>, <c>:E</c>, <c>:S</c> or <c>:W</c>.</summary>
    public const string VisibleDoor = "door";
    /// <summary>A hidden two-way door; add a side.</summary>
    public const string HiddenDoor = "hdoor";
    /// <summary>A visible one-way door that opens the way of its side; add a side.</summary>
    public const string VisibleOneWay = "oneway";
    /// <summary>A hidden one-way door; add a side.</summary>
    public const string HiddenOneWay = "honeway";
    /// <summary>A stair up.</summary>
    public const string StairsUp = "stairs:up";
    /// <summary>A stair down.</summary>
    public const string StairsDown = "stairs:down";
    /// <summary>An elevator.</summary>
    public const string Elevator = "elevator";
    /// <summary>A dark floor.</summary>
    public const string Darkness = "dark";
    /// <summary>A magic seal.</summary>
    public const string MagicSeal = "seal";
    /// <summary>A cell no one can enter.</summary>
    public const string Inaccessible = "rock";
    /// <summary>A pit.</summary>
    public const string Pit = "pit";
    /// <summary>A chute.</summary>
    public const string Chute = "chute";
    /// <summary>A turn table that spins clockwise.</summary>
    public const string RotatorClockwise = "rot:cw";
    /// <summary>A turn table that spins counter-clockwise.</summary>
    public const string RotatorCounterClockwise = "rot:ccw";
    /// <summary>A message, with a text.</summary>
    public const string Message = "message";
    /// <summary>A comment, with a text.</summary>
    public const string Comment = "comment";
    /// <summary>A key, with a name or number.</summary>
    public const string Key = "key";
    /// <summary>A combat, with a mob picked from a list.</summary>
    public const string Combat = "combat";
    /// <summary>The choice a combat starts with: a mob picked at random when the party meets it.</summary>
    public const string RandomMob = "Random";
    /// <summary>A special event.</summary>
    public const string SpecialEvent = "event";
    /// <summary>The start of a teleporter, with a number.</summary>
    public const string TeleporterStart = "tp:start";
    /// <summary>The end of a teleporter, with a number.</summary>
    public const string TeleporterEnd = "tp:end";

    /// <summary>The options that have a text beside them, which can be typed only while the option is on.</summary>
    public static readonly string[] WithText = [Message, Comment, Key, TeleporterStart, TeleporterEnd];

    /// <summary>The options that have a list to pick from beside them, which can be picked from only while the option is on.</summary>
    public static readonly string[] WithChoice = [Combat];

    /// <summary>A light source: a torch on the wall of a side; add <c>:N</c>, <c>:E</c>, <c>:S</c> or <c>:W</c>. Any of the sides can be on together.</summary>
    public const string LightSource = "light";

    /// <summary>Finds the side a light-source option names.</summary>
    /// <param name="option">An option name.</param>
    /// <returns>The side, or <see langword="null"/> if the option is not <c>light:N</c>, <c>light:E</c>, <c>light:S</c> or <c>light:W</c>.</returns>
    public static Facing? TorchSide(string option)
    {
        string[] parts = option.Split(':');
        if (parts.Length != 2 || parts[0] != LightSource || parts[1].Length != 1)
            return null;

        int index = "NESW".IndexOf(parts[1][0]);
        return index < 0 ? null : (Facing)index;
    }

    /// <summary>Turns a side's torch on or off in a set of torches.</summary>
    /// <param name="torches">The sides that have one now, as letters.</param>
    /// <param name="side">The side to flip.</param>
    /// <returns>The new set, in the order <c>NESW</c>.</returns>
    public static string FlipTorch(string torches, Facing side) =>
        new([.. "NESW".Where(letter => torches.Contains(letter) != (letter == Letter(side)))]);

    /// <summary>The letter that names a side in a door option.</summary>
    /// <param name="side">The side.</param>
    /// <returns><c>N</c>, <c>E</c>, <c>S</c> or <c>W</c>.</returns>
    public static char Letter(Facing side) => "NESW"[(int)side];

    /// <summary>Makes the name of a door option for a side.</summary>
    /// <param name="kind">One of the door option names.</param>
    /// <param name="side">The side.</param>
    /// <returns>The option, such as <c>door:N</c>.</returns>
    public static string ForSide(string kind, Facing side) => $"{kind}:{Letter(side)}";
}

/// <summary>
/// A dungeon floor being edited: its map, hidden doors and the things noted on its cells, which can be changed one
/// option at a time and written back as a floor file. It needs nothing but the data, so it is tested without a screen.
/// </summary>
internal sealed class FloorEditor
{
    private const char WallEdge = '#';
    private const char DoorEdge = 'd';

    private readonly char[][] _map;
    private readonly HashSet<DungeonEdgeMark> _hidden;
    private readonly Dictionary<(int X, int Y), CellMarks> _marks = [];
    private readonly DungeonFloorFile _source;

    private FloorEditor(DungeonFloorFile source)
    {
        _source = source;
        _map = [.. source.Map.Select(row => row.ToCharArray())];
        _hidden = [.. source.Hidden ?? []];
        foreach (DungeonCellNotes note in source.Notes ?? [])
        {
            CellMarks marks = MarksFor(note.X, note.Y);
            marks.MagicSeal = note.MagicSeal;
            marks.Message = note.Message;
            marks.Comment = note.Comment;
            marks.Key = note.Key;
            marks.Rotator = note.Rotator;
            marks.Combat = note.Combat;
            marks.SpecialEvent = note.SpecialEvent;
            marks.Torches = new([.. "NESW".Where(letter => note.Torches?.Contains(letter) == true)]);
        }

        // A teleporter's number is made up here, in the order the destinations appear, since the file lists only warps.
        var numbers = new Dictionary<DungeonPoint, int>();
        foreach (DungeonWarp warp in source.Warps ?? [])
        {
            if (!numbers.ContainsKey(warp.To))
            {
                numbers[warp.To] = numbers.Count + 1;
                CellMarks end = MarksFor(warp.To.X, warp.To.Y);
                end.Teleporter = TeleporterRole.End;
                end.Number = numbers[warp.To];
            }
        }

        // A cell that is the destination of one warp and the start of another keeps only its End part.
        foreach (DungeonWarp warp in source.Warps ?? [])
        {
            CellMarks start = MarksFor(warp.From.X, warp.From.Y);
            if (start.Teleporter is null)
            {
                start.Teleporter = TeleporterRole.Start;
                start.Number = numbers[warp.To];
            }
        }
    }

    /// <summary>Makes an editor for a floor file that has been checked.</summary>
    /// <param name="file">The floor.</param>
    /// <returns>The editor, holding a copy; the file is not changed.</returns>
    public static FloorEditor From(DungeonFloorFile file) => new(file);

    /// <summary>The number of cells across.</summary>
    public int Width => _source.Width;

    /// <summary>The number of cells down.</summary>
    public int Height => _source.Height;

    /// <summary>The floor's number.</summary>
    public int Number => _source.Floor;

    /// <summary>The floor's name.</summary>
    public string Name => _source.Name;

    /// <summary>Where the party starts.</summary>
    public DungeonStart Start => _source.Start;

    /// <summary>Says whether a cell is on the floor.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns><see langword="true"/> if the cell is on the floor.</returns>
    public bool InFloor(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

    /// <summary>Tells what a cell is.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The kind of cell, or <see cref="DungeonCell.Rock"/> off the floor.</returns>
    public DungeonCell CellAt(int x, int y) => InFloor(x, y) ? DungeonFloorFile.Cells[_map[2 * y + 1][2 * x + 1]] : DungeonCell.Rock;

    /// <summary>Tells what lies on one side of a cell.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="side">The side.</param>
    /// <returns>The kind of edge, ignoring whether it is hidden.</returns>
    public DungeonEdge EdgeAt(int x, int y, Facing side) => DungeonFloorFile.Edges[_map[EdgeRow(y, side)][EdgeColumn(x, side)]];

    /// <summary>Says whether the door on one side of a cell is hidden.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="side">The side.</param>
    /// <returns><see langword="true"/> if the edge is marked hidden.</returns>
    public bool IsHidden(int x, int y, Facing side) => _hidden.Contains(Mark(x, y, side));

    /// <summary>Finds the cells at the other end of a teleporter's link.</summary>
    /// <param name="x">The column of a teleporter's start or end.</param>
    /// <param name="y">The row of a teleporter's start or end.</param>
    /// <returns>
    /// For a start, the end with the same number; for an end, every start with its number (in order of row, then column).
    /// Empty if the cell is not a teleporter.
    /// </returns>
    public List<(int X, int Y)> TeleporterPartners(int x, int y)
    {
        if (MarksAt(x, y) is not { Teleporter: { } role } marks)
            return [];

        TeleporterRole other = role == TeleporterRole.Start ? TeleporterRole.End : TeleporterRole.Start;
        return [.. _marks.Where(entry => entry.Value.Teleporter == other && entry.Value.Number == marks.Number)
            .OrderBy(entry => entry.Key.Y).ThenBy(entry => entry.Key.X).Select(entry => entry.Key)];
    }

    /// <summary>What has been set on a cell besides its kind.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The marks, or <see langword="null"/> if none are set.</returns>
    public CellMarks? MarksAt(int x, int y) => _marks.GetValueOrDefault((x, y));

    /// <summary>Says whether an option is on for a cell.</summary>
    /// <param name="option">The option's name; see <see cref="FloorOptions"/>.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns><see langword="true"/> if the option is on.</returns>
    public bool IsOn(string option, int x, int y)
    {
        CellMarks? marks = MarksAt(x, y);
        DungeonCell cell = CellAt(x, y);
        return option switch
        {
            FloorOptions.StairsUp => cell == DungeonCell.UpStairs,
            FloorOptions.StairsDown => cell == DungeonCell.DownStairs,
            FloorOptions.Elevator => cell == DungeonCell.Elevator,
            FloorOptions.Darkness => cell == DungeonCell.DarkFloor,
            FloorOptions.Inaccessible => cell == DungeonCell.Rock,
            FloorOptions.Pit => cell == DungeonCell.Pit,
            FloorOptions.Chute => cell == DungeonCell.Shoot,
            FloorOptions.Key => cell == DungeonCell.Key,
            FloorOptions.RotatorClockwise => cell == DungeonCell.TurnTable && marks?.Rotator == "CW",
            FloorOptions.RotatorCounterClockwise => cell == DungeonCell.TurnTable && marks?.Rotator == "CCW",
            FloorOptions.MagicSeal => marks?.MagicSeal == true,
            FloorOptions.SpecialEvent => marks?.SpecialEvent == true,
            FloorOptions.Message => marks?.Message is not null,
            FloorOptions.Comment => marks?.Comment is not null,
            FloorOptions.Combat => marks?.Combat is not null,
            FloorOptions.TeleporterStart => marks?.Teleporter == TeleporterRole.Start,
            FloorOptions.TeleporterEnd => marks?.Teleporter == TeleporterRole.End,
            _ when FloorOptions.TorchSide(option) is { } side => marks?.Torches.Contains(FloorOptions.Letter(side)) == true,
            _ => IsDoorOn(option, x, y),
        };
    }

    /// <summary>The text beside an option that has one.</summary>
    /// <param name="option">The option's name; one of <see cref="FloorOptions.WithText"/>, or <see cref="FloorOptions.Combat"/> for the mob picked.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The text, empty if none is set.</returns>
    public string TextOf(string option, int x, int y)
    {
        CellMarks? marks = MarksAt(x, y);
        return option switch
        {
            FloorOptions.Message => marks?.Message ?? "",
            FloorOptions.Comment => marks?.Comment ?? "",
            FloorOptions.Key => marks?.Key ?? "",
            FloorOptions.Combat => marks?.Combat ?? "",
            FloorOptions.TeleporterStart or FloorOptions.TeleporterEnd when marks?.Teleporter is not null => marks.Number.ToString(System.Globalization.CultureInfo.InvariantCulture),
            _ => "",
        };
    }

    /// <summary>Sets the text beside an option, or the mob picked for a combat, if the option is on.</summary>
    /// <param name="option">The option's name; one of <see cref="FloorOptions.WithText"/>, or <see cref="FloorOptions.Combat"/>.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="text">The new text. For a teleporter it is the number; text that is not a number from 1 is ignored.</param>
    public void SetText(string option, int x, int y, string text)
    {
        if (!IsOn(option, x, y))
            return;

        CellMarks marks = MarksFor(x, y);
        switch (option)
        {
            case FloorOptions.Message: marks.Message = text; break;
            case FloorOptions.Comment: marks.Comment = text; break;
            case FloorOptions.Key: marks.Key = text; break;
            case FloorOptions.Combat: marks.Combat = text; break;
            case FloorOptions.TeleporterStart:
            case FloorOptions.TeleporterEnd:
                if (int.TryParse(text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int number) && number >= 1)
                {
                    marks.Number = number;
                    if (marks.Teleporter == TeleporterRole.End)
                        TakeEnd(x, y, number);
                }

                break;
        }
    }

    /// <summary>Turns an option on or off for a cell. Turning on a kind of cell replaces the kind it had.</summary>
    /// <param name="option">The option's name; see <see cref="FloorOptions"/>.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>
    /// <see langword="false"/> if the option cannot be set there: a door beside solid rock, anything on rock, rock on the
    /// party's start, or a cell that is not on the floor. Nothing is changed then.
    /// </returns>
    public bool Toggle(string option, int x, int y)
    {
        if (!InFloor(x, y))
            return false;

        bool on = IsOn(option, x, y);
        switch (option)
        {
            case FloorOptions.StairsUp: return SetKind(x, y, DungeonCell.UpStairs, on);
            case FloorOptions.StairsDown: return SetKind(x, y, DungeonCell.DownStairs, on);
            case FloorOptions.Elevator: return SetKind(x, y, DungeonCell.Elevator, on);
            case FloorOptions.Darkness: return SetKind(x, y, DungeonCell.DarkFloor, on);
            case FloorOptions.Inaccessible: return SetKind(x, y, DungeonCell.Rock, on);
            case FloorOptions.Pit: return SetKind(x, y, DungeonCell.Pit, on);
            case FloorOptions.Chute: return SetKind(x, y, DungeonCell.Shoot, on);
            case FloorOptions.Key: return SetKind(x, y, DungeonCell.Key, on);
            case FloorOptions.RotatorClockwise: return SetKind(x, y, DungeonCell.TurnTable, on, "CW");
            case FloorOptions.RotatorCounterClockwise: return SetKind(x, y, DungeonCell.TurnTable, on, "CCW");
        }

        if (CellAt(x, y) == DungeonCell.Rock)
            return false;

        CellMarks marks = MarksFor(x, y);
        switch (option)
        {
            case FloorOptions.MagicSeal: marks.MagicSeal = !on; break;
            case FloorOptions.SpecialEvent: marks.SpecialEvent = !on; break;
            case FloorOptions.Message: marks.Message = on ? null : ""; break;
            case FloorOptions.Comment: marks.Comment = on ? null : ""; break;
            case FloorOptions.Combat: marks.Combat = on ? null : FloorOptions.RandomMob; break;
            case FloorOptions.TeleporterStart: SetTeleporter(x, y, marks, on, TeleporterRole.Start); break;
            case FloorOptions.TeleporterEnd: SetTeleporter(x, y, marks, on, TeleporterRole.End); break;
            case var _ when FloorOptions.TorchSide(option) is { } side: marks.Torches = FloorOptions.FlipTorch(marks.Torches, side); break;
            default:
                Drop(x, y);
                return ToggleDoor(option, x, y, on);
        }

        Drop(x, y);
        return true;
    }

    /// <summary>Writes the floor, with its edits, as a floor file.</summary>
    /// <returns>
    /// The file. Its warps are the teleporters: each Start cell sends to the End cell with its number, and a Start with no
    /// End is left out.
    /// </returns>
    public DungeonFloorFile ToFile()
    {
        var ends = new Dictionary<int, DungeonPoint>();
        foreach (((int x, int y), CellMarks marks) in _marks)
        {
            if (marks.Teleporter == TeleporterRole.End)
                ends[marks.Number] = new DungeonPoint(x, y);
        }

        DungeonWarp[] warps = [.. _marks
            .Where(entry => entry.Value.Teleporter == TeleporterRole.Start && ends.ContainsKey(entry.Value.Number))
            .OrderBy(entry => entry.Value.Number).ThenBy(entry => entry.Key.Y).ThenBy(entry => entry.Key.X)
            .Select(entry => new DungeonWarp(new DungeonPoint(entry.Key.X, entry.Key.Y), ends[entry.Value.Number]))];
        DungeonCellNotes[] notes = [.. _marks
            .Where(entry => entry.Value.MagicSeal || entry.Value.Message is not null || entry.Value.Comment is not null
                || !string.IsNullOrEmpty(entry.Value.Key) || entry.Value.Rotator is not null || entry.Value.Combat is not null
                || entry.Value.SpecialEvent || entry.Value.Torches.Length > 0)
            .OrderBy(entry => entry.Key.Y).ThenBy(entry => entry.Key.X)
            .Select(entry => new DungeonCellNotes(entry.Key.X, entry.Key.Y, entry.Value.MagicSeal, entry.Value.Message,
                entry.Value.Comment, string.IsNullOrEmpty(entry.Value.Key) ? null : entry.Value.Key, entry.Value.Rotator,
                entry.Value.Combat, entry.Value.SpecialEvent, entry.Value.Torches.Length == 0 ? null : entry.Value.Torches))];
        DungeonEdgeMark[] hidden = [.. _hidden.OrderBy(mark => mark.Y).ThenBy(mark => mark.X).ThenBy(mark => mark.Side)];
        return _source with
        {
            Map = [.. _map.Select(row => new string(row))],
            Warps = warps.Length == 0 ? null : warps,
            Notes = notes.Length == 0 ? null : notes,
            Hidden = hidden.Length == 0 ? null : hidden,
        };
    }

    private static int EdgeRow(int y, Facing side) => side switch
    {
        Facing.North => 2 * y,
        Facing.South => 2 * y + 2,
        _ => 2 * y + 1,
    };

    private static int EdgeColumn(int x, Facing side) => side switch
    {
        Facing.West => 2 * x,
        Facing.East => 2 * x + 2,
        _ => 2 * x + 1,
    };

    // An edge is named by the cell it is north or west of, so a cell's south edge is the next cell's north edge.
    private static DungeonEdgeMark Mark(int x, int y, Facing side) => side switch
    {
        Facing.South => new DungeonEdgeMark(x, y + 1, Facing.North),
        Facing.East => new DungeonEdgeMark(x + 1, y, Facing.West),
        _ => new DungeonEdgeMark(x, y, side),
    };

    private static char OneWayCharacter(Facing side) => DungeonFloorFile.Edges.First(
        edge => edge.Value == side switch
        {
            Facing.North => DungeonEdge.OneWayNorth,
            Facing.East => DungeonEdge.OneWayEast,
            Facing.South => DungeonEdge.OneWaySouth,
            _ => DungeonEdge.OneWayWest,
        }).Key;

    private CellMarks MarksFor(int x, int y)
    {
        if (!_marks.TryGetValue((x, y), out CellMarks? marks))
            _marks[(x, y)] = marks = new CellMarks();

        return marks;
    }

    // Forgets a cell's marks once none is left, so a cell that was only looked at is not written.
    private void Drop(int x, int y)
    {
        if (_marks.TryGetValue((x, y), out CellMarks? marks) && marks.IsEmpty)
            _marks.Remove((x, y));
    }

    private bool IsDoorOn(string option, int x, int y)
    {
        if (!TryParseDoor(option, out string kind, out Facing side))
            return false;

        DungeonEdge edge = EdgeAt(x, y, side);
        bool hidden = IsHidden(x, y, side);
        return kind switch
        {
            FloorOptions.VisibleDoor => edge == DungeonEdge.Door && !hidden,
            FloorOptions.HiddenDoor => edge == DungeonEdge.Door && hidden,
            FloorOptions.VisibleOneWay => EdgeMatchesOneWay(edge, side) && !hidden,
            _ => EdgeMatchesOneWay(edge, side) && hidden,
        };
    }

    private static bool EdgeMatchesOneWay(DungeonEdge edge, Facing side) => edge == side switch
    {
        Facing.North => DungeonEdge.OneWayNorth,
        Facing.East => DungeonEdge.OneWayEast,
        Facing.South => DungeonEdge.OneWaySouth,
        _ => DungeonEdge.OneWayWest,
    };

    private static bool TryParseDoor(string option, out string kind, out Facing side)
    {
        kind = "";
        side = Facing.North;
        string[] parts = option.Split(':');
        if (parts.Length != 2 || parts[1].Length != 1
            || parts[0] is not (FloorOptions.VisibleDoor or FloorOptions.HiddenDoor or FloorOptions.VisibleOneWay or FloorOptions.HiddenOneWay))
            return false;

        int index = "NESW".IndexOf(parts[1][0]);
        if (index < 0)
            return false;

        kind = parts[0];
        side = (Facing)index;
        return true;
    }

    // A door that is on is taken away and leaves a wall; otherwise the edge becomes the door, unless solid rock is beside it.
    private bool ToggleDoor(string option, int x, int y, bool on)
    {
        if (!TryParseDoor(option, out string kind, out Facing side))
            return false;

        DungeonEdgeMark mark = Mark(x, y, side);
        if (on)
        {
            _map[EdgeRow(y, side)][EdgeColumn(x, side)] = WallEdge;
            _hidden.Remove(mark);
            return true;
        }

        (int nextX, int nextY) = new DungeonPosition(x, y, side).Relative(1, 0);
        if (CellAt(x, y) == DungeonCell.Rock || InFloor(nextX, nextY) && CellAt(nextX, nextY) == DungeonCell.Rock)
            return false;

        bool oneWay = kind is FloorOptions.VisibleOneWay or FloorOptions.HiddenOneWay;
        _map[EdgeRow(y, side)][EdgeColumn(x, side)] = oneWay ? OneWayCharacter(side) : DoorEdge;
        if (kind is FloorOptions.HiddenDoor or FloorOptions.HiddenOneWay)
            _hidden.Add(mark);
        else
            _hidden.Remove(mark);

        return true;
    }

    // Sets the kind of a cell, or clears it to an open floor if it already is that kind (and turn direction).
    private bool SetKind(int x, int y, DungeonCell kind, bool on, string? rotator = null)
    {
        if (kind == DungeonCell.Rock && !on)
        {
            if (Start.X == x && Start.Y == y)
                return false;

            SetCell(x, y, DungeonCell.Rock);
            foreach (Facing side in Enum.GetValues<Facing>())
            {
                _map[EdgeRow(y, side)][EdgeColumn(x, side)] = WallEdge;
                _hidden.Remove(Mark(x, y, side));
            }

            _marks.Remove((x, y));
            return true;
        }

        CellMarks marks = MarksFor(x, y);
        marks.Rotator = null;
        marks.Key = null;
        if (on)
            SetCell(x, y, DungeonCell.Floor);
        else
        {
            SetCell(x, y, kind);
            marks.Rotator = rotator;
            marks.Key = kind == DungeonCell.Key ? "" : null;
        }

        Drop(x, y);
        return true;
    }

    private void SetCell(int x, int y, DungeonCell kind) =>
        _map[2 * y + 1][2 * x + 1] = DungeonFloorFile.Cells.First(cell => cell.Value == kind).Key;

    // Makes a cell a teleporter's Start or End, or takes the part away if it already has it; an End is the only one for its number.
    private void SetTeleporter(int x, int y, CellMarks marks, bool on, TeleporterRole role)
    {
        if (on)
        {
            marks.Teleporter = null;
            return;
        }

        marks.Teleporter = role;
        if (role == TeleporterRole.End)
            TakeEnd(x, y, marks.Number);
    }

    private void TakeEnd(int x, int y, int number)
    {
        foreach (((int otherX, int otherY), CellMarks other) in _marks.ToArray())
        {
            if ((otherX, otherY) != (x, y) && other.Teleporter == TeleporterRole.End && other.Number == number)
            {
                other.Teleporter = null;
                Drop(otherX, otherY);
            }
        }
    }
}

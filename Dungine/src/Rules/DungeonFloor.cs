// 261207_code
// 261207_documentation

namespace Dungine.Rules;

/// <summary>What a cell of a dungeon floor is.</summary>
internal enum DungeonCell
{
    /// <summary>An open floor, lit.</summary>
    Floor,
    /// <summary>Solid rock; no one can enter it.</summary>
    Rock,
    /// <summary>A dark floor, where the party cannot see.</summary>
    DarkFloor,
    /// <summary>A stair down to the next floor.</summary>
    DownStairs,
    /// <summary>A stair up to the floor above.</summary>
    UpStairs,
    /// <summary>A key item.</summary>
    Key,
    /// <summary>A pit.</summary>
    Pit,
    /// <summary>A turn table, which spins the party.</summary>
    TurnTable,
    /// <summary>A shoot, a chute down to a lower floor.</summary>
    Shoot,
}

/// <summary>What stands between two neighbouring cells of a dungeon floor, or at the floor's edge.</summary>
internal enum DungeonEdge
{
    /// <summary>Nothing: the party walks through.</summary>
    Open,
    /// <summary>A wall.</summary>
    Wall,
    /// <summary>A door that opens both ways.</summary>
    Door,
    /// <summary>A door that opens only for the party walking north (up the map).</summary>
    OneWayNorth,
    /// <summary>A door that opens only for the party walking east (to the right).</summary>
    OneWayEast,
    /// <summary>A door that opens only for the party walking south (down the map).</summary>
    OneWaySouth,
    /// <summary>A door that opens only for the party walking west (to the left).</summary>
    OneWayWest,
}

/// <summary>A cell of a dungeon floor.</summary>
/// <param name="X">The column, counted from 0 at the left.</param>
/// <param name="Y">The row, counted from 0 at the top.</param>
internal readonly record struct DungeonPoint(int X, int Y);

/// <summary>A cell that sends the party to another cell of the same floor.</summary>
/// <param name="From">The cell that warps.</param>
/// <param name="To">The cell the party arrives in.</param>
internal sealed record DungeonWarp(DungeonPoint From, DungeonPoint To);

/// <summary>
/// A dungeon floor file, such as AppData/DungeonCrawler/DungeonMap/Floor01.json. A floor draws its walls between cells, unlike
/// the simple maps in the older simple maps, where a wall is a cell.
/// </summary>
/// <param name="Floor">The floor's number, from 1.</param>
/// <param name="Name">The floor's name, shown beside the view.</param>
/// <param name="EntryMessage">The first line of the message log when the party arrives.</param>
/// <param name="Start">Where the party starts.</param>
/// <param name="Width">The number of cells across.</param>
/// <param name="Height">The number of cells down.</param>
/// <param name="Map">
/// The floor from the top down, drawn at twice the cells' size plus one, so there are <c>2 * Height + 1</c> rows of
/// <c>2 * Width + 1</c> characters. The cell in column <c>x</c> and row <c>y</c> is at character <c>2 * x + 1</c> of row
/// <c>2 * y + 1</c>. The characters between cells are the edges: character <c>2 * x</c> of that row is the edge to the cell's
/// west, and character <c>2 * x + 1</c> of row <c>2 * y</c> the edge to its north. The characters at the corners, where
/// both are even, are <c>+</c>.
/// </param>
/// <param name="Warps">The cells that send the party to another cell. Optional.</param>
/// <param name="Hidden">The doors in <paramref name="Map"/> that stay hidden until found. Optional.</param>
/// <param name="Notes">What is set on cells besides their kind: seals, messages, comments, keys, turn directions, combat and events. Optional.</param>
internal sealed record DungeonFloorFile(
    int Floor, string Name, string EntryMessage, DungeonStart Start, int Width, int Height, string[] Map,
    DungeonWarp[]? Warps = null, DungeonEdgeMark[]? Hidden = null, DungeonCellNotes[]? Notes = null)
{
    /// <summary>Writes the floor as the text of a floor file, laid out like the shipped files, with a newline at the end.</summary>
    /// <returns>The file's text, which loads back as this floor.</returns>
    public string ToJson()
    {
        var text = new System.Text.StringBuilder("{\n");
        text.Append($"  \"floor\": {Floor},\n  \"name\": {Quote(Name)},\n  \"entryMessage\": {Quote(EntryMessage)},\n");
        text.Append($"  \"start\": {{ \"x\": {Start.X}, \"y\": {Start.Y}, \"facing\": \"{Start.Facing}\" }},\n");
        text.Append($"  \"width\": {Width},\n  \"height\": {Height},\n  \"map\": [\n");
        text.Append(string.Join(",\n", Map.Select(row => "    " + Quote(row))));
        text.Append("\n  ]");
        if (Hidden is { Length: > 0 })
        {
            text.Append(",\n  \"hidden\": [\n");
            text.Append(string.Join(",\n", Hidden.Select(mark =>
                $"    {{ \"x\": {mark.X}, \"y\": {mark.Y}, \"side\": \"{mark.Side}\" }}")));
            text.Append("\n  ]");
        }

        if (Notes is { Length: > 0 })
        {
            text.Append(",\n  \"notes\": [\n");
            text.Append(string.Join(",\n", Notes.Select(NoteJson)));
            text.Append("\n  ]");
        }

        if (Warps is { Length: > 0 })
        {
            text.Append(",\n  \"warps\": [\n");
            text.Append(string.Join(",\n", Warps.Select(warp =>
                $"    {{ \"from\": {{ \"x\": {warp.From.X}, \"y\": {warp.From.Y} }}, \"to\": {{ \"x\": {warp.To.X}, \"y\": {warp.To.Y} }} }}")));
            text.Append("\n  ]");
        }

        return text.Append("\n}\n").ToString();
    }

    // One note on one line, with only the things that are set.
    private static string NoteJson(DungeonCellNotes note)
    {
        var parts = new List<string> { $"\"x\": {note.X}", $"\"y\": {note.Y}" };
        if (note.MagicSeal)
            parts.Add("\"magicSeal\": true");
        if (note.Message is not null)
            parts.Add($"\"message\": {Quote(note.Message)}");
        if (note.Comment is not null)
            parts.Add($"\"comment\": {Quote(note.Comment)}");
        if (note.Key is not null)
            parts.Add($"\"key\": {Quote(note.Key)}");
        if (note.Rotator is not null)
            parts.Add($"\"rotator\": {Quote(note.Rotator)}");
        if (note.Combat is not null)
            parts.Add($"\"combat\": {Quote(note.Combat)}");
        if (note.SpecialEvent)
            parts.Add("\"specialEvent\": true");
        if (note.Torches is { Length: > 0 })
            parts.Add($"\"torches\": {Quote(note.Torches)}");
        return $"    {{ {string.Join(", ", parts)} }}";
    }

    // The map's + and < > characters must stay as they are, so the relaxed encoder is used.
    private static string Quote(string value) => System.Text.Json.JsonSerializer.Serialize(
        value, new System.Text.Json.JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

    /// <summary>The character at a corner of four cells.</summary>
    public const char Corner = '+';

    /// <summary>The characters for each kind of cell.</summary>
    internal static readonly IReadOnlyDictionary<char, DungeonCell> Cells = new Dictionary<char, DungeonCell>
    {
        [' '] = DungeonCell.Floor, ['#'] = DungeonCell.Rock, ['~'] = DungeonCell.DarkFloor,
        ['D'] = DungeonCell.DownStairs, ['U'] = DungeonCell.UpStairs,
        ['K'] = DungeonCell.Key, ['P'] = DungeonCell.Pit, ['T'] = DungeonCell.TurnTable, ['S'] = DungeonCell.Shoot,
    };

    /// <summary>The characters for each kind of edge.</summary>
    internal static readonly IReadOnlyDictionary<char, DungeonEdge> Edges = new Dictionary<char, DungeonEdge>
    {
        [' '] = DungeonEdge.Open, ['#'] = DungeonEdge.Wall, ['d'] = DungeonEdge.Door,
        ['^'] = DungeonEdge.OneWayNorth, ['>'] = DungeonEdge.OneWayEast,
        ['v'] = DungeonEdge.OneWaySouth, ['<'] = DungeonEdge.OneWayWest,
    };

    /// <summary>Checks the floor and reads it.</summary>
    /// <param name="file">The file named in an error.</param>
    /// <param name="maxSize">The most cells the floor can be across or down (<c>maxFloorSize</c>); <see langword="null"/> for no limit.</param>
    /// <returns>The floor.</returns>
    /// <exception cref="InvalidDataException">
    /// The size or the map's shape is wrong, a character is not one the format knows, a corner is not <c>+</c>, the
    /// floor's outer edge is open, an edge beside a rock cell is not a wall, the start is in rock, or a warp does not join two cells.
    /// </exception>
    public DungeonFloor Validate(string file, int? maxSize = null)
    {
        if (Floor < 1 || string.IsNullOrWhiteSpace(Name))
            throw new InvalidDataException($"{file}: a floor needs a \"floor\" number from 1 and a \"name\".");
        if (Width < 1 || Height < 1)
            throw new InvalidDataException($"{file}: \"width\" and \"height\" must be at least 1.");
        if (Width > maxSize || Height > maxSize)
            throw new InvalidDataException($"{file}: the floor is {Width} by {Height} cells; the most is {maxSize} by {maxSize}.");
        if (Map.Length != 2 * Height + 1)
            throw new InvalidDataException($"{file}: \"map\" has {Map.Length} rows; a floor {Height} cells high needs {2 * Height + 1}.");

        for (int row = 0; row < Map.Length; row++)
        {
            if (Map[row].Length != 2 * Width + 1)
                throw new InvalidDataException($"{file}: map row {row} is {Map[row].Length} characters long; a floor {Width} cells wide needs {2 * Width + 1}.");
            for (int column = 0; column < Map[row].Length; column++)
                CheckCharacter(file, row, column);
        }

        var floor = new DungeonFloor(this);
        CheckRock(file, floor);
        if (floor.CellAt(Start.X, Start.Y) == DungeonCell.Rock)
            throw new InvalidDataException($"{file}: \"start\" ({Start.X}, {Start.Y}) is not on the floor, or is solid rock.");
        foreach (DungeonWarp warp in Warps ?? [])
        {
            foreach (DungeonPoint end in new[] { warp.From, warp.To })
            {
                if (end.X < 0 || end.Y < 0 || end.X >= Width || end.Y >= Height)
                    throw new InvalidDataException($"{file}: a warp names ({end.X}, {end.Y}), which is off the floor.");
                if (floor.CellAt(end.X, end.Y) == DungeonCell.Rock)
                    throw new InvalidDataException($"{file}: a warp names ({end.X}, {end.Y}), which is solid rock.");
            }
        }

        foreach (DungeonCellNotes note in Notes ?? [])
        {
            if (note.X < 0 || note.Y < 0 || note.X >= Width || note.Y >= Height)
                throw new InvalidDataException($"{file}: a note names ({note.X}, {note.Y}), which is off the floor.");
            if (note.Rotator is not (null or "CW" or "CCW"))
                throw new InvalidDataException($"{file}: the note at ({note.X}, {note.Y}) has rotator \"{note.Rotator}\"; it must be \"CW\" or \"CCW\".");
            if (note.Torches is not null && (note.Torches.Any(letter => !"NESW".Contains(letter)) || note.Torches.Distinct().Count() != note.Torches.Length))
                throw new InvalidDataException($"{file}: the note at ({note.X}, {note.Y}) has torches \"{note.Torches}\"; it may hold each of N, E, S and W once.");
        }

        foreach (DungeonEdgeMark mark in Hidden ?? [])
            CheckHidden(file, mark);

        return floor;
    }

    private void CheckHidden(string file, DungeonEdgeMark mark)
    {
        bool north = mark.Side == Facing.North;
        if (!north && mark.Side != Facing.West)
            throw new InvalidDataException($"{file}: a hidden door at ({mark.X}, {mark.Y}) has side {mark.Side}; it must be North or West.");
        if (mark.X < 0 || mark.Y < 0 || mark.X > Width - (north ? 1 : 0) || mark.Y > Height - (north ? 0 : 1))
            throw new InvalidDataException($"{file}: a hidden door at ({mark.X}, {mark.Y}) is off the floor.");

        char edge = north ? Map[2 * mark.Y][2 * mark.X + 1] : Map[2 * mark.Y + 1][2 * mark.X];
        if (edge is not ('d' or '^' or '>' or 'v' or '<'))
            throw new InvalidDataException($"{file}: the hidden door at ({mark.X}, {mark.Y}), {mark.Side} side, is not a door in \"map\".");
    }

    private void CheckCharacter(string file, int row, int column)
    {
        char c = Map[row][column];
        bool cell = row % 2 == 1 && column % 2 == 1;
        bool corner = row % 2 == 0 && column % 2 == 0;
        bool known = corner ? c == Corner : cell ? Cells.ContainsKey(c) : Edges.ContainsKey(c);
        if (!known)
        {
            string kind = corner ? $"a corner, which must be '{Corner}'" : cell ? "a cell" : "an edge";
            throw new InvalidDataException($"{file}: map row {row}, character {column} holds '{c}', which is not {kind}.");
        }

        bool outer = row == 0 || column == 0 || row == Map.Length - 1 || column == Map[row].Length - 1;
        if (outer && !corner && !cell && c == ' ')
            throw new InvalidDataException($"{file}: map row {row}, character {column} leaves the floor's outer edge open.");
    }

    private void CheckRock(string file, DungeonFloor floor)
    {
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                if (floor.CellAt(x, y) != DungeonCell.Rock)
                    continue;
                foreach (Facing side in Enum.GetValues<Facing>())
                {
                    if (floor.EdgeToward(x, y, side) != DungeonEdge.Wall)
                        throw new InvalidDataException($"{file}: the {side} edge of the rock at ({x}, {y}) must be a wall.");
                }
            }
        }
    }
}

/// <summary>The cells and edges of a dungeon floor.</summary>
internal sealed class DungeonFloor
{
    private readonly string[] _map;
    private readonly DungeonWarp[] _warps;
    private readonly Dictionary<(int X, int Y), string> _messages;
    private readonly Dictionary<(int X, int Y), string> _torches;

    /// <summary>Reads a floor whose file has been checked.</summary>
    /// <param name="file">The checked file.</param>
    internal DungeonFloor(DungeonFloorFile file)
    {
        _map = file.Map;
        _warps = file.Warps ?? [];
        _messages = (file.Notes ?? []).Where(note => note.Message is not null)
            .ToDictionary(note => (note.X, note.Y), note => note.Message!);
        _torches = (file.Notes ?? []).Where(note => !string.IsNullOrEmpty(note.Torches))
            .ToDictionary(note => (note.X, note.Y), note => note.Torches!);
        Number = file.Floor;
        Name = file.Name;
        EntryMessage = file.EntryMessage;
        Start = file.Start;
        Width = file.Width;
        Height = file.Height;
    }

    /// <summary>The floor's number, from 1.</summary>
    public int Number { get; }

    /// <summary>The floor's name.</summary>
    public string Name { get; }

    /// <summary>The first line of the message log when the party arrives.</summary>
    public string EntryMessage { get; }

    /// <summary>Where the party starts.</summary>
    public DungeonStart Start { get; }

    /// <summary>The number of cells across.</summary>
    public int Width { get; }

    /// <summary>The number of cells down.</summary>
    public int Height { get; }

    /// <summary>Tells what a cell is.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The cell, or <see cref="DungeonCell.Rock"/> outside the floor.</returns>
    public DungeonCell CellAt(int x, int y) => InFloor(x, y)
        ? DungeonFloorFile.Cells[_map[2 * y + 1][2 * x + 1]] : DungeonCell.Rock;

    /// <summary>Tells what lies between a cell and its neighbour on one side.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="side">The side of the cell.</param>
    /// <returns>The edge, or <see cref="DungeonEdge.Wall"/> if the cell is outside the floor.</returns>
    public DungeonEdge EdgeToward(int x, int y, Facing side)
    {
        if (!InFloor(x, y))
            return DungeonEdge.Wall;

        char c = side switch
        {
            Facing.North => _map[2 * y][2 * x + 1],
            Facing.South => _map[2 * y + 2][2 * x + 1],
            Facing.West => _map[2 * y + 1][2 * x],
            _ => _map[2 * y + 1][2 * x + 2],
        };
        return DungeonFloorFile.Edges[c];
    }

    /// <summary>Tells what a cell's message says.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The message, which may be empty, or <see langword="null"/> if the cell has none.</returns>
    public string? MessageAt(int x, int y) => _messages.GetValueOrDefault((x, y));

    /// <summary>Tells whether a cell has a torch on the wall of a side.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="side">The side.</param>
    /// <returns><see langword="true"/> if the cell's notes put a torch on that side.</returns>
    public bool HasTorch(int x, int y, Facing side) =>
        _torches.TryGetValue((x, y), out string? sides) && sides.Contains("NESW"[(int)side]);

    /// <summary>How far, in cells, the light of a torch reaches.</summary>
    public const float LightReach = 3f;

    /// <summary>How far from the middle of its cell a torch stands, towards its wall, in cells.</summary>
    private const float TorchOffset = 0.45f;

    /// <summary>How far along a ray of light, in cells, the check for a wall steps.</summary>
    private const float LightStep = 0.05f;

    /// <summary>
    /// Tells how brightly the torches light a point of the floor: each torch adds a light that is full at the torch and
    /// fades to nothing <see cref="LightReach"/> cells away. Walls, doors and rock stop it: a torch lights a point only
    /// if a straight line from the torch to it crosses nothing but open edges.
    /// </summary>
    /// <param name="x">The point's place across, in cells, where the middle of the first cell is 0.5.</param>
    /// <param name="y">The point's place down, in cells.</param>
    /// <returns>The light from 0 (dark) to 1 (as bright as the torch itself).</returns>
    public float LightAt(float x, float y)
    {
        float light = 0;
        foreach (((int cellX, int cellY), string sides) in _torches)
        {
            foreach (char letter in sides)
            {
                (float dx, float dy) = letter switch { 'N' => (0f, -1f), 'E' => (1f, 0f), 'S' => (0f, 1f), _ => (-1f, 0f) };
                float torchX = cellX + 0.5f + dx * TorchOffset, torchY = cellY + 0.5f + dy * TorchOffset;
                float distance = MathF.Sqrt(MathF.Pow(x - torchX, 2) + MathF.Pow(y - torchY, 2));
                if (distance < LightReach && LightReaches(torchX, torchY, x, y))
                    light += MathF.Pow(1 - distance / LightReach, 2);
            }
        }

        return MathF.Min(1, light);
    }

    /// <summary>Tells whether a cell is a Darkness cell, which has no light of its own and shows only what torches light.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns><see langword="true"/> if the cell is <see cref="DungeonCell.DarkFloor"/>.</returns>
    public bool IsDark(int x, int y) => CellAt(x, y) == DungeonCell.DarkFloor;

    // Walks a straight line in small steps and fails on the first edge between cells that is not open.
    private bool LightReaches(float fromX, float fromY, float toX, float toY)
    {
        float length = MathF.Sqrt(MathF.Pow(toX - fromX, 2) + MathF.Pow(toY - fromY, 2));
        int steps = Math.Max(1, (int)MathF.Ceiling(length / LightStep));
        int cellX = (int)MathF.Floor(fromX), cellY = (int)MathF.Floor(fromY);
        for (int step = 1; step <= steps; step++)
        {
            float t = step / (float)steps;
            int nextX = (int)MathF.Floor(fromX + (toX - fromX) * t), nextY = (int)MathF.Floor(fromY + (toY - fromY) * t);
            if (nextX == cellX && nextY == cellY)
                continue;

            Facing sideX = nextX > cellX ? Facing.East : Facing.West, sideY = nextY > cellY ? Facing.South : Facing.North;
            if (nextX != cellX && nextY != cellY)
            {
                // Through a corner: it passes if either way round it is open.
                bool viaX = LightPasses(cellX, cellY, sideX) && LightPasses(nextX, cellY, sideY);
                bool viaY = LightPasses(cellX, cellY, sideY) && LightPasses(cellX, nextY, sideX);
                if (!viaX && !viaY)
                    return false;
            }
            else if (!LightPasses(cellX, cellY, nextX != cellX ? sideX : sideY))
            {
                return false;
            }

            (cellX, cellY) = (nextX, nextY);
        }

        return true;
    }

    // Light crosses only an open edge into a cell that is not rock.
    private bool LightPasses(int x, int y, Facing side)
    {
        (int dx, int dy) = side switch { Facing.North => (0, -1), Facing.East => (1, 0), Facing.South => (0, 1), _ => (-1, 0) };
        return EdgeToward(x, y, side) == DungeonEdge.Open && InFloor(x + dx, y + dy) && CellAt(x + dx, y + dy) != DungeonCell.Rock;
    }

    /// <summary>The cells that have a message, with the message.</summary>
    public IEnumerable<((int X, int Y) Cell, string Text)> Messages => _messages.Select(entry => (entry.Key, entry.Value));

    /// <summary>
    /// Finds the side of a cell with a message that has its sign: the first side, in the order north, east, south, west,
    /// whose edge is a wall (the Dungeon Crawler Map Editor draws the sign on the same one).
    /// </summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The side, or <see langword="null"/> if the cell has no message or no wall, where the message is on a signpost.</returns>
    public Facing? MessageWall(int x, int y)
    {
        if (MessageAt(x, y) is null)
            return null;

        foreach (Facing side in Enum.GetValues<Facing>())
        {
            if (EdgeToward(x, y, side) == DungeonEdge.Wall)
                return side;
        }

        return null;
    }

    /// <summary>Tells whether the party can step from a cell to its neighbour.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="direction">The way the party steps.</param>
    /// <returns>
    /// <see langword="true"/> if the edge is open, a door or a one-way door that opens that way, and the cell beyond is
    /// not rock.
    /// </returns>
    public bool CanStep(int x, int y, Facing direction)
    {
        DungeonEdge edge = EdgeToward(x, y, direction);
        bool passes = edge is DungeonEdge.Open or DungeonEdge.Door
            || edge == direction switch
            {
                Facing.North => DungeonEdge.OneWayNorth,
                Facing.East => DungeonEdge.OneWayEast,
                Facing.South => DungeonEdge.OneWaySouth,
                _ => DungeonEdge.OneWayWest,
            };
        (int nextX, int nextY) = new DungeonPosition(x, y, direction).Relative(1, 0);
        return passes && InFloor(nextX, nextY) && CellAt(nextX, nextY) != DungeonCell.Rock;
    }

    /// <summary>Finds the first cell of a kind, reading from the top left row by row.</summary>
    /// <param name="kind">The kind of cell.</param>
    /// <returns>Where it is, or <see langword="null"/> if the floor has none.</returns>
    public DungeonPoint? Find(DungeonCell kind)
    {
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                if (CellAt(x, y) == kind)
                    return new DungeonPoint(x, y);
            }
        }

        return null;
    }

    /// <summary>
    /// Works out where the party stands on arriving by a stair: on the floor's matching stair (the up stair when it came
    /// down, the down stair when it came up), or at the floor's start if it has none. It faces the start's way if it can
    /// step that way, and otherwise the first way it can step.
    /// </summary>
    /// <param name="stair">The stair the party arrives on: <see cref="DungeonCell.UpStairs"/> or <see cref="DungeonCell.DownStairs"/>.</param>
    /// <returns>The party's position.</returns>
    public DungeonPosition Arrive(DungeonCell stair)
    {
        DungeonPoint at = Find(stair) ?? new DungeonPoint(Start.X, Start.Y);
        Facing facing = CanStep(at.X, at.Y, Start.Facing)
            ? Start.Facing
            : Enum.GetValues<Facing>().Cast<Facing?>().FirstOrDefault(side => CanStep(at.X, at.Y, side!.Value)) ?? Start.Facing;
        return new DungeonPosition(at.X, at.Y, facing);
    }

    /// <summary>Finds where a cell sends the party.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The cell the party arrives in, or <see langword="null"/> if the cell is not a warp.</returns>
    public DungeonPoint? WarpFrom(int x, int y) =>
        _warps.FirstOrDefault(warp => warp.From == new DungeonPoint(x, y))?.To;

    private bool InFloor(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
}

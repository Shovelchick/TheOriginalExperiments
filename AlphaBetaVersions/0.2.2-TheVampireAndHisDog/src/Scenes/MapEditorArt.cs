// 261206_code
// 261206_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheVampireAndHisDog.Data;
using TheVampireAndHisDog.Rules;

namespace TheVampireAndHisDog.Scenes;

/// <summary>What a cell of the Dungeon Crawler Map Editor's grid looks like: a coloured tile with a symbol on it.</summary>
internal enum EditorTile
{
    /// <summary>Nothing: the cell keeps the grid's off-white.</summary>
    Empty,
    /// <summary>A stair up: light green with a dark green up arrow.</summary>
    StairsUp,
    /// <summary>A stair down: light green with a dark green down arrow.</summary>
    StairsDown,
    /// <summary>An elevator: yellow with a mark on the side of its door. Only floors made before light sources have them.</summary>
    Elevator,
    /// <summary>A light source: a torch on the wall of each side that has one (the legend shows one on the north).</summary>
    LightSource,
    /// <summary>A pit: pink, marked <c>^^^</c>.</summary>
    Pit,
    /// <summary>A chute: pink, marked <c>| |</c>.</summary>
    Chute,
    /// <summary>A rotator that turns clockwise: teal with a yellow clockwise arrow.</summary>
    RotatorClockwise,
    /// <summary>A rotator that turns counter-clockwise: teal with a yellow counter-clockwise arrow.</summary>
    RotatorCounterClockwise,
    /// <summary>Darkness: dark purple.</summary>
    Darkness,
    /// <summary>An inaccessible cell: solid black.</summary>
    Inaccessible,
    /// <summary>A key: light blue with a red key.</summary>
    Key,
    /// <summary>A teleporter: bright green with a dark green double arrow.</summary>
    Teleporter,
    /// <summary>A combat: red with a black skull.</summary>
    Combat,
    /// <summary>A magic seal: dark blue with a white spiral.</summary>
    MagicSeal,
    /// <summary>A special event: brown with a white exclamation mark.</summary>
    SpecialEvent,
    /// <summary>A message on a cell with a wall: a wooden sign bolted to the wall.</summary>
    Message,
    /// <summary>A message on a cell with no wall: a signpost.</summary>
    MessagePost,
    /// <summary>A comment: off-white with a black C.</summary>
    Comment,
}

/// <summary>What decides a cell's look: its kind and what is noted on it.</summary>
/// <param name="Kind">The cell's kind.</param>
/// <param name="Rotator"><c>CW</c> or <c>CCW</c> on a turn table.</param>
/// <param name="Teleporter">Whether the cell is a teleporter's start or end.</param>
/// <param name="Combat">Whether the party meets an enemy here.</param>
/// <param name="Seal">Whether the cell has a magic seal.</param>
/// <param name="Event">Whether a special event happens here.</param>
/// <param name="Message">Whether the cell has a message.</param>
/// <param name="Comment">Whether the cell has a comment.</param>
/// <param name="ElevatorDoor">The side of an elevator that has a door, if one does.</param>
/// <param name="MessageWall">The first side (north, east, south, west) with a wall, where a message's sign is bolted; none for a signpost.</param>
/// <param name="Torches">The sides with a torch on the wall, as letters of <c>NESW</c>; empty for none.</param>
internal readonly record struct CellLook(
    DungeonCell Kind, string? Rotator, bool Teleporter, bool Combat, bool Seal, bool Event, bool Message, bool Comment,
    Facing? ElevatorDoor, Facing? MessageWall = null, string Torches = "")
{
    /// <summary>Reads the look of a cell of a floor being edited.</summary>
    /// <param name="editor">The floor.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>
    /// The look. An elevator's door is where the floor has a door beside it: the floor does not record which side an
    /// elevator opens on, so the first side (north, east, south, west) with a door of any kind stands for it.
    /// </returns>
    public static CellLook Of(FloorEditor editor, int x, int y)
    {
        CellMarks? marks = editor.MarksAt(x, y);
        DungeonCell kind = editor.CellAt(x, y);
        Facing? door = null;
        if (kind == DungeonCell.Elevator)
        {
            foreach (Facing side in Enum.GetValues<Facing>())
            {
                if (editor.EdgeAt(x, y, side) is not (DungeonEdge.Open or DungeonEdge.Wall))
                {
                    door = side;
                    break;
                }
            }
        }

        Facing? wall = null;
        if (marks?.Message is not null)
        {
            foreach (Facing side in Enum.GetValues<Facing>())
            {
                if (editor.EdgeAt(x, y, side) == DungeonEdge.Wall)
                {
                    wall = side;
                    break;
                }
            }
        }

        return new CellLook(kind, marks?.Rotator, marks?.Teleporter is not null, marks?.Combat is not null,
            marks?.MagicSeal == true, marks?.SpecialEvent == true, marks?.Message is not null, marks?.Comment is not null, door, wall,
            marks?.Torches ?? "");
    }

    /// <summary>The look of a cell that shows one kind of tile, for the legend.</summary>
    /// <param name="tile">The tile.</param>
    /// <returns>The look.</returns>
    public static CellLook ForTile(EditorTile tile)
    {
        var plain = new CellLook(DungeonCell.Floor, null, false, false, false, false, false, false, null);
        return tile switch
        {
            EditorTile.StairsUp => plain with { Kind = DungeonCell.UpStairs },
            EditorTile.StairsDown => plain with { Kind = DungeonCell.DownStairs },
            EditorTile.Elevator => plain with { Kind = DungeonCell.Elevator, ElevatorDoor = Facing.North },
            EditorTile.Pit => plain with { Kind = DungeonCell.Pit },
            EditorTile.Chute => plain with { Kind = DungeonCell.Shoot },
            EditorTile.RotatorClockwise => plain with { Kind = DungeonCell.TurnTable, Rotator = "CW" },
            EditorTile.RotatorCounterClockwise => plain with { Kind = DungeonCell.TurnTable, Rotator = "CCW" },
            EditorTile.Darkness => plain with { Kind = DungeonCell.DarkFloor },
            EditorTile.Inaccessible => plain with { Kind = DungeonCell.Rock },
            EditorTile.Key => plain with { Kind = DungeonCell.Key },
            EditorTile.Teleporter => plain with { Teleporter = true },
            EditorTile.Combat => plain with { Combat = true },
            EditorTile.MagicSeal => plain with { Seal = true },
            EditorTile.SpecialEvent => plain with { Event = true },
            EditorTile.Message => plain with { Message = true, MessageWall = Facing.North },
            EditorTile.MessagePost => plain with { Message = true },
            EditorTile.Comment => plain with { Comment = true },
            EditorTile.LightSource => plain with { Torches = "N" },
            _ => plain,
        };
    }

    /// <summary>
    /// Chooses what shows on the cell. The cell's kind, when it has one (stairs, elevator, pit, chute, rotator, key,
    /// darkness or inaccessible), is the tile. On a plain floor the first of teleporter, combat, magic seal, special event,
    /// message and comment is the tile. Whatever else is noted shows as a small coloured chip along the cell's top edge,
    /// in that same order.
    /// </summary>
    /// <returns>The tile and the chips.</returns>
    public (EditorTile Tile, EditorTile[] Chips) Layers()
    {
        EditorTile kind = Kind switch
        {
            DungeonCell.UpStairs => EditorTile.StairsUp,
            DungeonCell.DownStairs => EditorTile.StairsDown,
            DungeonCell.Elevator => EditorTile.Elevator,
            DungeonCell.Pit => EditorTile.Pit,
            DungeonCell.Shoot => EditorTile.Chute,
            DungeonCell.TurnTable => Rotator == "CCW" ? EditorTile.RotatorCounterClockwise : EditorTile.RotatorClockwise,
            DungeonCell.Key => EditorTile.Key,
            DungeonCell.DarkFloor => EditorTile.Darkness,
            DungeonCell.Rock => EditorTile.Inaccessible,
            _ => EditorTile.Empty,
        };
        var noted = new List<EditorTile>();
        if (Teleporter)
            noted.Add(EditorTile.Teleporter);
        if (Combat)
            noted.Add(EditorTile.Combat);
        if (Seal)
            noted.Add(EditorTile.MagicSeal);
        if (Event)
            noted.Add(EditorTile.SpecialEvent);
        if (Message)
            noted.Add(MessageWall is null ? EditorTile.MessagePost : EditorTile.Message);
        if (Comment)
            noted.Add(EditorTile.Comment);

        if (kind != EditorTile.Empty)
            return (kind, [.. noted]);

        return noted.Count == 0 ? (EditorTile.Empty, []) : (noted[0], [.. noted.Skip(1)]);
    }
}

/// <summary>
/// Draws the Dungeon Crawler Map Editor's cells and edges from flat shapes: every colour, length and symbol is in
/// <see cref="MapEditorArtSettings"/> (AppData/DungeonCrawler/MapEditor/DungeonCrawlerMapEditor.json), and lengths are for a grid
/// <see cref="MapEditorArtSettings.ReferenceHeight"/> pixels high and grow with a taller one.
/// </summary>
internal sealed class MapEditorArt : IDisposable
{
    private readonly MapEditorArtSettings _art;
    private readonly UiFont _font;
    private readonly Texture2D _pixel;
    private float _scale = 1;

    /// <summary>Makes the pen.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="font">The font for the letters and marks on tiles; it must be set to draw to the window with no transform.</param>
    /// <param name="art">The settings.</param>
    public MapEditorArt(GraphicsDevice device, UiFont font, MapEditorArtSettings art)
    {
        _font = font;
        _art = art;
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData([Color.White]);
    }

    /// <summary>Sets the size lengths are drawn at.</summary>
    /// <param name="gridHeight">The grid's height in the window.</param>
    public void SetGridHeight(int gridHeight) => _scale = gridHeight / (float)_art.ReferenceHeight;

    /// <summary>The thickness of a line, in pixels.</summary>
    public int LineWidth => Math.Max(1, (int)MathF.Round(_art.LineWidth * _scale));

    /// <summary>Draws a filled rectangle.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="area">The rectangle.</param>
    /// <param name="color">The colour.</param>
    public void Rect(SpriteBatch sprites, Rectangle area, Color color)
    {
        if (area.Width > 0 && area.Height > 0)
            sprites.Draw(_pixel, area, color);
    }

    private void Line(SpriteBatch sprites, Vector2 from, Vector2 to, float thickness, Color color)
    {
        Vector2 along = to - from;
        float length = along.Length();
        if (length > 0)
            sprites.Draw(_pixel, from, null, color, MathF.Atan2(along.Y, along.X), new Vector2(0, 0.5f),
                new Vector2(length, thickness), SpriteEffects.None, 0);
    }

    // Fills a triangle with one-pixel rows, so its edges are the same at any angle.
    private void Triangle(SpriteBatch sprites, Vector2 a, Vector2 b, Vector2 c, Color color)
    {
        Vector2[] corners = [a, b, c];
        int top = (int)MathF.Floor(MathF.Min(a.Y, MathF.Min(b.Y, c.Y)));
        int bottom = (int)MathF.Ceiling(MathF.Max(a.Y, MathF.Max(b.Y, c.Y)));
        for (int y = top; y < bottom; y++)
        {
            float sample = y + 0.5f;
            float left = float.MaxValue, right = float.MinValue;
            for (int i = 0; i < 3; i++)
            {
                Vector2 p = corners[i], q = corners[(i + 1) % 3];
                if (p.Y <= sample && q.Y > sample || q.Y <= sample && p.Y > sample)
                {
                    float x = p.X + (sample - p.Y) * (q.X - p.X) / (q.Y - p.Y);
                    left = MathF.Min(left, x);
                    right = MathF.Max(right, x);
                }
            }

            if (left <= right)
            {
                int from = (int)MathF.Round(left);
                Rect(sprites, new Rectangle(from, y, Math.Max(1, (int)MathF.Round(right) - from), 1), color);
            }
        }
    }

    // Fills a disc, or a ring when a hole radius is given, with one-pixel rows.
    private void Disc(SpriteBatch sprites, Vector2 centre, float radius, Color color, float hole = 0)
    {
        for (int y = (int)MathF.Floor(centre.Y - radius); y < (int)MathF.Ceiling(centre.Y + radius); y++)
        {
            float dy = y + 0.5f - centre.Y;
            if (MathF.Abs(dy) > radius)
                continue;

            float outer = MathF.Sqrt(radius * radius - dy * dy);
            int left = (int)MathF.Round(centre.X - outer), right = (int)MathF.Round(centre.X + outer);
            if (MathF.Abs(dy) < hole)
            {
                float inner = MathF.Sqrt(hole * hole - dy * dy);
                int holeLeft = (int)MathF.Round(centre.X - inner), holeRight = (int)MathF.Round(centre.X + inner);
                Rect(sprites, new Rectangle(left, y, holeLeft - left, 1), color);
                Rect(sprites, new Rectangle(holeRight, y, right - holeRight, 1), color);
            }
            else
            {
                Rect(sprites, new Rectangle(left, y, right - left, 1), color);
            }
        }
    }

    private void Arrowhead(SpriteBatch sprites, Vector2 tip, Vector2 direction, Color color)
    {
        float length = _art.ArrowheadLength * _scale, half = _art.ArrowheadHalfWidth * _scale;
        Vector2 back = tip - direction * length;
        var across = new Vector2(-direction.Y, direction.X);
        Triangle(sprites, tip, back + across * half, back - across * half, color);
    }

    /// <summary>
    /// Draws one edge of a cell on its boundary line. A wall is a bright line. A door is the same line with its middle
    /// half in the door's colour, and across that middle a short line with an arrowhead at each end for a two-way door or
    /// one arrowhead, the way the door opens, for a one-way door; a hidden door is in another colour.
    /// </summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="start">The top left end of the edge.</param>
    /// <param name="horizontal">Whether the edge runs across the grid; otherwise it runs down it.</param>
    /// <param name="length">The edge's length in pixels.</param>
    /// <param name="edge">What the edge is.</param>
    /// <param name="hidden">Whether the door is hidden.</param>
    /// <param name="thickness">The line's thickness in pixels; 0 for the usual one.</param>
    public void DrawEdge(SpriteBatch sprites, Point start, bool horizontal, int length, DungeonEdge edge, bool hidden, int thickness = 0)
    {
        if (edge == DungeonEdge.Open)
            return;

        int width = thickness > 0 ? thickness : LineWidth;
        Rectangle Piece(int from, int to) => horizontal
            ? new Rectangle(start.X + from, start.Y, to - from, width)
            : new Rectangle(start.X, start.Y + from, width, to - from);

        if (edge == DungeonEdge.Wall)
        {
            Rect(sprites, Piece(0, length), _art.WallColor);
            return;
        }

        Color door = hidden ? _art.HiddenDoorColor : _art.DoorColor;
        int white = (int)MathF.Round(length * _art.DoorWhiteFraction);
        Rect(sprites, Piece(0, white), _art.WallColor);
        Rect(sprites, Piece(white, length - white), door);
        Rect(sprites, Piece(length - white, length), _art.WallColor);

        Vector2 centre = horizontal ? new Vector2(start.X + length / 2f, start.Y + width / 2f) : new Vector2(start.X + width / 2f, start.Y + length / 2f);
        Vector2 across = horizontal ? Vector2.UnitY : Vector2.UnitX;
        if (edge == DungeonEdge.Door)
        {
            float half = _art.TwoWayLength * _scale / 2;
            Line(sprites, centre - across * half, centre + across * half, width, door);
            Arrowhead(sprites, centre - across * half, -across, door);
            Arrowhead(sprites, centre + across * half, across, door);
            return;
        }

        Vector2 opens = edge switch
        {
            DungeonEdge.OneWayNorth => -Vector2.UnitY,
            DungeonEdge.OneWayEast => Vector2.UnitX,
            DungeonEdge.OneWaySouth => Vector2.UnitY,
            _ => -Vector2.UnitX,
        };
        // A door opens through its edge; if the file says otherwise, the arrow still crosses the line.
        float side = Vector2.Dot(opens, across);
        Vector2 direction = side == 0 ? across : across * MathF.Sign(side);
        float reach = _art.OneWayLength * _scale / 2;
        Line(sprites, centre - direction * reach, centre + direction * reach, width, door);
        Arrowhead(sprites, centre + direction * reach, direction, door);
    }

    /// <summary>Draws one kind of tile as a swatch, for the legend.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="swatch">The swatch's area.</param>
    /// <param name="tile">The tile.</param>
    public void DrawSwatchTile(SpriteBatch sprites, Rectangle swatch, EditorTile tile) => DrawCell(sprites, swatch, CellLook.ForTile(tile));

    /// <summary>Draws one kind of edge as a swatch, a short line across the middle of an area, for the legend.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="swatch">The swatch's area.</param>
    /// <param name="edge">The edge.</param>
    /// <param name="hidden">Whether it is a hidden door.</param>
    public void DrawSwatchEdge(SpriteBatch sprites, Rectangle swatch, DungeonEdge edge, bool hidden) =>
        DrawEdge(sprites, new Point(swatch.X, swatch.Center.Y - LineWidth / 2), true, swatch.Width, edge, hidden);

    /// <summary>Draws a cell's tile and chips inside its area, leaving the grid line on its top and left.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="cell">The cell's area in the window.</param>
    /// <param name="look">What decides the look.</param>
    public void DrawCell(SpriteBatch sprites, Rectangle cell, CellLook look)
    {
        (EditorTile tile, EditorTile[] chips) = look.Layers();
        int line = LineWidth;
        var inner = new Rectangle(cell.X + line, cell.Y + line, cell.Width - line, cell.Height - line);
        if (tile is not (EditorTile.Empty or EditorTile.Message or EditorTile.MessagePost))
            Rect(sprites, inner, BackgroundOf(tile));

        DrawSymbol(sprites, inner, tile, look);
        foreach (Facing side in Enum.GetValues<Facing>())
        {
            if (look.Torches.Contains(FloorOptions.Letter(side)))
                DrawTorch(sprites, inner, side);
        }

        int chip = Math.Max(2, (int)(Math.Min(inner.Width, inner.Height) * _art.ChipFraction));
        for (int i = 0; i < chips.Length; i++)
            Rect(sprites, new Rectangle(inner.X + i * chip, inner.Y, chip, chip), BackgroundOf(chips[i]));
    }

    private Color BackgroundOf(EditorTile tile) => tile switch
    {
        EditorTile.StairsUp or EditorTile.StairsDown => _art.StairsColor,
        EditorTile.Elevator => _art.ElevatorColor,
        EditorTile.Pit or EditorTile.Chute => _art.PitColor,
        EditorTile.RotatorClockwise or EditorTile.RotatorCounterClockwise => _art.RotatorColor,
        EditorTile.Darkness => _art.DarknessColor,
        EditorTile.Inaccessible => _art.InaccessibleColor,
        EditorTile.Key => _art.KeyColor,
        EditorTile.Teleporter => _art.TeleporterColor,
        EditorTile.Combat => _art.CombatColor,
        EditorTile.MagicSeal => _art.SealColor,
        EditorTile.SpecialEvent => _art.EventColor,
        EditorTile.Message or EditorTile.MessagePost or EditorTile.Comment => _art.NoteColor,
        _ => Color.Black,
    };

    private void Text(SpriteBatch sprites, string text, Rectangle area, Color color) =>
        _font.DrawMiddle(sprites, text, area.Center.ToVector2(), Math.Min(area.Width, area.Height) * _art.SymbolTextFraction, color, area.Width);

    private void DrawSymbol(SpriteBatch sprites, Rectangle area, EditorTile tile, CellLook look)
    {
        float size = Math.Min(area.Width, area.Height);
        Vector2 c = area.Center.ToVector2();
        float stroke = MathF.Max(1, size / 9);
        switch (tile)
        {
            case EditorTile.StairsUp:
            case EditorTile.StairsDown:
                float way = tile == EditorTile.StairsUp ? -1 : 1;
                Line(sprites, c - new Vector2(0, way * size * 0.3f), c + new Vector2(0, way * size * 0.05f), stroke, _art.StairsArrowColor);
                Triangle(sprites, c + new Vector2(0, way * size * 0.34f), c + new Vector2(-size * 0.24f, way * -size * 0.04f),
                    c + new Vector2(size * 0.24f, way * -size * 0.04f), _art.StairsArrowColor);
                break;
            case EditorTile.Elevator when look.ElevatorDoor is { } side:
                float bar = MathF.Max(2, size / 5), span = size * 0.5f;
                Rect(sprites, side switch
                {
                    Facing.North => new Rectangle((int)(c.X - span / 2), area.Y, (int)span, (int)bar),
                    Facing.South => new Rectangle((int)(c.X - span / 2), area.Bottom - (int)bar, (int)span, (int)bar),
                    Facing.West => new Rectangle(area.X, (int)(c.Y - span / 2), (int)bar, (int)span),
                    _ => new Rectangle(area.Right - (int)bar, (int)(c.Y - span / 2), (int)bar, (int)span),
                }, _art.ElevatorDoorColor);
                break;
            case EditorTile.Pit:
                Text(sprites, _art.PitSymbol, area, _art.PitSymbolColor);
                break;
            case EditorTile.Chute:
                Text(sprites, _art.ChuteSymbol, area, _art.PitSymbolColor);
                break;
            case EditorTile.RotatorClockwise:
            case EditorTile.RotatorCounterClockwise:
                DrawRotator(sprites, c, size, stroke, tile == EditorTile.RotatorClockwise ? 1 : -1);
                break;
            case EditorTile.Key:
                DrawKey(sprites, c, size, stroke);
                break;
            case EditorTile.Combat:
                DrawSkull(sprites, c, size);
                break;
            case EditorTile.Teleporter:
                Line(sprites, c - new Vector2(size * 0.3f, 0), c + new Vector2(size * 0.3f, 0), stroke, _art.TeleporterLineColor);
                Triangle(sprites, c + new Vector2(size * 0.42f, 0), c + new Vector2(size * 0.22f, -size * 0.17f),
                    c + new Vector2(size * 0.22f, size * 0.17f), _art.TeleporterLineColor);
                Triangle(sprites, c - new Vector2(size * 0.42f, 0), c - new Vector2(size * 0.22f, -size * 0.17f),
                    c - new Vector2(size * 0.22f, size * 0.17f), _art.TeleporterLineColor);
                break;
            case EditorTile.MagicSeal:
                DrawSpiral(sprites, c, size, MathF.Max(1, size / 12));
                break;
            case EditorTile.SpecialEvent:
                Text(sprites, _art.EventSymbol, area, _art.EventSymbolColor);
                break;
            case EditorTile.Message when look.MessageWall is { } wall:
                DrawWallSign(sprites, area, wall);
                break;
            case EditorTile.MessagePost:
                DrawSignpost(sprites, area);
                break;
            case EditorTile.Comment:
                Text(sprites, _art.CommentLetter, area, _art.LetterColor);
                break;
        }
    }

    // A torch on the wall of a side: a stick standing out from the wall, with an iron ring and a flame (an orange teardrop
    // with a yellow heart) at its end.
    private void DrawTorch(SpriteBatch sprites, Rectangle area, Facing side)
    {
        float size = Math.Min(area.Width, area.Height);
        float stick = Math.Max(1, size / 12), reach = size * 0.3f;
        Vector2 c = area.Center.ToVector2();
        // Unit vectors: out from the wall into the cell, and along the wall.
        Vector2 inward = side switch
        {
            Facing.North => new Vector2(0, 1),
            Facing.South => new Vector2(0, -1),
            Facing.West => new Vector2(1, 0),
            _ => new Vector2(-1, 0),
        };
        Vector2 wall = side switch
        {
            Facing.North => new Vector2(c.X, area.Y),
            Facing.South => new Vector2(c.X, area.Bottom),
            Facing.West => new Vector2(area.X, c.Y),
            _ => new Vector2(area.Right, c.Y),
        };
        Vector2 tip = wall + inward * reach;
        Line(sprites, wall, tip, stick, _art.TorchStickColor);
        Vector2 across = new(-inward.Y, inward.X);
        Triangle(sprites, tip + inward * size * 0.26f, tip - across * size * 0.13f, tip + across * size * 0.13f, _art.TorchFlameColor);
        Triangle(sprites, tip + inward * size * 0.14f, tip - across * size * 0.06f, tip + across * size * 0.06f, Color.Lerp(_art.TorchFlameColor, Color.Yellow, 0.7f));
    }

    // A wooden sign bolted to a wall: a board flush against the wall's side of the cell.
    private void DrawWallSign(SpriteBatch sprites, Rectangle area, Facing side)
    {
        float size = Math.Min(area.Width, area.Height);
        int along = Math.Max(6, (int)(size * 0.6f)), depth = Math.Max(5, (int)(size * 0.4f));
        int across = (int)(area.Center.X - along / 2f), down = (int)(area.Center.Y - along / 2f);
        DrawBoard(sprites, side switch
        {
            Facing.North => new Rectangle(across, area.Y, along, depth),
            Facing.South => new Rectangle(across, area.Bottom - depth, along, depth),
            Facing.West => new Rectangle(area.X, down, depth, along),
            _ => new Rectangle(area.Right - depth, down, depth, along),
        });
    }

    // A signpost: a post with a sign on top.
    private void DrawSignpost(SpriteBatch sprites, Rectangle area)
    {
        float size = Math.Min(area.Width, area.Height);
        int post = Math.Max(1, (int)(size / 9));
        int top = area.Y + (int)(size * 0.3f);
        Rect(sprites, new Rectangle((int)(area.Center.X - post / 2f), top, post, area.Bottom - top - 1), _art.PostColor);
        int wide = Math.Max(6, (int)(size * 0.7f)), high = Math.Max(5, (int)(size * 0.38f));
        DrawBoard(sprites, new Rectangle((int)(area.Center.X - wide / 2f), area.Y + (int)(size * 0.06f), wide, high));
    }

    // A wooden board with a dark edge, two lines of writing and a bolt at each end.
    private void DrawBoard(SpriteBatch sprites, Rectangle board)
    {
        Rect(sprites, board, _art.SignBorderColor);
        var face = new Rectangle(board.X + 1, board.Y + 1, Math.Max(1, board.Width - 2), Math.Max(1, board.Height - 2));
        Rect(sprites, face, _art.SignColor);
        if (face.Width >= face.Height)
        {
            Rect(sprites, new Rectangle(face.X + 2, face.Y + (int)(face.Height * 0.25f), Math.Max(1, face.Width - 4), 1), _art.SignWritingColor);
            Rect(sprites, new Rectangle(face.X + 2, face.Y + (int)(face.Height * 0.6f), Math.Max(1, (face.Width - 4) * 2 / 3), 1), _art.SignWritingColor);
            Rect(sprites, new Rectangle(face.X, face.Center.Y, 1, 1), _art.SignBoltColor);
            Rect(sprites, new Rectangle(face.Right - 1, face.Center.Y, 1, 1), _art.SignBoltColor);
        }
        else
        {
            Rect(sprites, new Rectangle(face.X + (int)(face.Width * 0.25f), face.Y + 2, 1, Math.Max(1, face.Height - 4)), _art.SignWritingColor);
            Rect(sprites, new Rectangle(face.X + (int)(face.Width * 0.6f), face.Y + 2, 1, Math.Max(1, (face.Height - 4) * 2 / 3)), _art.SignWritingColor);
            Rect(sprites, new Rectangle(face.Center.X, face.Y, 1, 1), _art.SignBoltColor);
            Rect(sprites, new Rectangle(face.Center.X, face.Bottom - 1, 1, 1), _art.SignBoltColor);
        }
    }

    /// <summary>Draws the line from a teleporter to the other end of its link.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="from">The middle of the selected cell.</param>
    /// <param name="to">The middle of the cell at the other end.</param>
    public void DrawLink(SpriteBatch sprites, Vector2 from, Vector2 to) =>
        Line(sprites, from, to, MathF.Max(1, MathF.Round(_art.LinkWidth * _scale)), _art.TeleporterLineColor);

    // An arc of about three quarters of a circle with an arrowhead where it ends.
    private void DrawRotator(SpriteBatch sprites, Vector2 c, float size, float stroke, int turn)
    {
        float radius = size * 0.27f;
        const int steps = 18;
        float start = MathHelper.ToRadians(-110), sweep = MathHelper.ToRadians(250) * turn;
        Vector2 previous = c + radius * new Vector2(MathF.Cos(start), MathF.Sin(start));
        for (int i = 1; i <= steps; i++)
        {
            float angle = start + sweep * i / steps;
            Vector2 next = c + radius * new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            Line(sprites, previous, next, stroke, _art.RotatorSymbolColor);
            previous = next;
        }

        float end = start + sweep;
        Vector2 tangent = turn * new Vector2(-MathF.Sin(end), MathF.Cos(end));
        var across = new Vector2(-tangent.Y, tangent.X);
        Vector2 tip = previous + tangent * size * 0.2f;
        Vector2 back = previous - tangent * size * 0.03f;
        Triangle(sprites, tip, back + across * size * 0.17f, back - across * size * 0.17f, _art.RotatorSymbolColor);
    }

    // A key lying on its side: a ring at the left, a shaft and two teeth.
    private void DrawKey(SpriteBatch sprites, Vector2 c, float size, float stroke)
    {
        Vector2 ring = c + new Vector2(-size * 0.2f, 0);
        Disc(sprites, ring, size * 0.17f, _art.KeyIconColor, size * 0.17f - stroke);
        float shaftEnd = c.X + size * 0.33f;
        Rect(sprites, new Rectangle((int)(ring.X + size * 0.17f), (int)(c.Y - stroke / 2), (int)(shaftEnd - ring.X - size * 0.17f), (int)MathF.Ceiling(stroke)), _art.KeyIconColor);
        Rect(sprites, new Rectangle((int)(shaftEnd - stroke), (int)c.Y, (int)MathF.Ceiling(stroke), (int)(size * 0.2f)), _art.KeyIconColor);
        Rect(sprites, new Rectangle((int)(shaftEnd - stroke * 3), (int)c.Y, (int)MathF.Ceiling(stroke), (int)(size * 0.14f)), _art.KeyIconColor);
    }

    // A skull: a round head with two eye holes, and a jaw with a gap between its teeth.
    private void DrawSkull(SpriteBatch sprites, Vector2 c, float size)
    {
        Color hole = _art.CombatColor;
        Disc(sprites, c + new Vector2(0, -size * 0.07f), size * 0.27f, _art.SkullColor);
        Rect(sprites, new Rectangle((int)(c.X - size * 0.15f), (int)(c.Y + size * 0.1f), (int)(size * 0.3f), (int)(size * 0.2f)), _art.SkullColor);
        Disc(sprites, c + new Vector2(-size * 0.1f, -size * 0.08f), size * 0.07f, hole);
        Disc(sprites, c + new Vector2(size * 0.1f, -size * 0.08f), size * 0.07f, hole);
        Rect(sprites, new Rectangle((int)(c.X - 0.5f), (int)(c.Y + size * 0.18f), 1, (int)(size * 0.12f)), hole);
    }

    // A spiral that winds outward from the middle, two and a half times round.
    private void DrawSpiral(SpriteBatch sprites, Vector2 c, float size, float stroke)
    {
        const int steps = 40;
        float turns = 2.5f, outer = size * 0.34f;
        Vector2 previous = c;
        for (int i = 1; i <= steps; i++)
        {
            float t = i / (float)steps;
            float angle = MathHelper.TwoPi * turns * t;
            Vector2 next = c + outer * t * new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            Line(sprites, previous, next, stroke, _art.SealSpiralColor);
            previous = next;
        }
    }

    /// <inheritdoc/>
    public void Dispose() => _pixel.Dispose();
}

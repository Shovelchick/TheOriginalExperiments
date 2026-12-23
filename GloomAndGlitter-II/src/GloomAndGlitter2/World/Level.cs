using Microsoft.Xna.Framework;

namespace GloomAndGlitter2.World;

public enum TileType : byte
{
    Empty,
    Solid,
    /// <summary>One-way platform: solid only from above.</summary>
    Platform,
    Spikes,
    /// <summary>Solid until shattered by a Glitter Bomb.</summary>
    Cracked,
    /// <summary>A Mourning Veil: solid unless the player is Strut Dashing.</summary>
    Veil,
    /// <summary>Arena portcullis: solid only while a boss fight is active.</summary>
    Barrier,
    /// <summary>A cracked dance floor: only a Death Drop gets through.</summary>
    Brittle,
}

/// <summary>Tile queries used by physics. Implemented by <see cref="Level"/>.</summary>
public interface ICollisionMap
{
    int Width { get; }
    int Height { get; }
    TileType GetTile(int tx, int ty);
}

/// <summary>A non-tile cell marker parsed from a map (spawns, doors, enemies, props).</summary>
public readonly record struct Marker(char Code, int X, int Y)
{
    /// <summary>World position of the bottom-centre of the cell, where feet stand.</summary>
    public Vector2 Feet => new(X * Level.Tile + Level.Tile / 2f, (Y + 1) * Level.Tile);
}

/// <summary>Link from a door marker in one level to a door marker in another.</summary>
public readonly record struct DoorLink(string Level, char Door);

/// <summary>Static, authored description of a level.</summary>
public sealed record LevelDef(
    string Id,
    string Area,
    string Name,
    string[] Map,
    string? West = null,
    string? East = null,
    IReadOnlyDictionary<char, DoorLink>? Doors = null,
    string[]? Chests = null,
    string? Boss = null,
    int MapX = 0,
    int MapY = 0,
    string? Shop = null);

/// <summary>
/// Runtime tile grid built from a <see cref="LevelDef"/>.
/// Map legend: '#' solid, '=' platform, '^' spikes, 'C' cracked, 'v' veil, 'X' barrier;
/// every other non-'.' character is a <see cref="Marker"/>.
/// </summary>
public sealed class Level : ICollisionMap
{
    public const int Tile = 16;

    private readonly TileType[] _tiles;
    private readonly HashSet<Point> _broken = new();

    public Level(LevelDef def, IEnumerable<Point>? brokenWalls = null)
    {
        Def = def;
        Height = def.Map.Length;
        Width = def.Map.Max(r => r.Length);
        _tiles = new TileType[Width * Height];
        for (int y = 0; y < Height; y++)
        {
            var row = def.Map[y];
            for (int x = 0; x < Width; x++)
            {
                char c = x < row.Length ? row[x] : '#';
                var t = c switch
                {
                    '#' => TileType.Solid,
                    '=' => TileType.Platform,
                    '^' => TileType.Spikes,
                    'C' => TileType.Cracked,
                    'v' => TileType.Veil,
                    'X' => TileType.Barrier,
                    'F' => TileType.Brittle,
                    _ => TileType.Empty,
                };
                _tiles[y * Width + x] = t;
                if (t == TileType.Empty && c != '.' && c != ' ') Markers.Add(new Marker(c, x, y));
            }
        }
        if (brokenWalls != null) foreach (var p in brokenWalls) _broken.Add(p);

        var barrierCols = Enumerable.Range(0, Width).Where(x => Enumerable.Range(0, Height).Any(y => Raw(x, y) == TileType.Barrier)).ToList();
        var bossMarker = Markers.FirstOrDefault(m => m.Code == 'B');
        if (def.Boss != null && barrierCols.Count > 0)
        {
            int min = barrierCols.Min(), max = barrierCols.Max();
            if (barrierCols.Any(c => c != min) && max - min > 2) ArenaCols = (min + 1, max - 1);
            else if (bossMarker.X > min) ArenaCols = (max + 1, Width - 1);
            else ArenaCols = (0, min - 1);
        }
    }

    public LevelDef Def { get; }
    public int Width { get; }
    public int Height { get; }
    public int PixelWidth => Width * Tile;
    public int PixelHeight => Height * Tile;
    public List<Marker> Markers { get; } = new();

    /// <summary>Column range (inclusive) that starts the boss fight when the player enters it.</summary>
    public (int Min, int Max)? ArenaCols { get; }

    public bool BarrierActive { get; set; }

    /// <summary>When true, cracked walls are treated as open (used by reachability tests).</summary>
    public bool TreatCrackedAsOpen { get; set; }

    /// <summary>When true, cracked floors are treated as open (used by reachability tests).</summary>
    public bool TreatBrittleAsOpen { get; set; }

    /// <summary>Breaks the cracked floor touching the tile row under <paramref name="area"/>, with its whole patch.</summary>
    public List<Point> BreakBrittle(Rectangle area)
    {
        var result = new List<Point>();
        var queue = new Queue<Point>();
        for (int y = area.Top / Tile; y <= (area.Bottom + 2) / Tile; y++)
            for (int x = area.Left / Tile; x <= (area.Right - 1) / Tile; x++)
                if (Raw(x, y) == TileType.Brittle && _broken.Add(new Point(x, y))) queue.Enqueue(new Point(x, y));
        while (queue.Count > 0)
        {
            var p = queue.Dequeue();
            result.Add(p);
            foreach (var n in new[] { new Point(p.X + 1, p.Y), new Point(p.X - 1, p.Y), new Point(p.X, p.Y + 1), new Point(p.X, p.Y - 1) })
                if (Raw(n.X, n.Y) == TileType.Brittle && _broken.Add(n)) queue.Enqueue(n);
        }
        return result;
    }

    public IReadOnlyCollection<Point> Broken => _broken;

    public TileType Raw(int x, int y) => x < 0 || y < 0 || x >= Width || y >= Height ? TileType.Empty : _tiles[y * Width + x];

    public TileType GetTile(int tx, int ty)
    {
        if (ty < 0) return TileType.Solid;
        if (ty >= Height) return TileType.Solid;
        if (tx < 0 || tx >= Width) return TileType.Empty;
        var t = _tiles[ty * Width + tx];
        if (t == TileType.Cracked && (TreatCrackedAsOpen || _broken.Contains(new Point(tx, ty)))) return TileType.Empty;
        if (t == TileType.Brittle && (TreatBrittleAsOpen || _broken.Contains(new Point(tx, ty)))) return TileType.Empty;
        if (t == TileType.Barrier && !BarrierActive) return TileType.Empty;
        return t;
    }

    public bool IsSolidAt(Vector2 worldPos)
    {
        var t = GetTile((int)MathF.Floor(worldPos.X / Tile), (int)MathF.Floor(worldPos.Y / Tile));
        return t is TileType.Solid or TileType.Cracked or TileType.Barrier or TileType.Brittle;
    }

    /// <summary>Breaks every cracked tile within <paramref name="radius"/> pixels. Returns the tiles broken.</summary>
    public List<Point> BreakCracked(Vector2 center, float radius)
    {
        var result = new List<Point>();
        int r = (int)MathF.Ceiling(radius / Tile) + 1;
        int cx = (int)(center.X / Tile), cy = (int)(center.Y / Tile);
        for (int y = cy - r; y <= cy + r; y++)
            for (int x = cx - r; x <= cx + r; x++)
            {
                if (Raw(x, y) != TileType.Cracked || _broken.Contains(new Point(x, y))) continue;
                var tileCenter = new Vector2(x * Tile + 8, y * Tile + 8);
                if (Vector2.Distance(tileCenter, center) > radius + 8) continue;
                _broken.Add(new Point(x, y));
                result.Add(new Point(x, y));
            }
        // Shatter whole connected cracked walls for a satisfying, unambiguous result.
        var queue = new Queue<Point>(result);
        while (queue.Count > 0)
        {
            var p = queue.Dequeue();
            foreach (var n in new[] { new Point(p.X + 1, p.Y), new Point(p.X - 1, p.Y), new Point(p.X, p.Y + 1), new Point(p.X, p.Y - 1) })
                if (Raw(n.X, n.Y) == TileType.Cracked && _broken.Add(n)) { result.Add(n); queue.Enqueue(n); }
        }
        return result;
    }

    public Marker? FindMarker(char code) =>
        Markers.Where(m => m.Code == code).Select(m => (Marker?)m).FirstOrDefault();

    /// <summary>Markers in reading order, used to index chests.</summary>
    public IEnumerable<Marker> MarkersOf(char code) => Markers.Where(m => m.Code == code).OrderBy(m => m.Y).ThenBy(m => m.X);
}

using Microsoft.Xna.Framework;

namespace BrinewickLamp2.Engine;

/// <summary>Walkable-area grid with A* pathfinding (4px cells over a 320x144 view).</summary>
public sealed class WalkMap
{
    public const int Cell = 4, GW = 80, GH = 36;
    private readonly bool[,] _ok = new bool[GW, GH];

    /// <summary>Marks a rectangle (pixels) walkable.</summary>
    public WalkMap Add(int x, int y, int w, int h) => Fill(x, y, w, h, true);

    /// <summary>Marks a rectangle (pixels) blocked.</summary>
    public WalkMap Block(int x, int y, int w, int h) => Fill(x, y, w, h, false);

    private WalkMap Fill(int x, int y, int w, int h, bool v)
    {
        for (int cy = 0; cy < GH; cy++)
            for (int cx = 0; cx < GW; cx++)
            {
                int px = cx * Cell + Cell / 2, py = cy * Cell + Cell / 2;
                if (px >= x && px < x + w && py >= y && py < y + h) _ok[cx, cy] = v;
            }
        return this;
    }

    /// <summary>Is the pixel inside the walkable area?</summary>
    public bool IsWalkable(float x, float y)
    {
        int cx = (int)(x / Cell), cy = (int)(y / Cell);
        return cx >= 0 && cy >= 0 && cx < GW && cy < GH && _ok[cx, cy];
    }

    private (int, int)? NearestCell(float x, float y)
    {
        int sx = Math.Clamp((int)(x / Cell), 0, GW - 1), sy = Math.Clamp((int)(y / Cell), 0, GH - 1);
        (int, int)? best = null;
        float bestD = float.MaxValue;
        for (int cy = 0; cy < GH; cy++)
            for (int cx = 0; cx < GW; cx++)
            {
                if (!_ok[cx, cy]) continue;
                float d = (cx - sx) * (cx - sx) + (cy - sy) * (cy - sy);
                if (d < bestD) { bestD = d; best = (cx, cy); }
            }
        return best;
    }

    private bool Los(Vector2 a, Vector2 b)
    {
        float d = Vector2.Distance(a, b);
        int steps = (int)(d / 2) + 1;
        for (int i = 1; i <= steps; i++)
        {
            var p = Vector2.Lerp(a, b, i / (float)steps);
            if (!IsWalkable(p.X, p.Y)) return false;
        }
        return true;
    }

    /// <summary>Finds a smoothed path; empty when no walkable area exists.</summary>
    public List<Vector2> FindPath(Vector2 from, Vector2 to)
    {
        var s = NearestCell(from.X, from.Y);
        var g = NearestCell(to.X, to.Y);
        if (s is null || g is null) return [];
        var (sx, sy) = s.Value;
        var (gx, gy) = g.Value;

        var cost = new float[GW, GH];
        var prev = new (int, int)[GW, GH];
        var closed = new bool[GW, GH];
        for (int x = 0; x < GW; x++) for (int y = 0; y < GH; y++) cost[x, y] = float.MaxValue;
        cost[sx, sy] = 0;
        var open = new PriorityQueue<(int, int), float>();
        open.Enqueue((sx, sy), 0);
        while (open.TryDequeue(out var cur, out _))
        {
            var (cx, cy) = cur;
            if (closed[cx, cy]) continue;
            closed[cx, cy] = true;
            if (cx == gx && cy == gy) break;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int nx = cx + dx, ny = cy + dy;
                    if (nx < 0 || ny < 0 || nx >= GW || ny >= GH || !_ok[nx, ny] || closed[nx, ny]) continue;
                    if (dx != 0 && dy != 0 && (!_ok[cx + dx, cy] || !_ok[cx, cy + dy])) continue;
                    float c = cost[cx, cy] + (dx != 0 && dy != 0 ? 1.414f : 1f);
                    if (c >= cost[nx, ny]) continue;
                    cost[nx, ny] = c;
                    prev[nx, ny] = (cx, cy);
                    float h = MathF.Abs(nx - gx) + MathF.Abs(ny - gy);
                    open.Enqueue((nx, ny), c + h);
                }
        }
        if (cost[gx, gy] == float.MaxValue) return [];

        var cells = new List<Vector2>();
        for (var c = (gx, gy); c != (sx, sy); c = prev[c.Item1, c.Item2])
            cells.Add(new Vector2(c.Item1 * Cell + Cell / 2, c.Item2 * Cell + Cell / 2));
        cells.Reverse();
        var end = IsWalkable(to.X, to.Y) ? to : (cells.Count > 0 ? cells[^1] : from);
        if (cells.Count > 0) cells[^1] = end; else cells.Add(end);

        var result = new List<Vector2>();
        var anchor = from;
        int i = 0;
        while (i < cells.Count)
        {
            int far = i;
            for (int j = cells.Count - 1; j >= i; j--)
                if (Los(anchor, cells[j])) { far = j; break; }
            result.Add(cells[far]);
            anchor = cells[far];
            i = far + 1;
        }
        return result;
    }
}

/// <summary>Base class for the game's rooms.</summary>
public abstract class Room(World world, string id, string name)
{
    private Canvas? _bg;

    protected World W { get; } = world;

    /// <summary>The player character.</summary>
    protected Actor Wren => W.Wren;

    /// <summary>A script that shows each string as a narration box.</summary>
    protected IEnumerable<IWait> Narr(params string[] lines)
    {
        foreach (var s in lines) yield return W.Narrate(s);
    }

    /// <summary>A handler that narrates fixed text.</summary>
    protected Func<IEnumerable<IWait>> Text(params string[] lines) => () => Narr(lines);

    /// <summary>A handler where Wren says fixed lines out loud.</summary>
    protected Func<IEnumerable<IWait>> Quip(params string[] lines) => () => Quips(lines);

    private IEnumerable<IWait> Quips(string[] lines)
    {
        foreach (var s in lines) yield return W.Say(W.Wren, s);
    }
    public string Id { get; } = id;
    public string Name { get; } = name;
    public WalkMap Walk { get; } = new();
    public List<Hotspot> Hotspots { get; } = [];
    public List<Actor> Actors { get; } = [];

    /// <summary>Y at which sprites are smallest / largest and the matching scales.</summary>
    public float YFar { get; protected set; } = 90;
    public float YNear { get; protected set; } = 140;
    public float ScaleFar { get; protected set; } = 0.7f;
    public float ScaleNear { get; protected set; } = 1.0f;

    /// <summary>Fog density 0..1 drawn over the scene.</summary>
    public float Fog { get; protected set; }

    /// <summary>True for open-air rooms, which pick up the time-of-day tint, rain and lightning.</summary>
    public bool Outdoor { get; protected set; }

    /// <summary>True for rooms where Wren is not drawn (the sea chart).</summary>
    public bool HideWren { get; protected set; }

    /// <summary>True while the room is pitch dark (only a small circle around Wren is visible).</summary>
    public virtual bool IsDark => false;

    /// <summary>Puts actors and props into the state the story flags call for. Runs on every entry and after loading a save.</summary>
    public virtual void Sync() { }

    /// <summary>Forces the background to be repainted next time (used when the time of day changes).</summary>
    public void Invalidate()
    {
        _bg = null;
        BackgroundVersion++;
    }

    internal int BackgroundVersion { get; private set; }

    /// <summary>Draws the static background (320x144).</summary>
    protected abstract void Paint(Canvas c);

    internal Canvas PaintFancy(FancyArt art)
    {
        var background = new Canvas(World.W, World.PlayH, FancyArt.Scale) { Materials = art };
        Paint(background);
        background.Materials = null;
        return background;
    }

    /// <summary>Draws animated things between the background and the actors.</summary>
    public virtual void Animate(Canvas c, float t) { }

    /// <summary>Draws things in front of the actors.</summary>
    public virtual void AnimateFront(Canvas c, float t) { }

    /// <summary>Script run each time the room is entered.</summary>
    public virtual IEnumerable<IWait> Enter(bool first) { yield break; }

    /// <summary>The painted background, created on first use.</summary>
    public Canvas Background
    {
        get
        {
            if (_bg is null)
            {
                _bg = new Canvas(World.W, World.PlayH);
                Paint(_bg);
            }
            return _bg;
        }
    }

    /// <summary>Perspective scale for a given foot position.</summary>
    public float ScaleAt(float y) => MathHelper.Lerp(ScaleFar, ScaleNear, Math.Clamp((y - YFar) / (YNear - YFar), 0, 1));

    /// <summary>One entry of a conversation menu.</summary>
    protected sealed record Topic(string Label, Func<IEnumerable<IWait>> Run, Func<bool>? When = null, bool Once = false);

    /// <summary>Convenience constructor for a topic.</summary>
    protected static Topic T(string label, Func<IEnumerable<IWait>> run, Func<bool>? when = null, bool once = false) => new(label, run, when, once);

    /// <summary>
    /// Runs a conversation menu: shows the topics that are currently available plus a closing line,
    /// plays the chosen topic and repeats until the player leaves.
    /// </summary>
    protected IEnumerable<IWait> Dialogue(string leaveLabel, Func<IEnumerable<IWait>> leave, params Topic[] topics)
    {
        while (true)
        {
            var shown = topics.Where(t => (t.When?.Invoke() ?? true) && !(t.Once && W.Flag("said:" + t.Label))).Take(4).ToList();
            var labels = shown.Select(t => t.Label).Append(leaveLabel).ToArray();
            var ch = W.Choose(labels);
            yield return ch;
            if (ch.Index >= shown.Count) { yield return W.Do(leave()); yield break; }
            var topic = shown[ch.Index];
            if (topic.Once) W.Set("said:" + topic.Label);
            yield return W.Do(topic.Run());
        }
    }

    /// <summary>Adds a hotspot and returns it for configuration.</summary>
    protected Hotspot Spot(string id, string name, int x, int y, int w, int h, int wx, int wy)
    {
        var s = new Hotspot(id, name, new Rectangle(x, y, w, h), new Point(wx, wy));
        Hotspots.Add(s);
        return s;
    }

    /// <summary>Adds an exit hotspot that moves Wren to another room.</summary>
    protected Hotspot ExitSpot(string id, string name, int x, int y, int w, int h, int wx, int wy, string room, int tx, int ty)
    {
        var s = Spot(id, name, x, y, w, h, wx, wy);
        s.IsExit = true;
        s.DefaultVerb = Verb.Use;
        s.On(Verb.Use, () => W.GoTo(room, tx, ty));
        s.On(Verb.Open, () => W.GoTo(room, tx, ty));
        return s;
    }
}



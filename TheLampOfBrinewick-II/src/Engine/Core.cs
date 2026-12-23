using Microsoft.Xna.Framework;

namespace BrinewickLamp2.Engine;

/// <summary>The six verbs of the interface.</summary>
public enum Verb { Look, Take, Use, Open, Talk, Give }

/// <summary>Something a running script can wait on (time, text, walking, a choice...).</summary>
public interface IWait
{
    /// <summary>True once the script may continue.</summary>
    bool Done { get; }

    /// <summary>Advances the wait.</summary>
    void Update(World w, float dt);
}

/// <summary>Yielded by a script to run another script inline.</summary>
public sealed class SubWait(IEnumerable<IWait> seq) : IWait
{
    /// <summary>The nested script.</summary>
    public IEnumerable<IWait> Seq { get; } = seq;
    public bool Done => true;
    public void Update(World w, float dt) { }
}

/// <summary>Waits for a number of seconds.</summary>
public sealed class PauseWait(float seconds) : IWait
{
    private float _left = seconds;
    public bool Done => _left <= 0;
    public void Update(World w, float dt) => _left -= dt;
}

/// <summary>Waits until an actor has finished walking.</summary>
public sealed class WalkWait(Actor a) : IWait
{
    public bool Done => !a.Walking;
    public void Update(World w, float dt) { }
}

/// <summary>Waits until the screen fade reaches a target brightness.</summary>
public sealed class FadeWait(float target) : IWait
{
    public bool Done { get; private set; }
    public void Update(World w, float dt)
    {
        float step = dt * 3.2f;
        w.Brightness = w.Brightness < target ? Math.Min(target, w.Brightness + step) : Math.Max(target, w.Brightness - step);
        Done = Math.Abs(w.Brightness - target) < 0.001f;
    }
}

/// <summary>How a text box is presented.</summary>
public enum BoxKind { Speech, Narration, Voice }

/// <summary>A line (or lines) of on-screen text.</summary>
public sealed class TextBox
{
    public required List<string> Lines { get; init; }
    public Actor? Who { get; init; }
    public Color Color { get; init; } = Color.White;
    public BoxKind Kind { get; init; }
    public float Duration { get; init; }
    public float Elapsed { get; set; }
}

/// <summary>Shows text until its timer runs out or the player clicks.</summary>
public sealed class TextWait : IWait
{
    private readonly TextBox _box;

    public TextWait(World w, TextBox box)
    {
        _box = box;
        w.Box = box;
        if (box.Who is { } a && box.Kind == BoxKind.Speech) a.Talking = true;
    }

    public bool Done { get; private set; }

    public void Update(World w, float dt)
    {
        _box.Elapsed += dt;
        bool skippable = _box.Elapsed > 0.15f || w.AutoSkip;
        if ((skippable && w.ConsumeSkip()) || _box.Elapsed >= _box.Duration || w.AutoSkip)
        {
            Done = true;
            if (_box.Who is { } a) a.Talking = false;
            if (w.Box == _box) w.Box = null;
        }
    }
}

/// <summary>A dialogue menu; <see cref="Index"/> is set when the player picks.</summary>
public sealed class ChoiceWait : IWait
{
    /// <summary>The option labels.</summary>
    public required string[] Options { get; init; }

    /// <summary>Chosen option, or -1 while pending.</summary>
    public int Index { get; set; } = -1;

    public bool Done => Index >= 0;

    public void Update(World w, float dt)
    {
        if (Done && w.Choice == this) w.Choice = null;
    }
}

/// <summary>An inventory item definition.</summary>
public sealed class ItemDef(string id, string name, string look, Action<Canvas> draw)
{
    private Canvas? _icon;
    public string Id { get; } = id;
    public string Name { get; } = name;

    /// <summary>Text shown when the item is looked at.</summary>
    public string Look { get; } = look;

    /// <summary>16x16 icon, drawn on first use.</summary>
    public Canvas Icon
    {
        get
        {
            if (_icon is null) { _icon = new Canvas(16, 16); draw(_icon); }
            return _icon;
        }
    }
}

/// <summary>A clickable region of a room.</summary>
public sealed class Hotspot(string id, string name, Rectangle bounds, Point walkTo)
{
    public string Id { get; } = id;
    public string Name { get; set; } = name;
    public Rectangle Bounds { get; } = bounds;

    /// <summary>Where Wren stands to interact.</summary>
    public Point WalkTo { get; } = walkTo;
    public Verb DefaultVerb { get; set; } = Verb.Look;
    public bool IsExit { get; set; }
    public Func<bool>? VisibleWhen { get; set; }
    public Func<string>? NameFn { get; set; }
    public Dictionary<Verb, Func<IEnumerable<IWait>>> Handlers { get; } = [];
    public Dictionary<string, Func<IEnumerable<IWait>>> UseWith { get; } = [];
    public Dictionary<string, Func<IEnumerable<IWait>>> GiveTo { get; } = [];

    /// <summary>Current display name.</summary>
    public string DisplayName => NameFn?.Invoke() ?? Name;

    /// <summary>Whether the hotspot is currently present.</summary>
    public bool Visible => VisibleWhen?.Invoke() ?? true;

    /// <summary>Registers a verb handler.</summary>
    public Hotspot On(Verb v, Func<IEnumerable<IWait>> fn) { Handlers[v] = fn; return this; }

    /// <summary>Registers a handler for using an inventory item on this hotspot.</summary>
    public Hotspot Using(string item, Func<IEnumerable<IWait>> fn) { UseWith[item] = fn; return this; }

    /// <summary>Registers a handler for giving an inventory item to this hotspot.</summary>
    public Hotspot Giving(string item, Func<IEnumerable<IWait>> fn) { GiveTo[item] = fn; return this; }

    /// <summary>Sets the verb used by a plain left click.</summary>
    public Hotspot Primary(Verb v) { DefaultVerb = v; return this; }

    /// <summary>Hides the hotspot until/unless the predicate holds.</summary>
    public Hotspot When(Func<bool> f) { VisibleWhen = f; return this; }
}

/// <summary>A character or animal that can stand and walk in a room.</summary>
public sealed class Actor(string id, string name, Canvas[] frames, Color voice)
{
    private List<Vector2> _path = [];
    private int _next;
    private float _anim;

    public string Id { get; } = id;
    public string Name { get; } = name;
    public Canvas[] Frames { get; } = frames;
    public Color Voice { get; } = voice;
    public float X { get; set; }
    public float Y { get; set; }
    public bool FaceLeft { get; set; }
    public bool Visible { get; set; } = true;
    public bool Talking { get; set; }
    public float Speed { get; set; } = 46f;
    public float SpriteScale { get; set; } = 1f;
    public bool Walking => _next < _path.Count;

    /// <summary>Index of the current sprite frame.</summary>
    public int FrameIndex
    {
        get
        {
            if (Walking) return 1 + ((int)(_anim * 6) & 1);
            if (Talking && Frames.Length > 3) return 3 + ((int)(_anim * 5) & 1);
            return 0;
        }
    }

    /// <summary>Current sprite frame.</summary>
    public Canvas Frame => Frames[FrameIndex];

    /// <summary>Starts walking along a path.</summary>
    public void SetPath(List<Vector2> path) { _path = path; _next = 0; }

    /// <summary>Stops walking.</summary>
    public void Stop() { _path = []; _next = 0; }

    /// <summary>Teleports the actor.</summary>
    public void PlaceAt(float x, float y) { X = x; Y = y; Stop(); }

    /// <summary>Advances animation and movement.</summary>
    public void Step(float dt, Room room)
    {
        _anim += dt;
        if (!Walking) return;
        float scale = room.ScaleAt(Y);
        float remaining = Speed * scale * dt;
        while (remaining > 0 && Walking)
        {
            var t = _path[_next];
            float dx = t.X - X, dy = t.Y - Y;
            float d = MathF.Sqrt(dx * dx + dy * dy);
            if (MathF.Abs(dx) > 0.05f) FaceLeft = dx < 0;
            if (d <= remaining) { X = t.X; Y = t.Y; remaining -= d; _next++; }
            else { X += dx / d * remaining; Y += dy / d * remaining; remaining = 0; }
        }
    }
}

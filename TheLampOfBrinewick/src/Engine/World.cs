using Microsoft.Xna.Framework;
using BrinewickLamp.Fancy;
using BrinewickLamp.Story;

namespace BrinewickLamp.Engine;

/// <summary>High-level game phase.</summary>
public enum Mode { Title, Playing, Ended }

/// <summary>
/// All game state and logic: rooms, inventory, flags, the script runner and the point-and-click
/// interaction rules. It has no dependency on a graphics device, so it can run headless.
/// </summary>
public sealed class World
{
    /// <summary>Virtual screen size and the height of the room view.</summary>
    public const int W = 320, H = 200, PlayH = 144, MaxScore = 100;

    private readonly Stack<IEnumerator<IWait>> _stack = new();
    private IWait? _wait;
    private bool _skip;
    private readonly HashSet<string> _flags = [];
    private readonly HashSet<string> _awarded = [];
    private readonly HashSet<string> _visited = [];
    private readonly List<(string A, string B, Func<IEnumerable<IWait>> Fn)> _combos = [];
    private int _defaultCounter;

    public Mode Mode { get; private set; } = Mode.Title;
    public Dictionary<string, Room> Rooms { get; } = [];
    public Room Room { get; private set; } = null!;
    public Actor Wren { get; }
    public List<string> Inventory { get; } = [];
    public int Score { get; private set; }
    public float Time { get; private set; }
    public float Brightness { get; set; }
    public TextBox? Box { get; set; }
    public ChoiceWait? Choice { get; set; }
    public Verb? SelVerb { get; private set; }
    public string? SelItem { get; private set; }
    public int MouseX { get; private set; }
    public int MouseY { get; private set; }
    public bool Quit { get; set; }
    public bool ConfirmQuit { get; set; }
    public bool AutoSkip { get; set; }

    /// <summary>True while the textured Fancy graphics are shown instead of the procedural pixel art.</summary>
    public bool Fancy { get; private set; }

    /// <summary>A short status message drawn in the corner, and the seconds it has left.</summary>
    public string? Toast { get; private set; }
    public float ToastTime { get; private set; }

    /// <summary>Switches between pixel art and Fancy graphics (F10). Does nothing but explain itself when the images are missing.</summary>
    public void ToggleFancy()
    {
        if (!Fancy && !FancyAssets.Available)
        {
            ShowToast("Fancy images not found (fancy folder)");
            return;
        }
        Fancy = !Fancy;
        ShowToast(Fancy ? "Fancy mode: ON  (F10 to switch)" : "Fancy mode: OFF  (F10 to switch)");
    }

    private void ShowToast(string text) { Toast = text; ToastTime = 2.2f; }

    /// <summary>Lets tests/automation answer dialogue choices.</summary>
    public Func<string[], int>? ChoiceProvider { get; set; }

    /// <summary>Raised with a sound name ("pickup", "score", "horn"...).</summary>
    public event Action<string>? SoundRequested;

    /// <summary>True while a script is running and the player cannot act.</summary>
    public bool Busy => _stack.Count > 0;

    public World()
    {
        Wren = new Actor("wren", "Wren", Sprites.Person(Sprites.WrenLook), P.Lamp);
        Items.Register();
        StoryBuilder.Build(this);
    }

    // ---- flags, score, inventory -------------------------------------------------

    /// <summary>Reads a story flag.</summary>
    public bool Flag(string f) => _flags.Contains(f);

    /// <summary>Sets a story flag.</summary>
    public void Set(string f) => _flags.Add(f);

    /// <summary>Awards points once per key.</summary>
    public void Award(int pts, string key)
    {
        if (!_awarded.Add(key)) return;
        Score += pts;
        Play("score");
    }

    public bool Has(string id) => Inventory.Contains(id);

    /// <summary>Adds an item to the inventory.</summary>
    public void AddItem(string id)
    {
        if (!Inventory.Contains(id)) Inventory.Add(id);
        Play("pickup");
    }

    /// <summary>Removes an item from the inventory (and any selection of it).</summary>
    public void RemoveItem(string id)
    {
        Inventory.Remove(id);
        if (SelItem == id) SelItem = null;
    }

    /// <summary>Plays a named sound effect.</summary>
    public void Play(string sound) => SoundRequested?.Invoke(sound);

    /// <summary>Registers a combination of two inventory items.</summary>
    public void Combo(string a, string b, Func<IEnumerable<IWait>> fn) => _combos.Add((a, b, fn));

    // ---- script helpers ----------------------------------------------------------

    public IWait Say(Actor a, string text) => new TextWait(this, new TextBox
    {
        Lines = PixelFont.Wrap(text, 150), Who = a, Color = a.Voice, Kind = BoxKind.Speech, Duration = 0.9f + text.Length * 0.05f,
    });

    public IWait Narrate(string text) => new TextWait(this, new TextBox
    {
        Lines = PixelFont.Wrap(text, 224), Color = P.Ink, Kind = BoxKind.Narration, Duration = 1.4f + text.Length * 0.045f,
    });

    /// <summary>Speech from somebody who is not on screen.</summary>
    public IWait Voice(Color c, string text) => new TextWait(this, new TextBox
    {
        Lines = PixelFont.Wrap(text, 220), Color = c, Kind = BoxKind.Voice, Duration = 0.9f + text.Length * 0.05f,
    });

    public IWait Pause(float s) => new PauseWait(s);
    public IWait WalkTo(Actor a, float x, float y)
    {
        a.SetPath(Room.Walk.FindPath(new Vector2(a.X, a.Y), new Vector2(x, y)));
        return new WalkWait(a);
    }

    public IWait Fade(float target) => new FadeWait(target);
    public SubWait Do(IEnumerable<IWait> seq) => new(seq);

    /// <summary>Shows a dialogue menu.</summary>
    public ChoiceWait Choose(params string[] options)
    {
        var c = new ChoiceWait { Options = options };
        Choice = c;
        return c;
    }

    /// <summary>Consumes a pending "skip" click.</summary>
    public bool ConsumeSkip()
    {
        bool s = _skip;
        _skip = false;
        return s;
    }

    /// <summary>Starts a script from nothing (ignored while another runs).</summary>
    public void Run(IEnumerable<IWait> script)
    {
        if (Busy) return;
        _stack.Push(script.GetEnumerator());
    }

    /// <summary>Moves to another room with a fade.</summary>
    public IEnumerable<IWait> GoTo(string id, float x, float y)
    {
        yield return Fade(0);
        Room = Rooms[id];
        _ = Room.Background;
        Wren.PlaceAt(x, y);
        Box = null;
        bool first = _visited.Add(id);
        yield return Fade(1);
        yield return Do(Room.Enter(first));
    }

    /// <summary>The "you died" sequence; the player is returned to the cove.</summary>
    public IEnumerable<IWait> Die(string how)
    {
        Play("splash");
        yield return Narrate(how);
        yield return Narrate("You have drowned. (Brinewick's tide is not known for its sympathy.)");
        var c = Choose("Try again", "Give up and go home");
        yield return c;
        if (c.Index == 1) { Quit = true; yield break; }
        yield return Do(GoTo("cove", 290, 124));
        yield return Say(Wren, "Right. Not doing that again.");
    }

    // ---- main loop ---------------------------------------------------------------

    /// <summary>Begins the game proper.</summary>
    public void Start()
    {
        Mode = Mode.Playing;
        Brightness = 0;
        Run(StartScript());
    }

    private IEnumerable<IWait> StartScript()
    {
        Wren.Visible = true;
        Room = Rooms["harbor"];
        Wren.PlaceAt(92, 108);
        yield return Do(GoTo("harbor", 92, 108));
    }

    /// <summary>Ends the game with the closing card.</summary>
    public void Finish() => Mode = Mode.Ended;

    /// <summary>Advances the simulation.</summary>
    public void Tick(float dt)
    {
        if (ToastTime > 0) ToastTime -= dt;
        if (ConfirmQuit) return;
        Time += dt;
        if (Mode == Mode.Playing && Room is not null)
        {
            Wren.Step(dt, Room);
            foreach (var a in Room.Actors) a.Step(dt, Room);
            if (Choice is { } ch && ChoiceProvider is { } p) ch.Index = Math.Clamp(p(ch.Options), 0, ch.Options.Length - 1);
        }
        RunScripts(dt);
        _skip = false;
    }

    private void RunScripts(float dt)
    {
        int guard = 0;
        while (_stack.Count > 0 && guard++ < 1000)
        {
            if (_wait is not null)
            {
                _wait.Update(this, dt);
                if (!_wait.Done) return;
                _wait = null;
            }
            var top = _stack.Peek();
            if (!top.MoveNext()) { _stack.Pop(); continue; }
            var y = top.Current;
            if (y is SubWait sw) { _stack.Push(sw.Seq.GetEnumerator()); continue; }
            _wait = y;
            if (_wait.Done) _wait = null;
        }
    }

    // ---- input -------------------------------------------------------------------

    /// <summary>Asks the running text to advance.</summary>
    public void Skip() => _skip = true;

    /// <summary>Pointer moved.</summary>
    public void MouseMove(int x, int y) { MouseX = x; MouseY = y; }

    /// <summary>Selects a verb (toggles off when chosen again).</summary>
    public void SelectVerb(Verb v)
    {
        if (Busy || Mode != Mode.Playing) return;
        SelVerb = SelVerb == v ? null : v;
        if (SelVerb is not (Verb.Use or Verb.Give or null)) SelItem = null;
    }

    /// <summary>Clears the verb/item selection.</summary>
    public void CancelSelection() { SelVerb = null; SelItem = null; }

    /// <summary>The hotspot under a point, topmost first.</summary>
    public Hotspot? HotspotAt(int x, int y)
    {
        if (Room is null || y >= PlayH) return null;
        for (int i = Room.Hotspots.Count - 1; i >= 0; i--)
        {
            var h = Room.Hotspots[i];
            if (h.Visible && h.Bounds.Contains(x, y)) return h;
        }
        return null;
    }

    /// <summary>Which inventory slot is under a point, or -1.</summary>
    public static int SlotAt(int x, int y)
    {
        int col = (x - 154) / 20, row = (y - 158) / 20;
        if (x < 154 || y < 158 || col >= 8 || row >= 2) return -1;
        return row * 8 + col;
    }

    /// <summary>Which verb button is under a point, or null.</summary>
    public static Verb? VerbAt(int x, int y)
    {
        for (int i = 0; i < 6; i++)
        {
            int bx = 6 + i % 3 * 48, by = 159 + i / 3 * 17;
            if (x >= bx && x < bx + 44 && y >= by && y < by + 15) return (Verb)i;
        }
        return null;
    }

    /// <summary>Which dialogue row is under a point, or -1.</summary>
    public int ChoiceRowAt(int x, int y)
    {
        if (Choice is null || y < 147) return -1;
        int row = (y - 147) / 10;
        return row < Choice.Options.Length ? row : -1;
    }

    /// <summary>A mouse click in virtual-screen coordinates.</summary>
    public void Click(int x, int y, bool right)
    {
        MouseMove(x, y);
        if (Mode == Mode.Title) { Start(); return; }
        if (Mode == Mode.Ended) { Quit = true; return; }
        if (ConfirmQuit) return;
        if (Choice is { } ch)
        {
            int row = ChoiceRowAt(x, y);
            if (row >= 0) ch.Index = row;
            return;
        }
        if (Busy) { Skip(); return; }

        if (y >= PlayH) { UiClick(x, y, right); return; }

        var h = HotspotAt(x, y);
        if (h is null)
        {
            if (right) { CancelSelection(); return; }
            CancelSelection();
            Run(WalkOnly(x, y));
            return;
        }
        Verb v;
        string? item = null;
        if (right) v = Verb.Look;
        else if (SelItem is not null) { v = SelVerb == Verb.Give ? Verb.Give : Verb.Use; item = SelItem; }
        else v = SelVerb ?? h.DefaultVerb;
        CancelSelection();
        Run(Interact(h, v, item));
    }

    private void UiClick(int x, int y, bool right)
    {
        if (VerbAt(x, y) is { } v && !right) { SelectVerb(v); return; }
        int slot = SlotAt(x, y);
        if (slot < 0 || slot >= Inventory.Count) return;
        string id = Inventory[slot];
        if (right || SelVerb == Verb.Look) { CancelSelection(); Run(LookItem(id)); return; }
        if (SelItem is not null && SelItem != id) { string other = SelItem; CancelSelection(); Run(CombineItems(other, id)); return; }
        if (SelItem == id) { SelItem = null; return; }
        SelItem = id;
        if (SelVerb is not Verb.Give) SelVerb = null;
    }

    // ---- interaction -------------------------------------------------------------

    private IEnumerable<IWait> WalkOnly(int x, int y)
    {
        yield return WalkTo(Wren, x, y);
    }

    private IEnumerable<IWait> LookItem(string id)
    {
        yield return Narrate(Items.Get(id).Look);
    }

    private IEnumerable<IWait> CombineItems(string a, string b)
    {
        foreach (var (x, y, fn) in _combos)
            if ((x == a && y == b) || (x == b && y == a))
            {
                yield return Do(fn());
                yield break;
            }
        yield return Say(Wren, "I don't think those two belong together.");
    }

    private IEnumerable<IWait> Interact(Hotspot h, Verb verb, string? item)
    {
        if (verb == Verb.Look && item is null)
            Wren.FaceLeft = h.Bounds.Center.X < Wren.X;
        else
        {
            yield return WalkTo(Wren, h.WalkTo.X, h.WalkTo.Y);
            Wren.FaceLeft = h.Bounds.Center.X < Wren.X;
        }

        Func<IEnumerable<IWait>>? fn = null;
        if (item is not null)
            (verb == Verb.Give ? h.GiveTo : h.UseWith).TryGetValue(item, out fn);
        else
            h.Handlers.TryGetValue(verb, out fn);

        if (fn is not null) yield return Do(fn());
        else yield return Do(DefaultReply(h, verb, item));
    }

    private IEnumerable<IWait> DefaultReply(Hotspot h, Verb verb, string? item)
    {
        string n = h.DisplayName.ToLowerInvariant();
        string[] pool = (verb, item) switch
        {
            (_, not null) when verb == Verb.Give => ["I don't think the " + n + " wants that.", "That's a generous thought, but no."],
            (_, not null) => ["That won't work on the " + n + ".", "Hmm. I can't see that doing anything to the " + n + "."],
            (Verb.Look, _) => ["Nothing special about the " + n + ".", "It's a " + n + ". It's doing its best."],
            (Verb.Take, _) => ["I can't take that.", "The " + n + " isn't going anywhere, and neither is it coming with me."],
            (Verb.Open, _) => ["It doesn't open.", "I can't open that."],
            (Verb.Talk, _) => ["The " + n + " isn't much of a conversationalist.", "I'd get no answer from the " + n + "."],
            _ => ["I can't do anything useful with that.", "Nothing happens."],
        };
        yield return Say(Wren, pool[_defaultCounter++ % pool.Length]);
    }

    // ---- helpers for the UI and for automated play ---------------------------------

    /// <summary>Shows the controls help.</summary>
    public void ShowHelp()
    {
        if (Busy || Mode != Mode.Playing) return;
        Run(Narr("Left-click: do the obvious thing (walk, talk, take, go).\nRight-click: look at something.\nOr pick a verb below, then click an object. To use an item, click it in your inventory, then click the target.", "Keys: 1-6 pick a verb, Space skips text, Esc cancels or quits, F2 gives a hint, F10 switches Fancy graphics on or off, F11 is fullscreen."));
    }

    /// <summary>Shows a hint for the current situation.</summary>
    public void ShowHint()
    {
        if (Busy || Mode != Mode.Playing) return;
        Run(Narr("Hint: " + Hint()));
    }

    private IEnumerable<IWait> Narr(params string[] lines)
    {
        foreach (var l in lines) yield return Narrate(l);
    }

    /// <summary>Runs an interaction against a hotspot of the current room by id (used by tests and automation).</summary>
    public bool DoCommand(string hotspotId, Verb verb, string? item = null)
    {
        var h = Room?.Hotspots.LastOrDefault(x => x.Id == hotspotId && x.Visible);
        if (h is null || Busy) return false;
        Run(Interact(h, verb, item));
        return true;
    }

    /// <summary>Combines two inventory items (used by tests and automation).</summary>
    public bool DoCombine(string a, string b)
    {
        if (Busy || !Has(a) || !Has(b)) return false;
        Run(CombineItems(a, b));
        return true;
    }

    // ---- hover text & hints ------------------------------------------------------

    /// <summary>The sentence shown above the verb panel.</summary>
    public string Sentence()
    {
        string? target = null;
        Hotspot? hot = null;
        if (MouseY < PlayH) { hot = HotspotAt(MouseX, MouseY); target = hot?.DisplayName; }
        else if (SlotAt(MouseX, MouseY) is var s and >= 0 && s < Inventory.Count) target = Items.Get(Inventory[s]).Name;

        if (SelItem is not null)
        {
            string it = Items.Get(SelItem).Name;
            return (SelVerb == Verb.Give ? $"Give {it} to " : $"Use {it} on ") + target;
        }
        if (SelVerb is { } v) return Phrase(v) + (target is null ? "" : " " + target);
        if (hot is not null)
            return hot.IsExit ? "Go to " + hot.DisplayName : Phrase(hot.DefaultVerb) + " " + hot.DisplayName;
        return target ?? "";
    }

    private static string Phrase(Verb v) => v switch
    {
        Verb.Look => "Look at", Verb.Take => "Take", Verb.Use => "Use", Verb.Open => "Open", Verb.Talk => "Talk to", _ => "Give",
    };

    /// <summary>A nudge toward the next step, based on what has happened so far.</summary>
    public string Hint()
    {
        if (!Flag("met_bram")) return "Start by getting your bearings. The fisherman on the quay looks like he has something on his mind.";
        if (!Has("pipe") && !Flag("pipe_returned")) return "Bram lost his pipe down on the cove. The steps to the cove are at the far left of the harbor.";
        if (Has("pipe")) return "Give Bram his pipe. He seems the grateful sort.";
        if (!Flag("cat_rescued") && !Has("fish")) return "Bram said you could help yourself to the sardines in his bucket.";
        if (!Flag("cat_rescued")) return "A hungry cat on a rock might come down for a sardine. Don't climb the rock yourself.";
        if (!Has("key") && !Flag("door_open")) return "Pilchard is home. Talk to Maud at the Drowned Bell.";
        if (!Flag("door_open")) return "The lighthouse key opens the lighthouse door, up the path on the right side of the harbor.";
        if (!Flag("met_tamsin")) return "Go inside the lighthouse and see who's there.";
        if (!Has("knife") && !Has("cord") && !Flag("lamp_wicked")) return "The shipping crate on the quay might hold something sharp.";
        if (!Has("rope") && !Has("cord") && !Flag("lamp_wicked")) return "The rope by the pier is thick, but a knife could make it useful.";
        if (Has("rope") && !Has("cord") && !Flag("lamp_wicked")) return "Use the knife on the rope to make a wick.";
        if (!Flag("lamp_oiled") && !Has("oil")) return "Maud promised lamp oil. Talk to her again.";
        if (!Flag("lamp_oiled") || !Flag("lamp_wicked")) return "Take the lamp supplies up to the lamp room, and use them on the lamp.";
        return "Use the tinderbox on the lamp.";
    }
}



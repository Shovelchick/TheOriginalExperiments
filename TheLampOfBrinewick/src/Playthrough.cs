using BrinewickLamp.Engine;
using BrinewickLamp.Fancy;
using BrinewickLamp.Story;

namespace BrinewickLamp;

/// <summary>
/// Headless automated walkthrough (`--selftest`). Drives the real game logic through the full puzzle chain,
/// exercises dead-ends, and can write PNG screenshots (`--shots &lt;dir&gt;`).
/// </summary>
public static class Playthrough
{
    private static World _w = null!;
    private static string? _shots;
    private static readonly Canvas Frame = new(World.W, World.H);
    private static readonly Canvas FrameHi = new(World.W * Stylizer.K, World.H * Stylizer.K);
    private static readonly HashSet<string> Asked = [];

    /// <summary>Runs the test; returns a process exit code.</summary>
    public static int Run(string? shotsDir)
    {
        _shots = shotsDir;
        if (_shots is not null) Directory.CreateDirectory(_shots);
        _w = new World { AutoSkip = true };
        _w.ChoiceProvider = ChooseNext;
        int failures = 0;
        void Check(bool ok, string what)
        {
            Console.WriteLine((ok ? "  ok   " : "  FAIL ") + what);
            if (!ok) failures++;
        }

        Console.WriteLine("Title screen");
        _w.Tick(0.1f);
        Shot("00-title");
        _w.Start();
        Settle();
        Check(_w.Room.Id == "harbor", "game starts in the harbor");
        Check(_w.Flag("ferry_gone"), "ferry intro played");
        if (FancyAssets.Available)
        {
            Renderer.ComposeFancy(_w, FrameHi);
            Check(FrameHi.Px.Distinct().Count() > 1000, "Fancy harbor frame renders with plenty of detail");
        }
        if (FancyAssets.Available)
        {
            Renderer.ComposeFancy(_w, FrameHi);
            Check(FrameHi.Px.Distinct().Count() > 1000, "Fancy harbor frame renders with plenty of detail");
        }
        _w.AutoSkip = false;
        Shot("01-harbor");
        _w.AutoSkip = true;

        Console.WriteLine("Harbor");
        Do("bram", Verb.Talk);
        Do("bucket", Verb.Take);
        Check(!_w.Has("fish"), "Bram refuses fish before the pipe is returned");
        Do("rope", Verb.Take);
        Check(_w.Has("rope"), "took rope");
        Do("crate", Verb.Open);
        Check(_w.Has("knife"), "knife from crate");
        Do("board", Verb.Look);
        Check(_w.DoCombine("knife", "rope"), "combine knife + rope");
        Settle();
        Check(_w.Has("cord") && !_w.Has("rope"), "rope became a wick cord");

        Console.WriteLine("Cove");
        Settle();
        _w.AutoSkip = false;
        _w.DoCommand("steps", Verb.Use);
        RunUntilBox();
        Shot("02-cove-text");
        _w.AutoSkip = true;
        Settle();
        Check(_w.Room.Id == "cove", "went to the cove");
        Shot("03-cove");
        Do("rock", Verb.Use);
        Check(_w.Room.Id == "cove" && !_w.Quit, "climbing the rock kills and respawns in the cove");
        Do("crab", Verb.Take);
        Do("pipe", Verb.Take);
        Check(_w.Has("pipe"), "found Bram's pipe");

        Console.WriteLine("Back to the harbor: return the pipe");
        Do("harbor_steps", Verb.Use);
        Check(_w.Room.Id == "harbor", "back at the harbor");
        Do("bram", Verb.Give, "pipe");
        Check(_w.Has("striker") && !_w.Has("pipe"), "Bram swapped pipe for tinderbox");
        Do("bucket", Verb.Take);
        Check(_w.Has("fish"), "got a sardine");

        Console.WriteLine("Rescue the cat");
        Do("steps", Verb.Use);
        Do("cat", Verb.Use, "fish");
        Check(_w.Flag("cat_rescued") && !_w.Has("fish"), "fed the cat and rescued it");

        Console.WriteLine("Tavern");
        Do("harbor_steps", Verb.Use);
        Do("tavern_door", Verb.Use);
        Check(_w.Room.Id == "tavern", "entered tavern");
        Check(_w.Has("key") && _w.Has("oil"), "Maud rewarded key and oil");
        Shot("04-tavern");
        Do("maud", Verb.Talk);
        Do("cat", Verb.Look);

        Console.WriteLine("Lighthouse");
        Do("door", Verb.Use);
        Do("harbor_hill_dummy", Verb.Use);
        Do("hill_path", Verb.Use);
        Check(_w.Room.Id == "lighthouse", "climbed to the lighthouse");
        Shot("05-lighthouse");
        Do("door", Verb.Use);
        Check(!_w.Flag("door_open"), "door is locked without the key");
        Do("door", Verb.Use, "key");
        Check(_w.Room.Id == "inside" && _w.Flag("door_open"), "key unlocked the door");
        Shot("06-inside");
        Do("log", Verb.Look);
        Do("tamsin", Verb.Talk);
        Do("stairs", Verb.Use);
        Check(_w.Room.Id == "lamp", "went up to the lamp room");
        Shot("07-lamp");

        Console.WriteLine("Lamp");
        Do("lamp", Verb.Use, "striker");
        Check(!_w.Flag("lamp_lit"), "can't light a dry, wickless lamp");
        Do("lamp", Verb.Use, "cord");
        Do("lamp", Verb.Use, "striker");
        Check(!_w.Flag("lamp_lit"), "can't light without oil");
        Do("telescope", Verb.Look);
        Do("lever", Verb.Use);
        Do("lamp", Verb.Use, "oil");
        _w.AutoSkip = false; _w.Tick(0.1f);
        Shot("08-lamp-ready");
        _w.AutoSkip = true;
        _w.DoCommand("lamp", Verb.Use, "striker");
        _w.AutoSkip = false;
        for (int i = 0; i < 400 && !_w.Flag("lamp_lit"); i++) _w.Tick(1f / 60);
        for (int i = 0; i < 100; i++) _w.Tick(1f / 60);
        Shot("09-lamp-lit");
        _w.AutoSkip = true;
        Settle();
        Check(_w.Flag("lamp_lit") && _w.Mode == Mode.Ended, "lamp lit and game ended");
        Check(_w.Score == World.MaxScore, $"perfect score ({_w.Score} of {World.MaxScore})");
        _w.Tick(0.1f);
        Shot("10-end");

        Console.WriteLine("Fancy mode");
        CheckFancy(Check);

        Console.WriteLine(failures == 0 ? "\nSELFTEST PASSED" : $"\nSELFTEST FAILED ({failures} failures)");
        return failures == 0 ? 0 : 1;
    }


    // Fancy mode: the F10 toggle, the image set, and that the end card renders.
    private static void CheckFancy(Action<bool, string> check)
    {
        check(FancyAssets.Available, "Fancy images found");
        if (!FancyAssets.Available) return;

        check(!_w.Fancy, "starts in pixel-art mode");
        _w.ToggleFancy();
        check(_w.Fancy, "F10 switches Fancy on");
        _w.ToggleFancy();
        check(!_w.Fancy, "F10 switches Fancy off again");

        foreach (var room in _w.Rooms.Values)
        {
            var bg = FancyAssets.Room(room.Id);
            check(bg is { W: World.W * Stylizer.K, H: World.PlayH * Stylizer.K }, $"image for room '{room.Id}'");
            foreach (var a in room.Actors.Append(_w.Wren))
                for (int i = 0; i < a.Frames.Length; i++)
                    if (FancyAssets.Sprite(a.Id, i) is null) check(false, $"sprite {a.Id}/{i}");
        }
        check(FancyAssets.Title() is { W: World.W * Stylizer.K, H: World.H * Stylizer.K }, "title image");
        check(Items.All.All(i => FancyAssets.Item(i.Id) is not null), "image for every item");

        Renderer.ComposeFancy(_w, FrameHi);
        check(FrameHi.Px.Distinct().Count() > 1000, "Fancy end card renders with plenty of detail");
    }

    // Picks the first dialogue option not yet asked; otherwise the last (the "leave" option).
    private static int ChooseNext(string[] opts)
    {
        for (int i = 0; i < opts.Length - 1; i++)
            if (Asked.Add(opts[i])) return i;
        return opts.Length - 1;
    }

    private static void Do(string hotspot, Verb v, string? item = null)
    {
        if (hotspot == "harbor_hill_dummy") return;
        Settle();
        if (!_w.DoCommand(hotspot, v, item))
        {
            Console.WriteLine($"  FAIL cannot {v} '{hotspot}' in {_w.Room?.Id}");
            Environment.Exit(1);
        }
        Settle();
    }

    private static void Settle()
    {
        for (int i = 0; i < 60 * 600 && _w.Busy; i++) _w.Tick(1f / 60);
        if (_w.Busy) { Console.WriteLine("  FAIL script did not finish"); Environment.Exit(1); }
    }

    private static void RunUntilBox()
    {
        for (int i = 0; i < 600 && _w.Box is null; i++) _w.Tick(1f / 60);
        for (int i = 0; i < 20; i++) _w.Tick(1f / 60);
    }

    private static void Shot(string name)
    {
        if (_shots is null) return;
        Renderer.Compose(_w, Frame);
        Frame.SavePng(Path.Combine(_shots, name + ".png"), 3);
        if (!FancyAssets.Available) return;
        Renderer.ComposeFancy(_w, FrameHi);
        FrameHi.SavePng(Path.Combine(_shots, name + "-fancy.png"), 1, opaque: true);
    }
}

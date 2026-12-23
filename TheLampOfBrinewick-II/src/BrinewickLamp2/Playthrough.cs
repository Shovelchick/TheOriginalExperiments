using BrinewickLamp2.Engine;
using BrinewickLamp2.Story;

namespace BrinewickLamp2;

/// <summary>
/// Headless automated walkthrough (`--selftest`). Drives the real game logic through the full puzzle chain,
/// exercises dead-ends, saving and both endings, and can write PNG screenshots (`--shots &lt;dir&gt;`).
/// </summary>
public static class Playthrough
{
    private static World _w = null!;
    private static string? _shots;
    private static readonly Canvas Frame = new(World.W, World.H);
    private static readonly Canvas FancyFrame = new(World.W, World.H, FancyArt.Scale);
    private static FancyArt _fancyArt = null!;
    private static readonly List<string> Wants = [];
    private static int _fails;

    private static void Check(bool ok, string what)
    {
        Console.WriteLine((ok ? "  ok   " : "  FAIL ") + what);
        if (!ok) _fails++;
    }

    /// <summary>Runs the test; returns a process exit code.</summary>
    public static int Run(string? shotsDir)
    {
        _shots = shotsDir;
        if (_shots is not null) Directory.CreateDirectory(Path.Combine(_shots, "fancy"));
        _fancyArt = new FancyArt();
        _w = new World { AutoSkip = true };
        _w.ChoiceProvider = ChooseNext;

        Console.WriteLine("Title screen");
        _w.Tick(0.1f);
        Shot("00-title");
        _w.Start();
        Settle();
        Check(_w.Room.Id == "lamp", "game starts in the lamp room");
        Check(_w.Flag("intro_done") && _w.Has("striker"), "intro played and Tamsin handed over the tinderbox");
        Shot("01-lamp");

        Console.WriteLine("Lamp room and keeper");
        Do("spyglass_stand", Verb.Take);
        Check(_w.Has("spyglass"), "took the spyglass");
        Do("windows", Verb.Use, "spyglass");
        Check(_w.Flag("saw_point"), "spied on Gannet Point");
        Do("hatch", Verb.Use);
        Check(_w.Room.Id == "keeper", "went down to the keeper's room");
        Shot("02-keeper");
        Want("What can you tell me about the false light?", "What is the Old Light?");
        Do("tamsin", Verb.Talk);
        Check(_w.Flag("ask_dibble"), "Tamsin pointed me to Mrs Dibble");
        Do("tides", Verb.Look);
        Do("shelf", Verb.Look);

        Console.WriteLine("The hill: goat, shed, lantern");
        Do("door", Verb.Use);
        Check(_w.Room.Id == "hill", "on the hill");
        Shot("03-hill");
        Do("shed", Verb.Open);
        Check(!_w.Flag("shed_open"), "the goat keeps the shed shut");
        Do("garden", Verb.Take);
        Check(_w.Has("rhubarb"), "took rhubarb");
        Do("biscuit", Verb.Give, "rhubarb");
        Check(_w.Flag("goat_moved"), "goat lured away");
        Do("shed", Verb.Open);
        Check(_w.Has("lantern") && _w.Has("bucket"), "found a lantern and a bucket");
        Do("tower_door", Verb.Use);
        Do("cask", Verb.Use, "lantern");
        Check(_w.Has("lantern_full") && !_w.Has("lantern"), "filled the lantern at the cask");
        Check(_w.DoCombine("striker", "lantern_full"), "tinderbox on the lantern");
        Settle();
        Check(_w.Has("lantern_lit"), "lantern is lit");
        Do("door", Verb.Use);
        Do("down", Verb.Use);
        Check(_w.Room.Id == "harbor", "down at the harbor");
        Shot("04-harbor");

        Console.WriteLine("Harbor people");
        Want("Who are you?", "Dreadful about the Gannet.", "Seen anything odd lately?");
        Do("crake", Verb.Talk);
        Check(_w.Flag("crake_met"), "met Mr Crake");
        Do("crake", Verb.Use, "spyglass");
        Want("What happened to the Gannet?", "Could I borrow a boat?", "Could I have a sardine?", "What do you make of Mr Crake?");
        Do("bram", Verb.Talk);
        Check(_w.Has("fish") && _w.Flag("dinghy_trouble"), "Bram: dinghy trouble and a sardine");
        Want("What's the matter, Pip?");
        Do("pip", Verb.Talk);
        Do("kite", Verb.Take);
        Do("hook", Verb.Take);
        Check(_w.Has("hook"), "took the boat hook");
        Do("kite", Verb.Use, "hook");
        Check(_w.Flag("kite_free") && _w.Has("roomkey"), "freed the kite and got Crake's room key");
        Want("Did you see anything last night?", "What do you know about the tides?");
        Do("pip", Verb.Talk);
        Do("rope", Verb.Take);
        Check(_w.Has("rope"), "took the mooring rope");
        Do("sea", Verb.Use, "bucket");
        Check(_w.Has("bucket_full"), "filled the bucket");
        Do("board", Verb.Look);
        Do("wreck", Verb.Use, "spyglass");
        Do("dinghy", Verb.Look);
        Do("dinghy", Verb.Use);
        Check(_w.Room.Id == "harbor", "the dinghy can't sail yet");

        Console.WriteLine("Cove at high tide");
        Do("steps", Verb.Use);
        Check(_w.Room.Id == "cove", "went to the cove");
        Shot("05-cove-high");
        Do("cave", Verb.Use);
        Check(_w.Room.Id == "cove", "cave is under water at high tide");
        Do("harbor_steps", Verb.Use);

        Console.WriteLine("The Drowned Bell");
        Do("tavern_door", Verb.Use);
        Check(_w.Room.Id == "tavern", "entered the tavern");
        Shot("06-tavern");
        Want("Who's lodging upstairs?", "Could I have some chowder?", "Got anything for a very bad cough?", "Bram's dinghy needs a bung.");
        Do("maud", Verb.Talk);
        Check(_w.Has("chowder") && _w.Has("cure") && _w.Has("cork"), "Maud: chowder, cough cure and a cork");
        Want("Are you alright?", "Tell me about the light you saw.", "How did she strike?");
        Do("dunstan", Verb.Talk);
        Check(_w.Flag("skipper_talk"), "heard the skipper's story");
        Do("cat", Verb.Look);
        Do("stairs_up", Verb.Use);
        Check(_w.Room.Id == "tavern", "Crake's room is locked");
        Do("stairs_up", Verb.Use, "roomkey");
        Check(_w.Room.Id == "crakeroom", "unlocked Room 2");
        Shot("07-crakeroom");

        Console.WriteLine("Crake's room");
        Check(_w.DoCombine("mirror", "blotter") == false, "can't read the blotter before taking it");
        Do("mirror", Verb.Take);
        Do("blotter", Verb.Take);
        Check(_w.Has("mirror") && _w.Has("blotter"), "took the mirror and the blotter");
        Do("desk", Verb.Look);
        Do("bag", Verb.Look);
        Check(_w.Phase == 0, "still morning");
        _w.DoCombine("mirror", "blotter");
        Settle();
        Check(_w.Flag("ledger_read") && _w.Phase == 1, "ledger read: the tide has gone out");
        Shot("08-crakeroom-afternoon");
        Do("door", Verb.Use);
        Do("door", Verb.Use);
        Check(_w.Room.Id == "harbor", "back at the harbor, low water");
        Shot("09-harbor-lowtide");
        Check(_w.DoCombine("chowder", "cure"), "doctored the chowder");
        Settle();
        Check(_w.Has("sleepy") && !_w.Has("chowder"), "Maud's chowder is now sleepy");

        Console.WriteLine("Tamsin refuses to go before I'm ready");
        Do("hill_path", Verb.Use);
        Do("tower_door", Verb.Use);
        Want("What's the plan?", "I'm ready. Let's end this tonight.");
        Do("tamsin", Verb.Talk);
        Check(_w.Phase == 1, "Tamsin: not ready yet");
        Check(_w.Flag("plan_heard"), "heard Tamsin's plan");
        Do("door", Verb.Use);
        Do("down", Verb.Use);

        Console.WriteLine("Chandlery");
        Do("chandlery_door", Verb.Use);
        Check(_w.Room.Id == "chandlery", "in the chandlery");
        Shot("10-chandlery");
        Do("oars", Verb.Take);
        Check(!_w.Has("oars"), "can't take the oars without proof");
        Want("Tell me about the Brinewick Bell.", "Sell anything unusual lately?");
        Do("dibble", Verb.Talk);
        Do("dibble", Verb.Give, "blotter");
        Check(_w.Has("clapper") && _w.Has("oars"), "Mrs Dibble gave the clapper and oars");
        Do("lanterns", Verb.Look);
        Do("door", Verb.Use);

        Console.WriteLine("Making the dinghy seaworthy");
        Do("dinghy", Verb.Use);
        Check(_w.Room.Id == "harbor", "the dinghy still isn't ready");
        Do("dinghy", Verb.Use, "oars");
        Do("dinghy", Verb.Use, "cork");
        Check(_w.Flag("dinghy_ready"), "dinghy ready");

        Console.WriteLine("The cave");
        Do("steps", Verb.Use);
        Shot("11-cove-low");
        Do("cave", Verb.Use);
        Check(_w.Room.Id == "cove" || _w.Room.Id == "cave", "cave is open at low tide");
        Check(_w.Room.Id == "cave", "went into the cave with the lit lantern");
        Shot("12-cave");
        Do("crate", Verb.Open);
        Check(!_w.Has("prism"), "can't open the crate by hand");
        Do("crate", Verb.Use, "hook");
        Check(_w.Has("prism"), "found the prism");
        Do("lanterns", Verb.Look);
        Do("cradle", Verb.Look);
        Do("out", Verb.Use);
        Do("harbor_steps", Verb.Use);

        Console.WriteLine("Sea chart, Seal Rocks and the reef");
        Do("dinghy", Verb.Use);
        Check(_w.Room.Id == "chart", "rowing: the chart");
        Shot("13-chart");
        Do("point", Verb.Use);
        Check(_w.Room.Id == "chart", "the race stops me going to the Point by day");
        Do("seals", Verb.Use);
        Check(_w.Room.Id == "seals", "rowed to Seal Rocks");
        Shot("14-seals");
        Do("marrow_far", Verb.Talk);
        Do("seal", Verb.Use, "fish");
        Check(_w.Flag("seal_fed"), "fed the seal");
        Shot("15-seals-fed");
        Want("Who are you?", "Tell me about the Brinewick Bell.", "Seen anything odd out by the Point?", "Could you teach me to signal?");
        Do("marrow", Verb.Talk);
        Check(_w.Has("card") && _w.Flag("jory_hungry"), "Marrow taught me the signal");
        Do("boat", Verb.Use);
        Do("reef", Verb.Use);
        Check(_w.Room.Id == "reef", "rowed to Wreck Reef");
        Shot("16-reef");
        Do("nameboard", Verb.Look);
        Do("ring", Verb.Look);
        Do("post", Verb.Look);
        Do("boat", Verb.Use);
        Do("home", Verb.Use);
        Check(_w.Room.Id == "harbor", "rowed home");

        Console.WriteLine("Saving and loading");
        string saved = _w.Serialize();
        var other = new World();
        Check(other.Deserialize(saved), "a fresh game can load the save");
        Check(other.Serialize() == saved, "save round-trips exactly");
        if (other.Serialize() != saved) { var a = saved.Split('\n'); var b = other.Serialize().Split('\n'); for (int i = 0; i < Math.Min(a.Length, b.Length); i++) if (a[i] != b[i]) Console.WriteLine("   saved: " + a[i] + "\n   other: " + b[i]); }
        Check(other.Score == _w.Score && other.Phase == _w.Phase && other.Room.Id == _w.Room.Id, "score, time of day and room restored");
        Check(!new World().Deserialize("garbage"), "garbage isn't loaded");

        Console.WriteLine("Ready for the night");
        Do("hill_path", Verb.Use);
        Do("tower_door", Verb.Use);
        Check(Guide.MissingForNight(_w) is null, "everything for the night is in hand");
        Want("I'm ready. Let's end this tonight.");
        Do("tamsin", Verb.Talk);
        Check(_w.Phase == 2 && _w.Room.Id == "keeper", "the storm has arrived");
        Shot("17-keeper-night");
        Do("door", Verb.Use);
        Shot("18-hill-night");
        Do("down", Verb.Use);
        Shot("19-harbor-night");

        Console.WriteLine("Out into the storm");
        Do("dinghy", Verb.Use);
        Check(_w.Room.Id == "chart", "on the chart in the storm");
        Want("Try again");
        Do("seals", Verb.Use);
        Check(_w.Room.Id == "harbor" && !_w.Quit, "rowing to Seal Rocks in a storm drowns me, and I get another go");
        Do("dinghy", Verb.Use);
        Do("point", Verb.Use);
        Check(_w.Room.Id == "gannet", "landed on Gannet Point");
        Shot("20-gannet");
        Do("door", Verb.Open);
        Check(_w.Room.Id == "chart", "Jory carried me back to my boat");
        Do("point", Verb.Use);
        Do("jory", Verb.Look);
        Want("Are you hungry?");
        Do("jory", Verb.Talk);
        Do("jory", Verb.Give, "sleepy");
        Check(_w.Flag("jory_asleep"), "Jory is asleep");
        Shot("21-gannet-jory-asleep");
        Do("sea", Verb.Use, "bucket_full");
        Do("door", Verb.Open);
        Check(_w.Room.Id == "oldlight", "inside the Old Light");
        Shot("22-oldlight");
        Do("slate", Verb.Look);
        Do("cask", Verb.Take);
        Check(_w.Has("oil"), "took oil");
        Do("stairs", Verb.Use);
        Check(_w.Room.Id == "oldtop", "in the lantern room");
        Shot("23-oldtop");

        Console.WriteLine("The lantern room");
        Do("lamp2", Verb.Use, "striker");
        Check(!_w.Flag("lamp2_lit"), "can't light the dry lamp");
        Do("lamp2", Verb.Use, "oil");
        Do("lamp2", Verb.Use, "striker");
        Check(!_w.Flag("lamp2_lit"), "can't light without a wick");
        Do("false_lamp", Verb.Use, "bucket_full");
        Check(_w.Flag("false_out"), "put out the false lamp");
        Do("false_wick", Verb.Take);
        Check(_w.Has("wick"), "took the wick");
        Do("lamp2", Verb.Use, "wick");
        Do("lamp2", Verb.Use, "striker");
        Check(!_w.Flag("lamp2_lit"), "can't light without the prism");
        Do("frame", Verb.Look);
        Do("frame", Verb.Use, "prism");
        Check(_w.Flag("prism_set"), "fitted the prism");
        Do("bell", Verb.Look);
        Do("bell", Verb.Use);
        Do("bell", Verb.Use, "clapper");
        Do("bell", Verb.Use, "rope");
        Do("lamp2", Verb.Use, "striker");
        Check(_w.Flag("lamp2_lit") && !_w.Flag("finale_done"), "lit the old lamp");
        Shot("24-oldtop-lit");
        Do("shutter", Verb.Look);
        Do("bell", Verb.Use);
        Check(_w.Flag("bell_rung") && !_w.Flag("finale_done"), "rang the bell");

        Console.WriteLine("The signal and the finale (both endings)");
        string beforeLast = _w.Serialize();
        int scoreBefore = _w.Score;
        Want("Short flash", "Short flash", "Short flash", "Long flash", "Short flash", "Long flash", "Hold the rope and shout for the lifeboat.");
        Do("shutter", Verb.Use);
        Check(_w.Flag("morse_done") && _w.Flag("finale_done"), "signalled the Mary Alder (after one wrong try) and the finale ran");
        Check(!_w.Flag("mercy") && _w.Mode == Mode.Ended, "ending 1: justice");
        int justice = _w.Score;
        Console.WriteLine($"     justice ending score: {justice} of {World.MaxScore}");
        Shot("25-end-justice");

        Check(_w.Deserialize(beforeLast) && _w.Mode == Mode.Playing && _w.Room.Id == "oldtop", "loaded the save from just before the signal");
        Check(_w.Score == scoreBefore, "score restored");
        Want("Long flash", "Short flash", "Long flash", "Haul him up.");
        Do("shutter", Verb.Use);
        Check(_w.Flag("mercy") && _w.Mode == Mode.Ended, "ending 2: mercy");
        Console.WriteLine($"     mercy ending score: {_w.Score} of {World.MaxScore}");
        Check(_w.Score == World.MaxScore, $"perfect score ({_w.Score} of {World.MaxScore})");
        _w.Tick(0.1f);
        Shot("26-end-mercy");

        Console.WriteLine("Every item has an icon and every room paints");
        foreach (var it in Items.All) Check(it.Icon.W == 16, $"icon for {it.Id}");
        foreach (var room in _w.Rooms.Values) Check(room.Background.Px.Length == World.W * World.PlayH, $"room {room.Id} paints");

        Console.WriteLine(_fails == 0 ? "\nSELFTEST PASSED" : $"\nSELFTEST FAILED ({_fails} failures)");
        return _fails == 0 ? 0 : 1;
    }

    // Queue of dialogue lines to choose, in order; anything not wanted ends the conversation.
    private static void Want(params string[] labels) { Wants.Clear(); Wants.AddRange(labels); }

    private static int ChooseNext(string[] opts)
    {
        for (int w = 0; w < Wants.Count; w++)
        {
            int i = Array.IndexOf(opts, Wants[w]);
            if (i < 0) continue;
            Wants.RemoveAt(w);
            return i;
        }
        return opts.Length - 1;
    }

    private static void Do(string hotspot, Verb v, string? item = null)
    {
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

    private static void Shot(string name)
    {
        if (_shots is not null)
        {
            bool skip = _w.AutoSkip;
            _w.AutoSkip = false;
            for (int i = 0; i < 40; i++) _w.Tick(1f / 60);
            _w.AutoSkip = skip;
        }

        Renderer.Compose(_w, Frame);
        Renderer.Compose(_w, FancyFrame, _fancyArt);
        Check(Frame.Get(80, 90) != FancyFrame.Get(80, 90) || Frame.Get(180, 100) != FancyFrame.Get(180, 100),
            $"Fancy rendering differs at {name}");
        if (_shots is null) return;
        Frame.SavePng(Path.Combine(_shots, name + ".png"), 3);
        FancyFrame.SavePng(Path.Combine(_shots, "fancy", name + ".png"));
    }
}

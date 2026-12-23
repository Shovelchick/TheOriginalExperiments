using Microsoft.Xna.Framework;
using BrinewickLamp.Engine;

namespace BrinewickLamp.Story;

/// <summary>The fog-bound harbor where Wren arrives.</summary>
public sealed class HarborRoom : Room
{
    private static readonly Color BramVoice = new(0xe5, 0x8a, 0x4a);
    private readonly Actor _bram, _ferryman;
    private float _ferryX = 168;
    private bool _ferryHere = true;

    public HarborRoom(World w) : base(w, "harbor", "Brinewick Harbor")
    {
        YFar = 98; YNear = 140; ScaleFar = 0.82f; ScaleNear = 1.08f; Fog = 0.3f;
        Walk.Add(6, 100, 310, 40).Add(52, 86, 66, 16);

        _bram = new Actor("bram", "Bram", Sprites.Person(Sprites.BramLook), BramVoice) { X = 164, Y = 124 };
        _ferryman = new Actor("ferryman", "Ferryman", Sprites.Person(Sprites.FerrymanLook), new Color(0x9a, 0xd8, 0xe0)) { X = _ferryX - 6, Y = 93, FaceLeft = true };
        Actors.Add(_bram);
        Actors.Add(_ferryman);

        ExitSpot("steps", "steps to the cove", 0, 100, 32, 42, 36, 122, "cove", 290, 124);
        ExitSpot("tavern_door", "The Drowned Bell", 240, 64, 24, 36, 252, 106, "tavern", 40, 132);
        ExitSpot("hill_path", "path to the lighthouse", 292, 92, 28, 50, 298, 122, "lighthouse", 30, 126);

        Spot("tavern", "tavern", 214, 22, 72, 78, 252, 106)
            .On(Verb.Look, Text("The Drowned Bell: the village tavern, squat and crooked, leaning on its neighbours the way old sailors lean on bars."));
        Spot("sign", "tavern sign", 190, 58, 22, 16, 205, 106)
            .On(Verb.Look, Text("A painted bell, half-submerged in painted waves. The tavern is honest about its name, at least."));

        Spot("lighthouse_far", "lighthouse", 290, 8, 22, 44, 300, 122)
            .On(Verb.Look, Text("Brinewick Light, high on the headland. Its great lamp is dark, like a missing tooth in a smile."))
            .On(Verb.Use, () => W.GoTo("lighthouse", 30, 126));

        Spot("board", "notice board", 34, 66, 26, 22, 48, 106)
            .On(Verb.Look, NoticeBoard)
            .On(Verb.Take, Quip("I'm not stealing the parish notices. They're about the only thing that works here."));

        Spot("rope", "mooring rope", 98, 104, 16, 10, 106, 116).When(() => !W.Has("rope") && !W.Has("cord") && !W.Flag("lamp_wicked"))
            .Primary(Verb.Take)
            .On(Verb.Look, Text("A coil of thick, tarry mooring rope. Somebody has lost a boat, or a temper."))
            .On(Verb.Take, TakeRope);

        Spot("crate", "shipping crate", 126, 100, 24, 22, 138, 126).Primary(Verb.Open)
            .On(Verb.Look, () => W.Flag("crate_open")
                ? Narr("An open crate full of straw and regret.")
                : Narr("A stout shipping crate. Stencilled on the side: FRAGILE (MOSTLY)."))
            .On(Verb.Open, OpenCrate)
            .On(Verb.Take, Quip("It's built like a tank. I'll leave it where it is."));

        Spot("bucket", "bucket of sardines", 176, 112, 16, 14, 184, 128).Primary(Verb.Take)
            .On(Verb.Look, Text("A bucket of fresh sardines, glittering like spilled coins. Bram guards it jealously."))
            .On(Verb.Take, TakeFish);

        Spot("net", "fishing net", 194, 96, 20, 30, 190, 128)
            .On(Verb.Look, Text("A net hung out to dry. It has been patched so often that the patches have patches."))
            .On(Verb.Take, Quip("Bram would hang me from it."));

        Spot("sea", "sea", 0, 58, 320, 38, 70, 108)
            .On(Verb.Look, Text("The harbor is thick with fog. Somewhere out there, the sea is carrying on without you."))
            .On(Verb.Take, Quip("I'd need a considerably larger bucket."))
            .On(Verb.Use, Quip("Cold, grey and entirely uninviting. No."));

        Spot("ferry", "ferry", 130, 78, 80, 20, 118, 100).When(() => _ferryHere)
            .On(Verb.Look, Text("The evening ferry, wheezing like a walrus with a cold."))
            .On(Verb.Talk, () => FerrymanChat());

        Spot("bram", "Bram", 154, 98, 22, 30, 170, 126).Primary(Verb.Talk)
            .On(Verb.Look, Text("A weathered fisherman with a beard like a hedge, patching a net with ferocious concentration."))
            .On(Verb.Talk, TalkBram)
            .On(Verb.Take, Quip("I don't think he'd take that well."))
            .Giving("pipe", GivePipe);
    }

    // ---- painting ---------------------------------------------------------------

    protected override void Paint(Canvas c)
    {
        c.VGrad(0, 0, 320, 60, P.Navy, P.Indigo, P.Dusk, P.Pink, P.Peach);
        c.Speckle(0, 0, 320, 22, P.White, 26, 11);
        for (int i = 0; i < 5; i++) c.Dither(20 + i * 63, 14 + (i * 7) % 18, 52, 6, default, P.Haze, 5);
        c.Poly(P.Indigo, (0, 62), (0, 48), (22, 40), (50, 52), (80, 60), (110, 62));
        // headland and the distant lighthouse
        c.Poly(P.Slate, (200, 64), (240, 62), (270, 44), (300, 38), (320, 40), (320, 64));
        c.Dither(200, 40, 120, 24, default, P.GrassDark, 3);
        c.Rect(296, 12, 8, 26, P.White); c.Rect(296, 18, 8, 4, P.Red); c.Rect(296, 28, 8, 4, P.Red);
        c.Rect(295, 8, 10, 4, P.Navy); c.Rect(297, 5, 6, 3, P.Navy); c.Rect(296, 12, 1, 26, P.Haze);
        // sea
        c.VGrad(0, 58, 320, 40, P.Teal, P.Sea, P.SeaDeep);
        c.Rect(0, 58, 320, 1, P.Peach);
        for (int i = 0; i < 40; i++) c.Rect((i * 37) % 320, 62 + (i * 11) % 34, 6 + i % 12, 1, P.Foam);
        // quay
        c.Rect(0, 96, 320, 48, P.Cobble);
        for (int y = 98; y < 144; y += 6)
        {
            c.Rect(0, y, 320, 1, P.StoneDark);
            for (int x = (y / 6 % 2) * 8; x < 320; x += 16) c.Rect(x, y, 1, 6, P.StoneDark);
        }
        c.Speckle(0, 98, 320, 46, P.Stone, 90, 3);
        c.Rect(0, 94, 320, 5, P.StoneLight); c.Rect(0, 98, 320, 1, P.StoneDark);
        // cove steps
        for (int i = 0; i < 5; i++) { c.Rect(0, 104 + i * 8, 28 - i * 2, 6, P.StoneLight); c.Rect(0, 109 + i * 8, 28 - i * 2, 2, P.StoneDark); }
        // pier
        c.Rect(52, 88, 68, 36, P.Wood);
        for (int y = 88; y < 124; y += 3) { c.Rect(52, y, 68, 1, P.WoodDark); c.Rect(52 + (y * 7) % 20, y + 1, 1, 2, P.WoodDark); }
        c.Rect(52, 88, 68, 2, P.WoodLight);
        for (int x = 56; x < 120; x += 20) { c.Rect(x, 78, 4, 14, P.WoodDark); c.Rect(x, 78, 4, 2, P.WoodLight); }
        c.Rect(52, 124, 68, 2, P.WoodDark);
        // tavern
        c.Rect(214, 36, 72, 64, new Color(0xb8, 0xa7, 0x8a));
        for (int y = 38; y < 100; y += 7) c.Rect(214, y, 72, 1, new Color(0xa0, 0x8f, 0x74));
        c.Rect(214, 36, 3, 64, P.WoodDark); c.Rect(283, 36, 3, 64, P.WoodDark); c.Rect(214, 66, 72, 3, P.WoodDark);
        c.Poly(P.Roof, (206, 40), (250, 14), (294, 40));
        for (int i = 0; i < 5; i++) c.Line(212 + i * 3, 38 - i * 4, 288 - i * 3, 38 - i * 4, P.RoofDark);
        c.Poly(P.RoofDark, (206, 40), (294, 40), (292, 44), (208, 44));
        c.Rect(270, 12, 9, 18, P.StoneDark); c.Rect(268, 10, 13, 3, P.Stone);
        foreach (int wx in new[] { 222, 262 })
        {
            c.Rect(wx, 46, 18, 16, P.WoodDark); c.Rect(wx + 2, 48, 14, 12, P.Lamp);
            c.Rect(wx + 8, 48, 2, 12, P.WoodDark); c.Rect(wx + 2, 53, 14, 2, P.WoodDark);
            c.Dither(wx - 3, 44, 24, 20, default, P.Lamp, 3);
            c.Rect(wx - 1, 62, 20, 2, P.WoodLight);
        }
        c.Rect(241, 64, 24, 36, P.WoodDark); c.Rect(243, 66, 20, 34, P.Wood);
        c.Rect(252, 66, 1, 34, P.WoodDark); c.Disc(260, 84, 1, P.Brass);
        c.Rect(240, 62, 26, 3, P.WoodLight);
        // hanging sign
        c.Rect(206, 56, 8, 2, P.WoodDark); c.Line(190, 58, 214, 58, P.WoodDark);
        c.Rect(192, 60, 18, 12, P.WoodLight); c.Frame(192, 60, 18, 12, P.WoodDark);
        c.Poly(P.Brass, (198, 70), (200, 63), (204, 63), (206, 70)); c.Rect(197, 69, 10, 1, P.BrassDark);
        c.Rect(196, 71, 12, 1, P.Teal);
        // net rack
        c.Rect(193, 98, 3, 28, P.WoodDark); c.Rect(208, 98, 3, 28, P.WoodDark); c.Rect(193, 98, 18, 2, P.WoodLight);
        for (int y = 101; y < 118; y += 3) for (int x = 196; x < 208; x += 3) c.Set(x + (y / 3 % 2), y, P.Haze);
        // notice board
        c.Rect(37, 82, 3, 18, P.WoodDark); c.Rect(54, 82, 3, 18, P.WoodDark);
        c.Rect(33, 66, 28, 20, P.WoodLight); c.Frame(33, 66, 28, 20, P.WoodDark);
        c.Rect(37, 69, 10, 12, P.White); c.Rect(50, 72, 8, 8, new Color(0xe8, 0xdd, 0xb0));
        for (int i = 0; i < 4; i++) c.Rect(38, 71 + i * 3, 8, 1, P.Slate);
        c.Set(38, 69, P.Red);
        // rope coil handled dynamically; crate
        c.Rect(126, 102, 24, 20, P.Wood); c.Frame(126, 102, 24, 20, P.WoodDark);
        c.Rect(126, 102, 24, 3, P.WoodLight); c.Line(126, 104, 150, 121, P.WoodDark); c.Line(150, 104, 126, 121, P.WoodDark);
        c.Rect(128, 111, 9, 2, P.Navy);
        // bollards
        foreach (int bx in new[] { 150, 232, 276 }) { c.Rect(bx, 90, 5, 8, P.StoneDark); c.Rect(bx - 1, 89, 7, 2, P.Stone); }
    }

    public override void Animate(Canvas c, float t)
    {
        // shimmering water
        for (int i = 0; i < 26; i++)
        {
            int x = (int)((i * 41 + t * (6 + i % 4)) % 320);
            int y = 62 + (i * 13) % 30;
            if (((int)(t * 2) + i) % 3 != 0) c.Rect(x, y, 4 + i % 5, 1, P.Foam);
        }
        // rope coil
        if (!W.Has("rope") && !W.Has("cord") && !W.Flag("lamp_wicked"))
        {
            var tan = new Color(0xb0, 0x8a, 0x55);
            c.Ellipse(106, 109, 8, 4, P.SandDark); c.Ellipse(106, 109, 6, 3, tan); c.Ellipse(106, 109, 3, 1, P.Wood);
            c.Line(112, 110, 118, 114, tan);
        }
        // fish bucket
        c.Poly(P.Stone, (176, 112), (192, 112), (190, 126), (178, 126));
        c.Rect(176, 112, 16, 2, P.StoneLight); c.Rect(177, 117, 14, 1, P.StoneDark);
        for (int i = 0; i < 4; i++) c.Rect(178 + i * 3, 109 - i % 2, 2, 4, new Color(0xb8, 0xc7, 0xd6));
        // chimney smoke
        for (int i = 0; i < 7; i++)
        {
            float k = (t * 0.6f + i * 0.15f) % 1f;
            c.Disc(274 + (int)(MathF.Sin(t + i) * 3 + k * 9), 8 - (int)(k * 8), 2 + (int)(k * 2), P.Haze);
        }
        // ferry
        if (_ferryHere)
        {
            _ferryman.X = _ferryX - 8; _ferryman.Visible = true;
            int fx = (int)_ferryX;
            c.Poly(P.WoodDark, (fx - 40, 84), (fx + 42, 84), (fx + 30, 97), (fx - 32, 97));
            c.Rect(fx - 40, 84, 82, 2, P.Red); c.Rect(fx - 34, 90, 70, 1, P.Roof);
            c.Rect(fx + 8, 70, 22, 14, P.White); c.Rect(fx + 8, 70, 22, 2, P.Red);
            c.Rect(fx + 12, 74, 5, 5, P.Glass); c.Rect(fx + 21, 74, 5, 5, P.Glass);
            c.Rect(fx + 30, 60, 5, 12, P.StoneDark);
            for (int i = 0; i < 5; i++)
            {
                float k = (t * 0.7f + i * 0.2f) % 1f;
                c.Disc(fx + 32 - (int)(k * 14), 58 - (int)(k * 16), 2 + (int)(k * 3), P.White);
            }
            c.Rect(fx - 40, 96, 82, 1, P.SeaDeep);
        }
        else _ferryman.Visible = false;
        // distant birds
        for (int i = 0; i < 3; i++)
        {
            int bx = (int)((t * (10 + i * 3) + i * 90) % 340) - 10, by = 24 + i * 9 + (int)(MathF.Sin(t * 2 + i) * 2);
            bool up = ((int)(t * 4) + i) % 2 == 0;
            c.Line(bx - 3, by + (up ? -1 : 1), bx, by, P.Ink); c.Line(bx, by, bx + 3, by + (up ? -1 : 1), P.Ink);
        }
    }

    // ---- scripts ----------------------------------------------------------------

    public override IEnumerable<IWait> Enter(bool first)
    {
        if (!first || W.Flag("ferry_gone")) { _ferryHere = false; yield break; }
        yield return W.Narrate("BRINEWICK HARBOR. The last ferry of the evening coughs out a cloud of steam and drops you at the end of the pier.");
        yield return W.Say(_ferryman, "End of the line, miss. Mind the planks. They bite.");
        yield return W.Say(Wren, "Thanks. Is that the lighthouse up there? Why isn't it lit?");
        yield return W.Say(_ferryman, "Three nights dark, and the fog thick as porridge. That's why I don't sail after dusk any more.");
        yield return W.Say(Wren, "Keeper Pell wrote asking for a spare pair of hands. Apprentice lamplighter, reporting for duty.");
        yield return W.Say(_ferryman, "Then you'd best be quick. Good luck, lamplighter.");
        W.Set("ferry_gone");
        for (float t = 0; t < 4.2f; t += 0.05f) { _ferryX -= 3.4f; yield return W.Pause(0.05f); }
        _ferryHere = false;
        _ferryman.Visible = false;
        yield return W.Narrate("The ferry slips away into the fog. You are on your own.");
        yield return W.Narrate("Hint: left-click does the obvious thing, right-click looks. Pick a verb for anything else. F1 for help, F2 for a hint.");
    }

    private IEnumerable<IWait> FerrymanChat()
    {
        yield return W.Say(Wren, "Is he still there?");
        yield return W.Narrate("The ferry is gone. The harbor swallowed it whole.");
    }

    private IEnumerable<IWait> NoticeBoard()
    {
        yield return W.Narrate("A weathered notice, nailed up in a hurry:\n'LIGHT OUT. Keeper T. Pell not seen since Tuesday. Anyone with news, ask at THE DROWNED BELL. - The Parish.'");
        yield return W.Narrate("Underneath, in crayon: 'Also, has anybody seen Pilchard??'");
    }

    private IEnumerable<IWait> TakeRope()
    {
        W.AddItem("rope");
        W.Award(3, "rope");
        yield return W.Narrate("You take the mooring rope. It's tarry and heavy, and it smells of old adventures.");
    }

    private IEnumerable<IWait> OpenCrate()
    {
        if (W.Flag("crate_open")) { yield return W.Say(Wren, "Already open. Nothing else in it but straw."); yield break; }
        W.Set("crate_open");
        yield return W.Narrate("You wedge the lid up. Inside, nested in straw: a small, keen fish-knife.");
        W.AddItem("knife");
        W.Award(5, "knife");
        yield return W.Narrate("You take the fish-knife.");
    }

    private IEnumerable<IWait> TakeFish()
    {
        if (W.Has("fish") || W.Flag("cat_rescued")) { yield return W.Say(Wren, "I've got what I need from the bucket."); yield break; }
        if (!W.Flag("bram_ok"))
        {
            yield return W.Say(_bram, "Oi! Those are bait, not a buffet. Paws off, lamplighter.");
            yield break;
        }
        W.AddItem("fish");
        W.Award(5, "fish");
        yield return W.Say(_bram, "Take what you like, you've earned it.");
        yield return W.Narrate("You take a sardine from the bucket.");
    }

    private IEnumerable<IWait> GivePipe()
    {
        W.RemoveItem("pipe");
        yield return W.Say(Wren, "Bram? I believe this is yours.");
        yield return W.Say(_bram, "My PIPE! Eleven years I've had her. Where d'you find her?");
        yield return W.Say(Wren, "Half-buried at the cove.");
        yield return W.Say(_bram, "Typical. The sand takes everything it can. Well, a debt's a debt.");
        yield return W.Say(_bram, "Here. This was Tamsin's, up at the lighthouse. She lent me it years ago and I never gave it back.");
        W.AddItem("striker");
        W.Set("pipe_returned"); W.Set("bram_ok");
        W.Award(10, "pipe_returned");
        W.Award(5, "striker");
        yield return W.Narrate("Bram gives you a battered tinderbox.");
        yield return W.Say(_bram, "And help yourself to the sardines. Tell Tamsin I said sorry.");
    }

    private IEnumerable<IWait> TalkBram()
    {
        W.Set("met_bram");
        if (!W.Flag("bram_greeted"))
        {
            W.Set("bram_greeted");
            yield return W.Say(_bram, "Hmph. You'll be the lamplighter's girl. Don't suppose you've seen a pipe? Brass bowl, chewed stem.");
            yield return W.Say(Wren, "I only just arrived.");
            yield return W.Say(_bram, "Then you're no use. Not yet, anyway.");
        }
        while (true)
        {
            var opts = new List<string> { "Who are you?", "What happened to the lighthouse?" };
            if (!W.Flag("pipe_returned")) { opts.Add("Where did you lose your pipe?"); opts.Add("Could I have some sardines?"); }
            else opts.Add("Any advice?");
            opts.Add("Never mind.");
            var ch = W.Choose([.. opts]);
            yield return ch;
            string pick = opts[ch.Index];
            if (pick == "Never mind.") { yield return W.Say(Wren, "I'll let you get back to your net."); yield break; }
            switch (pick)
            {
                case "Who are you?":
                    yield return W.Say(_bram, "Bram Oddie. Forty years on this quay. Forty years of mending this net, and it still has holes.");
                    break;
                case "What happened to the lighthouse?":
                    yield return W.Say(_bram, "Went dark Tuesday night. And Tamsin hasn't been down since. She'd never let the lamp go out. Not for love, not for money.");
                    yield return W.Say(_bram, "Maud at the Drowned Bell might know something. Tamsin always left her spare key with her.");
                    W.Set("heard_maud");
                    break;
                case "Where did you lose your pipe?":
                    yield return W.Say(_bram, "Down the cove, where I beach the dinghy. Sand swallows everything. Steps are on your left.");
                    break;
                case "Could I have some sardines?":
                    yield return W.Say(_bram, "Bait. Not for sale. Not for charity. Fetch my pipe and we'll talk.");
                    break;
                default:
                    yield return W.Say(_bram, "Talk to Maud. Mind the rocks in the cove. And never trust a seagull.");
                    break;
            }
        }
    }
}


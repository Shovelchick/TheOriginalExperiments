using Microsoft.Xna.Framework;
using BrinewickLamp2.Engine;

namespace BrinewickLamp2.Story;

/// <summary>Brinewick Harbor: the quay, the dinghy, the wreck on the reef and most of the village.</summary>
public sealed class HarborRoom : Room
{
    private readonly Actor _bram, _pip, _crake;

    public HarborRoom(World w) : base(w, "harbor", "Brinewick Harbor")
    {
        YFar = 98; YNear = 140; ScaleFar = 0.82f; ScaleNear = 1.08f; Fog = 0.12f; Outdoor = true;
        Walk.Add(6, 100, 310, 40).Add(36, 86, 66, 16);

        _bram = new Actor("bram", "Bram", Sprites.Person(Sprites.BramLook), Voices.Bram) { X = 126, Y = 126 };
        _pip = new Actor("pip", "Pip", Sprites.Person(Sprites.PipLook), Voices.Pip) { X = 150, Y = 112, SpriteScale = 0.78f };
        _crake = new Actor("crake", "Crake", Sprites.Person(Sprites.CrakeLook), Voices.Crake) { X = 224, Y = 126, SpriteScale = 1.12f, FaceLeft = true };
        Actors.Add(_bram); Actors.Add(_pip); Actors.Add(_crake);

        Spot("sea", "sea", 0, 58, 320, 38, 70, 106)
            .On(Verb.Look, () => Narr(W.Phase == 2 ? "The harbor is a heaving black bowl, white with spume. You'd have to be mad to row on that." : "Grey-green water under a flat sky. Out near the reef, a stricken boat tilts like a drunk."))
            .On(Verb.Take, Quip("I'd need a considerably larger bucket."))
            .On(Verb.Use, Quip("Cold, grey and entirely uninviting. No."))
            .Using("bucket", FillBucket)
            .Using("bucket_full", Quip("It's already full of sea. I'm not carrying more."));

        ExitSpot("steps", "steps to the cove", 0, 100, 32, 42, 36, 122, "cove", 290, 124);
        ExitSpot("chandlery_door", "Dibble's Chandlery", 166, 66, 24, 34, 178, 106, "chandlery", 40, 128);
        ExitSpot("tavern_door", "The Drowned Bell", 241, 64, 24, 36, 252, 106, "tavern", 40, 132);
        ExitSpot("hill_path", "path to the lighthouse", 292, 92, 28, 50, 298, 122, "hill", 14, 124);

        Spot("chandlery", "chandlery", 146, 40, 52, 60, 178, 106)
            .On(Verb.Look, Text("DIBBLE'S CHANDLERY, ropes, lamps and nautical oddments. The window is a pyramid of tin lanterns, brass compasses and an upside-down diving helmet containing a plant."));

        Spot("tavern", "tavern", 214, 22, 72, 42, 252, 106)
            .On(Verb.Look, Text("The Drowned Bell, still squat and crooked, still leaning on its neighbour the way old sailors lean on bars."));
        Spot("sign", "tavern sign", 200, 56, 16, 18, 205, 106)
            .On(Verb.Look, () => W.Flag("kite_free") ? Narr("A painted bell, half-submerged in painted waves.") : Narr("A painted bell, half-submerged in painted waves, with a red paper kite hopelessly tangled round it."));
        Spot("kite", "kite", 196, 44, 24, 14, 205, 108).When(() => !W.Flag("kite_free"))
            .On(Verb.Look, Text("A red diamond kite, speared on the tavern sign's iron bracket, its tail flapping like a flag of surrender. Too high to reach by hand."))
            .On(Verb.Take, Quip("I can't reach. It needs something long."))
            .Using("hook", FreeKite);

        Spot("board", "notice board", 34, 66, 26, 22, 48, 106)
            .On(Verb.Look, NoticeBoard)
            .On(Verb.Take, Quip("The parish would miss its notices. Probably."));

        Spot("rope", "mooring rope", 82, 104, 16, 10, 92, 114).When(() => !W.Has("rope") && !W.Flag("rope_taken")).Primary(Verb.Take)
            .On(Verb.Look, Text("A coil of thick, tarry mooring rope. Long enough, and strong enough, to hang a bell from."))
            .On(Verb.Take, TakeRope);

        Spot("hook", "boat hook", 138, 84, 8, 34, 140, 118).When(() => !W.Has("hook") && !W.Flag("hook_taken")).Primary(Verb.Take)
            .On(Verb.Look, Text("A long boat hook leaning against the chandlery wall."))
            .On(Verb.Take, TakeHook);

        Spot("dinghy", "Bram's dinghy", 40, 70, 54, 20, 76, 98).Primary(Verb.Use)
            .On(Verb.Look, DinghyLook)
            .On(Verb.Take, Quip("It's a boat. It's bigger than I am and wetter."))
            .On(Verb.Use, Row)
            .On(Verb.Open, Row)
            .Using("oars", FitOars)
            .Using("cork", FitBung);

        Spot("wreck", "wreck of the Gannet", 106, 56, 44, 22, 100, 100)
            .On(Verb.Look, Text("Half a mile out, the Gannet lies on her side on Wreck Reef, her mast like a broken finger. The tide's started to claw her apart."))
            .Using("spyglass", () => Wreck());

        Spot("bucket", "bucket of sardines", 108, 112, 16, 14, 116, 128).Primary(Verb.Take)
            .On(Verb.Look, Text("Bram's bait bucket, brimming with sardines. They glitter like spilled coins."))
            .On(Verb.Take, Quip("Not without asking. Bram counts them."));

        Spot("net", "fishing net", 134, 108, 28, 14, 148, 128)
            .On(Verb.Look, Text("A net spread over the cobbles. Its holes outnumber its string, but Bram is mending it with ferocious concentration."))
            .On(Verb.Take, Quip("Bram would hang me from it."));

        Spot("bram", "Bram", 112, 98, 22, 30, 138, 128).Primary(Verb.Talk)
            .On(Verb.Look, Text("Bram Oddie: forty years on this quay, beard like a hedge, and a brass pipe clamped in his teeth. He glares at the sea as though it owes him money."))
            .On(Verb.Talk, TalkBram)
            .On(Verb.Take, Quip("I don't think he'd take that well."));

        Spot("pip", "Pip", 144, 98, 18, 24, 164, 122).Primary(Verb.Talk).When(() => W.Phase < 2)
            .On(Verb.Look, Text("Pip Tolliver, aged about ten, with a gap in her teeth, a woolly hat and the busy look of someone who knows everyone's secrets and charges for them."))
            .On(Verb.Talk, TalkPip)
            .On(Verb.Take, Quip("She'd bite."));

        Spot("crake", "Mr Crake", 212, 96, 24, 32, 236, 126).Primary(Verb.Talk).When(() => W.Phase == 0)
            .On(Verb.Look, Text("Silas Crake: tall, stooped, in a black coat that has never been rained on. He examines the wreck through a small brass eyeglass, the way a butcher examines a calf."))
            .On(Verb.Talk, TalkCrake)
            .On(Verb.Take, Quip("I'd rather not touch him."))
            .Using("spyglass", LookAtCrake);
    }

    public override void Sync()
    {
        _crake.Visible = W.Phase == 0;
        _pip.Visible = W.Phase < 2;
        if (W.Phase == 2) _bram.PlaceAt(190, 126);
    }

    protected override void Paint(Canvas c)
    {
        int ph = W.Phase;
        Art.Sky(c, 0, 60, ph, 11);
        if (ph == 2) c.Speckle(0, 0, 320, 30, P.Haze, 14, 11);
        c.Poly(P.Indigo, (0, 62), (0, 48), (22, 40), (50, 52), (80, 60), (110, 62));
        c.Poly(P.Slate, (200, 64), (240, 62), (270, 44), (300, 38), (320, 40), (320, 64));
        c.Dither(200, 40, 120, 24, default, P.GrassDark, 3);
        c.Rect(296, 12, 8, 26, P.White); c.Rect(296, 18, 8, 4, P.Red); c.Rect(296, 28, 8, 4, P.Red);
        c.Rect(295, 8, 10, 4, P.Navy); c.Rect(297, 5, 6, 3, P.Navy); c.Rect(296, 12, 1, 26, P.Haze);
        Art.Sea(c, 58, 40, ph);
        // quay
        c.Rect(0, 96, 320, 48, P.Cobble);
        for (int y = 98; y < 144; y += 6)
        {
            c.Rect(0, y, 320, 1, P.StoneDark);
            for (int x = (y / 6 % 2) * 8; x < 320; x += 16) c.Rect(x, y, 1, 6, P.StoneDark);
        }
        c.Speckle(0, 98, 320, 46, P.Stone, 90, 3);
        c.Rect(0, 94, 320, 5, P.StoneLight); c.Rect(0, 98, 320, 1, P.StoneDark);
        for (int i = 0; i < 5; i++) { c.Rect(0, 104 + i * 8, 28 - i * 2, 6, P.StoneLight); c.Rect(0, 109 + i * 8, 28 - i * 2, 2, P.StoneDark); }
        // pier
        c.Rect(36, 88, 66, 36, P.Wood);
        for (int y = 88; y < 124; y += 3) { c.Rect(36, y, 66, 1, P.WoodDark); c.Rect(36 + (y * 7) % 20, y + 1, 1, 2, P.WoodDark); }
        c.Rect(36, 88, 66, 2, P.WoodLight);
        for (int x = 40; x < 100; x += 20) { c.Rect(x, 78, 4, 14, P.WoodDark); c.Rect(x, 78, 4, 2, P.WoodLight); }
        // chandlery
        c.Rect(146, 46, 52, 54, new Color(0x9a, 0xa8, 0x8c));
        for (int y = 48; y < 100; y += 6) c.Rect(146, y, 52, 1, new Color(0x82, 0x90, 0x76));
        c.Rect(146, 46, 3, 54, P.WoodDark); c.Rect(195, 46, 3, 54, P.WoodDark);
        c.Poly(P.RoofDark, (140, 50), (172, 28), (204, 50));
        for (int i = 0; i < 4; i++) c.Line(146 + i * 3, 48 - i * 4, 198 - i * 3, 48 - i * 4, P.Roof);
        c.Rect(150, 54, 14, 20, P.WoodDark); c.Rect(152, 56, 10, 16, ph == 2 ? P.Lamp : P.Glass);
        c.Rect(156, 56, 1, 16, P.WoodDark); c.Rect(152, 62, 10, 1, P.WoodDark);
        c.Rect(166, 66, 24, 34, P.WoodDark); c.Rect(168, 68, 20, 32, new Color(0x2a, 0x6a, 0x5a));
        c.Rect(177, 68, 1, 32, P.WoodDark); c.Disc(184, 86, 1, P.Brass);
        c.Rect(150, 38, 44, 6, P.Brass); c.Frame(150, 38, 44, 6, P.BrassDark);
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
            c.Dither(wx - 3, 44, 24, 20, default, P.Lamp, ph == 2 ? 6 : 3);
            c.Rect(wx - 1, 62, 20, 2, P.WoodLight);
        }
        c.Rect(241, 64, 24, 36, P.WoodDark); c.Rect(243, 66, 20, 34, P.Wood);
        c.Rect(252, 66, 1, 34, P.WoodDark); c.Disc(260, 84, 1, P.Brass);
        c.Rect(240, 62, 26, 3, P.WoodLight);
        // hanging sign
        c.Line(200, 58, 214, 58, P.WoodDark);
        c.Rect(202, 60, 12, 12, P.WoodLight); c.Frame(202, 60, 12, 12, P.WoodDark);
        c.Poly(P.Brass, (205, 70), (207, 63), (210, 63), (212, 70));
        c.Rect(203, 71, 10, 1, P.Teal);
        // notice board
        c.Rect(37, 82, 3, 18, P.WoodDark); c.Rect(54, 82, 3, 18, P.WoodDark);
        c.Rect(33, 66, 28, 20, P.WoodLight); c.Frame(33, 66, 28, 20, P.WoodDark);
        c.Rect(37, 69, 10, 12, P.White); c.Rect(50, 72, 8, 8, new Color(0xe8, 0xdd, 0xb0));
        for (int i = 0; i < 4; i++) c.Rect(38, 71 + i * 3, 8, 1, P.Slate);
        c.Set(38, 69, P.Red);
        // net on the cobbles
        for (int y = 108; y < 122; y += 3) for (int x = 134; x < 162; x += 3) c.Set(x + (y / 3 % 2), y, P.Haze);
        // bollards
        foreach (int bx in new[] { 104, 168, 204, 288 }) { c.Rect(bx, 90, 5, 8, P.StoneDark); c.Rect(bx - 1, 89, 7, 2, P.Stone); }
        // boat hook leaning on the wall
        if (!W.Has("hook") && !W.Flag("hook_taken")) { c.Line(140, 116, 144, 86, P.WoodLight); c.Line(141, 116, 145, 86, P.Wood); c.Poly(P.StoneLight, (143, 86), (148, 85), (148, 90), (146, 90), (146, 88)); }
    }

    public override void Animate(Canvas c, float t)
    {
        if (c.Materials is { } fancy)
        {
            fancy.DrawHarborProps(c, W, t);
            return;
        }
        for (int i = 0; i < 20; i++)
        {
            int x = (int)((i * 41 + t * (6 + i % 4)) % 320);
            int y = 62 + (i * 13) % 30;
            if (((int)(t * 2) + i) % 3 != 0) c.Rect(x, y, 4 + i % 5, 1, W.Phase == 2 ? P.Dusk : P.Foam);
        }
        // wreck of the Gannet, tilting on the reef
        c.Poly(P.WoodDark, (108, 70), (146, 74), (140, 80), (112, 80));
        c.Line(124, 74, 128, 56, P.WoodDark); c.Line(125, 74, 129, 56, P.Wood); c.Line(128, 60, 140, 70, P.Haze);
        c.Rect(104, 78, 46, 2, P.Foam);
        // dinghy, bobbing at the pier
        int bob = (int)(MathF.Sin(t * 1.7f) * 1.5f);
        c.Poly(P.Wood, (46, 78 + bob), (88, 78 + bob), (82, 87 + bob), (54, 87 + bob));
        c.Rect(46, 78 + bob, 42, 2, P.WoodLight); c.Rect(54, 86 + bob, 28, 1, P.WoodDark);
        c.Rect(62, 82 + bob, 18, 1, P.WoodDark);
        if (W.Flag("dinghy_oars")) { c.Line(58, 80 + bob, 74, 90 + bob, P.WoodLight); c.Line(76, 80 + bob, 62, 90 + bob, P.WoodLight); }
        // fish bucket
        c.Poly(P.Stone, (108, 112), (124, 112), (122, 126), (110, 126));
        c.Rect(108, 112, 16, 2, P.StoneLight); c.Rect(109, 117, 14, 1, P.StoneDark);
        for (int i = 0; i < 4; i++) c.Rect(110 + i * 3, 109 - i % 2, 2, 4, new Color(0xb8, 0xc7, 0xd6));
        // rope coil
        if (!W.Has("rope") && !W.Flag("rope_taken"))
        {
            var tan = new Color(0xb0, 0x8a, 0x55);
            c.Ellipse(90, 109, 8, 4, P.SandDark); c.Ellipse(90, 109, 6, 3, tan); c.Ellipse(90, 109, 3, 1, P.Wood);
            c.Line(96, 110, 102, 114, tan);
        }
        // the kite
        if (!W.Flag("kite_free"))
        {
            float sway = MathF.Sin(t * 3) * 2;
            c.Poly(P.Red, (208, 44), (214, 50 + (int)sway), (208, 58), (202, 50 - (int)sway));
            c.Line(208, 44, 208, 58, P.White);
            for (int i = 0; i < 5; i++) c.Rect(207 + (int)(MathF.Sin(t * 5 + i) * 2), 58 + i * 3, 2, 2, i % 2 == 0 ? P.Yellow : P.Red);
        }
        // chimney smoke
        for (int i = 0; i < 7; i++)
        {
            float k = (t * 0.6f + i * 0.15f) % 1f;
            c.Disc(274 + (int)(MathF.Sin(t + i) * 3 + k * 9), 8 - (int)(k * 8), 2 + (int)(k * 2), P.Haze);
        }
        for (int i = 0; i < 3; i++)
        {
            int bx = (int)((t * (10 + i * 3) + i * 90) % 340) - 10, by = 24 + i * 9 + (int)(MathF.Sin(t * 2 + i) * 2);
            bool up = ((int)(t * 4) + i) % 2 == 0;
            c.Line(bx - 3, by + (up ? -1 : 1), bx, by, P.Ink); c.Line(bx, by, bx + 3, by + (up ? -1 : 1), P.Ink);
        }
    }

    public override IEnumerable<IWait> Enter(bool first)
    {
        if (first && W.Phase == 0)
        {
            yield return W.Narrate("BRINEWICK HARBOR. The fog's gone, and the morning shows what the night did: out on Wreck Reef, the Gannet lies on her side, and half the village stands on the quay looking at her.");
            yield return W.Say(Wren, "Everyone's here. Somebody must have seen something.");
        }
    }

    // ---- scripts ---------------------------------------------------------------

    private IEnumerable<IWait> NoticeBoard()
    {
        yield return W.Narrate("PARISH NOTICES. 'FISHING SMACK GANNET ASHORE ON WRECK REEF. All hands saved, thanks be. Anyone with news, see Keeper Pell.'");
        yield return W.Narrate("Underneath, in smart copperplate: 'Salvage enquiries: Mr S. Crake, Crake & Daughter, at the Drowned Bell. Generous terms.' Underneath that, in crayon: 'Pip says he's a rat.'");
    }

    private IEnumerable<IWait> TakeRope()
    {
        W.AddItem("rope"); W.Set("rope_taken");
        W.Award(3, "rope");
        yield return W.Narrate("You haul the mooring rope onto your shoulder. It's tarry and heavy, and it smells of old adventures.");
    }

    private IEnumerable<IWait> TakeHook()
    {
        W.AddItem("hook"); W.Set("hook_taken");
        W.Award(3, "hook");
        yield return W.Narrate("You take the boat hook. Long enough to reach most things, if you don't mind looking like a toll collector.");
    }

    private IEnumerable<IWait> FillBucket()
    {
        W.RemoveItem("bucket");
        W.AddItem("bucket_full");
        W.Award(3, "bucket_filled");
        yield return W.Narrate("You dip the bucket over the quay edge and haul it up, heavy with cold seawater.");
    }

    private IEnumerable<IWait> FreeKite()
    {
        yield return W.Narrate("You stretch the boat hook up to the sign and gently lift the kite off its bracket. It drifts down into your hands.");
        W.Set("kite_free");
        W.Award(7, "kite");
        yield return W.Do(PipThanks());
    }

    private IEnumerable<IWait> PipThanks()
    {
        yield return W.Say(_pip, "My kite! You got my kite!");
        yield return W.Say(Wren, "It's a bit crumpled.");
        yield return W.Say(_pip, "It's still the best kite in Brinewick. I'll tell you something good, 'cos you're not like the others.");
        yield return W.Say(_pip, "Mr Crake dropped his room key by the pump, when he came back from looking at the wreck. Well. I helped him drop it, since he kicked Pilchard.");
        W.AddItem("roomkey");
        W.Set("got_roomkey");
        W.Award(5, "roomkey");
        yield return W.Narrate("Pip presses a small iron key into your hand: ROOM 2.");
        yield return W.Say(_pip, "Mind he doesn't see you. He's really got a thing about his room.");
    }

    private IEnumerable<IWait> Wreck()
    {
        yield return W.Narrate("Through the glass: the Gannet's deck, sprung planks, a tangle of nets. And her bows point east, toward Gannet Point, as if she'd been steering for the dark and not away from it.");
        yield return W.Say(Wren, "She wasn't off course. She was following something.");
    }

    private IEnumerable<IWait> LookAtCrake()
    {
        yield return W.Narrate("You raise the spyglass casually. Crake's glossy boots are crusted white to the ankle with dried salt, and a tidy tin of lamp oil sits in his coat pocket: CRAKE & DAUGHTER, MARINE SUPPLY.");
        yield return W.Say(Wren, "For a man who's never been aboard anything, he's very salty.");
        W.Award(3, "crake_boots");
    }

    private IEnumerable<IWait> DinghyLook()
    {
        string s = "Bram's dinghy, Dogwatch: eight feet of tarred clinker, the colour of a very old pudding.";
        if (!W.Flag("dinghy_oars") && !W.Flag("dinghy_bung")) s += " She has no oars and the bung hole gapes like a mouth.";
        else if (!W.Flag("dinghy_oars")) s += " The bung's in, but there are no oars.";
        else if (!W.Flag("dinghy_bung")) s += " Her oars are shipped, but the bung hole gapes.";
        else s += " Oars shipped, bung in. She's ready.";
        yield return W.Narrate(s);
    }

    private IEnumerable<IWait> FitOars()
    {
        if (W.Flag("dinghy_oars")) { yield return W.Say(Wren, "Oars are shipped already."); yield break; }
        W.RemoveItem("oars");
        W.Set("dinghy_oars");
        yield return W.Narrate("You slot Alf Dibble's oars into the rowlocks. They fit as if they'd always been there.");
        yield return W.Do(CheckDinghy());
    }

    private IEnumerable<IWait> FitBung()
    {
        if (W.Flag("dinghy_bung")) { yield return W.Say(Wren, "The bung's in."); yield break; }
        W.RemoveItem("cork");
        W.Set("dinghy_bung");
        yield return W.Narrate("You wedge the big cork into the bung hole and thump it home with your fist. A few drips. Then none.");
        yield return W.Do(CheckDinghy());
    }

    private IEnumerable<IWait> CheckDinghy()
    {
        if (W.Flag("dinghy_oars") && W.Flag("dinghy_bung") && !W.Flag("dinghy_ready"))
        {
            W.Set("dinghy_ready");
            W.Award(8, "dinghy_ready");
            yield return W.Say(_bram, "Well, I'll be. She floats and she'll row. Take her, lamplighter, and mind the Point.");
            yield return W.Narrate("The Dogwatch is ready to sail. (Use the dinghy to row out to the sea chart.)");
        }
    }

    private IEnumerable<IWait> Row()
    {
        if (!W.Flag("dinghy_ready"))
        {
            yield return W.Say(Wren, !W.Flag("dinghy_oars") && !W.Flag("dinghy_bung")
                ? "No oars and a hole in the bottom. She'd go nowhere, and then down."
                : (!W.Flag("dinghy_oars") ? "Nothing to row with." : "I'd sink before I'd left the quay. She needs a bung."));
            yield break;
        }
        yield return W.Narrate(W.Phase == 2 ? "You cast off in the teeth of the storm. The harbor lights shrink behind you." : "You cast off and push out onto the water.");
        yield return W.Do(W.GoTo("chart", 160, 100));
    }

    private IEnumerable<IWait> TalkBram()
    {
        if (W.Phase == 2)
        {
            yield return W.Say(_bram, "You're going out in THAT? You're a braver girl than your yellow coat suggests.");
            yield return W.Say(_bram, "Row for the east side of the Point and keep her bow to the swell. Tamsin's lamp is behind you. Aim for the dark.");
            yield break;
        }
        yield return W.Do(Dialogue("Never mind.", () => Say(_bram, "Talk to Maud. Mind the rocks. And never trust a seagull."),
            T("What happened to the Gannet?", Gannet, once: true),
            T("Could I borrow a boat?", Boat, once: true),
            T("Could I have a sardine?", Sardine, () => W.Flag("dinghy_trouble"), once: true),
            T("What do you make of Mr Crake?", AboutCrake, () => W.Flag("crake_met"), once: true)));
    }

    private IEnumerable<IWait> Say(Actor a, string s) { yield return W.Say(a, s); }

    private IEnumerable<IWait> Gannet()
    {
        yield return W.Say(_bram, "Dunstan Oakes' boat, on the reef at three. He's as good a seaman as any in Brinewick. Knows every rock.");
        yield return W.Say(_bram, "Says he saw a light off the Point, bright as a lamp. I said, there's no light off the Point. Hasn't been since Josiah Pell's day.");
        yield return W.Say(_bram, "A man steers for a light, he steers for a light. That's all a light's for.");
    }

    private IEnumerable<IWait> Boat()
    {
        yield return W.Say(Wren, "I need to get out to the reef, maybe the Point. Could I borrow the Dogwatch?");
        yield return W.Say(_bram, "Eh? You can borrow her and welcome. But she's got no oars; mine went to the bottom, and Alf Dibble's were the only good pair in the village, hanging in his widow's shop.");
        yield return W.Say(_bram, "And she's sprung her bung. Leaks like a colander. Want a bung? Ask Maud. She's got a cellar full of corks.");
        W.Set("dinghy_trouble");
        W.Award(3, "dinghy_trouble");
    }

    private IEnumerable<IWait> Sardine()
    {
        yield return W.Say(_bram, "Sardines? Well, you did return my pipe. One. Not a bite more. Give her a good fish, and a seal'll do anything.");
        W.AddItem("fish");
        W.Award(4, "fish");
        yield return W.Narrate("Bram hands you a sardine, and then watches you very closely until you've put it away.");
    }

    private IEnumerable<IWait> AboutCrake()
    {
        yield return W.Say(_bram, "That one? Never bought a fish in his life, and yet his boots are salt to the knee and he never loses his smile. A man who wears wet boots dry is hiding a boat.");
    }

    private IEnumerable<IWait> TalkPip()
    {
        yield return W.Do(Dialogue("See you, Pip.", () => Say(_pip, "Bye! Don't tell Maud I told you."),
            T("What's the matter, Pip?", PipProblem, () => !W.Flag("kite_free"), once: true),
            T("Did you see anything last night?", PipSaw, once: true),
            T("What do you know about the tides?", PipTides, once: true),
            T("About that key...", () => Say(_pip, "Shh! Not so loud! Use it quick and put it back."), () => W.Flag("got_roomkey"), once: true)));
    }

    private IEnumerable<IWait> PipProblem()
    {
        yield return W.Say(_pip, "My kite! It got stuck on the tavern sign. It's the best kite in Brinewick and Maud says she'll hang me from the sign if I go up after it.");
        yield return W.Say(_pip, "If you got it down, I'd tell you something worth knowing.");
    }

    private IEnumerable<IWait> PipSaw()
    {
        yield return W.Say(_pip, "I was out on the quay at midnight, listening for ghosts. I saw a lantern go out to the Point in a boat. Red in front, white behind. Like a toad's eye.");
        yield return W.Say(_pip, "And Jory Mulch rows out there every night. He's Mr Crake's man. Big, slow, and a bit soft in the head. Mostly he eats.");
        W.Set("jory_clue");
        W.Award(3, "jory_clue");
    }

    private IEnumerable<IWait> PipTides()
    {
        yield return W.Say(_pip, "Low water's at three. Then the cove goes all the way out, and you can walk right into the cave. Don't go in without a light, though. It's dark as a cow's inside.");
        yield return W.Say(_pip, "And never row to the Point on the ebb. The race'll take your boat and your hat.");
    }

    private IEnumerable<IWait> TalkCrake()
    {
        yield return W.Do(Dialogue("Good day, Mr Crake.", () => Say(_crake, "Good day, Miss Wren. Do mind the cobbles."),
            T("Who are you?", WhoCrake, once: true),
            T("Dreadful about the Gannet.", AboutWreck, once: true),
            T("Seen anything odd lately?", Odd, once: true)));
    }

    private IEnumerable<IWait> WhoCrake()
    {
        W.Set("crake_met");
        W.Award(2, "crake_met");
        yield return W.Say(_crake, "Silas Crake, of Crake and Daughter, Salvage and Marine Assurance. I have an office in Falmouth, and a lodging at the Bell, and a great fondness for villages in distress.");
        yield return W.Say(Wren, "Crake and Daughter. Where's the daughter?");
        yield return W.Say(_crake, "Away. Much away.");
    }

    private IEnumerable<IWait> AboutWreck()
    {
        yield return W.Say(_crake, "A tragedy. A pity. And, to be practical, an opportunity. The village can't afford to raise a smack from Wreck Reef, but my firm can. I've already put in a bid.");
        yield return W.Say(Wren, "You've been quick off the mark.");
        yield return W.Say(_crake, "In my trade, the early bird gets the wreck.");
    }

    private IEnumerable<IWait> Odd()
    {
        yield return W.Say(Wren, "Did you see a light off Gannet Point last night?");
        yield return W.Narrate("For half a second, Crake's smile freezes. Then it thaws.");
        yield return W.Say(_crake, "A light off the Point? On this coast, Miss Wren? There's a lighthouse. Surely that's the only light worth steering for. Maybe the poor captain saw a star.");
        yield return W.Say(Wren, "That's an odd thing to say.");
        yield return W.Say(_crake, "I'm an odd sort of man. Good day to you.");
        W.Award(2, "crake_odd");
    }
}

/// <summary>Dibble's Chandlery: ropes, lanterns, and the widow of the Brinewick Bell's keeper.</summary>
public sealed class ChandleryRoom : Room
{
    private readonly Actor _dibble;

    public ChandleryRoom(World w) : base(w, "chandlery", "Dibble's Chandlery")
    {
        YFar = 102; YNear = 140; ScaleFar = 0.9f; ScaleNear = 1.1f;
        Walk.Add(10, 104, 306, 36).Block(180, 104, 100, 14);

        _dibble = new Actor("dibble", "Mrs Dibble", Sprites.Person(Sprites.DibbleLook), Voices.Dibble) { X = 236, Y = 100, FaceLeft = true, SpriteScale = 1.2f };
        Actors.Add(_dibble);

        ExitSpot("door", "door to the harbor", 20, 56, 30, 48, 36, 110, "harbor", 178, 108);

        Spot("dibble", "Mrs Dibble", 222, 56, 28, 44, 210, 112).Primary(Verb.Talk)
            .On(Verb.Look, Text("Mabel Dibble, who has sold rope and regret to Brinewick for forty years. Little round spectacles, a bun like a ship's bell, and a way of looking at you as though you've been put on the wrong shelf."))
            .On(Verb.Talk, TalkDibble)
            .On(Verb.Take, Quip("Unwise."))
            .Giving("blotter", ShowBlotter)
            .Using("blotter", ShowBlotter);

        Spot("lanterns", "lanterns", 70, 14, 110, 46, 120, 108)
            .On(Verb.Look, Text("Row upon row of tin lanterns hanging from the beams. Clear glass for the harbor, green for starboard. The red shelf is empty, with a handwritten 'SOLD OUT' propped against the dust."))
            .On(Verb.Take, Quip("Mrs Dibble sells those. I'd have to pay."));

        Spot("helmet", "diving helmet", 54, 80, 24, 24, 66, 112)
            .On(Verb.Look, Text("A brass diving helmet, sitting on the counter with a begonia in it. Mrs Dibble's late husband's. She says it 'has seen things'."))
            .On(Verb.Take, Quip("It's heavier than Wren, and it'd smell of begonia."));

        Spot("oars", "pair of oars", 96, 50, 16, 52, 112, 112).When(() => !W.Flag("oars_got"))
            .On(Verb.Look, Text("A pair of long oars hung on pegs by the door, scrubbed pale as bone. A tag on each: ALF D. A little brass plate beneath them: DO NOT TOUCH."))
            .On(Verb.Take, () => OarsAsk());

        Spot("clapper_shelf", "dusty shelf", 126, 56, 30, 18, 140, 108).When(() => !W.Flag("clapper_got"))
            .On(Verb.Look, Text("A shelf of keepsakes. Between a ship in a bottle and a stuffed puffin sits a heavy iron bell clapper on a leather loop, polished by someone who couldn't bear to throw it away."))
            .On(Verb.Take, () => ClapperAsk());

        Spot("barrel", "pickle barrel", 276, 82, 28, 26, 270, 116)
            .On(Verb.Look, Text("A barrel of pickled something. The label says 'PICKLES (MOSTLY)'. Mrs Dibble has never said what the rest of it is."))
            .On(Verb.Take, Quip("I'm not tempted."));

        Spot("model", "model ship", 262, 44, 40, 30, 274, 116)
            .On(Verb.Look, Text("A model of the Mary Alder in a glass case, every rope perfect. 'Alf made it the winter before he died,' Mrs Dibble says, if you ask."));

        Spot("ropes", "coils of rope", 12, 76, 36, 30, 30, 114)
            .On(Verb.Look, Text("Hemp, manila, tarred, plain: every kind of rope there is, in coils taller than you. None of it for free."))
            .On(Verb.Take, Quip("Mrs Dibble would charge me by the fathom."));
    }

    public override void Sync() { _dibble.Visible = true; }

    protected override void Paint(Canvas c)
    {
        c.Rect(0, 0, 320, 102, P.WoodDark);
        for (int x = 0; x < 320; x += 14) { c.Rect(x, 0, 13, 102, P.Shade(P.Wood, 0.85f)); c.Rect(x + 13, 0, 1, 102, P.WoodDark); }
        c.Dither(0, 0, 320, 102, default, P.Ink, 3);
        Art.Planks(c, 102, 42);
        // beams
        c.Rect(0, 0, 320, 8, P.WoodDark); c.Rect(0, 8, 320, 1, P.Ink);
        // door
        c.Rect(20, 56, 30, 48, P.WoodDark); c.Rect(23, 59, 24, 45, new Color(0x2a, 0x6a, 0x5a));
        c.Rect(34, 59, 1, 45, P.WoodDark); c.Disc(43, 84, 1, P.Brass);
        c.Dither(23, 59, 24, 45, default, P.Fog, 3);
        // rope coils
        for (int i = 0; i < 3; i++) { c.Ellipse(30, 86 + i * 8, 15, 5, i % 2 == 0 ? P.SandDark : new Color(0xb0, 0x8a, 0x55)); c.Ellipse(30, 86 + i * 8, 5, 2, P.WoodDark); }
        // counter
        c.Rect(46, 98, 260, 6, P.WoodLight);
        // lanterns hanging
        for (int row = 0; row < 3; row++)
            for (int i = 0; i < 9; i++)
            {
                int lx = 72 + i * 12 + (row % 2) * 6, ly = 14 + row * 15;
                c.Line(lx + 3, 8, lx + 3, ly, P.Ink);
                var glass = row == 2 ? P.Dusk : (i % 3 == 0 ? new Color(0x4a, 0x9a, 0x6a) : P.Glass);
                c.Rect(lx, ly, 7, 9, glass); c.Frame(lx, ly, 7, 9, P.StoneDark); c.Rect(lx + 1, ly - 2, 5, 2, P.StoneDark);
            }
        c.Rect(70, 56, 112, 3, P.WoodLight);
        // diving helmet on the counter
        c.Disc(66, 90, 10, P.Brass); c.Disc(66, 90, 8, P.BrassDark); c.Rect(60, 88, 12, 6, P.Glass); c.Rect(59, 99, 14, 3, P.Brass);
        c.Poly(P.Grass, (64, 84), (70, 76), (74, 84), (68, 86));
        // oars on pegs
        if (!W.Flag("oars_got")) { c.Line(103, 54, 105, 102, P.WoodLight); c.Line(108, 54, 110, 102, P.WoodLight); c.Poly(P.Wood, (101, 98), (107, 98), (106, 104), (102, 104)); }
        // keepsake shelf
        c.Rect(126, 70, 34, 3, P.WoodLight);
        c.Poly(P.Glass, (130, 68), (146, 68), (146, 58), (130, 58)); c.Line(132, 66, 144, 60, P.Ink); c.Rect(150, 62, 8, 7, P.White);
        // model ship case
        c.Rect(262, 44, 40, 30, P.Glass); c.Frame(262, 44, 40, 30, P.BrassDark);
        c.Poly(P.WoodDark, (266, 66), (298, 66), (294, 72), (270, 72)); c.Line(282, 66, 282, 48, P.WoodDark); c.Poly(P.White, (283, 50), (296, 62), (283, 62));
        Art.Barrel(c, 276, 84, 28, 24);
    }

    public override void AnimateFront(Canvas c, float t)
    {
        c.Rect(180, 92, 104, 6, P.WoodLight); c.Rect(180, 98, 104, 14, P.Wood);
        for (int x = 180; x < 284; x += 13) { c.Rect(x, 100, 11, 10, P.Shade(P.Wood, 0.85f)); c.Frame(x, 100, 11, 10, P.WoodDark); }
        c.Rect(180, 112, 104, 3, P.WoodDark);
        c.Rect(198, 86, 8, 6, P.Haze); c.Rect(240, 84, 12, 8, P.White);
    }

    public override IEnumerable<IWait> Enter(bool first)
    {
        if (first) yield return W.Narrate("DIBBLE'S CHANDLERY. It smells of tar, hemp and paraffin, and every inch of ceiling is hung with something swinging.");
    }

    private IEnumerable<IWait> OarsAsk()
    {
        if (W.Flag("dibble_shown")) yield break;
        yield return W.Say(_dibble, "Those oars? My Alf's. He rowed to the bell post in them for thirty-one years. They're not for sale, dear, and they're not for lending.");
        yield return W.Say(Wren, "Even if I could prove who stole the bell?");
        yield return W.Say(_dibble, "Bring me that, and you can have them with my blessing. And the other thing. Mind, I won't be fooled.");
    }

    private IEnumerable<IWait> ClapperAsk()
    {
        if (W.Flag("dibble_shown")) yield break;
        yield return W.Say(_dibble, "Don't you touch that. It's all I have left of the bell. The thieves took the bell and left the clapper in the sand, because it's the bell that fetches the money.");
        yield return W.Say(_dibble, "If you ever bring the bell home, you'll have it back. Not before.");
    }

    private IEnumerable<IWait> ShowBlotter()
    {
        if (!W.Flag("ledger_read"))
        {
            yield return W.Say(_dibble, "That's a sheet of blotting paper, dear. I sell it by the quire. It's no good to me backwards.");
            yield break;
        }
        if (W.Flag("dibble_shown")) { yield return W.Say(_dibble, "You've shown me already, dear. I've not stopped looking at it since."); yield break; }
        W.Set("dibble_shown");
        yield return W.Say(Wren, "Mrs Dibble, I held this up to a mirror. It's from Mr Crake's desk. Read it.");
        yield return W.Narrate("Mrs Dibble takes the blotter. Her spectacles flash. Her lips move: 'Gannet... 3 a.m... J.M. on the lamp... bell in the cove cave till Friday...'");
        yield return W.Say(_dibble, "That's Crake's hand. I've sold him enough ink to know it. My Alf's bell. Stolen, cut off its post with a saw, and hidden in a cave.");
        yield return W.Say(_dibble, "Twenty years. TWENTY YEARS I've polished that clapper, waiting for someone to ask me for it.");
        W.AddItem("clapper"); W.AddItem("oars");
        W.Set("clapper_got"); W.Set("oars_got");
        W.Award(10, "clapper");
        W.Award(8, "oars");
        yield return W.Narrate("Mrs Dibble takes down the clapper and the oars, and presses both into your arms.");
        yield return W.Say(_dibble, "Take them. You bring that bell home, and you hang that man.");
    }

    private IEnumerable<IWait> TalkDibble()
    {
        yield return W.Do(Dialogue("Thank you, Mrs Dibble.", () => Say("Mind the step on your way out. It's seen off better than you."),
            T("Tell me about the Brinewick Bell.", BellStory, once: true),
            T("Sell anything unusual lately?", Unusual, once: true),
            T("Could I borrow your husband's oars?", () => OarsAsk(), () => W.Flag("bell_story") && !W.Flag("dibble_shown"), once: true),
            T("Show her the blotter.", ShowBlotter, () => W.Has("blotter") && !W.Flag("dibble_shown"))));
    }

    private IEnumerable<IWait> Say(string line) { yield return W.Say(_dibble, line); }

    private IEnumerable<IWait> BellStory()
    {
        yield return W.Say(_dibble, "My Alf was the bell-keeper for thirty-one years. Every low water, out he'd row to the post on Wreck Reef with a pot of grease and a pair of oars. A great round bell of Cornish bronze, rung by the swell.");
        yield return W.Say(_dibble, "You'd hear it in the thickest fog from here to the Point. Not one ship lost on that reef in my lifetime. Then one winter morning: no bell. The post cut through with a saw, and the clapper lying in the sand.");
        yield return W.Say(_dibble, "Crake and Daughter opened the very week after. Funny, that.");
        W.Set("bell_story");
        W.Award(3, "bell_story");
    }

    private IEnumerable<IWait> Unusual()
    {
        yield return W.Say(_dibble, "Now you mention it. Mr Crake bought every last pane of red glass I had, and six bolts of lamp wick, all in a week. 'Marine signalling', he said. I thought: you don't signal with red. You warn with red.");
        W.Set("red_glass_clue");
        W.Award(3, "red_glass");
    }
}

/// <summary>The Drowned Bell: Maud's chowder, Pilchard's bar, and the stairs to Crake's room.</summary>
public sealed class TavernRoom : Room
{
    private readonly Actor _maud, _cat, _dunstan;

    public TavernRoom(World w) : base(w, "tavern", "The Drowned Bell")
    {
        YFar = 100; YNear = 140; ScaleFar = 0.9f; ScaleNear = 1.1f;
        Walk.Add(10, 104, 306, 36).Block(92, 104, 56, 18);

        _maud = new Actor("maud", "Maud", Sprites.Person(Sprites.MaudLook), Voices.Maud) { X = 236, Y = 98, FaceLeft = true, SpriteScale = 1.25f };
        _cat = new Actor("pilchard", "Pilchard", Sprites.Cat(), P.White) { X = 196, Y = 85, SpriteScale = 1.2f };
        _dunstan = new Actor("dunstan", "Dunstan", Sprites.Person(Sprites.DunstanLook), Voices.Dunstan) { X = 160, Y = 124, SpriteScale = 1.1f };
        Actors.Add(_maud); Actors.Add(_cat); Actors.Add(_dunstan);

        ExitSpot("door", "door to the harbor", 62, 50, 28, 52, 76, 108, "harbor", 252, 108);

        Spot("stairs_up", "stairs to the rooms", 276, 14, 40, 88, 292, 108)
            .On(Verb.Look, () => W.Flag("crake_room_open")
                ? Narr("The stairs to the rooms above, creaking under their own weight. Room 2 is unlocked.")
                : Narr("A narrow stair climbing to the guests' rooms. A sign: GUESTS ONLY. ROOM 2 IS MR CRAKE'S. DON'T."))
            .On(Verb.Use, GoUp).Primary(Verb.Use)
            .On(Verb.Open, GoUp)
            .Using("roomkey", UnlockRoom);

        Spot("maud", "Maud", 222, 56, 28, 40, 226, 108).Primary(Verb.Talk)
            .On(Verb.Look, Text("Maud Pargeter, landlady of the Drowned Bell. Broad of shoulder, broader of heart, and she can hear a sailor lie through a closed door."))
            .On(Verb.Talk, TalkMaud)
            .On(Verb.Take, Quip("Unwise."));

        Spot("cat", "Pilchard", 182, 66, 28, 16, 196, 108)
            .On(Verb.Look, Text("Pilchard, back on the bar and acting as if she'd never left. A purr like a small, damp engine."))
            .On(Verb.Talk, Quip("Good girl. Don't ever do that again."))
            .On(Verb.Take, Quip("She's got her paws on the bar and her whole life in order. I'll leave her."));

        Spot("dunstan", "Dunstan Oakes", 146, 96, 24, 32, 140, 126).Primary(Verb.Talk)
            .On(Verb.Look, Text("Dunstan Oakes, skipper of the Gannet: a big, grey-bearded man with a bandaged hand, a blanket round his shoulders, and the look of a man who hasn't blinked since three o'clock."))
            .On(Verb.Talk, TalkDunstan)
            .On(Verb.Take, Quip("He's been through enough."));

        Spot("fireplace", "fireplace", 8, 36, 48, 66, 34, 108)
            .On(Verb.Look, Text("A cheerful fire. Somebody's hung their socks to dry in front of it, which seems optimistic."))
            .On(Verb.Use, Quip("I'm warm enough. Besides, that's Maud's good fire."));

        Spot("window", "window", 100, 28, 30, 30, 114, 106)
            .On(Verb.Look, () => Narr(W.Phase == 2 ? "Rain hammers the glass in handfuls." : "Beyond the glass, the harbor, and somebody's wet washing."));

        Spot("menu", "chalkboard", 136, 30, 32, 30, 152, 106)
            .On(Verb.Look, Text("TODAY: Chowder.\nTOMORROW: Chowder.\nTHE DAY AFTER: Ask.\n(Underlined three times: NO CREDIT FOR MR CRAKE.)"));

        Spot("table", "table", 98, 98, 44, 24, 120, 130)
            .On(Verb.Look, Text("A round table with a half-finished game of dominoes. Whoever was winning left in a hurry when the Gannet went on the reef."));

        Spot("bottles", "shelf of bottles", 168, 14, 104, 52, 220, 106)
            .On(Verb.Look, Text("Rows of dusty bottles, most hand-labelled. 'Maud's Cough Cure (do NOT use as a cough cure).' 'Sloe gin (do NOT wave at Bram).'"))
            .On(Verb.Take, () => Say(_maud, "Oi! Pay first, take after. Ask me nicely and you may get one."));

        Spot("bar", "bar", 150, 78, 120, 24, 196, 108)
            .On(Verb.Look, Text("A long, scarred bar, polished by generations of elbows."))
            .On(Verb.Use, Quip("A drink would be lovely. But a lamp won't light itself."));

        Spot("lantern", "lantern", 204, 6, 22, 26, 214, 106)
            .On(Verb.Look, Text("A hanging lantern, the warm heart of the room."))
            .On(Verb.Take, Quip("I'd need Maud's permission. And a ladder."));
    }

    public override void Sync()
    {
        _maud.Visible = true; _cat.Visible = true;
        _dunstan.Visible = W.Phase < 2;
    }

    protected override void Paint(Canvas c)
    {
        c.Rect(0, 0, 320, 100, P.WoodDark);
        for (int x = 0; x < 320; x += 12)
        {
            c.Rect(x, 0, 11, 100, P.Wood);
            c.Rect(x + 10, 0, 1, 100, P.WoodDark);
            c.Rect(x + 3, 0, 1, 100, P.Shade(P.Wood, 0.85f));
        }
        c.Rect(0, 62, 320, 3, P.WoodDark); c.Rect(0, 62, 320, 1, P.WoodLight);
        c.Dither(0, 0, 320, 100, default, P.Ink, 3);
        Art.Planks(c, 100, 44);
        c.Rect(6, 34, 52, 68, P.Stone); c.Rect(6, 34, 52, 6, P.StoneLight);
        for (int y = 42; y < 100; y += 8) c.Rect(6, y, 52, 1, P.StoneDark);
        c.Rect(14, 48, 36, 52, P.Ink);
        c.Rect(16, 98, 32, 3, P.StoneDark);
        c.Rect(2, 30, 60, 5, P.WoodLight); c.Rect(2, 30, 60, 1, P.White);
        c.Line(10, 44, 54, 44, P.Haze);
        c.Rect(18, 44, 3, 6, P.Red); c.Rect(30, 44, 3, 6, P.Teal); c.Rect(42, 44, 3, 6, P.Yellow);
        c.Rect(62, 50, 28, 52, P.WoodDark); c.Rect(65, 53, 22, 49, P.Wood);
        c.Rect(75, 53, 1, 49, P.WoodDark); c.Rect(65, 70, 22, 1, P.WoodDark); c.Disc(84, 80, 1, P.Brass);
        c.Dither(66, 54, 20, 46, default, P.Fog, 2);
        Art.Window(c, 100, 26, 30, 30, W.Phase);
        c.Rect(134, 28, 36, 34, P.WoodLight); c.Rect(136, 30, 32, 30, P.Ink);
        for (int i = 0; i < 5; i++) c.Rect(139, 34 + i * 5, 14 + (i * 7) % 12, 1, P.White);
        // bottle shelves
        c.Rect(168, 14, 104, 56, P.WoodDark);
        foreach (int sy in new[] { 32, 54 })
        {
            c.Rect(168, sy + 12, 104, 3, P.WoodLight);
            for (int x = 172; x < 268; x += 7)
            {
                var col = ((x / 7) % 4) switch { 0 => P.Sea, 1 => P.GrassLight, 2 => P.Amber, _ => P.Red };
                int h = 8 + (x / 7) % 3 * 2;
                c.Rect(x, sy + 12 - h, 4, h, col); c.Rect(x + 1, sy + 12 - h - 3, 2, 3, col); c.Rect(x + 1, sy + 12 - h + 1, 1, h - 2, P.White);
            }
        }
        c.Rect(168, 14, 104, 2, P.WoodLight);
        // stairs up on the right
        c.Rect(276, 14, 40, 88, P.WoodDark); c.Rect(280, 18, 32, 84, P.Ink);
        for (int i = 0; i < 8; i++) { c.Rect(280 + i * 3, 96 - i * 10, 32 - i * 3, 4, P.WoodLight); c.Rect(280 + i * 3, 100 - i * 10, 32 - i * 3, 2, P.WoodDark); }
        c.Rect(274, 12, 44, 4, P.WoodLight);
        c.Ellipse(300, 106, 14, 4, P.Wood);
    }

    public override void AnimateFront(Canvas c, float t)
    {
        if (c.Materials is not null) return;
        c.Rect(150, 84, 122, 5, P.WoodLight); c.Rect(150, 89, 122, 15, P.Wood);
        for (int x = 150; x < 272; x += 17) { c.Rect(x, 91, 15, 11, P.Shade(P.Wood, 0.85f)); c.Frame(x, 91, 15, 11, P.WoodDark); }
        c.Rect(150, 102, 122, 3, P.WoodDark);
        foreach (int mx in new[] { 216, 250 }) { c.Rect(mx, 78, 5, 6, P.Haze); c.Rect(mx, 78, 5, 1, P.White); c.Rect(mx + 5, 79, 2, 3, P.Haze); }
        c.Ellipse(120, 112, 21, 6, P.WoodLight); c.Ellipse(120, 111, 19, 5, P.Wood);
        c.Rect(118, 113, 5, 9, P.WoodDark);
        c.Rect(112, 108, 4, 2, P.White); c.Rect(122, 109, 4, 2, P.White); c.Rect(117, 111, 4, 2, P.Ink);
        c.Ellipse(98, 122, 6, 2, P.WoodDark); c.Ellipse(142, 122, 6, 2, P.WoodDark);
    }

    public override void Animate(Canvas c, float t)
    {
        if (c.Materials is not null)
        {
            float flicker = 0.14f + (MathF.Sin(t * 9) + MathF.Sin(t * 13)) * 0.035f;
            FancyArt.Glow(c, 36, 91, 72, 46, P.Amber, flicker);
            FancyArt.Glow(c, 114, 103, 13, 19, P.Lamp, flicker * 0.8f);
            return;
        }
        for (int i = 0; i < 6; i++)
        {
            float h = 14 + 8 * MathF.Sin(t * 9 + i * 1.7f) + (i % 3) * 3;
            int fx = 18 + i * 5;
            c.Poly(P.Ember, (fx - 3, 98), (fx + 3, 98), (fx, 98 - (int)h));
            c.Poly(P.Amber, (fx - 2, 98), (fx + 2, 98), (fx, 98 - (int)(h * 0.7f)));
            c.Poly(P.Lamp, (fx - 1, 98), (fx + 1, 98), (fx, 98 - (int)(h * 0.4f)));
        }
        c.Rect(16, 96, 32, 4, P.WoodDark);
        c.Dither(0, 20, 110, 84, default, P.Amber, 2 + (int)(MathF.Sin(t * 11) + 1));
        c.Dither(180, 4, 70, 60, default, P.Lamp, 1);
        c.Rect(214, 0, 1, 10, P.Ink); c.Rect(208, 10, 14, 12, P.Lamp); c.Frame(208, 10, 14, 12, P.BrassDark);
        c.Rect(207, 8, 16, 3, P.BrassDark);
    }

    public override IEnumerable<IWait> Enter(bool first)
    {
        if (first)
            yield return W.Narrate("THE DROWNED BELL. The tavern smells of woodsmoke, chowder and wet dog. In the corner, a big grey-bearded man in a blanket stares into the fire as though it had insulted him.");
    }

    private IEnumerable<IWait> Say(Actor a, string line) { yield return W.Say(a, line); }

    private IEnumerable<IWait> GoUp()
    {
        if (W.Flag("crake_room_open")) { yield return W.Do(W.GoTo("crakeroom", 70, 116)); yield break; }
        yield return W.Narrate("You put a foot on the first stair. It creaks like a gull.");
        yield return W.Say(_maud, "Guests only, love. And Mr Crake's room is locked. Always. And no, I haven't a spare, I've a very good memory.");
    }

    private IEnumerable<IWait> UnlockRoom()
    {
        if (W.Flag("crake_room_open")) { yield return W.Say(Wren, "It's unlocked already."); yield break; }
        yield return W.Narrate("You glance at Maud. She's polishing a mug with great attention to its inside.");
        W.RemoveItem("roomkey");
        W.Set("crake_room_open");
        W.Award(5, "crake_room_open");
        yield return W.Narrate("You creep up the stairs and ease Room 2's lock open with Pip's key. The door swings gently inward.");
        yield return W.Do(W.GoTo("crakeroom", 70, 116));
    }

    private IEnumerable<IWait> TalkDunstan()
    {
        if (W.Phase == 2) { yield return W.Say(_dunstan, "Go careful, Wren."); yield break; }
        yield return W.Do(Dialogue("Rest easy, skipper.", () => Say(_dunstan, "If you see that light again, steer the other way."),
            T("Are you alright?", () => Say(_dunstan, "Fingers burned on the tiller and my pride's gone down with my catch. I'll live."), once: true),
            T("Tell me about the light you saw.", Light, once: true),
            T("How did she strike?", Strike, once: true)));
    }

    private IEnumerable<IWait> Light()
    {
        yield return W.Say(_dunstan, "It was off the Point. White, steady, the colour of a good lamp. I thought: that's the Old Light, someone's had it relit. I put the helm over to stand clear of the rocks I knew.");
        yield return W.Say(_dunstan, "And all that time, Brinewick's own light was bright behind me. I saw it plain, but I'd the new light dead ahead. A man trusts what's in front of him.");
        yield return W.Say(_dunstan, "It flickered once, a flash of red like a lid. Then Wreck Reef took me by the keel.");
        W.Set("skipper_talk");
        W.Award(4, "skipper_talk");
    }

    private IEnumerable<IWait> Strike()
    {
        yield return W.Say(_dunstan, "The old Brinewick Bell never rang. That's what's wrong. Even in a flat calm, it'd tink. I've steered by that bell since I was a lad. Last night: silence.");
        yield return W.Say(_dunstan, "I'd have known the reef was there if it had rung.");
    }

    private IEnumerable<IWait> TalkMaud()
    {
        yield return W.Do(Dialogue("Thanks, Maud.", () => Say(_maud, "Mind how you go, love. And tell Tamsin the chowder's on the house when she's up."),
            T("Who's lodging upstairs?", Lodger, once: true),
            T("Could I have some chowder?", Chowder, once: true),
            T("Got anything for a very bad cough?", Cure, once: true),
            T("Bram's dinghy needs a bung.", Bung, () => W.Flag("dinghy_trouble"), once: true)));
    }

    private IEnumerable<IWait> Lodger()
    {
        yield return W.Say(_maud, "Only the one. Mr Crake. Room 2, paid a month in advance. Pays in cash, tips cats and not people, and doesn't eat chowder, if you can believe it.");
        yield return W.Say(_maud, "He's out all day looking at wrecks. Then back at dusk, wet to the knee, smelling of tar. Funny sort of salvage man.");
        W.Award(2, "lodger");
    }

    private IEnumerable<IWait> Chowder()
    {
        yield return W.Say(_maud, "You lit that lamp for us, love; you can have a hot meal for it. Here, in a can, for the road. It's still warm.");
        W.AddItem("chowder");
        W.Award(4, "chowder");
        yield return W.Narrate("Maud hands you a warm tin can of chowder with a lid tied down with string.");
    }

    private IEnumerable<IWait> Cure()
    {
        yield return W.Say(_maud, "A cough? You don't sound it. ...Ah. You'll be wanting the Cure. It's for emergencies. Two drops will flatten a horse, so go easy.");
        yield return W.Say(Wren, "It says 'do NOT use as a cough cure'.");
        yield return W.Say(_maud, "That's right. I'd hate for someone to spoil a good drink with it.");
        W.AddItem("cure");
        W.Award(4, "cure");
        yield return W.Narrate("Maud lifts a brown bottle down from the shelf and hands it over, with the expression of a woman who is definitely not going to ask what it's for.");
    }

    private IEnumerable<IWait> Bung()
    {
        yield return W.Say(_maud, "A bung? Dinghy of Bram's, is it? Here.");
        yield return W.Narrate("Maud digs a big champagne cork out of a drawer and rolls it across the bar.");
        yield return W.Say(_maud, "From the night Mr Crake celebrated the wreck of the Betsy last winter. Drank it all himself and called it 'insurance'. I've kept the cork in case.");
        W.AddItem("cork");
        W.Award(5, "cork");
    }
}

/// <summary>Silas Crake's room above the tavern: a tidy desk, a shaving mirror and a blotter that tells tales.</summary>
public sealed class CrakeRoom : Room
{
    public CrakeRoom(World w) : base(w, "crakeroom", "Room 2")
    {
        YFar = 108; YNear = 140; ScaleFar = 0.95f; ScaleNear = 1.1f;
        Walk.Add(10, 110, 300, 30).Block(210, 108, 70, 12);

        ExitSpot("door", "door to the stairs", 12, 48, 30, 60, 40, 118, "tavern", 292, 108);

        Spot("desk", "writing desk", 190, 70, 90, 38, 236, 120)
            .On(Verb.Look, () => W.Flag("blotter_taken")
                ? Narr("A tidy writing desk, a spotless inkwell and a blotter pad missing its top sheet.")
                : Narr("A tidy writing desk with a brass inkwell, a pen laid precisely parallel to the edge, and a pink blotter pad. The sheet on top is marked with hurried writing. All backwards."))
            .On(Verb.Open, Quip("The drawers are empty. Crake's a careful man."));

        Spot("blotter", "blotter", 214, 86, 30, 12, 232, 120).When(() => !W.Flag("blotter_taken")).Primary(Verb.Take)
            .On(Verb.Look, Text("The top sheet of blotting paper has soaked up whatever Crake wrote last, in a stiff mirror-image. Too small to read at a glance. Perhaps it would read right in a mirror."))
            .On(Verb.Take, TakeBlotter);

        Spot("mirror", "shaving mirror", 130, 50, 28, 32, 144, 120).When(() => !W.Flag("mirror_taken")).Primary(Verb.Take)
            .On(Verb.Look, Text("A small round shaving mirror in a tin frame, hung from a nail beside the washstand. S.C. is scratched on the back."))
            .On(Verb.Take, TakeMirror);

        Spot("bed", "bed", 60, 78, 80, 32, 100, 120)
            .On(Verb.Look, Text("A narrow bed, made so tightly the blanket would bounce a coin. Under it, three pairs of identical black boots."));

        Spot("wardrobe", "wardrobe", 270, 36, 40, 74, 276, 116)
            .On(Verb.Look, Text("A big oak wardrobe with a padlock the size of a pie. Whatever's in there, Crake doesn't want sharing."))
            .On(Verb.Open, Quip("A padlock the size of a pie. No."));

        Spot("bag", "carpet bag", 90, 112, 36, 20, 108, 128)
            .On(Verb.Look, Text("A carpet bag spilling charts: Gannet Point is circled in red on every one. Under them, a tide table with LOW 3.10 underlined."))
            .On(Verb.Take, Quip("It's heavy with things I shouldn't have seen. Better leave it exactly as I found it."));

        Spot("window", "window", 160, 30, 26, 34, 172, 114)
            .On(Verb.Look, () => Narr("From up here you can see the harbor, the wreck on the reef, and, far off across the bay, a dark stump of rock that Crake has been watching more than he's been sleeping."));

        Spot("hat", "top hat", 226, 28, 16, 14, 232, 112)
            .On(Verb.Look, Text("A shiny black top hat hangs on a peg. Spotless, which seems unlikely on this coast."))
            .On(Verb.Take, Quip("No. It's a hat I'd never be seen wearing."));

        Spot("policy", "framed policy", 100, 30, 24, 22, 112, 112)
            .On(Verb.Look, Text("A framed insurance policy: CRAKE & DAUGHTER. 'We cover every loss.' Beneath it, a pencilled scrawl: 'especially ours.'"));
    }

    protected override void Paint(Canvas c)
    {
        c.Rect(0, 0, 320, 108, new Color(0x7a, 0x70, 0x66));
        for (int x = 0; x < 320; x += 16) c.Rect(x, 0, 1, 108, new Color(0x6a, 0x60, 0x56));
        c.Dither(0, 0, 320, 108, default, P.Ink, 3);
        Art.Planks(c, 108, 36, 0.6f);
        c.Rect(12, 48, 30, 60, P.WoodDark); c.Rect(15, 51, 24, 57, P.Wood); c.Rect(26, 51, 1, 57, P.WoodDark); c.Disc(35, 82, 1, P.Brass);
        Art.Window(c, 160, 30, 26, 34, W.Phase);
        // bed
        c.Rect(60, 80, 80, 30, P.WoodDark); c.Rect(62, 82, 76, 12, P.White); c.Rect(62, 94, 76, 14, new Color(0x40, 0x48, 0x58));
        c.Rect(62, 82, 18, 8, P.Haze);
        // wardrobe
        c.Rect(270, 36, 40, 74, P.Wood); c.Frame(270, 36, 40, 74, P.WoodDark); c.Rect(289, 36, 1, 74, P.WoodDark);
        c.Rect(284, 70, 5, 6, P.StoneLight); c.Frame(284, 70, 5, 6, P.StoneDark);
        // desk
        c.Rect(190, 76, 90, 6, P.WoodLight); c.Rect(190, 82, 90, 28, P.Wood); c.Rect(194, 110, 4, 8, P.WoodDark); c.Rect(272, 110, 4, 8, P.WoodDark);
        for (int x = 194; x < 280; x += 20) { c.Frame(x, 84, 18, 12, P.WoodDark); c.Set(x + 9, 90, P.Brass); }
        c.Rect(246, 70, 6, 6, P.Ink); c.Rect(247, 68, 1, 3, P.White);
        // blotter on the desk
        if (!W.Flag("blotter_taken")) { c.Rect(214, 72, 30, 6, new Color(0xe8, 0xb8, 0xc0)); for (int i = 0; i < 3; i++) c.Rect(216, 73 + i * 2, 12 + i * 4, 1, P.Navy); }
        // mirror on a nail, washstand
        if (!W.Flag("mirror_taken")) { c.Disc(144, 66, 11, P.StoneLight); c.Disc(144, 66, 9, P.Glass); c.Line(138, 62, 142, 60, P.White); }
        c.Rect(124, 88, 40, 6, P.WoodLight); c.Rect(126, 94, 36, 14, P.Wood); c.Ellipse(144, 88, 12, 3, P.White);
        // policy
        c.Rect(100, 30, 24, 22, P.White); c.Frame(100, 30, 24, 22, P.WoodDark);
        for (int i = 0; i < 4; i++) c.Rect(103, 34 + i * 4, 10 + (i * 3) % 8, 1, P.Slate);
        // hat peg
        c.Rect(226, 40, 2, 4, P.WoodDark); c.Rect(226, 34, 14, 3, P.Ink); c.Rect(229, 26, 8, 8, P.Ink);
        // bag
        c.Ellipse(108, 126, 18, 7, P.Roof); c.Rect(92, 114, 34, 12, P.Roof); c.Rect(92, 114, 34, 2, P.RoofDark);
        c.Poly(P.Chart, (96, 112), (120, 108), (122, 114), (98, 116));
    }

    public override void Animate(Canvas c, float t)
    {
        if (W.Phase == 1) c.Dither(150, 20, 60, 60, default, P.Gold, 2);
    }

    public override IEnumerable<IWait> Enter(bool first)
    {
        if (first)
        {
            yield return W.Narrate("ROOM 2. It is the tidiest room you have ever seen. Everything's at right angles. There's not a speck of dust; not a hint of Silas Crake.");
            yield return W.Say(Wren, "A man this neat has something to hide. I'll be quick.");
        }
    }

    private IEnumerable<IWait> TakeBlotter()
    {
        W.Set("blotter_taken");
        W.AddItem("blotter");
        W.Award(5, "blotter");
        yield return W.Narrate("You peel the top sheet from the blotter pad, fold it, and tuck it in your pocket. It's covered in pink ink, all of it backwards.");
    }

    private IEnumerable<IWait> TakeMirror()
    {
        W.Set("mirror_taken");
        W.AddItem("mirror");
        W.Award(3, "mirror");
        yield return W.Narrate("You lift the shaving mirror off its nail. Crake will miss it. Briefly.");
    }
}

using Microsoft.Xna.Framework;
using BrinewickLamp2.Engine;

namespace BrinewickLamp2.Story;

/// <summary>The shingle below the Old Light on Gannet Point, in the storm, with Jory Mulch guarding the door.</summary>
public sealed class GannetRoom : Room
{
    private readonly Actor _jory;

    public GannetRoom(World w) : base(w, "gannet", "Gannet Point")
    {
        YFar = 102; YNear = 140; ScaleFar = 0.88f; ScaleNear = 1.1f; Outdoor = true;
        Walk.Add(6, 104, 310, 36);

        _jory = new Actor("jory", "Jory", Sprites.Person(Sprites.JoryLook), Voices.Jory) { X = 160, Y = 124, SpriteScale = 1.2f, FaceLeft = true };
        Actors.Add(_jory);

        ExitSpot("boat", "dinghy back to the chart", 0, 100, 34, 44, 22, 124, "chart", 160, 100);

        Spot("sea", "sea", 0, 40, 320, 60, 70, 110)
            .On(Verb.Look, Text("A heaving black sea, white at the edges. Far off to the west, small and steady: the gold flash of Brinewick Light."))
            .Using("bucket", FillBucket)
            .Using("bucket_full", Quip("Already full of sea. There's plenty more where that came from."));

        Spot("tower", "Old Light", 190, 14, 70, 92, 230, 112)
            .On(Verb.Look, Text("The Old Light: sixty feet of tired stone, cracked and leaning, with a rusty iron door and a ring of new glass round the top that does not belong. From behind that glass comes a hard, white, steady light."))
            .Using("spyglass", PeerUp);

        Spot("false_light", "false light", 200, 0, 50, 24, 228, 112)
            .On(Verb.Look, Text("A hard white light at the top of the tower, with a flicker of red at the edges. From the sea it looks like a lighthouse, a real one, pointing the way home. From here it looks like a trap."))
            .Using("spyglass", PeerUp);

        Spot("door", "iron door", 214, 68, 26, 38, 228, 114).Primary(Verb.Open)
            .On(Verb.Look, () => Narr(W.Flag("jory_asleep") ? "A heavy iron door, ajar. A snore like a distant saw drifts out." : "A heavy iron door with a bar across it. Jory has pitched his chair directly in front of it, a rather fine piece of ironwork in itself."))
            .On(Verb.Open, EnterDoor).On(Verb.Use, EnterDoor);

        Spot("jory", "Jory Mulch", 142, 96, 36, 36, 176, 126).Primary(Verb.Talk).When(() => !W.Flag("jory_asleep"))
            .On(Verb.Look, Text("Jory Mulch is the size of a doorway, with the small, patient eyes of a very large dog. A tin mug, a pasty crust and a lantern sit beside him. He's not noticed you yet."))
            .On(Verb.Talk, TalkJory)
            .On(Verb.Take, Quip("He's the size of a wardrobe, with fists to match. No."))
            .Giving("sleepy", FeedJory)
            .Giving("chowder", Quip("He's already supped. But he'd never turn down chowder... I need to be sure he'll sleep first."));

        Spot("jory_asleep", "sleeping Jory", 130, 114, 44, 22, 176, 128).When(() => W.Flag("jory_asleep"))
            .On(Verb.Look, Text("Jory Mulch lies flat on his back beside the brazier with his empty chowder tin on his chest, snoring like a drain."))
            .On(Verb.Talk, Quip("Let sleeping Jorys lie."))
            .On(Verb.Take, Quip("He must weigh a quarter of a ton. And I don't think he'd mind much, but I would."));

        Spot("brazier", "brazier", 98, 108, 24, 20, 120, 130)
            .On(Verb.Look, Text("An old iron drum with holes punched in it, full of burning driftwood. It spits sparks at the rain."))
            .On(Verb.Take, Quip("It's hot. That is what it's for."));

        Spot("crates", "crates", 262, 96, 40, 34, 280, 130)
            .On(Verb.Look, Text("A stack of crates under a tarpaulin, stencilled CRAKE & DAUGHTER. Inside: lamp glass, red and clear, and a reel of galvanised wire."))
            .On(Verb.Open, Quip("Nothing I need. I've seen enough glass today."));

        Spot("rocks", "rocks", 20, 90, 70, 18, 60, 118)
            .On(Verb.Look, Text("A line of black teeth pointing out to sea. The spray comes over them like the lid of a boiling pot."));
    }

    public override void Sync()
    {
        _jory.Visible = !W.Flag("jory_asleep");
        if (!W.Flag("jory_asleep")) _jory.PlaceAt(160, 124);
    }

    protected override void Paint(Canvas c)
    {
        Art.Sky(c, 0, 60, 2, 9);
        Art.Sea(c, 56, 48, 2);
        // the spur
        c.Poly(P.StoneDark, (0, 108), (40, 96), (120, 98), (200, 94), (320, 98), (320, 144), (0, 144));
        c.VGrad(0, 100, 320, 44, P.Stone, P.StoneDark, P.Ink);
        c.Speckle(0, 100, 320, 44, P.StoneLight, 100, 6);
        c.Speckle(0, 100, 320, 44, P.Ink, 120, 7);
        for (int i = 0; i < 6; i++) Art.Rock(c, 8 + i * 14, 84 + (i * 3) % 8, 30, 22, i + 40);
        // tower
        c.Poly(P.StoneDark, (196, 106), (204, 24), (246, 24), (256, 106));
        c.Poly(P.Stone, (204, 106), (210, 28), (232, 28), (232, 106));
        for (int y = 30; y < 104; y += 9) c.Rect(204 + (y % 18 == 0 ? 0 : 3), y, 50, 1, P.Navy);
        c.Dither(196, 24, 62, 82, default, P.Ink, 4);
        c.Line(212, 30, 218, 60, P.Ink); c.Line(218, 60, 214, 82, P.Ink);
        c.Rect(200, 20, 52, 6, P.StoneDark); c.Rect(200, 20, 52, 1, P.Stone);
        // door
        c.Rect(214, 68, 26, 38, P.StoneDark); c.Rect(216, 70, 22, 36, P.Rust);
        for (int y = 72; y < 106; y += 6) c.Rect(216, y, 22, 1, P.Ink);
        c.Rect(226, 70, 2, 36, P.Ink); c.Rect(232, 86, 3, 3, P.Brass);
        // crates
        c.Rect(262, 98, 40, 32, P.Wood); c.Frame(262, 98, 40, 32, P.WoodDark); c.Line(262, 98, 302, 130, P.WoodDark);
        c.Poly(P.Slate, (258, 98), (306, 98), (302, 108), (262, 108));
        // brazier
        c.Rect(98, 112, 24, 18, P.Rust); c.Frame(98, 112, 24, 18, P.Ink);
        for (int i = 0; i < 5; i++) c.Rect(102 + i * 4, 118, 2, 2, P.Ink);
        // jetty
        c.Rect(0, 100, 34, 44, P.WoodDark); for (int x = 2; x < 34; x += 6) c.Rect(x, 100, 1, 44, P.Ink);
    }

    public override void Animate(Canvas c, float t)
    {
        // false lamp: hard white with a slow red flicker
        float f = 0.5f + 0.5f * MathF.Sin(t * 7);
        c.Rect(210, 4, 36, 16, P.White);
        c.Rect(210, 4, 36, 2, P.Haze);
        c.Rect(222, 4, 2, 16, P.StoneDark);
        if (!W.Flag("false_out"))
        {
            c.Dither(176, 0, 100, 40, default, P.White, 3 + (int)(f * 2));
            if (f > 0.85f) c.Rect(210, 12, 36, 8, P.Red);
        }
        else c.Rect(210, 4, 36, 16, P.Navy);
        // brazier fire
        for (int i = 0; i < 4; i++)
        {
            float h = 6 + 5 * MathF.Sin(t * 10 + i * 2);
            c.Poly(P.Ember, (100 + i * 5, 112), (104 + i * 5, 112), (102 + i * 5, 112 - (int)h));
            c.Poly(P.Lamp, (101 + i * 5, 112), (103 + i * 5, 112), (102 + i * 5, 112 - (int)(h * 0.5f)));
        }
        c.Dither(76, 90, 80, 50, default, P.Amber, 2 + (int)f);
        if (W.Flag("jory_asleep"))
        {
            c.Ellipse(150, 126, 22, 5, Sprites.JoryLook.Pants);
            c.Ellipse(138, 124, 6, 4, Sprites.JoryLook.Skin);
            c.Rect(132, 120, 10, 3, Sprites.JoryLook.HatColor ?? P.Navy);
            c.Rect(150, 120, 14, 4, Sprites.JoryLook.Coat);
            c.Rect(156, 121, 8, 3, P.StoneLight);
            for (int i = 0; i < 3; i++)
            {
                float k = (t * 0.6f + i * 0.33f) % 1f;
                PixelFont.Draw(c, "z", 138 + i * 4 + (int)(k * 6), 114 - (int)(k * 14), P.Haze, P.Ink);
            }
        }
    }

    public override IEnumerable<IWait> Enter(bool first)
    {
        if (first)
        {
            yield return W.Narrate("GANNET POINT. The dinghy grinds up the jetty in a smother of foam. Above you, a dead tower, and at the top of it, a living, stolen light.");
            yield return W.Say(Wren, "There it is. The false light. A bright beautiful lie.");
            if (!W.Flag("jory_asleep"))
                yield return W.Narrate("Between you and the door, a very large young man in a striped jersey looks at you the way a cow looks at a train.");
        }
    }

    private IEnumerable<IWait> FillBucket()
    {
        W.RemoveItem("bucket");
        W.AddItem("bucket_full");
        W.Award(3, "bucket_filled");
        yield return W.Narrate("You lower the bucket into a passing wave and the sea fills it for you, and then some. You're soaked.");
    }

    private IEnumerable<IWait> PeerUp()
    {
        yield return W.Narrate("Through the glass: a lantern room with sheets of red glass leaning against its frame, a mechanical shutter, and a lamp the size of a milk churn burning white behind a lens that isn't a lens at all, just a bundle of mirrors.");
        yield return W.Say(Wren, "It's a theatre prop. A good one.");
    }

    private IEnumerable<IWait> EnterDoor()
    {
        if (!W.Flag("jory_asleep"))
        {
            yield return W.Say(Wren, "Excuse me. I need to get through.");
            yield return W.Say(_jory, "No visitors. Mr Crake says. Go home.");
            yield return W.Narrate("Jory picks you up around the middle as though you were a parcel, carries you back down the jetty, and puts you in your dinghy, gently, like putting a kitten in a basket.");
            yield return W.Say(_jory, "Go on, now. There's a good girl.");
            yield return W.Do(W.GoTo("chart", 160, 100));
            yield return W.Say(Wren, "I need to get him out of the way. Somehow.");
            yield break;
        }
        yield return W.Do(W.GoTo("oldlight", 40, 124));
    }

    private IEnumerable<IWait> TalkJory()
    {
        yield return W.Do(Dialogue("Never mind.", () => Say("Right. Off you go, then."),
            T("Who are you?", () => Say("Jory. Jory Mulch. I look after the light. Mr Crake pays me in pasties."), once: true),
            T("Awful night for it.", () => Say("Aye. The pasties get cold. I hate it when the pasties get cold."), once: true),
            T("What's the light for?", () => Say("It's for... er. It's Mr Crake's. I'm not meant to say. Please don't ask me."), once: true),
            T("Are you hungry?", Hungry)));
    }

    private IEnumerable<IWait> Say(string line) { yield return W.Say(_jory, line); }

    private IEnumerable<IWait> Hungry()
    {
        yield return W.Say(_jory, "Am I hungry? Miss, I'm always hungry. I've had my pasty. It was a small pasty. Mr Crake doesn't believe in big ones.");
        yield return W.Say(Wren, "I'll see what I can do.");
        W.Set("jory_asked");
    }

    private IEnumerable<IWait> FeedJory()
    {
        W.RemoveItem("sleepy");
        yield return W.Say(Wren, "Jory? I've brought you supper. From Maud, at the Drowned Bell. A proper hot chowder.");
        yield return W.Say(_jory, "From MAUD? Maud's chowder? ...Is it a trick?");
        yield return W.Say(Wren, "It's a chowder.");
        yield return W.Narrate("Jory takes the can in both enormous hands, prises the lid with a thumb, and downs the lot in three long, noisy swallows.");
        yield return W.Say(_jory, "Oh. Oh, that's... that's the best... chowder... I ever... had...");
        yield return W.Narrate("His eyes drift together. His head tilts. He slides gently off his chair and onto the shingle and begins to snore like a drain.");
        W.Set("jory_asleep");
        W.Award(12, "jory_asleep");
        _jory.Visible = false;
        yield return W.Say(Wren, "Two drops would flatten a horse. I wonder how much I put in. Never mind. Sleep well, Jory.");
    }
}

/// <summary>Ground floor of the Old Light: Crake's stores and the stairs up.</summary>
public sealed class OldLightRoom : Room
{
    public OldLightRoom(World w) : base(w, "oldlight", "The Old Light")
    {
        YFar = 106; YNear = 140; ScaleFar = 0.95f; ScaleNear = 1.1f;
        Walk.Add(8, 108, 304, 32).Block(120, 106, 60, 12);

        ExitSpot("door", "door to the Point", 14, 54, 32, 56, 38, 116, "gannet", 210, 118);
        ExitSpot("stairs", "stone stairs", 244, 18, 70, 86, 252, 114, "oldtop", 270, 128);

        Spot("cask", "oil barrel", 130, 70, 38, 42, 148, 124)
            .On(Verb.Look, () => Narr(W.Flag("oil_taken")
                ? "A barrel of lamp oil, tapped and stacked with flasks. Wren has what she needs."
                : "A barrel of lamp oil, stencilled CRAKE & DAUGHTER, with a rack of corked flasks beside it. More oil than a small shop's worth."))
            .On(Verb.Take, TakeOil).Primary(Verb.Take)
            .On(Verb.Open, TakeOil);

        Spot("bench", "workbench", 66, 84, 60, 26, 94, 122)
            .On(Verb.Look, Text("A workbench strewn with tools: a glass cutter, a pot of lamp black, a pile of broken red glass panes, and a bundle of cut mirror sheets. The false light was built here, piece by piece."))
            .On(Verb.Take, Quip("Nothing here that I need. The oil's the thing."));

        Spot("slate", "slate", 56, 24, 48, 34, 80, 112)
            .On(Verb.Look, Schedule);

        Spot("cot", "cot", 190, 92, 46, 24, 214, 124)
            .On(Verb.Look, Text("A narrow cot with a stained blanket and an enormous pillow-shaped dent. Jory's bed, and the biggest feet in the county."));

        Spot("barrels", "barrels", 270, 90, 40, 30, 284, 128)
            .On(Verb.Look, Text("Barrels stacked under the stairs. Several say BRANDY. A few say TOBACCO. One, optimistically, says TEA."))
            .On(Verb.Open, Quip("A smuggler's stores. I'm not looking at any of it."));

        Spot("chimney", "hearth", 14, 82, 36, 28, 40, 120)
            .On(Verb.Look, Text("A cold hearth with a kettle and a long iron poker. Over the mantel, someone's scratched a tally of ships: thirteen strokes."))
            .On(Verb.Use, Quip("It's cold, and I've no kindling."));
    }

    protected override void Paint(Canvas c)
    {
        Art.Wall(c, 0, 106, P.StoneDark, P.Ink);
        Art.Planks(c, 106, 38, 0.55f);
        c.Rect(14, 54, 32, 56, P.StoneDark); c.Rect(17, 57, 26, 53, P.Rust); c.Rect(29, 57, 2, 53, P.Ink); c.Rect(36, 84, 3, 3, P.Brass);
        c.Dither(17, 57, 26, 53, default, P.Storm, 7);
        // hearth
        c.Rect(14, 86, 36, 24, P.Ink); c.Rect(10, 80, 44, 6, P.StoneLight);
        for (int i = 0; i < 13; i++) c.Rect(18 + i * 2, 82, 1, 3, P.White);
        // slate
        c.Rect(56, 24, 48, 34, P.WoodDark); c.Rect(58, 26, 44, 30, P.Ink);
        for (int i = 0; i < 4; i++) c.Rect(61, 30 + i * 6, 14 + (i * 9) % 22, 1, P.White);
        // bench
        c.Rect(66, 90, 60, 5, P.WoodLight); c.Rect(68, 95, 4, 14, P.WoodDark); c.Rect(120, 95, 4, 14, P.WoodDark);
        for (int i = 0; i < 5; i++) { c.Rect(72 + i * 9, 82, 7, 8, P.Red); c.Frame(72 + i * 9, 82, 7, 8, P.StoneDark); }
        // barrel and flasks
        Art.Barrel(c, 130, 74, 38, 38);
        c.Rect(144, 94, 4, 4, P.Brass);
        for (int i = 0; i < 4; i++) { c.Rect(172 + i * 4, 98, 3, 12, P.Amber); c.Rect(172 + i * 4, 96, 3, 2, P.Wood); }
        // cot
        c.Rect(190, 100, 46, 10, P.Wood); c.Rect(192, 94, 42, 8, new Color(0x6a, 0x5a, 0x7a)); c.Ellipse(196, 96, 6, 3, P.White);
        // barrels
        Art.Barrel(c, 270, 96, 22, 24); Art.Barrel(c, 292, 100, 20, 22); Art.Barrel(c, 280, 82, 20, 18);
        // stairs up
        for (int i = 0; i < 9; i++)
        {
            int sx = 244 + i * 7, sy = 100 - i * 9;
            c.Rect(sx, sy, 14, 4, P.StoneLight); c.Rect(sx, sy + 4, 14, 3, P.StoneDark);
        }
        c.Rect(246, 12, 70, 6, P.Ink);
    }

    public override void Animate(Canvas c, float t)
    {
        c.Dither(100, 20, 220, 90, default, P.White, W.Flag("false_out") ? 0 : 1);
    }

    public override IEnumerable<IWait> Enter(bool first)
    {
        if (first)
        {
            yield return W.Narrate("THE OLD LIGHT, GROUND FLOOR. A damp stone room that smells of lamp oil, brandy and boot polish. The staircase goes up into the light; Jory's snores follow you in.");
            yield return W.Say(Wren, "The oil's here. The light is up there. I'd better be quick.");
        }
    }

    private IEnumerable<IWait> TakeOil()
    {
        if (W.Flag("oil_taken")) { yield return W.Say(Wren, "One flask is plenty. I've only got two hands."); yield break; }
        W.Set("oil_taken");
        W.AddItem("oil");
        W.Award(3, "oil");
        yield return W.Narrate("You pull a flask of lamp oil from the rack and tuck it under your arm. Crake's oil, to light the true light. There's a pleasing sort of justice in it.");
    }

    private IEnumerable<IWait> Schedule()
    {
        yield return W.Narrate("Chalked on the slate, in careful, round, un-Jory-like script:\nTONIGHT: Mary Alder, 10 bells, off the Point. Brass, copper, tobacco.\n9: lamp up. 9.30: bell OFF the post. 11: S.C. by boat. Burn the slate.");
        if (!W.Flag("schedule_read"))
        {
            W.Set("schedule_read");
            W.Award(4, "schedule");
            yield return W.Say(Wren, "It's in his own hand. 'Burn the slate.' A man who writes his crimes in chalk.");
        }
    }
}

/// <summary>The lantern room of the Old Light: a false lamp, a true lens, a bell, a shutter and the finale.</summary>
public sealed class OldTopRoom : Room
{
    private readonly Actor _crake;

    public OldTopRoom(World w) : base(w, "oldtop", "The Old Lantern Room")
    {
        YFar = 106; YNear = 140; ScaleFar = 0.95f; ScaleNear = 1.12f; Outdoor = true;
        Walk.Add(10, 108, 300, 32).Block(100, 106, 56, 14);

        _crake = new Actor("crake", "Crake", Sprites.Person(Sprites.CrakeLook), Voices.Crake) { X = 290, Y = 126, SpriteScale = 1.12f, FaceLeft = true, Visible = false };
        Actors.Add(_crake);

        ExitSpot("hatch", "stairs down", 262, 100, 52, 44, 272, 126, "oldlight", 252, 114);

        Spot("false_lamp", "false lamp", 196, 62, 52, 48, 222, 124)
            .On(Verb.Look, FalseLamp)
            .On(Verb.Take, Quip("It's a trap. Literally. And it's hot."))
            .On(Verb.Use, Quip("Turning it off with a switch would be too easy. It's got no switch. It has a shutter and a very large flame."))
            .Using("bucket_full", Douse)
            .Using("bucket", Quip("There's nothing in the bucket. I'd need it full of seawater."))
            .Using("striker", Quip("It's already burning. That's the problem."));

        Spot("false_wick", "false lamp's wick", 208, 70, 30, 20, 222, 124).When(() => W.Flag("false_out") && !W.Flag("wick_taken")).Primary(Verb.Take)
            .On(Verb.Look, Text("The false lamp's wick: a fat plait of cord, drowned and steaming. Still perfectly good."))
            .On(Verb.Take, TakeWick);

        Spot("frame", "empty lens frame", 66, 18, 90, 90, 100, 126)
            .On(Verb.Look, LookFrame)
            .Using("prism", SetPrism)
            .Using("rope", Quip("It's a lens frame, not a clothesline."));

        Spot("lamp2", "old lamp", 98, 64, 42, 42, 124, 126).Primary(Verb.Use)
            .On(Verb.Look, LookLamp2)
            .On(Verb.Use, Quip("I need to give it something. Oil, a wick, a spark, and a lens to throw it. In order."))
            .Using("oil", FillLamp)
            .Using("wick", WickLamp)
            .Using("striker", LightLamp)
            .Using("rope", Quip("Rope's no use as a wick. I've done that one."));

        Spot("bell", "great bell", 14, 22, 54, 90, 54, 122)
            .On(Verb.Look, LookBell)
            .On(Verb.Use, RingBell)
            .On(Verb.Take, Quip("It's two tons of bronze. I'd sooner lift the tower."))
            .Using("clapper", FitClapper)
            .Using("rope", FitRope);

        Spot("shutter", "shutter lever", 296, 36, 20, 50, 300, 118)
            .On(Verb.Look, Text("A big iron lever, wired to a brass shutter in front of the lamp. Pull to open, release to close: it makes the light flash. Long and short."))
            .On(Verb.Use, Morse);

        Spot("windows", "windows", 6, 4, 308, 14, 150, 118)
            .On(Verb.Look, () => Narr(W.Flag("lamp2_lit")
                ? "Rain slants across the beam. Beyond it, the dark, and in the dark, small and yellow and steady, the riding lights of a ship."
                : "Rain beats on the glass; somewhere out in it a ship is feeling its way toward the Point."))
            .Using("spyglass", () => Peer());
    }

    public override void Sync() { _crake.Visible = false; _crake.PlaceAt(290, 126); }

    protected override void Paint(Canvas c)
    {
        Art.Sky(c, 0, 100, 2, 33);
        Art.Sea(c, 62, 40, 2);
        for (int x = 0; x < 320; x += 64) { c.Rect(x, 0, 6, 100, P.BrassDark); c.Rect(x, 0, 2, 100, P.Brass); }
        c.Rect(0, 0, 320, 6, P.BrassDark); c.Rect(0, 62, 320, 3, P.BrassDark);
        c.Rect(0, 96, 320, 8, P.WoodDark); c.Rect(0, 96, 320, 2, P.WoodLight);
        for (int x = 3; x < 320; x += 16) c.Rect(x, 84, 2, 10, P.Brass);
        Art.Planks(c, 104, 40, 0.6f);
        // true lens frame: ring of brass uprights
        c.Rect(64, 18, 94, 4, P.Brass);
        c.Rect(64, 100, 94, 8, P.BrassDark); c.Rect(64, 98, 94, 2, P.Brass);
        for (int x = 66; x < 156; x += 15) { c.Rect(x, 20, 3, 80, P.Brass); c.Rect(x, 20, 1, 80, P.White); }
        c.Rect(100, 84, 22, 14, P.BrassDark);
        // false lamp on a plank table
        c.Rect(190, 96, 64, 5, P.WoodLight); c.Rect(196, 100, 4, 14, P.WoodDark); c.Rect(244, 100, 4, 14, P.WoodDark);
        c.Rect(200, 62, 44, 34, P.StoneDark); c.Frame(200, 62, 44, 34, P.Ink);
        // bell frame
        c.Rect(12, 20, 4, 90, P.WoodDark); c.Rect(60, 20, 4, 90, P.WoodDark); c.Rect(12, 18, 52, 6, P.WoodLight);
        // hatch
        c.Ellipse(288, 126, 26, 10, P.WoodDark); c.Ellipse(288, 126, 22, 8, P.Ink);
        for (int i = 0; i < 4; i++) c.Rect(268 + i * 6, 120 + i * 2, 22, 3, P.WoodLight);
        // lever
        c.Rect(300, 80, 8, 20, P.StoneDark); c.Rect(298, 34, 4, 50, P.Brass);
        c.Line(304, 84, 308, 56, P.Red); c.Disc(308, 55, 3, P.Red);
        c.Rect(222, 84, 20, 4, P.Brass);
    }

    public override void Animate(Canvas c, float t)
    {
        bool lit2 = W.Flag("lamp2_lit");
        // false lamp
        if (!W.Flag("false_out"))
        {
            float f = 0.5f + 0.5f * MathF.Sin(t * 7);
            if (c.Materials is { } fancy) fancy.DrawFalseLamp(c, f);
            else
            {
                c.Rect(204, 66, 36, 26, P.White);
                if (f > 0.85f) c.Rect(204, 66, 36, 26, P.Red);
                c.Rect(214, 70, 16, 18, P.Lamp); c.Poly(P.Amber, (216, 88), (228, 88), (222, 72));
                c.Dither(160, 30, 140, 90, default, P.White, 3);
            }
            // red glass leaning
            c.Poly(P.Red, (250, 70), (268, 70), (266, 108), (248, 108));
            c.Dither(250, 70, 18, 38, default, P.White, 4);
        }
        else
        {
            c.Rect(204, 66, 36, 26, P.StoneDark);
            c.Rect(214, 70, 16, 18, P.Ink);
            if (!W.Flag("wick_taken")) { c.Rect(218, 78, 8, 10, P.Sand); c.Rect(220, 74, 4, 6, P.Brass); }
            // steam
            for (int i = 0; i < 4; i++)
            {
                float k = (t * 0.6f + i * 0.25f) % 1f;
                c.Disc(222 + (int)(MathF.Sin(t + i) * 3), 66 - (int)(k * 22), 2 + (int)(k * 2), P.Haze);
            }
        }
        // the prism, when set
        if (W.Flag("prism_set"))
        {
            c.Poly(P.Glass, (70, 40), (92, 36), (92, 76), (70, 80));
            c.Line(72, 44, 86, 40, P.White);
            c.Poly(P.Glass, (130, 36), (152, 40), (152, 80), (130, 76));
        }
        if (W.Flag("lamp2_oiled")) c.Rect(104, 94, 14, 4, P.Amber);
        if (W.Flag("lamp2_wicked")) c.Rect(110, 80, 2, 14, P.White);
        // the bell
        int swing = W.Flag("bell_rung") ? (int)(MathF.Sin(t * 3) * 2) : 0;
        c.Poly(P.Bell, (22 + swing, 40), (48 + swing, 40), (56 + swing, 94), (14 + swing, 94));
        c.Rect(20 + swing, 36, 30, 6, P.BrassDark);
        c.Rect(22 + swing, 40, 5, 54, P.White); c.Rect(14 + swing, 92, 42, 4, P.BrassDark);
        c.Rect(34 + swing, 28, 2, 10, P.WoodDark);
        if (W.Flag("bell_clapper")) { c.Rect(34 + swing, 90, 2, 10, P.StoneDark); c.Disc(35 + swing, 102, 3, P.Stone); }
        if (W.Flag("bell_rope")) c.Line(35 + swing, 30, 60, 20, P.Sand);
        if (!lit2) return;
        // the true lamp burns
        c.Rect(108, 74, 6, 18, P.Lamp); c.Poly(P.White, (109, 90), (113, 90), (111, 70));
        c.Dither(60, 14, 100, 90, default, P.Lamp, 4 + (int)(MathF.Sin(t * 6) + 1));
        float a = t * 0.9f;
        for (int side = -1; side <= 1; side += 2)
        {
            float dx = MathF.Cos(a) * side;
            for (int k = 0; k < 130; k++)
            {
                int bx = 112 + (int)(dx * k * 1.5f), by = 60 + k / 6;
                int hw = 1 + k / 14;
                c.Dither(bx - hw, by - hw / 2, hw * 2, Math.Max(2, hw), default, P.Lamp, 6);
            }
        }
    }

    public override IEnumerable<IWait> Enter(bool first)
    {
        if (first)
        {
            yield return W.Narrate("THE OLD LANTERN ROOM. Rain batters the glass. To the right, on a plank table, the false lamp burns white and ugly behind a screen of cut mirrors. To the left, a huge dead bronze bell in a timber frame. In the middle, the old lens, stripped bare.");
            yield return W.Say(Wren, "The false light, the bell, the lens. Everything Crake stole in one room. All right. One thing at a time.");
        }
    }

    private IEnumerable<IWait> FalseLamp()
    {
        if (W.Flag("false_out")) { yield return W.Narrate("The false lamp lies in darkness, steaming sulkily. It's just a lump of brass and mirrors now."); yield break; }
        yield return W.Narrate("A huge oil lamp burning white behind a baffle of mirrors, fed from a drum of Crake's oil. A bundle of red glass panes leans against the table: ready to be flipped in front of the flame when a ship comes too close, to flash 'danger' the wrong way, or the right way.");
        yield return W.Say(Wren, "It can't be turned off. There's no valve, no switch. But it's only a flame. Water would put it out.");
    }

    private IEnumerable<IWait> Douse()
    {
        if (W.Flag("false_out")) { yield return W.Say(Wren, "It's out."); yield break; }
        W.RemoveItem("bucket_full");
        W.AddItem("bucket");
        W.Set("false_out");
        W.Award(6, "false_out");
        yield return W.Narrate("You haul the bucket up and fling the whole freezing load at the false lamp. A huge shriek of steam, a hiss like a cat on a hot stove, and the false light goes out.");
        yield return W.Narrate("In the sudden dark, Brinewick Light's golden beam sweeps across the room, a long way off, and everything snaps back to its right place.");
        yield return W.Say(Wren, "Hello, wick. You're coming with me.");
    }

    private IEnumerable<IWait> TakeWick()
    {
        W.Set("wick_taken");
        W.AddItem("wick");
        W.Award(3, "wick");
        yield return W.Narrate("You fish the sodden wick from the false lamp. It's heavy with oil, and perfectly sound. A wick that has misled twelve ships; it'll do honest work now.");
    }

    private IEnumerable<IWait> LookFrame()
    {
        if (W.Flag("prism_set")) { yield return W.Narrate("The old lens frame, brass uprights and its prism back in place. The other prism-slots stay empty, but this one is enough, with a good lamp behind it."); yield break; }
        yield return W.Narrate("The brass frame of a once-great lens, empty of its glass, except for a single slot right in the middle of the front face. Where a curved slab, the size of a loaf, should slide in.");
        yield return W.Say(Wren, "One prism, in the right place, will throw the beam like a lens ten times the size. Crake took the rest to build his theatre.");
    }

    private IEnumerable<IWait> SetPrism()
    {
        if (W.Flag("prism_set")) { yield return W.Say(Wren, "It's in already."); yield break; }
        W.RemoveItem("prism");
        W.Set("prism_set");
        W.Award(8, "prism_set");
        yield return W.Narrate("You slide the prism into its slot. It seats with a note like a struck glass. The whole frame glints; a faint rainbow crawls up the brass.");
    }

    private IEnumerable<IWait> LookLamp2()
    {
        if (W.Flag("lamp2_lit")) { yield return W.Narrate("The old lamp burns clear and gold behind its prism, and the beam turns out into the storm."); yield break; }
        yield return W.Narrate("The Old Light's own lamp: a reservoir, a wick holder, a flint plate. Cold, but remarkably clean. Somebody has kept it dusted and waiting.");
        string need = "";
        if (!W.Flag("lamp2_oiled")) need += "It needs oil. ";
        if (!W.Flag("lamp2_wicked")) need += "It needs a wick. ";
        if (!W.Flag("prism_set")) need += "It needs its prism. ";
        if (!W.Flag("false_out")) need += "And the false lamp has to go out, or this one will never be seen. ";
        need += "And a spark, when it's ready.";
        yield return W.Narrate(need);
    }

    private IEnumerable<IWait> FillLamp()
    {
        if (W.Flag("lamp2_oiled")) { yield return W.Say(Wren, "Full already."); yield break; }
        W.RemoveItem("oil");
        W.Set("lamp2_oiled");
        W.Award(3, "lamp2_oiled");
        yield return W.Narrate("You uncork Crake's flask and pour it into the old reservoir. It glugs in, golden and sweet.");
    }

    private IEnumerable<IWait> WickLamp()
    {
        if (W.Flag("lamp2_wicked")) { yield return W.Say(Wren, "It's got a wick."); yield break; }
        W.RemoveItem("wick");
        W.Set("lamp2_wicked");
        W.Award(3, "lamp2_wicked");
        yield return W.Narrate("You thread the wick up through the holder and trim it level with the wet blade of your hand. It sits in the oil as if it were born there.");
    }

    private IEnumerable<IWait> LightLamp()
    {
        if (W.Flag("lamp2_lit")) { yield return W.Say(Wren, "Already burning."); yield break; }
        if (!W.Flag("lamp2_oiled")) { yield return W.Narrate("The spark leaps and dies. There's nothing in the reservoir to catch."); yield return W.Say(Wren, "Oil first."); yield break; }
        if (!W.Flag("lamp2_wicked")) { yield return W.Narrate("Sparks spit into the oil and fizzle. No wick."); yield return W.Say(Wren, "I need a wick."); yield break; }
        if (!W.Flag("prism_set")) { yield return W.Narrate("The flame leaps up, then wilts: with no prism, the light scatters in all directions and shows nothing to anyone."); yield return W.Say(Wren, "A lamp without a lens is just a bonfire. I need that prism in the frame."); yield break; }
        if (!W.Flag("false_out")) { yield return W.Narrate("You strike the steel. A spark leaps, catches. But against the glare of the false lamp, the true light is just a small, honest candle."); yield return W.Say(Wren, "It'd never be seen. The false one has to go out first."); yield break; }
        yield return W.Say(Wren, "Come on... come on...");
        yield return W.Narrate("You strike the steel. A spark leaps, catches the wick, and trembles.");
        W.Set("lamp2_lit");
        W.Award(12, "lamp2_lit");
        W.Play("light");
        yield return W.Pause(1.0f);
        yield return W.Narrate("The flame climbs. In the old prism the light swells, gathers, and pours out across the dark: a true light, burning steady and gold from the Point, a second beam beside Brinewick's.");
        yield return W.Do(CheckFinale());
    }

    private IEnumerable<IWait> LookBell()
    {
        string s = "The Brinewick Bell: bronze, tall as a man, green round the lip, with BRINEWICK 1871 cast in raised letters. ";
        if (!W.Flag("bell_clapper")) s += "There's no clapper in it: it hangs dumb. ";
        if (!W.Flag("bell_rope")) s += "And no rope to swing it.";
        else if (W.Flag("bell_clapper")) s += "It's ready to ring.";
        yield return W.Narrate(s);
        if (!W.Flag("bell_seen")) { W.Set("bell_seen"); W.Award(4, "bell_seen"); yield return W.Say(Wren, "Found you. Twenty years you've been missing."); }
    }

    private IEnumerable<IWait> FitClapper()
    {
        if (W.Flag("bell_clapper")) { yield return W.Say(Wren, "Clapper's fitted."); yield break; }
        W.RemoveItem("clapper");
        W.Set("bell_clapper");
        W.Award(5, "bell_clapper");
        yield return W.Narrate("You reach up into the bronze mouth and hook the clapper onto its iron staple. It swings in the dark with a faint, bronzy hum.");
        yield return W.Say(Wren, "Mrs Dibble, this is for you.");
    }

    private IEnumerable<IWait> FitRope()
    {
        if (W.Flag("bell_rope")) { yield return W.Say(Wren, "The rope's tied."); yield break; }
        W.RemoveItem("rope");
        W.Set("bell_rope");
        W.Award(3, "bell_rope");
        yield return W.Narrate("You reeve the mooring rope through the ring on the bell's crown and over the beam, and knot it fast. The free end hangs down to the floor.");
    }

    private IEnumerable<IWait> RingBell()
    {
        if (!W.Flag("bell_clapper")) { yield return W.Say(Wren, "Without a clapper, it'd go 'thunk'. I mean, it'd go nothing."); yield break; }
        if (!W.Flag("bell_rope")) { yield return W.Say(Wren, "I can't reach the clapper to swing it. It needs a rope."); yield break; }
        yield return W.Narrate("You wrap both hands round the rope and haul. The bell swings out, back, out again, and strikes.");
        W.Play("bell");
        yield return W.Pause(0.5f);
        yield return W.Narrate("A great, round, golden note rolls out of the tower, the sound that guided ships for a hundred years and has been silent for twenty. It rolls out across the dark water and flattens the wind.");
        if (!W.Flag("bell_rung"))
        {
            W.Set("bell_rung");
            W.Award(4, "bell_rung");
            yield return W.Say(Wren, "There you are, old girl. Say it again.");
            yield return W.Do(CheckFinale());
        }
    }

    private IEnumerable<IWait> Peer()
    {
        yield return W.Narrate("Through the glass, bobbing at the very edge of vision: a ship's lights, port red and starboard green, and the white of a masthead lantern. She is steering for the Point, dead on the false light's old bearing.");
        yield return W.Say(Wren, "The Mary Alder. She's heading right for the reef.");
    }

    private IEnumerable<IWait> Morse()
    {
        if (W.Flag("morse_done")) { yield return W.Say(Wren, "She's answered. No need for more."); yield break; }
        if (!W.Flag("lamp2_lit")) { yield return W.Say(Wren, "I've nothing lit to flash with."); yield break; }
        if (!W.Has("card")) { yield return W.Say(Wren, "A long, a short... I know there's a code. I don't know which. Marrow, on Seal Rocks, might."); yield break; }
        yield return W.Narrate("You take the iron lever in both hands. Beyond the glass, a ship's lantern. You need to tell her which way is safe: the three-letter word on Marrow's card.");
        string[] want = ["Long flash", "Short flash", "Long flash"];
        while (true)
        {
            bool ok = true;
            for (int i = 0; i < 3; i++)
            {
                while (true)
                {
                    var ch = W.Choose("Long flash", "Short flash", "Look at Marrow's card");
                    yield return ch;
                    if (ch.Index == 2) { yield return W.Narrate("MARROW'S CARD: 'CHANNEL OPEN: long, short, long. SAY AGAIN: nothing, and look sorry.'"); continue; }
                    string pick = ch.Index == 0 ? "Long flash" : "Short flash";
                    W.Play("pickup");
                    yield return W.Narrate($"You {(ch.Index == 0 ? "haul the lever down and hold it" : "snap the lever down and release")}. The shutter flashes {(ch.Index == 0 ? "long" : "short")}.");
                    if (pick != want[i]) ok = false;
                    break;
                }
            }
            if (ok) break;
            yield return W.Narrate("Silence. Then from the ship, one slow flash: SAY AGAIN. You swallow and start over.");
        }
        yield return W.Pause(0.8f);
        W.Set("morse_done");
        W.Award(10, "morse_done");
        yield return W.Narrate("Out in the rain, the ship's masthead lantern blinks: long, short, long. Then once more, as if to say: thank you.");
        yield return W.Do(CheckFinale());
    }

    // ---- the finale ----------------------------------------------------------------

    private IEnumerable<IWait> CheckFinale()
    {
        if (W.Flag("lamp2_lit") && W.Flag("bell_rung") && W.Flag("morse_done") && !W.Flag("finale_done"))
            yield return W.Do(Finale());
    }

    private IEnumerable<IWait> Finale()
    {
        W.Set("finale_done");
        W.Play("horn");
        yield return W.Voice(Voices.Quill, "BRINEWICK LIGHT, BRINEWICK LIGHT. MARY ALDER. We see you both and we hear the bell. We're taking the true one. Altering course. Thank you, whoever you are!");
        yield return W.Narrate("Out in the storm, the Mary Alder's horn answers: once, twice. Her lights swing wide of the reef, and begin to creep toward the safe channel.");
        yield return W.Say(Wren, "She's turning. She's turning!");
        yield return W.Pause(0.6f);

        _crake.Visible = true;
        _crake.PlaceAt(290, 126);
        yield return W.Narrate("A boot on the stair. Then another. Silas Crake climbs out of the hatch, soaked to the skin, his top hat gone, a long iron marlinspike in his fist.");
        yield return W.Say(_crake, "Well, well. The lamplighter's apprentice. I did wonder what had become of Mulch's supper.");
        _crake.SetPath([new Vector2(240, 128)]);
        yield return new WalkWait(_crake);
        yield return W.Say(Wren, "Mr Crake. It's over. The Mary Alder's turned. She can see the true light and she can hear the bell.");
        yield return W.Say(_crake, "Nine hundred pounds of brass and copper and Dutch tobacco, a hold full of cargo that no one would ever have asked after. That's what you've turned away tonight. Thirteen ships in seven years, girl.");
        yield return W.Say(Wren, "Thirteen ships. And eleven men on the Gannet who might have died.");
        yield return W.Say(_crake, "The sea doesn't care about men. I only chose where it took them.");
        yield return W.Say(_crake, "I'll put your pretty light out and you with it. No one knows you're here but the gulls.");
        _crake.SetPath([new Vector2(160, 126)]);
        yield return new WalkWait(_crake);
        yield return W.Narrate("He raises the marlinspike over the lens frame. You throw yourself across the floor and grab the bell rope with both hands.");
        W.Play("bell");
        yield return W.Narrate("The Brinewick Bell booms out, a note like the end of the world. Crake flinches back as though he'd been struck, and the whole tower hums.");
        yield return W.Say(_crake, "Stop that RACKET!");
        W.Play("bell");
        yield return W.Narrate("A gust slams the gallery door open. Wind and rain rip through the lantern room. Crake staggers back through the doorway, catches his heel on the sill, and goes over the rail.");
        yield return W.Narrate("The bell rope, still tight in your fists, lurches. You've hauled it off the beam. The far end is knotted round the rail, and Silas Crake is hanging from it, a body's length down, in the dark and the rain, with the bell tolling at every swing of his weight.");
        _crake.Visible = false;
        yield return W.Say(Wren, "Hold on! Don't let go!");
        yield return W.Say(_crake, "Help me! The rope's wet. I can't. Girl, I can't, I'll fall!");

        var ch = W.Choose("Haul him up.", "Hold the rope and shout for the lifeboat.");
        yield return ch;
        if (ch.Index == 0)
        {
            W.Set("mercy");
            W.Award(20, "mercy");
            yield return W.Narrate("You plant your boots on the sill, lean back and haul. The rope runs through your gloves, burning. Hand over hand, with the bell booming at every heave, you bring him in over the rail like a catch of eels.");
            yield return W.Narrate("Crake collapses on the planks, coughing seawater, quite thoroughly beaten. You tie his wrists with the bell rope before he's got his breath back.");
            yield return W.Say(_crake, "You... you saved me.");
            yield return W.Say(Wren, "Don't mistake it for anything personal. I'd do it for the Gannet's rats.");
        }
        else
        {
            W.Award(10, "justice");
            yield return W.Narrate("You brace against the frame and hold, and hold, and shout until your voice cracks. The bell tolls, tolls, tolls with every swing, loud enough to carry to the village.");
            yield return W.Narrate("It takes eleven minutes. Then, out of the dark, a pulling boat: Bram Oddie at the stern, four fishermen at the oars, and a lantern in the bow. They fish Crake off the end of the rope like a very large, very wet sardine.");
            yield return W.Say(_crake, "I demand a lawyer.");
            yield return W.Say(Wren, "You'll get a magistrate. Bram, mind the knots.");
        }
        yield return W.Pause(0.5f);
        yield return W.Narrate("In the long, grey light before dawn the storm blows itself out. Far off, a ship's horn answers the bell from the harbor mouth: the Mary Alder, safe, her lamps blazing.");
        yield return W.Narrate("From the tops of two headlands, two lights burn over a quiet sea. One of them is the Old Light of Brinewick, and tonight, for the first time in twenty years, it tells the truth.");
        W.Award(10, "finale");
        yield return W.Pause(1.2f);
        yield return W.Fade(0);
        W.Finish();
    }
}

using Microsoft.Xna.Framework;
using BrinewickLamp2.Engine;

namespace BrinewickLamp2.Story;

/// <summary>The cove below the harbor: at low water its cave opens.</summary>
public sealed class CoveRoom : Room
{
    public CoveRoom(World w) : base(w, "cove", "The Cove")
    {
        YFar = 98; YNear = 140; ScaleFar = 0.85f; ScaleNear = 1.08f; Fog = 0.1f; Outdoor = true;
        Walk.Add(60, 100, 256, 40);

        ExitSpot("harbor_steps", "steps up to the harbor", 292, 96, 28, 46, 298, 124, "harbor", 40, 124);

        Spot("sea", "sea", 70, 42, 200, 52, 130, 104)
            .On(Verb.Look, () => Narr(W.Phase switch
            {
                1 => "The tide has drawn out a long way, leaving shining sand, weed and the smell of low water. Far out, the sea pretends it never left.",
                2 => "The sea is a roaring black wall, flinging itself at the shingle.",
                _ => "Grey, restless water, coming in with the air of someone who plans to stay.",
            }))
            .On(Verb.Use, Quip("I'm not going in. Next question."));

        Spot("cave", "cave mouth", 8, 80, 50, 34, 66, 108).Primary(Verb.Use)
            .On(Verb.Look, () => W.Phase switch
            {
                1 => Narr("The tide has pulled back from a gaping black mouth in the cliff, wide enough for a cart. Wet tracks lead in. Something drips, patiently."),
                2 => Narr("The cave mouth is completely under the surging sea."),
                _ => Narr("A tide-mark ring in the cliff shows where the sea goes. Right now it goes all the way in: the cave's mouth is under three feet of water."),
            })
            .On(Verb.Use, EnterCave)
            .On(Verb.Open, EnterCave);

        Spot("rock", "tall rock", 190, 56, 66, 40, 226, 108)
            .On(Verb.Look, () => Narr(W.Phase == 1
                ? "The rock where Pilchard was stranded last month. At low water, you can walk right up to it. A few paw prints remain on the top, and a lot of gull."
                : "A tall, barnacled rock, cut off from the beach by deep water. You once got a cat off it. It was the only dry thing about that day."))
            .On(Verb.Use, Quip("Not again. Once was enough."))
            .On(Verb.Take, Quip("Rocks of this size generally resist being taken."));

        Spot("log", "driftwood", 94, 112, 58, 14, 124, 132)
            .On(Verb.Look, Text("A bleached log of driftwood. Someone has sat here to think rather a lot."))
            .On(Verb.Use, Text("You sit for a moment. The sea does what the sea does. You feel faintly better."));

        Spot("crab", "crab", 166, 126, 16, 10, 174, 134)
            .On(Verb.Look, Text("A small crab, patrolling its patch of sand with the confidence of a landlord. Possibly the same crab."))
            .On(Verb.Take, Quip("OW! He didn't like that."))
            .On(Verb.Talk, Quip("Seen a bell? ...no? Typical."));

        Spot("pool", "tide pool", 244, 114, 36, 14, 262, 134)
            .On(Verb.Look, Text("A tide pool, fuller than it looks. A starfish regards you with five-fold disapproval."))
            .On(Verb.Take, Quip("It's holding on harder than I can pull. Fair play to it."));

        Spot("tracks", "wheel tracks", 62, 112, 38, 16, 80, 126).When(() => W.Phase == 1)
            .On(Verb.Look, Text("Two deep wheel-ruts in the wet sand, running from the cave mouth to the foot of the steps and back. Whatever was hauled up here was heavy, round and recent."));
    }

    protected override void Paint(Canvas c)
    {
        int ph = W.Phase;
        Art.Sky(c, 0, 46, ph, 5);
        Art.Sea(c, 42, ph == 1 ? 34 : 56, ph);
        c.Poly(P.Slate, (100, 46), (150, 38), (200, 40), (250, 36), (320, 42), (320, 46));
        int shore = ph == 1 ? 74 : 92;
        c.VGrad(0, shore, 320, 144 - shore, P.SandDark, P.Sand, P.SandLight);
        for (int x = 0; x < 320; x++) c.Rect(x, shore - 2 + (int)(Math.Sin(x * 0.12) * 2), 1, 5, P.Foam);
        c.Dither(0, shore + 4, 320, 8, default, P.SandDark, 6);
        c.Speckle(0, shore + 6, 320, 144 - shore, P.SandDark, 160, 5);
        c.Speckle(0, shore + 6, 320, 144 - shore, P.SandLight, 90, 6);
        // wet sand band at low tide
        if (ph == 1) { c.Dither(0, shore + 2, 320, 22, default, P.SandDark, 8); c.Speckle(0, shore + 6, 320, 20, P.Teal, 40, 8); }
        // cliff
        c.Poly(P.StoneDark, (0, 0), (62, 0), (68, 36), (60, 70), (78, 112), (0, 112));
        c.Poly(P.Stone, (0, 0), (40, 0), (46, 40), (30, 80), (0, 100));
        c.Dither(0, 0, 80, 112, default, P.Navy, 2);
        for (int i = 0; i < 12; i++) c.Line(4 + i * 6, 2 + i * 3, 10 + i * 6, 30 + i * 6, P.StoneDark);
        // cave mouth
        c.Ellipse(32, 99, 24, 20, P.Ink); c.Ellipse(32, 101, 20, 16, P.Navy);
        if (ph != 1) { c.Rect(8, 96, 52, 20, P.Sea); c.Rect(8, 96, 52, 2, P.Teal); c.Dither(8, 98, 52, 16, default, P.SeaDeep, 6); }
        c.Rect(0, 106, 82, 6, P.StoneDark);
        // tide mark on the cliff
        c.Dither(0, 88, 82, 3, default, P.Moss, 8);
        // big rock
        c.Poly(P.StoneDark, (190, 96), (196, 72), (208, 62), (232, 58), (246, 66), (256, 96));
        c.Poly(P.Stone, (200, 94), (204, 74), (214, 64), (232, 60), (232, 94));
        c.Rect(210, 58, 26, 4, P.Stone); c.Rect(210, 58, 26, 1, P.StoneLight);
        c.Speckle(192, 62, 64, 34, P.Haze, 22, 8);
        c.Dither(188, 82, 72, 14, default, P.Teal, ph == 1 ? 2 : 5);
        // driftwood
        c.Poly(P.Wood, (94, 120), (100, 112), (146, 114), (152, 122), (146, 126), (100, 126));
        c.Rect(100, 113, 46, 2, P.WoodLight); c.Rect(100, 124, 46, 2, P.WoodDark);
        // tide pool
        c.Ellipse(262, 122, 18, 5, P.Stone); c.Ellipse(262, 122, 15, 4, P.Sea); c.Ellipse(262, 122, 10, 2, P.Teal);
        c.Disc(256, 122, 1, P.Ember); c.Disc(266, 123, 1, P.Pink);
        // steps up to the harbor
        for (int i = 0; i < 5; i++)
        {
            c.Rect(296 + i * 2, 100 + i * 9, 24 - i * 2, 7, P.StoneLight);
            c.Rect(296 + i * 2, 106 + i * 9, 24 - i * 2, 3, P.StoneDark);
        }
        foreach (var (sx, sy) in new[] { (88, 132), (150, 136), (206, 126), (232, 138), (286, 134) }) { c.Rect(sx, sy, 3, 2, P.White); c.Set(sx + 1, sy, P.Pink); }
        // wheel tracks
        if (ph == 1) { c.Line(70, 114, 100, 124, P.SandDark); c.Line(70, 117, 100, 127, P.SandDark); c.Line(100, 124, 130, 130, P.SandDark); c.Line(100, 127, 130, 133, P.SandDark); }
    }

    public override void Animate(Canvas c, float t)
    {
        int shore = W.Phase == 1 ? 74 : 92;
        for (int i = 0; i < 14; i++)
        {
            int x = (int)((i * 59 + t * (5 + i % 4)) % 320);
            int y = 48 + (i * 17) % Math.Max(10, shore - 52);
            if (((int)(t * 2) + i) % 3 != 0) c.Rect(x, y, 5 + i % 6, 1, W.Phase == 2 ? P.Dusk : P.Foam);
        }
        for (int x = 0; x < 320; x += 2)
        {
            float k = MathF.Sin(x * 0.07f + t * 1.1f);
            if (k > 0.6f) c.Rect(x, shore + (int)(k * 2), 2, 1, P.White);
        }
        int cx = 174 + (int)(MathF.Sin(t * 0.8f) * 8), cy = 132;
        c.Ellipse(cx, cy, 3, 2, P.Ember); c.Set(cx - 2, cy - 3, P.Ember); c.Set(cx + 2, cy - 3, P.Ember);
        c.Set(cx - 4, cy + 1, P.Ember); c.Set(cx + 4, cy + 1, P.Ember); c.Set(cx - 2, cy - 1, P.Ink); c.Set(cx + 2, cy - 1, P.Ink);
    }

    public override IEnumerable<IWait> Enter(bool first)
    {
        if (first) yield return W.Narrate("THE COVE. Waves rattle the shingle. A month ago you pulled a cat off that rock. Now the whole beach seems to be watching you.");
    }

    private IEnumerable<IWait> EnterCave()
    {
        if (W.Phase != 1)
        {
            yield return W.Say(Wren, W.Phase == 2 ? "Underwater. Absolutely not." : "It's under the sea. I'd need gills, or a lower tide.");
            yield break;
        }
        if (!W.Has("lantern_lit"))
        {
            yield return W.Narrate("You step to the mouth of the cave. The dark inside is total, and breathing.");
            yield return W.Say(Wren, "I'd walk straight into a wall in there. I need a light.");
            if (!W.Flag("cave_peeked")) { W.Set("cave_peeked"); }
            yield break;
        }
        yield return W.Do(W.GoTo("cave", 30, 126));
    }
}

/// <summary>The cove cave, dark until Wren has a lit lantern.</summary>
public sealed class CaveRoom : Room
{
    public CaveRoom(World w) : base(w, "cave", "The Cave")
    {
        YFar = 100; YNear = 140; ScaleFar = 0.9f; ScaleNear = 1.1f;
        Walk.Add(8, 104, 304, 36);

        ExitSpot("out", "way out to the cove", 0, 76, 28, 66, 22, 124, "cove", 70, 116);

        Spot("crate", "nailed crate", 190, 74, 46, 36, 212, 122).When(() => !IsDark).Primary(Verb.Open)
            .On(Verb.Look, () => W.Flag("prism_got")
                ? Narr("A crate with its lid prised off, a cloud of straw, and a hollow where the prism lay.")
                : Narr("A stout crate stencilled 'CRAKE & DAUGHTER: GLASS, HANDLE WITH CARE', with the lid nailed down tight."))
            .On(Verb.Open, () => OpenCrate(false))
            .On(Verb.Take, Quip("It weighs a ton, and I've no use for a crate. I want what's in it."))
            .Using("hook", () => OpenCrate(true))
            .Using("knife", Quip("I don't have a knife. Sort of an oversight."));

        Spot("lanterns", "stack of lanterns", 90, 70, 60, 42, 124, 124).When(() => !IsDark)
            .On(Verb.Look, LookLanterns)
            .On(Verb.Take, Quip("They're evidence, not souvenirs. Leave them in place for the magistrate."));

        Spot("cradle", "empty bell cradle", 240, 50, 60, 62, 262, 124).When(() => !IsDark)
            .On(Verb.Look, LookCradle)
            .On(Verb.Take, Quip("There's nothing there to take. That's the problem."));

        Spot("candle", "candle stub", 150, 96, 12, 14, 156, 124).When(() => !IsDark)
            .On(Verb.Look, Text("A fat candle stub melted on a stone ledge, still faintly warm. Recent."))
            .On(Verb.Take, Quip("I've a lantern already."));

        Spot("drips", "dripping rock", 44, 20, 50, 40, 70, 112).When(() => !IsDark)
            .On(Verb.Look, Text("The ceiling sweats, one drop at a time, into a dark pool. It sounds like the sea counting."));

        Spot("dark", "darkness", 30, 8, 280, 130, 120, 120).When(() => IsDark)
            .On(Verb.Look, Text("It's pitch dark. You can see your own hands, and not much further."))
            .On(Verb.Take, Quip("I'd be grabbing at nothing."))
            .On(Verb.Use, Quip("A light first. Then ideas."));
    }

    public override bool IsDark => !W.Has("lantern_lit");

    protected override void Paint(Canvas c)
    {
        c.Rect(0, 0, 320, 104, P.StoneDark);
        for (int i = 0; i < 22; i++) c.Poly(P.Stone, (i * 15 - 6, 0), (i * 15 + 10, 0), (i * 15 + 4 + (i * 7) % 12, 30 + (i * 13) % 34));
        c.Speckle(0, 0, 320, 104, P.Ink, 220, 31);
        c.Dither(0, 0, 320, 104, default, P.Navy, 7);
        // floor of wet sand
        c.VGrad(0, 100, 320, 44, P.SandDark, P.Sand);
        c.Speckle(0, 100, 320, 44, P.SandDark, 120, 9);
        c.Dither(0, 100, 320, 12, default, P.SeaDeep, 5);
        // mouth of the cave on the left
        c.Poly(P.Day, (0, 76), (22, 84), (28, 112), (0, 144)); c.Dither(0, 76, 30, 68, default, P.Fog, 4);
        // lamps
        Art.Crate(c, 190, 74, 46, 36); c.Rect(196, 86, 18, 3, P.Ink); c.Rect(196, 91, 12, 2, P.Ink);
        // lantern stack
        for (int r = 0; r < 3; r++)
            for (int i = 0; i < 5; i++)
            {
                int lx = 92 + i * 11 + (r % 2) * 5, ly = 72 + r * 13;
                c.Rect(lx, ly, 8, 10, P.Red); c.Frame(lx, ly, 8, 10, P.StoneDark); c.Rect(lx + 1, ly - 2, 6, 2, P.StoneDark); c.Rect(lx + 2, ly + 2, 4, 4, P.Amber);
            }
        // cradle
        c.Rect(240, 56, 60, 6, P.WoodDark); c.Rect(240, 56, 60, 1, P.WoodLight);
        c.Rect(244, 56, 5, 56, P.WoodDark); c.Rect(291, 56, 5, 56, P.WoodDark);
        c.Rect(250, 100, 40, 12, P.Wood);
        c.Rect(252, 94, 36, 4, P.Bell); c.Rect(252, 94, 36, 1, P.White);
        c.Line(254, 112, 286, 112, P.WoodDark);
        // drag marks
        for (int i = 0; i < 4; i++) c.Line(30 + i * 3, 128, 238, 112 - i * 2, P.SandDark);
        // candle
        c.Rect(150, 104, 12, 6, P.StoneDark); c.Rect(154, 98, 5, 6, P.White); c.Rect(155, 96, 2, 2, P.Lamp);
    }

    public override void Animate(Canvas c, float t)
    {
        int dy = (int)((t * 20) % 40);
        c.Rect(68, 54 + dy, 1, 3, P.Glass);
        if (W.Has("lantern_lit")) c.Dither(0, 0, 320, 144, default, P.Amber, 1 + (int)(MathF.Sin(t * 9) + 1) % 2);
    }

    public override IEnumerable<IWait> Enter(bool first)
    {
        if (!W.Has("lantern_lit"))
            yield return W.Narrate("THE CAVE. It's dark in here, truly dark. The sound of dripping surrounds you. Somewhere ahead, something big sits in the black.");
        else if (!W.Flag("cave_entered"))
        {
            W.Set("cave_entered");
            W.Award(5, "cave_entered");
            yield return W.Narrate("THE CAVE. Your lantern pushes the dark back a few yards. Wet stone, a floor of ridged sand, and a smell of tar and brine.");
            yield return W.Say(Wren, "This isn't a natural cave. Somebody's been using it.");
        }
    }

    private IEnumerable<IWait> LookLanterns()
    {
        yield return W.Narrate("Dozens of tin lanterns with red-glass fronts, boxed in straw. Every one fitted with a shutter that would flip the colour from red to a plain, steady white.");
        if (!W.Flag("lanterns_seen"))
        {
            W.Set("lanterns_seen");
            W.Award(3, "lanterns_seen");
            yield return W.Say(Wren, "A light that looks red from one side and white from the other. A ship can't tell a false beacon from a true one. And they've got dozens ready.");
        }
    }

    private IEnumerable<IWait> LookCradle()
    {
        yield return W.Narrate("A great timber cradle, big enough for a bell as tall as a man. Deep gouges in the sand lead out to the left, where you came in: something heavy has been dragged here, and dragged away.");
        if (!W.Flag("cradle_seen"))
        {
            W.Set("cradle_seen");
            W.Award(3, "cradle_seen");
            yield return W.Say(Wren, "The bell was here. The drag marks are fresh. Wet, still. 'Friday' came early. They've taken it to the Point.");
        }
    }

    private IEnumerable<IWait> OpenCrate(bool withHook)
    {
        if (W.Flag("prism_got")) { yield return W.Say(Wren, "Empty, now."); yield break; }
        if (!withHook)
        {
            yield return W.Narrate("The lid is nailed down tight. You pull at it until your fingers hurt. It doesn't give.");
            yield return W.Say(Wren, "I need something to lever it with. Something long, with a hook.");
            yield break;
        }
        yield return W.Narrate("You jam the iron hook under the lid and heave. The nails scream, the lid pops, and a drift of straw bursts into the lantern light.");
        yield return W.Narrate("Nestled inside, wrapped in sailcloth, lies a curved slab of cut glass: a lighthouse lens prism, a hundred little suns trapped in it.");
        W.Set("prism_got");
        W.AddItem("prism");
        W.Award(15, "prism");
        yield return W.Say(Wren, "One of the Old Light's missing prisms. They took the real lens apart to make a false one. Right. Now I've something to put it back with.");
    }
}

/// <summary>The sea chart, where Wren picks where to row.</summary>
public sealed class ChartRoom : Room
{
    public ChartRoom(World w) : base(w, "chart", "The Sea Chart")
    {
        HideWren = true;
        Walk.Add(0, 100, 320, 40);

        Spot("home", "back to Brinewick Harbor", 12, 86, 74, 50, 40, 120).Primary(Verb.Use)
            .On(Verb.Look, Text("Brinewick Harbor: the quay, the pier and the tavern's tiny chimney."))
            .On(Verb.Use, () => Go("harbor", 76, 100, "You row home through the chop."));

        Spot("seals", "Seal Rocks", 36, 18, 70, 38, 60, 120).Primary(Verb.Use)
            .On(Verb.Look, Text("Seal Rocks: a low bar of black stone, a smudge of smoke, and a notation: 'MARROW'."))
            .On(Verb.Use, ToSeals);

        Spot("reef", "Wreck Reef", 136, 56, 70, 34, 140, 120).Primary(Verb.Use)
            .On(Verb.Look, Text("Wreck Reef, a long sprinkle of tiny black teeth, with a bell symbol drawn at the seaward end and crossed out in a different, shakier ink."))
            .On(Verb.Use, ToReef);

        Spot("point", "Gannet Point", 232, 18, 78, 50, 280, 120).Primary(Verb.Use)
            .On(Verb.Look, Text("Gannet Point, a hooked finger of rock with a lighthouse symbol and 'THE RACE' written across the water like a warning."))
            .On(Verb.Use, ToPoint);
    }

    protected override void Paint(Canvas c)
    {
        c.Rect(0, 0, 320, 144, P.Chart);
        c.Speckle(0, 0, 320, 144, P.SandDark, 200, 2);
        c.Dither(0, 0, 320, 144, default, P.Wood, 2);
        // frame
        c.Frame(3, 3, 314, 138, P.ChartInk); c.Frame(6, 6, 308, 132, P.ChartInk);
        // water
        c.Rect(8, 8, 304, 128, new Color(0xb8, 0xcc, 0xc0));
        for (int y = 12; y < 134; y += 6) for (int x = 10 + (y / 6 % 2) * 7; x < 310; x += 14) c.Rect(x, y, 4, 1, new Color(0x90, 0xac, 0xa8));
        // land masses
        c.Poly(P.SandLight, (8, 96), (30, 88), (60, 84), (88, 92), (98, 110), (96, 136), (8, 136)); c.Dither(8, 96, 90, 40, default, P.Sand, 4);
        c.Poly(P.SandLight, (230, 18), (260, 14), (300, 22), (312, 40), (296, 58), (262, 50), (246, 62), (236, 50)); c.Dither(230, 14, 82, 48, default, P.Sand, 4);
        c.Poly(P.SandLight, (38, 26), (68, 22), (100, 30), (92, 46), (60, 52), (40, 42)); c.Dither(38, 22, 62, 30, default, P.Sand, 4);
        // reef dots
        for (int i = 0; i < 24; i++) c.Set(140 + (i * 13) % 66, 64 + (i * 7) % 24, P.ChartInk);
        for (int i = 0; i < 16; i++) c.Set(150 + (i * 17) % 50, 66 + (i * 5) % 20, P.ChartInk);
        // symbols
        c.Rect(106, 108, 5, 10, P.ChartInk); c.Rect(104, 106, 9, 3, P.ChartInk); // harbor mark spot
        c.Rect(280, 40, 3, 14, P.Red); c.Rect(278, 38, 7, 3, P.Red);
        // dotted routes
        for (int x = 100; x < 140; x += 5) c.Rect(x, 100 - (x - 100) / 3, 2, 1, P.ChartInk);
        for (int x = 210; x < 270; x += 5) c.Rect(x, 82 - (x - 210) / 5, 2, 1, P.Red);
        // compass rose
        int cx = 40, cy = 62;
        c.Disc(cx, cy, 11, P.Chart); c.Frame(cx - 11, cy - 11, 22, 22, P.ChartInk);
        c.Poly(P.ChartInk, (cx, cy - 16), (cx + 3, cy), (cx - 3, cy)); c.Poly(P.Red, (cx, cy + 14), (cx + 3, cy), (cx - 3, cy));
        c.Poly(P.ChartInk, (cx - 14, cy), (cx, cy - 3), (cx, cy + 3)); c.Poly(P.ChartInk, (cx + 14, cy), (cx, cy - 3), (cx, cy + 3));
        PixelFont.Draw(c, "N", cx - 2, cy - 27, P.ChartInk);
        // labels
        PixelFont.Draw(c, "BRINEWICK", 18, 120, P.ChartInk);
        PixelFont.Draw(c, "SEAL ROCKS", 38, 54, P.ChartInk);
        PixelFont.Draw(c, "WRECK REEF", 134, 92, P.ChartInk);
        PixelFont.Draw(c, "GANNET PT", 250, 66, P.ChartInk);
        PixelFont.Draw(c, "THE RACE", 214, 88, P.Red);
    }

    public override void Animate(Canvas c, float t)
    {
        // a little dinghy bobbing near the harbor
        int bob = (int)(MathF.Sin(t * 2) * 1.5f);
        c.Poly(P.WoodDark, (118, 112 + bob), (132, 112 + bob), (129, 117 + bob), (121, 117 + bob));
        c.Line(125, 112 + bob, 125, 104 + bob, P.WoodDark);
        for (int i = 0; i < 10; i++) c.Rect(((i * 61 + (int)(t * 6)) % 300) + 8, 14 + (i * 23) % 110, 5, 1, P.White);
        if (W.Phase == 2) { c.Dither(8, 8, 304, 128, default, P.Navy, 9); c.Rect(280, 36, 4, 6, P.Lamp); }
    }

    public override IEnumerable<IWait> Enter(bool first)
    {
        if (first) yield return W.Narrate("THE SEA CHART. You sit in the dinghy with the chart across your knees and a clear view of every rock that could kill you. Click where you want to row.");
    }

    private IEnumerable<IWait> Go(string room, int x, int y, string line)
    {
        yield return W.Narrate(line);
        yield return W.Do(W.GoTo(room, x, y));
    }

    private IEnumerable<IWait> ToSeals()
    {
        if (W.Phase == 2) { yield return W.Do(W.Die("You steer for Seal Rocks in the teeth of the storm. A breaker lifts the dinghy and flips her like a pancake.")); yield break; }
        W.Award(4, "first_row");
        yield return W.Do(Go("seals", 30, 126, "You row out across the grey swell. Seal Rocks rise out of the haze, and a seal watches you come."));
    }

    private IEnumerable<IWait> ToReef()
    {
        if (W.Phase == 0) { yield return W.Say(Wren, "The reef's under the tide. It'll show itself at low water."); yield break; }
        if (W.Phase == 2) { yield return W.Do(W.Die("You make for Wreck Reef in the storm. You find it, though not the way you intended: the dinghy goes up on its teeth and comes apart.")); yield break; }
        W.Award(4, "first_row");
        yield return W.Do(Go("reef", 40, 126, "You row out toward the Gannet's broken mast. The reef shows its teeth, dry now, in the long afternoon light."));
    }

    private IEnumerable<IWait> ToPoint()
    {
        if (W.Phase < 2)
        {
            yield return W.Narrate("You turn the dinghy east. Off Gannet Point the sea has gone to a seething, lumpy brown: the race, running full on the ebb.");
            yield return W.Say(Wren, "Not in daylight, not on this tide. The race would take me onto the rocks. Slack water, after dark, as Tamsin said.");
            yield break;
        }
        yield return W.Narrate("You haul on the oars, bow into the swell. Rain drives horizontally. Behind you, Brinewick Light swings its gold beam over the water; ahead, on the Point, a second light burns hard and white and wrong.");
        yield return W.Do(W.GoTo("gannet", 40, 126));
    }
}

/// <summary>Seal Rocks: Old Marrow the signalman, and Clement the seal who guards the landing.</summary>
public sealed class SealsRoom : Room
{
    private readonly Actor _marrow, _seal;

    public SealsRoom(World w) : base(w, "seals", "Seal Rocks")
    {
        YFar = 100; YNear = 140; ScaleFar = 0.88f; ScaleNear = 1.08f; Fog = 0.08f; Outdoor = true;
        Walk.Add(6, 104, 308, 36);

        _marrow = new Actor("marrow", "Old Marrow", Sprites.Person(Sprites.MarrowLook), Voices.Marrow) { X = 252, Y = 118, FaceLeft = true, SpriteScale = 1.1f };
        _seal = new Actor("clement", "Clement", Sprites.Seal(), P.Haze) { X = 148, Y = 126, SpriteScale = 1.3f, Speed = 40 };
        Actors.Add(_marrow); Actors.Add(_seal);

        ExitSpot("boat", "dinghy back to the chart", 0, 100, 36, 44, 24, 124, "chart", 160, 100);

        Spot("seal", "seal", 124, 108, 48, 24, 112, 128).When(() => !W.Flag("seal_fed")).Primary(Verb.Talk)
            .On(Verb.Look, Text("A big grey seal, flat across the landing like a draught excluder. She has an expression of enormous, wet patience, and a hungry eye on your pockets."))
            .On(Verb.Talk, Quip("Hello. Er. Hello, madam. Could I get past?"))
            .On(Verb.Take, Quip("She's a hundred and fifty kilos of seal, and not at all interested in being taken."))
            .Using("fish", FeedSeal).Giving("fish", FeedSeal);

        Spot("marrow_far", "Old Marrow", 232, 90, 22, 32, 130, 124).When(() => !W.Flag("seal_fed")).Primary(Verb.Talk)
            .On(Verb.Look, Text("An old man in a sou'wester and a very long white beard, standing on the far side of the seal, waving."))
            .On(Verb.Talk, () => Shout());

        Spot("marrow", "Old Marrow", 146, 92, 22, 32, 176, 124).When(() => W.Flag("seal_fed")).Primary(Verb.Talk)
            .On(Verb.Look, Text("Old Marrow, a hermit with a beard to his belt and a sou'wester to his eyebrows. Fifty years a signalman for the Navy, thirty a hermit for his own good."))
            .On(Verb.Talk, TalkMarrow)
            .On(Verb.Take, Quip("He's an old man, not a lobster pot."));

        Spot("hut", "hut", 210, 56, 78, 56, 250, 122)
            .On(Verb.Look, Text("A hut built from the ribs of three wrecks: planks of teak, painted pine and one bright blue door with a ship's name on it. Smoke wanders out of a tin chimney."))
            .On(Verb.Open, Quip("It's his home. I'll wait to be asked in."));

        Spot("flags", "signal flags", 284, 30, 30, 40, 280, 116)
            .On(Verb.Look, Text("A line of signal flags on a stripped mast, most of them patched from curtains. One's labelled in Marrow's hand: 'MEANS: I REQUIRE A LARGE SANDWICH.'"));

        Spot("fire", "fire pit", 200, 112, 30, 16, 214, 130)
            .On(Verb.Look, Text("A neat ring of stones with a smoking kettle, three mugs and a very small amount of soot."))
            .On(Verb.Use, Quip("It's Marrow's hearth. I'll let him do the poking."));

        Spot("seals", "other seals", 40, 98, 70, 30, 60, 128)
            .On(Verb.Look, Text("Four more seals, sprawled over the rocks like bags of wet washing, ignoring each other with great dignity."))
            .On(Verb.Talk, Quip("Good morning. ...Nobody likes me."));

        Spot("sea", "sea", 0, 40, 320, 58, 70, 108)
            .On(Verb.Look, Text("A long swell sliding under the haze, no longer bothering to look dangerous."));
    }

    public override void Sync()
    {
        _seal.Visible = !W.Flag("seal_fed");
        if (W.Flag("seal_fed")) _marrow.PlaceAt(176, 124);
        else _marrow.PlaceAt(252, 118);
    }

    protected override void Paint(Canvas c)
    {
        int ph = W.Phase;
        Art.Sky(c, 0, 56, ph, 23);
        Art.Sea(c, 52, 48, ph);
        c.VGrad(0, 98, 320, 46, P.StoneLight, P.Stone, P.StoneDark);
        c.Speckle(0, 98, 320, 46, P.StoneDark, 160, 12);
        c.Speckle(0, 98, 320, 46, P.White, 50, 13);
        for (int i = 0; i < 9; i++) Art.Rock(c, i * 36 - 8, 90 + (i * 7) % 12, 40, 18, i + 3);
        // landing steps
        c.Rect(0, 100, 38, 44, P.StoneDark);
        for (int i = 0; i < 4; i++) c.Rect(0, 104 + i * 9, 36 - i * 3, 7, P.Stone);
        // hut
        c.Rect(214, 66, 70, 42, P.Wood);
        for (int x = 214; x < 284; x += 7) c.Rect(x, 66, 1, 42, P.WoodDark);
        c.Poly(P.RoofDark, (208, 68), (249, 48), (290, 68));
        c.Rect(230, 78, 18, 30, P.Teal); c.Frame(230, 78, 18, 30, P.WoodDark); c.Rect(238, 78, 1, 30, P.WoodDark);
        PixelFont.Draw(c, "ETTA", 231, 82, P.White);
        c.Rect(258, 76, 16, 14, P.WoodDark); c.Rect(260, 78, 12, 10, P.Lamp);
        c.Rect(272, 50, 6, 10, P.StoneDark);
        // flagpole
        c.Rect(296, 28, 2, 76, P.WoodDark);
        for (int i = 0; i < 4; i++) { c.Rect(284, 30 + i * 8, 10, 6, i % 2 == 0 ? P.Red : (i == 1 ? P.Yellow : P.Teal)); c.Rect(288, 30 + i * 8, 2, 6, P.White); }
        // fire ring
        c.Ellipse(214, 122, 14, 4, P.StoneDark); c.Ellipse(214, 122, 10, 3, P.Ink);
    }

    public override void Animate(Canvas c, float t)
    {
        for (int i = 0; i < 12; i++)
        {
            int x = (int)((i * 41 + t * (5 + i % 4)) % 320);
            c.Rect(x, 56 + (i * 9) % 38, 5 + i % 6, 1, W.Phase == 2 ? P.Dusk : P.Foam);
        }
        for (int i = 0; i < 5; i++)
        {
            float k = (t * 0.5f + i * 0.2f) % 1f;
            c.Disc(214 + (int)(MathF.Sin(t + i) * 3), 116 - (int)(k * 30), 1 + (int)(k * 2), P.Haze);
        }
        c.Rect(210, 116, 8, 5, P.Ember); c.Rect(211, 115, 6, 3, P.Lamp);
    }

    public override IEnumerable<IWait> Enter(bool first)
    {
        if (first)
        {
            yield return W.Narrate("SEAL ROCKS. A low, black archipelago lazing in the swell, strewn with seals. A hut stands at the far end, built from the ribs of wrecks.");
            if (!W.Flag("seal_fed")) yield return W.Say(Wren, "There's a person over there. But one rather large seal is in the way.");
        }
    }

    private IEnumerable<IWait> Shout()
    {
        yield return W.Say(Wren, "Hello! Mr Marrow? I need to talk to you!");
        yield return W.Say(_marrow, "Can't hear! Clement's in your way! She'll shift for a fish. Nothing else!");
    }

    private IEnumerable<IWait> FeedSeal()
    {
        W.RemoveItem("fish");
        yield return W.Say(Wren, "Here, Clement. Bram's compliments.");
        yield return W.Narrate("The sardine vanishes with a snap and a gulp. The seal gives you a look of the deepest respect, rolls over twice, and slides off into the swell with a splash.");
        _seal.SetPath([new Vector2(130, 122), new Vector2(110, 108)]);
        yield return new WalkWait(_seal);
        _seal.Visible = false;
        W.Set("seal_fed");
        W.Award(6, "seal_fed");
        _marrow.SetPath([new Vector2(200, 124), new Vector2(176, 124)]);
        yield return new WalkWait(_marrow);
        yield return W.Say(_marrow, "Well, I'll be. She hasn't moved for a stranger since the Armistice. Come up, come up!");
    }

    private IEnumerable<IWait> TalkMarrow()
    {
        yield return W.Do(Dialogue("I should go.", () => Say("Fair winds, lamplighter. And mind the Point."),
            T("Who are you?", Who, once: true),
            T("Tell me about the Brinewick Bell.", BellTale, once: true),
            T("Seen anything odd out by the Point?", Jory, once: true),
            T("Could you teach me to signal?", Teach, once: true)));
    }

    private IEnumerable<IWait> Say(string line) { yield return W.Say(_marrow, line); }

    private IEnumerable<IWait> Who()
    {
        yield return W.Say(_marrow, "Josiah Marrow, signalman, retired. Fifty years flashing lamps at ships that rarely answered. These seals answer a good deal better.");
        yield return W.Say(_marrow, "Seen more weather than most men have had hot dinners. Don't mind the beard. It's very much alive.");
    }

    private IEnumerable<IWait> BellTale()
    {
        yield return W.Say(_marrow, "The Brinewick Bell! Ah, I miss her. Tink, tonk, tink on the swell, every night from my hut. Nobody believes me, but I could tell the state of the tide by her pitch.");
        yield return W.Say(_marrow, "She went quiet twenty years ago. And last winter, in a southwesterly gale, I heard her again, faint, off the Point. Somebody's put her somewhere she can't be heard.");
    }

    private IEnumerable<IWait> Jory()
    {
        yield return W.Say(_marrow, "Jory Mulch rows over to the Point every dusk, regular as a clock, with a hamper and a lantern. Big lad. Soft. Fond of his supper above everything.");
        yield return W.Say(_marrow, "Between you and me, a hot meal on a cold night and he'd forget his own mother. I've watched him weep over a pasty.");
        W.Set("jory_hungry");
        W.Award(3, "jory_hungry");
    }

    private IEnumerable<IWait> Teach()
    {
        yield return W.Say(Wren, "Mr Marrow, when I light the Old Light tonight I'll need to talk to a ship. Could you teach me the signals?");
        yield return W.Say(_marrow, "A ship? Which?");
        yield return W.Say(Wren, "The Mary Alder, Captain Quill. And a man called Crake who's drawing ships onto the reef.");
        yield return W.Say(_marrow, "Quill! I taught that boy his Morse. Well. It's simple, lamplighter. A shutter on the lamp, and two kinds of flash: long and short.");
        yield return W.Say(_marrow, "The word you want is K. 'Go ahead, the channel is open.' Long, short, long. You flash it when the lamp's burning true, and Quill will answer.");
        yield return W.Narrate("Marrow scribbles on a greasy card and presses it into your hand.");
        W.AddItem("card");
        W.Set("morse_learned");
        W.Award(12, "morse");
        yield return W.Say(_marrow, "Don't get it backwards. A short first and he'll take it for a fishing boat in trouble.");
    }
}

/// <summary>Wreck Reef, dry at low water: the Gannet's grave and the empty bell post.</summary>
public sealed class ReefRoom : Room
{
    public ReefRoom(World w) : base(w, "reef", "Wreck Reef")
    {
        YFar = 100; YNear = 140; ScaleFar = 0.88f; ScaleNear = 1.08f; Outdoor = true;
        Walk.Add(8, 104, 304, 36);

        ExitSpot("boat", "dinghy back to the chart", 0, 100, 36, 44, 24, 124, "chart", 160, 100);

        Spot("wreck", "wreck of the Gannet", 90, 40, 130, 70, 150, 122)
            .On(Verb.Look, Text("The Gannet, a forty-foot fishing smack, lies on her side with her keel to the sea like a stranded whale. Her mast is snapped, her nets are everywhere, and she smells of the dark inside of boats."))
            .On(Verb.Open, Quip("The hatch is jammed. I think she'd like to be left in peace."))
            .On(Verb.Take, Quip("There's probably a lot of fish, but no."));

        Spot("nameboard", "nameboard", 120, 70, 44, 14, 140, 120)
            .On(Verb.Look, Nameboard)
            .On(Verb.Take, Quip("It's screwed fast to her stern. Her skipper might want it."));

        Spot("ring", "life ring", 192, 56, 20, 20, 200, 120)
            .On(Verb.Look, LifeRing)
            .On(Verb.Take, Quip("It's lashed to the rail. And the Gannet will need it when she's raised."));

        Spot("post", "bell post", 258, 30, 40, 90, 262, 118).Primary(Verb.Look)
            .On(Verb.Look, BellPost)
            .On(Verb.Take, Quip("It's solid iron bolted into the reef."))
            .On(Verb.Use, Quip("Sans bell, there's nothing to use."));

        Spot("pools", "tide pools", 16, 116, 70, 20, 50, 132)
            .On(Verb.Look, Text("Rock pools bright with anemones. One of them has a hermit crab in a boot."))
            .On(Verb.Take, Quip("The crab wouldn't give up the boot. Neither would I."));

        Spot("gulls", "gulls", 20, 60, 70, 40, 60, 118)
            .On(Verb.Look, Text("A raft of gulls shouting on the reef. They've found the Gannet's stores. They've found them in a big way."))
            .On(Verb.Talk, Quip("'Excuse me?' ... 'MINE!' Nothing there for me."));

        Spot("sea", "sea", 0, 40, 320, 56, 70, 108)
            .On(Verb.Look, Text("The sea has drawn back, leaving the reef bare and glistening. In a few hours it'll all be under again."));
    }

    protected override void Paint(Canvas c)
    {
        int ph = W.Phase;
        Art.Sky(c, 0, 50, ph, 29);
        Art.Sea(c, 46, 54, ph);
        c.VGrad(0, 96, 320, 48, P.Stone, P.StoneDark, P.Ink);
        c.Speckle(0, 96, 320, 48, P.StoneLight, 110, 4);
        c.Speckle(0, 96, 320, 48, P.Moss, 90, 5);
        for (int i = 0; i < 12; i++) Art.Rock(c, i * 28 - 10, 86 + (i * 5) % 14, 36, 22, i + 7);
        // the Gannet, on her side
        c.Poly(P.WoodDark, (92, 104), (112, 70), (200, 56), (226, 84), (214, 108), (130, 112));
        c.Poly(P.Wood, (108, 100), (122, 76), (196, 64), (210, 84), (206, 102), (136, 106));
        for (int i = 0; i < 6; i++) c.Line(116 + i * 16, 100 - i * 2, 130 + i * 14, 70 + i * 2, P.WoodDark);
        c.Rect(190, 36, 4, 40, P.WoodDark); c.Rect(188, 36, 8, 2, P.WoodLight);
        c.Line(194, 40, 232, 56, P.Haze); c.Line(194, 44, 226, 62, P.Haze);
        c.Rect(124, 72, 42, 14, P.White); c.Frame(124, 72, 42, 14, P.WoodDark);
        PixelFont.Draw(c, "GANNET", 128, 76, P.Navy);
        // life ring
        c.Disc(202, 66, 8, P.Red); c.Disc(202, 66, 4, P.WoodDark); c.Rect(196, 66, 12, 3, P.White);
        // the empty post
        c.Rect(268, 34, 8, 84, P.StoneDark); c.Rect(268, 34, 3, 84, P.Stone);
        c.Rect(258, 30, 28, 6, P.StoneDark); c.Rect(258, 30, 28, 1, P.Stone);
        c.Rect(262, 36, 3, 20, P.Rust); c.Rect(282, 36, 3, 20, P.Rust);
        c.Rect(266, 112, 12, 6, P.Stone);
        for (int i = 0; i < 3; i++) c.Rect(260 + i * 8, 28, 3, 2, P.Ink);
    }

    public override void Animate(Canvas c, float t)
    {
        for (int i = 0; i < 12; i++)
        {
            int x = (int)((i * 41 + t * (5 + i % 4)) % 320);
            c.Rect(x, 50 + (i * 9) % 40, 5 + i % 6, 1, P.Foam);
        }
        for (int i = 0; i < 4; i++)
        {
            int gx = (int)((t * (14 + i * 3) + i * 70) % 340) - 10, gy = 20 + i * 8 + (int)(MathF.Sin(t * 3 + i) * 2);
            bool up = ((int)(t * 5) + i) % 2 == 0;
            c.Line(gx - 3, gy + (up ? -1 : 1), gx, gy, P.Ink); c.Line(gx, gy, gx + 3, gy + (up ? -1 : 1), P.Ink);
        }
    }

    public override IEnumerable<IWait> Enter(bool first)
    {
        if (first)
        {
            yield return W.Narrate("WRECK REEF. With the tide out, the reef is a long field of black teeth and bright weed, and across it, tilted like a toppled tower, the Gannet.");
            yield return W.Say(Wren, "Eleven men's lives went onto this reef, and every one of them lived. That was luck, not light.");
        }
    }

    private IEnumerable<IWait> Nameboard()
    {
        yield return W.Narrate("GANNET, BRINEWICK, in white letters on blue. Beneath the stern rail there's a long scrape of fresh paint, and a smear of black grease, as though someone leaned out of a boat to take a good look.");
        if (!W.Flag("nameboard_seen"))
        {
            W.Set("nameboard_seen");
            W.Award(8, "nameboard");
            yield return W.Say(Wren, "Someone came out here at low water after she struck, and took something off her. Hawser, compass, log, lantern. They looted her before the village woke.");
        }
    }

    private IEnumerable<IWait> LifeRing()
    {
        yield return W.Narrate("A red-and-white life ring lashed to the rail. On it, stencilled: GANNET. Not one of the crew had time to throw it.");
        if (!W.Flag("ring_seen")) { W.Set("ring_seen"); W.Award(6, "ring"); }
    }

    private IEnumerable<IWait> BellPost()
    {
        yield return W.Narrate("A stout iron post, taller than a man, with a crown of heavy hooks where a bell would have hung. Four great bolts have been sawn clean through. The cuts are bright and silver. Twenty years should have rusted them.");
        yield return W.Narrate("But there's fresh grease on the hooks, and a new sawn mark beside the old. Somebody has been back to take or leave something.");
        if (!W.Flag("post_seen"))
        {
            W.Set("post_seen");
            W.Award(3, "post");
            yield return W.Say(Wren, "Sawn, not broken. The bell didn't fall. It was stolen. And whoever stole it greased the hooks to hang it again somewhere else.");
        }
    }
}

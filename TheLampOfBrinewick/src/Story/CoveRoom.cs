using Microsoft.Xna.Framework;
using BrinewickLamp.Engine;

namespace BrinewickLamp.Story;

/// <summary>The windswept cove: Bram's lost pipe, and a stranded cat.</summary>
public sealed class CoveRoom : Room
{
    private readonly Actor _cat;

    public CoveRoom(World w) : base(w, "cove", "The Cove")
    {
        YFar = 98; YNear = 140; ScaleFar = 0.85f; ScaleNear = 1.08f; Fog = 0.3f;
        Walk.Add(68, 102, 248, 38);

        _cat = new Actor("pilchard", "Pilchard", Sprites.Cat(), P.White) { X = 224, Y = 62, Speed = 70 };
        Actors.Add(_cat);

        ExitSpot("harbor_steps", "steps up to the harbor", 292, 96, 28, 46, 298, 124, "harbor", 40, 124);

        Spot("cat", "cat", 212, 46, 26, 18, 226, 108).When(() => !W.Flag("cat_rescued")).Primary(Verb.Talk)
            .On(Verb.Look, Text("A ginger cat, stranded on the rock by the tide, glaring at the water as though it owes her money."))
            .On(Verb.Talk, TalkCat)
            .On(Verb.Take, Quip("It's thirty feet of freezing water away. She's safer there than I would be."))
            .Using("fish", FeedCat)
            .Giving("fish", FeedCat);

        Spot("rock", "tall rock", 190, 56, 66, 40, 226, 108).When(() => true)
            .On(Verb.Look, Text("A tall, barnacled rock, cut off from the beach by deep water. The tide is not shy about it."))
            .On(Verb.Use, ClimbRock)
            .On(Verb.Open, ClimbRock)
            .On(Verb.Take, Quip("Rocks of this size generally resist being taken."));

        Spot("pipe", "something shiny", 110, 124, 16, 10, 118, 134)
            .When(() => !W.Has("pipe") && !W.Flag("pipe_returned")).Primary(Verb.Take)
            .On(Verb.Look, Text("Half-buried in the sand, glinting: the brass bowl of a pipe."))
            .On(Verb.Take, TakePipe);

        Spot("log", "driftwood", 94, 112, 58, 14, 124, 132)
            .On(Verb.Look, Text("A bleached log of driftwood. Someone has sat here to think rather a lot."))
            .On(Verb.Use, Text("You sit for a moment. The sea does what the sea does. You feel faintly better."));

        Spot("crab", "crab", 166, 126, 16, 10, 174, 134)
            .On(Verb.Look, Text("A small crab, patrolling its patch of sand with the confidence of a landlord."))
            .On(Verb.Take, Quip("OW! He didn't like that."))
            .On(Verb.Talk, Quip("Any chance you've seen a pipe? ...no? Typical."));

        Spot("pool", "tide pool", 244, 114, 36, 14, 262, 134)
            .On(Verb.Look, Text("A tide pool. A starfish regards you with five-fold disapproval."))
            .On(Verb.Take, Quip("It's holding on harder than I can pull. Fair play to it."));

        Spot("cave", "dark cave", 10, 86, 40, 24, 70, 108)
            .On(Verb.Look, Text("A narrow cave in the cliff. Something drips inside, patiently."))
            .On(Verb.Use, Quip("No. Absolutely not. It's mostly drips in there."))
            .On(Verb.Open, Quip("There's nothing to open. It's a hole."));

        Spot("sea", "sea", 70, 42, 120, 52, 130, 106)
            .On(Verb.Look, Text("Grey, restless water. The tide is coming in with the air of someone who plans to stay."))
            .On(Verb.Use, Quip("I'm not going in. Next question."));
    }

    protected override void Paint(Canvas c)
    {
        c.VGrad(0, 0, 320, 46, P.Navy, P.Indigo, P.Dusk, P.Pink, P.Peach);
        c.Speckle(0, 0, 320, 18, P.White, 22, 21);
        for (int i = 0; i < 4; i++) c.Dither(30 + i * 80, 12 + (i * 9) % 14, 56, 6, default, P.Haze, 5);
        c.VGrad(0, 42, 320, 56, P.Teal, P.Sea, P.SeaDeep);
        c.Rect(0, 42, 320, 1, P.Peach);
        // far headland
        c.Poly(P.Slate, (100, 46), (150, 38), (200, 40), (250, 36), (320, 42), (320, 46));
        // sand
        c.VGrad(0, 92, 320, 52, P.SandDark, P.Sand, P.SandLight);
        for (int x = 0; x < 320; x++) c.Rect(x, 90 + (int)(Math.Sin(x * 0.12) * 2), 1, 5, P.Foam);
        c.Dither(0, 96, 320, 8, default, P.SandDark, 6);
        c.Speckle(0, 98, 320, 46, P.SandDark, 160, 5);
        c.Speckle(0, 98, 320, 46, P.SandLight, 90, 6);
        // cliff
        c.Poly(P.StoneDark, (0, 0), (62, 0), (68, 36), (60, 70), (78, 112), (0, 112));
        c.Poly(P.Stone, (0, 0), (40, 0), (46, 40), (30, 80), (0, 100));
        c.Dither(0, 0, 80, 112, default, P.Navy, 2);
        for (int i = 0; i < 12; i++) c.Line(4 + i * 6, 2 + i * 3, 10 + i * 6, 30 + i * 6, P.StoneDark);
        c.Ellipse(30, 99, 18, 12, P.Ink); c.Ellipse(30, 101, 14, 9, P.Navy);
        c.Rect(0, 106, 82, 6, P.StoneDark);
        // big rock
        c.Poly(P.StoneDark, (190, 96), (196, 72), (208, 62), (232, 58), (246, 66), (256, 96));
        c.Poly(P.Stone, (200, 94), (204, 74), (214, 64), (232, 60), (232, 94));
        c.Rect(210, 58, 26, 4, P.Stone); c.Rect(210, 58, 26, 1, P.StoneLight);
        c.Speckle(192, 62, 64, 34, P.Haze, 22, 8);
        c.Dither(188, 82, 72, 14, default, P.Teal, 5);
        // driftwood
        c.Poly(P.Wood, (94, 120), (100, 112), (146, 114), (152, 122), (146, 126), (100, 126));
        c.Rect(100, 113, 46, 2, P.WoodLight); c.Rect(100, 124, 46, 2, P.WoodDark);
        c.Line(110, 114, 108, 108, P.WoodDark); c.Line(130, 113, 134, 107, P.WoodDark);
        // tide pool
        c.Ellipse(262, 122, 18, 5, P.Stone); c.Ellipse(262, 122, 15, 4, P.Sea); c.Ellipse(262, 122, 10, 2, P.Teal);
        c.Disc(256, 122, 1, P.Ember); c.Disc(266, 123, 1, P.Pink);
        // steps up to the harbor (right)
        for (int i = 0; i < 5; i++)
        {
            c.Rect(296 + i * 2, 100 + i * 9, 24 - i * 2, 7, P.StoneLight);
            c.Rect(296 + i * 2, 106 + i * 9, 24 - i * 2, 3, P.StoneDark);
        }
        // a few shells
        foreach (var (sx, sy) in new[] { (88, 132), (150, 136), (206, 126), (232, 138), (286, 134) }) { c.Rect(sx, sy, 3, 2, P.White); c.Set(sx + 1, sy, P.Pink); }
        // seaweed
        for (int i = 0; i < 6; i++) c.Line(210 + i * 6, 94, 208 + i * 7, 90 - i % 3, P.GrassDark);
    }

    public override void Animate(Canvas c, float t)
    {
        for (int i = 0; i < 18; i++)
        {
            int x = (int)((i * 59 + t * (5 + i % 4)) % 320);
            int y = 48 + (i * 17) % 38;
            if (((int)(t * 2) + i) % 3 != 0) c.Rect(x, y, 5 + i % 6, 1, P.Foam);
        }
        // breaking waves along the shoreline
        for (int x = 0; x < 320; x += 2)
        {
            float k = MathF.Sin(x * 0.07f + t * 1.1f);
            if (k > 0.6f) c.Rect(x, 92 + (int)(k * 2), 2, 1, P.White);
        }
        // pipe glint
        if (!W.Has("pipe") && !W.Flag("pipe_returned"))
        {
            c.Rect(116, 129, 5, 3, P.Brass); c.Rect(116, 129, 5, 1, P.BrassDark);
            if ((int)(t * 2.5f) % 3 == 0) { c.Set(118, 126, P.White); c.Rect(117, 127, 3, 1, P.White); c.Set(118, 128, P.White); }
        }
        // crab
        int cx = 174 + (int)(MathF.Sin(t * 0.8f) * 8), cy = 132;
        c.Ellipse(cx, cy, 3, 2, P.Ember); c.Set(cx - 2, cy - 3, P.Ember); c.Set(cx + 2, cy - 3, P.Ember);
        c.Set(cx - 4, cy + 1, P.Ember); c.Set(cx + 4, cy + 1, P.Ember); c.Set(cx - 2, cy - 1, P.Ink); c.Set(cx + 2, cy - 1, P.Ink);
    }

    public override IEnumerable<IWait> Enter(bool first)
    {
        if (!first) yield break;
        yield return W.Narrate("THE COVE. Waves rattle the shingle. Far out on a rock, a lone ginger cat glares at the tide.");
        yield return W.Say(Wren, "That poor thing. There must be a way to coax her down.");
    }

    private IEnumerable<IWait> TakePipe()
    {
        W.AddItem("pipe");
        W.Award(5, "pipe_found");
        yield return W.Narrate("You dig the pipe out of the sand: a brass-bowled pipe with a well-chewed stem. A tiny B.O. is scratched on the bowl.");
    }

    private IEnumerable<IWait> TalkCat()
    {
        yield return W.Say(Wren, "Here, kitty kitty!");
        yield return W.Say(_cat, "Mrrow.");
        yield return W.Say(Wren, "Not impressed. I should find something she'd actually want.");
    }

    private IEnumerable<IWait> ClimbRock()
    {
        yield return W.Say(Wren, "It's only a little wet. How hard can it be?");
        yield return W.Narrate("You wade out and heave yourself at the rock. The rock, unmoved, lets you do it.");
        yield return W.Do(W.Die("A wave arrives from nowhere and takes you with it, like a very rude guest."));
    }

    private IEnumerable<IWait> FeedCat()
    {
        W.RemoveItem("fish");
        yield return W.Say(Wren, "Here, Pilchard. I've got a sardine with your name on it.");
        yield return W.Narrate("You lob the sardine in a high arc. It lands on the rock with a wet slap.");
        yield return W.Say(_cat, "Mrrp?");
        yield return W.Pause(0.4f);
        _cat.SetPath([new Vector2(222, 80), new Vector2(222, 100), new Vector2(236, 110)]);
        yield return new WalkWait(_cat);
        yield return W.Narrate("Pilchard leaps down, inhales the sardine in a single tragic gulp, and winds around your ankles, purring like a small, damp engine.");
        yield return W.Say(Wren, "Come on, you. Maud's worried sick.");
        _cat.SetPath([new Vector2(270, 118), new Vector2(298, 124), new Vector2(310, 126)]);
        yield return new WalkWait(_cat);
        _cat.Visible = false;
        W.Set("cat_rescued");
        W.Award(15, "cat_rescued");
        yield return W.Narrate("Pilchard trots off up the steps toward the harbor, tail high, as though she'd planned the whole thing.");
    }
}

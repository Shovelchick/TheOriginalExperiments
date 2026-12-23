using Microsoft.Xna.Framework;
using BrinewickLamp.Engine;

namespace BrinewickLamp.Story;

/// <summary>The Drowned Bell tavern: Maud the innkeeper holds the lighthouse key.</summary>
public sealed class TavernRoom : Room
{
    private static readonly Color MaudVoice = new(0xf0, 0x8f, 0xb0);
    private readonly Actor _maud, _cat;

    public TavernRoom(World w) : base(w, "tavern", "The Drowned Bell")
    {
        YFar = 100; YNear = 140; ScaleFar = 0.9f; ScaleNear = 1.1f;
        Walk.Add(10, 104, 306, 36).Block(92, 104, 56, 18);

        _maud = new Actor("maud", "Maud", Sprites.Person(Sprites.MaudLook), MaudVoice) { X = 250, Y = 98, FaceLeft = true, SpriteScale = 1.25f };
        _cat = new Actor("pilchard", "Pilchard", Sprites.Cat(), P.White) { X = 196, Y = 85, SpriteScale = 1.2f, Visible = false };
        Actors.Add(_maud);
        Actors.Add(_cat);

        ExitSpot("door", "door to the harbor", 62, 50, 28, 52, 76, 108, "harbor", 252, 108);

        Spot("maud", "Maud", 236, 56, 28, 40, 236, 108).Primary(Verb.Talk)
            .On(Verb.Look, Text("Maud Pargeter, landlady of the Drowned Bell. Broad of shoulder, broader of heart, and she can hear a sailor lie through a closed door."))
            .On(Verb.Talk, TalkMaud)
            .On(Verb.Take, Quip("Unwise."));

        Spot("cat", "Pilchard", 182, 66, 28, 16, 196, 108).When(() => _cat.Visible).Primary(Verb.Look)
            .On(Verb.Look, Text("Pilchard, restored to the bar and already acting as though she never left. A single sardine-scented purr rattles her whole body."))
            .On(Verb.Talk, Quip("Good girl. Don't ever do that again."))
            .On(Verb.Take, Quip("She's got her paws on the bar and her whole life in order. I'll leave her."));

        Spot("fireplace", "fireplace", 8, 36, 48, 66, 34, 108)
            .On(Verb.Look, Text("A cheerful fire. Somebody has hung their socks to dry in front of it, which seems optimistic."))
            .On(Verb.Use, Quip("I'm warm enough. Besides, that's Maud's good fire."))
            .On(Verb.Take, Quip("It's fire. It's mostly a 'don't touch' sort of thing."));

        Spot("window", "window", 100, 28, 30, 30, 114, 106)
            .On(Verb.Look, Text("Beyond the glass, fog presses against the panes like a crowd at a shop window."));

        Spot("menu", "chalkboard", 136, 30, 32, 30, 152, 106)
            .On(Verb.Look, Text("TODAY: Chowder.\nTOMORROW: Chowder.\nTHE DAY AFTER: Ask."));

        Spot("table", "table", 98, 98, 44, 24, 120, 130)
            .On(Verb.Look, Text("A round table with a half-finished game of dominoes. Whoever was winning seems to have left in a hurry when the lamp went out."))
            .On(Verb.Take, Quip("I'm not breaking up a game in progress."));

        Spot("bottles", "shelf of bottles", 170, 16, 140, 52, 220, 106)
            .On(Verb.Look, Text("Row upon row of dusty bottles, most with hand-written labels. 'Maud's Cough Cure (do NOT use as a cough cure).'"))
            .On(Verb.Take, MaudScolds);

        Spot("bar", "bar", 150, 78, 170, 24, 196, 108)
            .On(Verb.Look, Text("A long, scarred bar, polished by generations of elbows."))
            .On(Verb.Use, Quip("A drink would be lovely. But a lamp won't light itself."));

        Spot("lantern", "lantern", 204, 6, 22, 26, 214, 106)
            .On(Verb.Look, Text("A hanging lantern, the warm heart of the room. Reassuringly lit, unlike a certain other lamp."))
            .On(Verb.Take, Quip("It's well out of reach, and I'd need Maud's permission. And a ladder."));
    }

    protected override void Paint(Canvas c)
    {
        // back wall
        c.Rect(0, 0, 320, 100, P.WoodDark);
        for (int x = 0; x < 320; x += 12)
        {
            c.Rect(x, 0, 11, 100, P.Wood);
            c.Rect(x + 10, 0, 1, 100, P.WoodDark);
            c.Rect(x + 3, 0, 1, 100, P.Shade(P.Wood, 0.85f));
        }
        c.Rect(0, 62, 320, 3, P.WoodDark); c.Rect(0, 62, 320, 1, P.WoodLight);
        c.Dither(0, 0, 320, 100, default, P.Ink, 3);
        // floor
        c.Rect(0, 100, 320, 44, P.Shade(P.WoodLight, 0.7f));
        for (int y = 100; y < 144; y += 5) { c.Rect(0, y, 320, 1, P.WoodDark); }
        for (int y = 100, i = 0; y < 144; y += 5, i++)
            for (int x = (i % 2) * 30; x < 320; x += 60) c.Rect(x, y, 1, 5, P.WoodDark);
        c.Rect(0, 98, 320, 3, P.WoodDark);
        // fireplace
        c.Rect(6, 34, 52, 68, P.Stone); c.Rect(6, 34, 52, 6, P.StoneLight);
        for (int y = 42; y < 100; y += 8) c.Rect(6, y, 52, 1, P.StoneDark);
        c.Rect(14, 48, 36, 52, P.Ink);
        c.Rect(16, 98, 32, 3, P.StoneDark);
        c.Rect(2, 30, 60, 5, P.WoodLight); c.Rect(2, 30, 60, 1, P.White);
        // socks
        c.Line(10, 44, 54, 44, P.Haze);
        c.Rect(18, 44, 3, 6, P.Red); c.Rect(30, 44, 3, 6, P.Teal); c.Rect(42, 44, 3, 6, P.Yellow);
        // door
        c.Rect(62, 50, 28, 52, P.WoodDark); c.Rect(65, 53, 22, 49, P.Wood);
        c.Rect(75, 53, 1, 49, P.WoodDark); c.Rect(65, 70, 22, 1, P.WoodDark); c.Disc(84, 80, 1, P.Brass);
        c.Poly(P.Slate, (68, 56), (84, 56), (84, 60), (68, 60));
        c.Dither(66, 54, 20, 46, default, P.Fog, 2);
        // window
        c.Rect(98, 26, 34, 34, P.WoodDark); c.Rect(101, 29, 28, 28, P.Navy);
        c.VGrad(101, 29, 28, 28, P.Indigo, P.Dusk, P.Haze);
        c.Rect(114, 29, 2, 28, P.WoodDark); c.Rect(101, 42, 28, 2, P.WoodDark);
        c.Dither(101, 29, 28, 28, default, P.Fog, 7);
        // chalkboard
        c.Rect(134, 28, 36, 34, P.WoodLight); c.Rect(136, 30, 32, 30, P.Ink);
        for (int i = 0; i < 5; i++) c.Rect(139, 34 + i * 5, 14 + (i * 7) % 12, 1, P.White);
        // bottle shelves
        c.Rect(168, 14, 146, 56, P.WoodDark);
        foreach (int sy in new[] { 32, 54 })
        {
            c.Rect(168, sy + 12, 146, 3, P.WoodLight);
            for (int x = 172; x < 310; x += 7)
            {
                var col = ((x / 7) % 4) switch { 0 => P.Sea, 1 => P.GrassLight, 2 => P.Amber, _ => P.Red };
                int h = 8 + (x / 7) % 3 * 2;
                c.Rect(x, sy + 12 - h, 4, h, col); c.Rect(x + 1, sy + 12 - h - 3, 2, 3, col); c.Rect(x + 1, sy + 12 - h + 1, 1, h - 2, P.White);
            }
        }
        c.Rect(168, 14, 146, 2, P.WoodLight);
        // barrels by the bar
        c.Ellipse(300, 106, 14, 4, P.Wood);
    }

    public override void AnimateFront(Canvas c, float t)
    {
        // bar front (drawn after actors so Maud stands behind it)
        c.Rect(150, 84, 170, 5, P.WoodLight); c.Rect(150, 89, 170, 15, P.Wood);
        for (int x = 150; x < 320; x += 17) { c.Rect(x, 91, 15, 11, P.Shade(P.Wood, 0.85f)); c.Frame(x, 91, 15, 11, P.WoodDark); }
        c.Rect(150, 102, 170, 3, P.WoodDark);
        // mugs on bar
        foreach (int mx in new[] { 216, 270, 284 }) { c.Rect(mx, 78, 5, 6, P.Haze); c.Rect(mx, 78, 5, 1, P.White); c.Rect(mx + 5, 79, 2, 3, P.Haze); }
        // table
        c.Ellipse(120, 112, 21, 6, P.WoodLight); c.Ellipse(120, 111, 19, 5, P.Wood);
        c.Rect(118, 113, 5, 9, P.WoodDark);
        c.Rect(112, 108, 4, 2, P.White); c.Rect(122, 109, 4, 2, P.White); c.Rect(117, 111, 4, 2, P.Ink);
        c.Ellipse(98, 122, 6, 2, P.WoodDark); c.Ellipse(142, 122, 6, 2, P.WoodDark);
    }

    public override void Animate(Canvas c, float t)
    {
        // fire
        for (int i = 0; i < 6; i++)
        {
            float h = 14 + 8 * MathF.Sin(t * 9 + i * 1.7f) + (i % 3) * 3;
            int fx = 18 + i * 5;
            c.Poly(P.Ember, (fx - 3, 98), (fx + 3, 98), (fx, 98 - (int)h));
            c.Poly(P.Amber, (fx - 2, 98), (fx + 2, 98), (fx, 98 - (int)(h * 0.7f)));
            c.Poly(P.Lamp, (fx - 1, 98), (fx + 1, 98), (fx, 98 - (int)(h * 0.4f)));
        }
        c.Rect(16, 96, 32, 4, P.WoodDark);
        // firelight and lantern glow
        c.Dither(0, 20, 110, 84, default, P.Amber, 2 + (int)(MathF.Sin(t * 11) + 1));
        c.Dither(180, 4, 70, 60, default, P.Lamp, 1);
        // lantern
        c.Rect(214, 0, 1, 10, P.Ink); c.Rect(208, 10, 14, 12, P.Lamp); c.Frame(208, 10, 14, 12, P.BrassDark);
        c.Rect(207, 8, 16, 3, P.BrassDark);
    }

    public override IEnumerable<IWait> Enter(bool first)
    {
        _cat.Visible = W.Flag("cat_rescued");
        if (first)
        {
            yield return W.Narrate("THE DROWNED BELL. The tavern smells of woodsmoke, chowder and wet dog. A woman polishes a mug behind the bar and watches you, unblinking.");
        }
        if (W.Flag("cat_rescued") && !W.Flag("maud_rewarded"))
        {
            W.Set("maud_rewarded");
            yield return W.Say(_maud, "PILCHARD! Oh, you daft, wet, wonderful thing!");
            yield return W.Say(_cat, "Mrrow.");
            yield return W.Say(_maud, "You did this? You fetched her down off the cove rocks?");
            yield return W.Say(Wren, "A sardine did most of the work.");
            yield return W.Say(_maud, "Then you've earned your key. Tamsin's spare, as promised. And the lamp oil she ordered, which has been in my cellar all week.");
            W.AddItem("key"); W.AddItem("oil");
            W.Award(10, "key"); W.Award(5, "oil");
            yield return W.Narrate("Maud hands you a heavy brass key and a flask of lamp oil.");
            yield return W.Say(_maud, "Tell Tamsin the chowder's on the house when she's back on her feet.");
        }
    }

    private IEnumerable<IWait> MaudScolds()
    {
        yield return W.Say(_maud, "Oi! Pay first, take after. That's the arrangement.");
    }

    private IEnumerable<IWait> TalkMaud()
    {
        if (!W.Flag("met_maud"))
        {
            W.Set("met_maud");
            yield return W.Say(_maud, "Evening, love. Don't stand in the doorway; you're letting the fog in.");
            yield return W.Say(Wren, "I'm Wren. Keeper Pell sent for me. I'm her new apprentice.");
            yield return W.Say(_maud, "Tamsin? Haven't seen her since Tuesday. Poor soul. Poor ships.");
        }
        while (true)
        {
            var opts = new List<string> { "Do you know where Keeper Pell is?" };
            if (!W.Flag("maud_deal")) opts.Add("Is there any way to get the spare key?");
            else if (!W.Flag("cat_rescued")) opts.Add("About your cat...");
            opts.Add("Tell me about the Drowned Bell.");
            opts.Add("Never mind.");
            var ch = W.Choose([.. opts]);
            yield return ch;
            string pick = opts[ch.Index];
            if (pick == "Never mind.") yield break;
            switch (pick)
            {
                case "Do you know where Keeper Pell is?":
                    if (W.Flag("maud_rewarded"))
                        yield return W.Say(_maud, "Wherever she is, she'll want that lamp lit. Go on, love. The key opens the door at the foot of the tower.");
                    else
                    {
                        yield return W.Say(_maud, "Not a clue. She left her spare key with me ages ago, 'for emergencies'. This feels like one.");
                        yield return W.Say(_maud, "But I've a rule: lighthouse keys don't go to strangers.");
                    }
                    break;
                case "Is there any way to get the spare key?":
                    W.Set("maud_deal");
                    yield return W.Say(_maud, "Well. There's Pilchard, my cat. She chased a gull onto the cove rocks Tuesday and the tide cut her off.");
                    yield return W.Say(_maud, "I've not slept. Bring her home and the key's yours. And the lamp oil Tamsin ordered, while I'm at it.");
                    yield return W.Say(Wren, "I'll see what I can do.");
                    break;
                case "About your cat...":
                    yield return W.Say(_maud, "Still on the rocks, poor mite. She eats nothing but sardines. Won't touch anything else.");
                    break;
                default:
                    yield return W.Say(_maud, "Best chowder, worst roof, wettest name on the coast. Anything else?");
                    break;
            }
        }
    }
}


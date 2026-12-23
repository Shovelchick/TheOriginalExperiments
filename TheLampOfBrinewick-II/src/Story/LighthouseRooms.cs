using Microsoft.Xna.Framework;
using BrinewickLamp2.Engine;

namespace BrinewickLamp2.Story;

/// <summary>Voice colours shared by the cast.</summary>
public static class Voices
{
    public static readonly Color Tamsin = new(0xa8, 0xe0, 0xa0);
    public static readonly Color Bram = new(0xe5, 0x8a, 0x4a);
    public static readonly Color Maud = new(0xf0, 0x8f, 0xb0);
    public static readonly Color Pip = new(0xf4, 0xe0, 0x70);
    public static readonly Color Crake = new(0xc0, 0xa8, 0xe8);
    public static readonly Color Marrow = new(0xd8, 0xc8, 0x98);
    public static readonly Color Dibble = new(0x70, 0xd8, 0xb8);
    public static readonly Color Jory = new(0xd0, 0x80, 0x60);
    public static readonly Color Dunstan = new(0x90, 0xb8, 0xf0);
    public static readonly Color Quill = new(0xff, 0xb0, 0x70);
}

/// <summary>The lamp room at the top of Brinewick Light, where the story begins and Tamsin explains the trouble.</summary>
public sealed class LampRoom : Room
{
    private readonly Actor _tamsin;

    public LampRoom(World w) : base(w, "lamp", "The Lamp Room")
    {
        YFar = 106; YNear = 140; ScaleFar = 0.95f; ScaleNear = 1.12f; Fog = 0.0f;
        Walk.Add(10, 108, 300, 32).Block(136, 106, 48, 14);

        _tamsin = new Actor("tamsin", "Tamsin", Sprites.Person(Sprites.TamsinLook), Voices.Tamsin) { X = 232, Y = 126, FaceLeft = true, SpriteScale = 1.15f };
        Actors.Add(_tamsin);

        ExitSpot("hatch", "stairs down", 8, 100, 50, 44, 54, 124, "keeper", 262, 112);

        Spot("tamsin", "Keeper Pell", 218, 84, 30, 44, 214, 126).Primary(Verb.Talk).When(() => !W.Flag("intro_done"))
            .On(Verb.Look, Text("Tamsin Pell, keeper of Brinewick Light, on a stool with her bad ankle on a cushion and a look on her face like a gathering squall."))
            .On(Verb.Talk, () => Quips("Not now, Wren. Listen first."));

        Spot("lamp", "lamp", 138, 74, 44, 34, 160, 126).Primary(Verb.Look)
            .On(Verb.Look, () => W.Phase == 2
                ? Narr("The lamp burns steady and gold. Whatever happens tonight, this one is telling the truth.")
                : Narr("The great lamp, cold after its night's work. The wick is blackened, the brass is smeared with salt, and you could see your face in the oil. Yours, for the record, is looking worried."))
            .On(Verb.Use, Quip("It's out until dusk. Tamsin would have my ears if I fiddled with it."))
            .On(Verb.Take, Quip("It's bolted to the floor and weighs more than I do."));

        Spot("lens", "great lens", 134, 6, 52, 70, 160, 126)
            .On(Verb.Look, Text("Three hundred pieces of cut glass in brass rings. Last month it was grey with dust. Now it throws a river of gold over the water every night, and you did that."))
            .On(Verb.Take, Quip("Three hundred pieces of glass. Nope."));

        Spot("spyglass_stand", "spyglass stand", 252, 76, 24, 34, 252, 122)
            .On(Verb.Look, () => W.Flag("got_spyglass")
                ? Narr("A brass stand with an empty cradle, where the spyglass used to sit.")
                : Narr("A brass stand by the window. In its cradle sits a battered old spyglass."))
            .On(Verb.Take, TakeSpyglass).Primary(Verb.Take);

        Spot("windows", "windows", 70, 6, 58, 58, 100, 120)
            .On(Verb.Look, () => W.Phase == 2
                ? Narr("Black glass, hard rain, and the great beam of the lamp wheeling out over the water.")
                : Narr("Rain-washed windows and a sea like pewter. Out past the headland, a distant smudge: Gannet Point."))
            .Using("spyglass", PeerAtPoint);

        Spot("barometer", "barometer", 40, 40, 26, 26, 54, 120)
            .On(Verb.Look, () => Narr(W.Phase == 2 ? "The needle has fallen off the bottom of the dial, which Tamsin says it isn't designed to do." : "The needle is dropping while you watch. Past STORMY. Past VERY STORMY. Into a section labelled, in Tamsin's handwriting, 'WELL, REALLY'."));

        Spot("lever", "foghorn lever", 290, 54, 20, 46, 292, 118)
            .On(Verb.Look, Text("A brass lever marked FOGHORN."))
            .On(Verb.Use, Quip("No fog, no foghorn. Tamsin's rules."));

        Spot("log", "keeper's log", 296, 100, 20, 14, 292, 124)
            .On(Verb.Look, Text("The keeper's log, open on the desk. Last night's entry, in your own careful hand: 'Lamp lit 6.40. Fog: none. Weather: turning.' Below it, in Tamsin's: 'Ship ashore on Wreck Reef, 3 a.m. SEE ME.'"));
    }

    public override void Sync() { _tamsin.Visible = !W.Flag("intro_done"); }

    protected override void Paint(Canvas c)
    {
        int ph = W.Phase;
        Art.Sky(c, 0, 62, ph, 41);
        c.Speckle(0, 0, 320, 40, P.White, ph == 2 ? 0 : 6, 41);
        Art.Sea(c, 58, 42, ph);
        for (int x = 0; x < 320; x += 64) { c.Rect(x, 0, 6, 100, P.BrassDark); c.Rect(x, 0, 2, 100, P.Brass); }
        c.Rect(0, 0, 320, 6, P.BrassDark); c.Rect(0, 62, 320, 3, P.BrassDark);
        c.Rect(0, 96, 320, 8, P.WoodDark); c.Rect(0, 96, 320, 2, P.WoodLight);
        c.Rect(0, 92, 320, 2, P.BrassDark);
        for (int x = 3; x < 320; x += 16) c.Rect(x, 84, 2, 10, P.Brass);
        c.Rect(0, 104, 320, 40, P.Shade(P.WoodLight, 0.65f));
        for (int y = 104; y < 144; y += 5) c.Rect(0, y, 320, 1, P.WoodDark);
        for (int i = 0; i < 12; i++) c.Line(160, 104, i * 30 - 20, 144, P.WoodDark);
        c.Ellipse(32, 126, 28, 12, P.WoodDark); c.Ellipse(32, 126, 24, 10, P.Ink);
        for (int i = 0; i < 4; i++) c.Rect(12 + i * 6, 118 + i * 3, 22, 3, P.WoodLight);
        c.Rect(140, 96, 40, 12, P.BrassDark); c.Rect(142, 94, 36, 4, P.Brass);
        c.Rect(136, 104, 48, 4, P.BrassDark);
        c.Rect(150, 84, 20, 12, P.Brass); c.Rect(150, 84, 20, 2, P.White);
        c.Rect(152, 90, 16, 4, P.Ink);
        c.Disc(53, 52, 12, P.BrassDark); c.Disc(53, 52, 10, P.White);
        c.Line(53, 52, 47, 58, P.Red); c.Disc(53, 52, 1, P.Ink);
        c.Rect(43, 52, 20, 1, P.Haze);
        // spyglass stand
        c.Line(264, 112, 258, 128, P.WoodDark); c.Line(264, 112, 270, 128, P.WoodDark); c.Line(264, 112, 264, 130, P.WoodDark);
        c.Rect(246, 80, 4, 10, P.BrassDark); c.Rect(272, 92, 4, 8, P.BrassDark);
        // lever + desk
        c.Rect(296, 80, 8, 24, P.StoneDark); c.Rect(290, 54, 4, 40, P.Brass);
        c.Line(300, 84, 304, 62, P.Red); c.Disc(304, 61, 3, P.Red);
        c.Rect(290, 104, 28, 6, P.Wood); c.Rect(290, 104, 28, 1, P.WoodLight); c.Rect(294, 110, 3, 8, P.WoodDark); c.Rect(311, 110, 3, 8, P.WoodDark);
        c.Rect(296, 100, 14, 4, P.White); c.Rect(296, 100, 14, 1, P.Haze);
    }

    public override void Animate(Canvas c, float t)
    {
        if (c.Materials is { } fancy)
        {
            fancy.DrawLampProps(c, W, t);
            return;
        }
        bool lit = W.Phase == 2;
        for (int ring = 0; ring < 7; ring++)
        {
            int y = 10 + ring * 12;
            int hw = 24 - Math.Abs(3 - ring) * 3;
            var glass = lit ? P.Lamp : (ring % 2 == 0 ? P.Glass : P.Haze);
            c.Rect(160 - hw, y, hw * 2, 11, glass);
            c.Rect(160 - hw, y + 10, hw * 2, 1, lit ? P.Amber : P.Slate);
            for (int x = 160 - hw; x < 160 + hw; x += 6) c.Rect(x, y, 1, 11, lit ? P.Amber : P.Dusk);
        }
        c.Rect(134, 6, 52, 3, P.Brass); c.Rect(134, 90, 52, 3, P.Brass);
        c.Rect(135, 6, 3, 87, P.Brass); c.Rect(182, 6, 3, 87, P.Brass);
        if (!lit)
        {
            c.Dither(136, 8, 48, 82, default, P.Navy, 4);
            if (!W.Flag("got_spyglass")) { c.Poly(P.Brass, (250, 82), (276, 94), (274, 100), (248, 88)); c.Rect(250, 84, 3, 2, P.Lamp); }
            return;
        }
        c.Rect(158, 78, 4, 10, P.Lamp); c.Poly(P.White, (158, 88), (162, 88), (160, 70));
        float glow = 0.5f + 0.5f * MathF.Sin(t * 6);
        c.Dither(100, 0, 120, 100, default, P.Lamp, 3 + (int)(glow * 2));
        float a = t * 0.9f;
        for (int side = -1; side <= 1; side += 2)
        {
            float dx = MathF.Cos(a) * side;
            for (int k = 0; k < 150; k++)
            {
                int bx = 160 + (int)(dx * k * 1.3f), by = 50 + k / 5;
                int hw = 1 + k / 12;
                c.Dither(bx - hw, by - hw / 2, hw * 2, Math.Max(2, hw), default, P.Lamp, 6);
            }
        }
    }

    public override IEnumerable<IWait> Enter(bool first)
    {
        if (W.Flag("intro_done")) yield break;
        yield return W.Narrate("THE LAMP ROOM, BRINEWICK LIGHT. A month has passed since you lit the lamp. It has burned every night since, and Keeper Pell has stopped calling you 'the new girl'. This morning she isn't smiling.");
        yield return W.Say(_tamsin, "Wren. Don't take your coat off. The Gannet went onto Wreck Reef at three this morning.");
        yield return W.Say(Wren, "Dunstan Oakes' boat? But the lamp was burning. I lit it myself!");
        yield return W.Say(_tamsin, "All night, bright as a new penny. And Dunstan swears he saw a light too. Steady, white, fine on his starboard bow, right where no light should be.");
        yield return W.Say(Wren, "A light where there isn't one. Somebody has set out a false light.");
        yield return W.Say(_tamsin, "Wreckers, lass. My grandfather kept this lamp when they worked this coast. We haven't lost a ship on that reef in sixty years.");
        yield return W.Say(Wren, "Who would do such a thing?");
        yield return W.Say(_tamsin, "That's what you're going to find out. I'd go myself, but this ankle has opinions about stairs, and folk will talk to a girl more readily than to an old woman who shouts.");
        W.AddItem("striker");
        W.Award(5, "striker");
        yield return W.Narrate("Tamsin presses her old tinderbox into your hand.");
        yield return W.Say(_tamsin, "Take that. And the spyglass by the window. And Wren? The glass is falling like a stone. Whatever they're planning, they'll try it tonight.");
        yield return W.Say(Wren, "Then I'd better be quick.");
        W.Set("intro_done");
        _tamsin.SetPath([new Vector2(120, 124), new Vector2(54, 124)]);
        yield return new WalkWait(_tamsin);
        _tamsin.Visible = false;
        yield return W.Narrate("Tamsin limps down the stairs to rest. Time to find out who's setting the sea on fire. (Left-click does the obvious thing; F2 is a hint; F3 your journal.)");
    }

    private IEnumerable<IWait> Quips(string line) { yield return W.Say(_tamsin, line); }

    private IEnumerable<IWait> TakeSpyglass()
    {
        if (W.Flag("got_spyglass")) { yield return W.Say(Wren, "I've already got it."); yield break; }
        W.Set("got_spyglass");
        W.AddItem("spyglass");
        W.Award(3, "spyglass");
        yield return W.Narrate("You take the brass spyglass. It's heavier than it looks, and warmer.");
    }

    private IEnumerable<IWait> PeerAtPoint()
    {
        yield return W.Do(Lookouts.PeerAtPoint(W));
    }
}

/// <summary>Scenes shared by several rooms.</summary>
public static class Lookouts
{
    /// <summary>Wren studies Gannet Point through the spyglass (the first clue).</summary>
    public static IEnumerable<IWait> PeerAtPoint(World w)
    {
        yield return w.Narrate("You raise the spyglass and find Gannet Point: a black spur of rock with the stump of a ruined tower, the Old Light, abandoned since before Tamsin was born.");
        yield return w.Narrate("There's a dinghy hauled up on the shingle. Smoke from a tin chimney. And at the top of the tower, where there should be nothing but broken stone, a flash of new glass.");
        if (!w.Flag("saw_point"))
        {
            w.Set("saw_point");
            w.Award(5, "saw_point");
            yield return w.Say(w.Wren, "Somebody's living in that ruin. And they've glazed it.");
        }
        else yield return w.Say(w.Wren, "Still there. Still smoky. Still suspicious.");
    }
}

/// <summary>The ground floor of the tower: Tamsin's room, the oil cask and the road to the lamp.</summary>
public sealed class KeeperRoom : Room
{
    private readonly Actor _tamsin;

    public KeeperRoom(World w) : base(w, "keeper", "The Keeper's Room")
    {
        YFar = 104; YNear = 140; ScaleFar = 0.95f; ScaleNear = 1.12f;
        Walk.Add(8, 106, 304, 34).Block(186, 104, 44, 18).Block(100, 104, 40, 8);

        _tamsin = new Actor("tamsin", "Tamsin", Sprites.Person(Sprites.TamsinLook), Voices.Tamsin) { X = 48, Y = 104, SpriteScale = 1.15f };
        Actors.Add(_tamsin);

        ExitSpot("door", "door to the hill", 150, 54, 26, 52, 162, 110, "hill", 240, 114);
        ExitSpot("stairs", "spiral stairs", 238, 24, 78, 78, 236, 112, "lamp", 52, 128);

        Spot("tamsin", "Keeper Pell", 34, 56, 30, 48, 74, 112).Primary(Verb.Talk).When(() => W.Flag("intro_done"))
            .On(Verb.Look, Text("Tamsin Pell, silver-haired, sharp-eyed, ankle propped on a stool. She has the look of someone listening very hard to the weather."))
            .On(Verb.Talk, TalkTamsin)
            .On(Verb.Take, Quip("I don't think she'd go for being carried."))
            .Giving("blotter", ShowBlotter)
            .Giving("prism", () => TamsinSays("Ah. That's one of the Old Light's. Keep it safe. Don't give it to me, give it back to the tower."))
            .Giving("striker", () => TamsinSays("That's my old tinderbox. Keep it. Fire's the only thing I trust more than weather."));

        Spot("cot", "cot", 12, 82, 76, 28, 92, 112)
            .On(Verb.Look, Text("A narrow cot with a patchwork blanket, much slept in these past weeks."));

        Spot("stove", "stove", 108, 62, 30, 42, 124, 112)
            .On(Verb.Look, Text("A potbellied stove, ticking as it settles. A kettle on top sings quietly to itself."))
            .On(Verb.Use, Quip("I'd only burn my fingers. They're already busy."));

        Spot("shelf", "bookshelf", 100, 34, 36, 22, 124, 112)
            .On(Verb.Look, Shelf)
            .On(Verb.Take, Quip("They're Tamsin's. She'd know."));

        Spot("cask", "oil cask", 190, 70, 34, 38, 208, 124)
            .On(Verb.Look, () => Narr("The oil cask, full to the brim since the Mary Alder's delivery. It smells of lemons and safety. A brass tap sticks out of its belly."))
            .On(Verb.Open, Quip("Tap's the only way in, and it only works with something under it."))
            .Using("lantern", FillLantern)
            .Using("bucket", Quip("Oil in a seawater bucket? Maud would call that a cocktail."));

        Spot("tides", "tide table", 8, 34, 22, 28, 28, 108)
            .On(Verb.Look, TideTable);

        Spot("map", "coast chart", 186, 30, 38, 28, 206, 108)
            .On(Verb.Look, Text("A hand-inked chart of the coast. Brinewick, the Light, the cove. Out east: Gannet Point, with 'OLD LIGHT (disused)' in tiny letters, and a pencilled 'NEVER AT EBB: THE RACE' beside it."));

        Spot("slit", "narrow window", 90, 30, 14, 30, 100, 108)
            .On(Verb.Look, () => Narr(W.Phase == 2 ? "Rain hammers the slit window. The sea beyond is a roar." : "Grey light and gulls."));
    }

    public override void Sync() { _tamsin.Visible = W.Flag("intro_done"); }

    protected override void Paint(Canvas c)
    {
        Art.Wall(c, 0, 102, P.StoneDark, P.Navy);
        Art.Planks(c, 102, 42);
        c.Rect(90, 30, 14, 30, P.Ink); c.VGrad(93, 33, 8, 24, W.Phase == 2 ? P.Storm : P.Dusk, W.Phase == 2 ? P.Navy : P.Haze);
        c.Rect(108, 66, 30, 36, P.Ink); c.Rect(110, 68, 26, 32, P.StoneDark);
        c.Rect(116, 76, 14, 10, P.Ember); c.Rect(118, 78, 10, 6, P.Lamp);
        c.Rect(120, 44, 6, 22, P.StoneDark); c.Rect(114, 100, 18, 3, P.StoneDark);
        c.Rect(100, 54, 36, 3, P.WoodLight);
        c.Rect(104, 40, 5, 14, P.Red); c.Rect(110, 36, 5, 18, P.Teal); c.Rect(116, 42, 5, 12, P.Sand); c.Rect(122, 38, 6, 16, P.Brass);
        c.Rect(148, 52, 30, 52, P.StoneLight); c.Rect(151, 55, 24, 49, P.Wood);
        c.Rect(162, 55, 1, 49, P.WoodDark); c.Rect(151, 76, 24, 1, P.WoodDark); c.Disc(170, 82, 1, P.Brass);
        // cask with tap
        c.Ellipse(207, 100, 14, 4, P.WoodDark);
        c.Rect(193, 72, 28, 28, P.Wood); c.Ellipse(207, 72, 14, 4, P.WoodLight);
        for (int y = 76; y < 98; y += 8) c.Rect(193, y, 28, 2, P.Stone);
        c.Rect(206, 88, 3, 4, P.Brass); c.Rect(205, 92, 5, 2, P.BrassDark);
        // stairs
        for (int i = 0; i < 9; i++)
        {
            int sx = 238 + i * 8, sy = 100 - i * 9;
            c.Rect(sx, sy, 12, 4, P.WoodLight); c.Rect(sx, sy + 4, 12, 2, P.WoodDark);
            c.Rect(sx + 10, sy - 14, 1, 14, P.Brass);
        }
        c.Line(248, 84, 318, 4, P.Brass);
        c.Rect(310, 0, 10, 20, P.Ink);
        c.Dither(300, 0, 20, 40, default, P.Amber, 2);
        // tide table + chart
        c.Rect(8, 34, 22, 28, P.Chart); c.Frame(8, 34, 22, 28, P.ChartInk);
        for (int i = 0; i < 6; i++) c.Rect(11, 38 + i * 4, 12 + (i * 3) % 6, 1, P.ChartInk);
        c.Rect(186, 30, 38, 28, P.Chart); c.Frame(186, 30, 38, 28, P.ChartInk);
        c.Poly(P.Sea, (190, 36), (210, 34), (220, 44), (214, 54), (192, 54));
        c.Rect(213, 36, 4, 4, P.Stone); c.Set(216, 38, P.Red);
        c.Ellipse(160, 126, 40, 8, P.Roof); c.Ellipse(160, 126, 34, 6, P.RoofDark); c.Ellipse(160, 126, 20, 3, P.Roof);
    }

    public override void AnimateFront(Canvas c, float t)
    {
        c.Rect(12, 94, 76, 14, P.Wood); c.Rect(12, 94, 76, 2, P.WoodLight);
        c.Rect(12, 98, 76, 8, P.Teal); c.Rect(12, 98, 76, 1, P.Foam);
        for (int x = 14; x < 86; x += 12) c.Rect(x, 99, 6, 6, P.Yellow);
        c.Rect(12, 108, 4, 6, P.WoodDark); c.Rect(84, 108, 4, 6, P.WoodDark);
        c.Rect(70, 90, 16, 6, P.White);
    }

    public override void Animate(Canvas c, float t)
    {
        c.Dither(60, 40, 120, 70, default, P.Amber, 1 + (int)(MathF.Sin(t * 8) + 1));
        if (W.Phase == 2 && (t % 7.3f) < 0.12f) c.Dither(88, 28, 18, 34, default, P.White, 12);
    }

    public override IEnumerable<IWait> Enter(bool first)
    {
        if (first) yield return W.Narrate("THE KEEPER'S ROOM. The ground floor of the tower smells of lamp oil, kettle steam and old books.");
        yield break;
    }

    private IEnumerable<IWait> TamsinSays(string text) { yield return W.Say(_tamsin, text); }

    private IEnumerable<IWait> Shelf()
    {
        yield return W.Narrate("Keeper's logs, back to 1862. A fat volume labelled 'WRECKS AND WRECKERS: A LOCAL HISTORY' has a bookmark at a chapter on the Brinewick Bell.");
        yield return W.Narrate("'...hung on a post at the seaward end of Wreck Reef, the bell tolled with every swell and was heard in any fog from here to the Point. Rung by the tide itself, it saved a hundred ships.' The page after that has been torn out.");
        W.Set("bell_lore");
    }

    private IEnumerable<IWait> TideTable()
    {
        yield return W.Narrate("TIDES FOR BRINEWICK, TODAY. Low water: 3.10 in the afternoon. High water: a little after midnight.");
        yield return W.Narrate("In Tamsin's pencil: 'The cove cave and Wreck Reef dry out at low water. The race off Gannet Point runs hard on the ebb. Only at slack, after dark, can a boat land there.'");
        W.Set("read_tides");
        W.Award(4, "tides");
    }

    private IEnumerable<IWait> FillLantern()
    {
        W.RemoveItem("lantern");
        W.AddItem("lantern_full");
        W.Award(4, "lantern_filled");
        yield return W.Narrate("You hold the lantern under the tap and give it a measure of lamp oil. It glugs gratefully.");
        yield return W.Say(_tamsin, "Not too much, girl. It's for a little light, not a bonfire.");
    }

    private IEnumerable<IWait> ShowBlotter()
    {
        if (!W.Flag("ledger_read"))
        {
            yield return W.Say(Wren, "It's a sheet of blotting paper. I can't make head or tail of it. It's all backwards.");
            yield return W.Say(_tamsin, "Backwards is how blotting paper keeps its secrets. Find a mirror, lass.");
            yield break;
        }
        yield return W.Say(_tamsin, "'Gannet - 3 a.m. - J.M. on the lamp. Bell in the cove cave till Friday.' Silas Crake. That's his signature, the old snake.");
        yield return W.Say(_tamsin, "Keep it. It'll hang him, and Mrs Dibble will want to see it.");
    }

    private IEnumerable<IWait> TalkTamsin()
    {
        if (W.Phase == 2)
        {
            yield return W.Say(_tamsin, "Go on, Wren. The Mary Alder's coming up the coast and she's counting on our light. Both of them.");
            yield return W.Say(_tamsin, "I'll keep this one burning. You light the other.");
            yield break;
        }
        yield return W.Do(Dialogue("That's all for now.", () => TamsinSays("Mind the steps. And the goat."),
            T("What can you tell me about the false light?", FalseLight, once: true),
            T("What is the Old Light?", OldLight, once: true),
            T("Who is Silas Crake?", AboutCrake, () => W.Flag("crake_met"), once: true),
            T("Show her the evidence.", () => ShowBlotter(), () => W.Has("blotter")),
            T("What's the plan?", Plan, () => W.Flag("ledger_read"), once: true),
            T("I'm ready. Let's end this tonight.", GoTonight, () => W.Flag("ledger_read"))));
    }

    private IEnumerable<IWait> FalseLight()
    {
        yield return W.Say(_tamsin, "A false light only works if it looks like a real one. White, steady, and in the right place for a ship's captain to trust it.");
        yield return W.Say(_tamsin, "That takes a good lamp, a good lens and somebody on the Point to mind it. Wreckers always have a man on the spot. Ask who's been rowing out there.");
    }

    private IEnumerable<IWait> OldLight()
    {
        yield return W.Say(_tamsin, "The first lighthouse on this coast. Built on Gannet Point by my great-great-grandfather, Josiah Pell, before this one was thought of.");
        yield return W.Say(_tamsin, "It has a splendid lens, if the salvage men haven't stripped it. And down on Wreck Reef there used to be a sea-bell, the Brinewick Bell. Rung by the swell. It vanished twenty years back, the same winter a salvage firm opened in the village.");
        yield return W.Say(_tamsin, "Ask Mrs Dibble at the chandlery. Her Alf was the bell's keeper, God rest him.");
        W.Set("ask_dibble"); W.Award(2, "ask_dibble");
    }

    private IEnumerable<IWait> AboutCrake()
    {
        yield return W.Say(_tamsin, "Silas Crake. Turned up in spring with a clipboard and a smile like a dentist. 'Crake & Daughter, Salvage and Marine Assurance.' There's no daughter.");
        yield return W.Say(_tamsin, "Every wreck on this coast has found its way into his ledger. I never could prove a thing.");
    }

    private IEnumerable<IWait> Plan()
    {
        yield return W.Say(Wren, "So. The bell is in the cove cave, Jory Mulch tends the false light on the Point, and the Old Light has no proper lens.");
        yield return W.Say(_tamsin, "Then here's how it goes. After dark the race slackens and a boat can land on the Point. Put out the false lamp. Light the Old Light properly, with its own lens, oil, wick and spark.");
        yield return W.Say(_tamsin, "Hang the bell, and ring it. And signal the Mary Alder. She's due past the Point tonight, in this very blow. Captain Quill is a good man and he'll trust a true light before a false one if he sees both.");
        yield return W.Say(Wren, "I'll need the prism from the cave, a way to quiet whoever's guarding it, and the means to row.");
        yield return W.Say(_tamsin, "And the bell's clapper, and a good rope, and a way to talk to a ship. Ask around the village, lass. Old Marrow out on Seal Rocks was a signalman before he was a hermit.");
        W.Set("plan_heard");
    }

    private IEnumerable<IWait> GoTonight()
    {
        string? missing = Guide.MissingForNight(W);
        if (missing is not null)
        {
            yield return W.Say(Wren, "Not yet. There's a piece missing.");
            yield return W.Say(_tamsin, "Then find it first. " + missing);
            yield break;
        }
        yield return W.Say(Wren, "I have the prism, the clapper, the rope, the card, the tinderbox, the bucket, a boat I can row, and a chowder that would put a whale to sleep. I'm ready.");
        yield return W.Say(_tamsin, "Then go. I'll light this lamp when the sun goes. And Wren? Come back.");
        W.Award(5, "night_begins");
        yield return W.Fade(0);
        W.SetPhase(2);
        W.Play("horn");
        yield return W.Pause(0.6f);
        yield return W.Do(W.GoTo("keeper", 70, 112));
        yield return W.Narrate("The afternoon bleeds out of the sky. By dusk the storm has arrived: wind, rain, and a sea like an angry blackboard. The great lamp above you swings into life.");
        yield return W.Say(_tamsin, "Dinghy's at the quay. Go on, girl.");
    }
}

/// <summary>The hilltop and garden outside Brinewick Light, with its goat and its shed.</summary>
public sealed class HillRoom : Room
{
    private readonly Actor _goat;

    public HillRoom(World w) : base(w, "hill", "The Hill")
    {
        YFar = 104; YNear = 140; ScaleFar = 0.9f; ScaleNear = 1.1f; Fog = 0.1f; Outdoor = true;
        Walk.Add(6, 108, 308, 32);

        _goat = new Actor("biscuit", "Biscuit", Sprites.Goat(), P.White) { X = 98, Y = 122, Speed = 30, SpriteScale = 1.1f };
        Actors.Add(_goat);

        ExitSpot("down", "path down to the harbor", 0, 100, 26, 44, 14, 124, "harbor", 296, 124);
        ExitSpot("tower_door", "door to the lighthouse", 230, 80, 24, 26, 242, 112, "keeper", 162, 112);

        Spot("tower", "lighthouse", 216, 24, 52, 58, 242, 112)
            .On(Verb.Look, Text("Brinewick Light, red and white against a washed sky. The lamp room windows catch the grey light like a row of tired eyes."))
            .On(Verb.Use, () => W.GoTo("keeper", 162, 112));

        Spot("shed", "tool shed", 36, 78, 44, 40, 70, 118)
            .On(Verb.Look, () => W.Flag("shed_open")
                ? Narr("The tool shed, door swinging open. Nothing left inside but cobwebs and a smell of tar.")
                : Narr("A lopsided tool shed with a rope-latch door. Hoofprints cover the step. Biscuit has lived in front of it so long she's practically a doormat."))
            .On(Verb.Open, OpenShed).Primary(Verb.Open)
            .On(Verb.Use, OpenShed);

        Spot("biscuit", "goat", 84, 100, 30, 28, 110, 126).When(() => !W.Flag("goat_moved")).Primary(Verb.Talk)
            .On(Verb.Look, Text("Biscuit, the lighthouse goat: white, bearded, and totally untroubled by the idea of other people's property. She is lying across the shed door like a draught excluder."))
            .On(Verb.Talk, GoatTalk)
            .On(Verb.Take, Quip("She's far too heavy, and far too convinced of her own right to be there."))
            .Using("rhubarb", FeedGoat).Giving("rhubarb", FeedGoat);

        Spot("goat_away", "goat", 140, 118, 30, 24, 150, 134).When(() => W.Flag("goat_moved"))
            .On(Verb.Look, Text("Biscuit, deep in the garden, eating with a look of holy concentration. She's earned it. Rhubarb is the one language she respects."))
            .On(Verb.Talk, Quip("Good girl. Don't look at me like that. You already have all the rhubarb you'll ever need."));

        Spot("garden", "rhubarb patch", 120, 112, 56, 28, 148, 130)
            .On(Verb.Look, Text("The keeper's rhubarb patch: tall pink stalks, huge green leaves, an optimistic scarecrow made of a broom and a sou'wester."))
            .On(Verb.Take, TakeRhubarb).Primary(Verb.Take);

        Spot("scarecrow", "scarecrow", 176, 90, 18, 34, 186, 124)
            .On(Verb.Look, Text("A scarecrow with a broom for a spine and a lighthouse-keeper's cap on its head. The gulls use it for perching."))
            .On(Verb.Talk, Quip("'Evening.' No reply. Professional of him."));

        Spot("washing", "washing line", 100, 66, 70, 22, 130, 118)
            .On(Verb.Look, Text("Tamsin's washing: seven pairs of thick wool stockings and a nightshirt the size of a mainsail. All of it flapping gently in the wind."))
            .On(Verb.Take, Quip("They're not mine and they're not dry."));

        Spot("point_view", "Gannet Point", 280, 54, 36, 30, 296, 118)
            .On(Verb.Look, Text("Far to the east, a dark stump of rock: Gannet Point. A rag of smoke is pulled sideways over it."))
            .Using("spyglass", () => Lookouts.PeerAtPoint(W));

        Spot("sea", "sea", 0, 58, 200, 34, 100, 112)
            .On(Verb.Look, () => Narr("Pewter water and white horses beyond the headland. Somewhere out there, a wrecked fishing smack is slowly being unpicked by the reef."))
            .On(Verb.Use, Quip("It's a long way down. And a long way wet."));

        Spot("bench", "bench", 190, 98, 34, 16, 206, 120)
            .On(Verb.Look, Text("A weathered bench facing the sea. A good place to think, if the wind will let you."))
            .On(Verb.Use, Text("You sit for a moment. The sea shoulders in against the cliff. You get up again, having thought of nothing useful."));
    }

    public override void Sync()
    {
        if (W.Flag("goat_moved")) { _goat.PlaceAt(150, 130); _goat.FaceLeft = false; }
        else _goat.PlaceAt(98, 122);
    }

    protected override void Paint(Canvas c)
    {
        int ph = W.Phase;
        Art.Sky(c, 0, 70, ph, 17);
        Art.Sea(c, 66, 38, ph);
        c.Poly(P.GrassDark, (0, 106), (0, 96), (60, 92), (140, 94), (200, 100), (320, 98), (320, 144), (0, 144));
        c.VGrad(0, 98, 320, 46, P.GrassLight, P.Grass, P.GrassDark);
        c.Speckle(0, 100, 320, 44, P.GrassDark, 200, 2);
        c.Speckle(0, 100, 320, 44, P.GrassLight, 120, 3);
        c.Poly(P.SandDark, (0, 120), (0, 132), (120, 132), (210, 120), (234, 112), (252, 112), (252, 106), (226, 106), (200, 112), (120, 124));
        c.Dither(0, 118, 260, 16, default, P.Sand, 5);
        // tower
        c.Poly(P.White, (218, 106), (226, 24), (256, 24), (264, 106));
        for (int i = 0; i < 6; i++)
        {
            int y0 = 24 + i * 14;
            if (i % 2 == 0) c.Poly(P.Red, (226 - i, y0), (256 + i, y0), (258 + i, y0 + 14), (224 - i, y0 + 14));
        }
        c.Dither(218, 24, 18, 82, default, P.Haze, 5);
        c.Dither(250, 24, 14, 82, default, P.Slate, 4);
        for (int y = 36; y < 100; y += 22) { c.Rect(238, y, 4, 8, P.Ink); c.Rect(239, y + 1, 2, 5, P.Navy); }
        c.Rect(214, 20, 56, 5, P.StoneDark); c.Rect(214, 20, 56, 1, P.Stone);
        for (int x = 216; x < 268; x += 6) c.Rect(x, 14, 1, 6, P.StoneDark);
        c.Rect(214, 14, 56, 1, P.StoneDark);
        c.Rect(224, 0, 36, 14, P.Navy); c.Frame(224, 0, 36, 14, P.BrassDark);
        c.Rect(240, 0, 2, 14, P.BrassDark);
        c.Rect(230, 80, 24, 28, P.StoneDark); c.Rect(232, 82, 20, 26, P.Wood);
        c.Poly(P.Wood, (232, 82), (252, 82), (242, 76)); c.Rect(242, 82, 1, 26, P.WoodDark);
        c.Rect(232, 92, 20, 1, P.WoodDark); c.Rect(244, 94, 4, 5, P.Brass); c.Rect(245, 95, 2, 2, P.Ink);
        c.Rect(228, 106, 28, 3, P.StoneLight);
        // shed
        c.Rect(36, 82, 44, 36, P.WoodLight); c.Frame(36, 82, 44, 36, P.WoodDark);
        for (int x = 40; x < 78; x += 6) c.Rect(x, 82, 1, 36, P.WoodDark);
        c.Poly(P.RoofDark, (32, 84), (58, 70), (84, 84));
        c.Rect(50, 92, 16, 26, P.WoodDark); c.Rect(52, 94, 12, 24, P.Wood); c.Rect(58, 94, 1, 24, P.WoodDark); c.Rect(62, 104, 2, 2, P.Brass);
        // rhubarb patch and scarecrow
        c.Rect(120, 118, 58, 20, P.Shade(P.SandDark, 0.7f));
        for (int i = 0; i < 9; i++)
        {
            int rx = 124 + i * 6;
            c.Line(rx, 126, rx + 1, 114, P.Red); c.Line(rx + 1, 126, rx + 2, 114, P.Pink);
            c.Poly(P.Grass, (rx - 3, 114), (rx + 6, 108), (rx + 8, 116), (rx, 118)); c.Line(rx, 114, rx + 6, 111, P.GrassDark);
        }
        c.Line(185, 124, 185, 96, P.WoodDark); c.Line(176, 106, 194, 106, P.WoodDark);
        c.Rect(181, 90, 8, 6, P.Roof); c.Rect(179, 95, 12, 2, P.Roof);
        c.Rect(180, 106, 10, 10, P.Stone);
        // washing line
        c.Line(100, 66, 170, 70, P.Haze);
        for (int i = 0; i < 6; i++) { int sx = 106 + i * 10; c.Rect(sx, 68 + i / 3, 4, 10, i % 2 == 0 ? P.White : P.Haze); }
        c.Rect(98, 64, 2, 30, P.WoodDark); c.Rect(170, 68, 2, 26, P.WoodDark);
        // bench
        c.Rect(192, 106, 32, 4, P.WoodLight); c.Rect(192, 100, 32, 3, P.WoodLight); c.Rect(194, 110, 3, 7, P.WoodDark); c.Rect(218, 110, 3, 7, P.WoodDark);
        // far headland with Gannet Point
        c.Poly(P.Slate, (270, 66), (290, 58), (320, 56), (320, 70));
        c.Rect(296, 50, 5, 12, P.StoneDark); c.Rect(295, 48, 7, 3, P.StoneDark);
    }

    public override void Animate(Canvas c, float t)
    {
        for (int i = 0; i < 3; i++)
        {
            int bx = (int)((t * (12 + i * 4) + i * 100) % 340) - 10, by = 22 + i * 10 + (int)(MathF.Sin(t * 2 + i) * 2);
            bool up = ((int)(t * 4) + i) % 2 == 0;
            c.Line(bx - 3, by + (up ? -1 : 1), bx, by, P.Ink); c.Line(bx, by, bx + 3, by + (up ? -1 : 1), P.Ink);
        }
        if (W.Phase == 2) { c.Disc(242, 6, 7, P.Lamp); }
    }

    public override IEnumerable<IWait> Enter(bool first)
    {
        if (first) yield return W.Narrate("THE HILL. The wind combs the grass flat. Tamsin's goat, Biscuit, is lying squarely across the shed door as if she'd been installed there.");
    }

    private IEnumerable<IWait> GoatTalk()
    {
        yield return W.Say(Wren, "Excuse me, Biscuit. I need to get into the shed.");
        yield return W.Say(_goat, "Meh.");
        yield return W.Say(Wren, "Is that a yes or a no?");
        yield return W.Narrate("Biscuit chews, regards you with one yellow, horizontal-pupilled eye, and does not move. The rhubarb patch is just a few steps away; she keeps glancing at it.");
    }

    private IEnumerable<IWait> TakeRhubarb()
    {
        if (W.Has("rhubarb") || W.Flag("goat_moved")) { yield return W.Say(Wren, "I've plenty of rhubarb, thanks."); yield break; }
        W.AddItem("rhubarb");
        W.Award(2, "rhubarb");
        yield return W.Narrate("You twist off a thick stalk of rhubarb. Biscuit's head swings round like a weathervane.");
    }

    private IEnumerable<IWait> FeedGoat()
    {
        W.RemoveItem("rhubarb");
        yield return W.Say(Wren, "Here, Biscuit. A bribe. You can have the whole garden afterwards.");
        yield return W.Narrate("Biscuit's ears go up. She takes the rhubarb with great delicacy, then leaps to her feet and trots off after the rest of the patch.");
        _goat.SetPath([new Vector2(120, 126), new Vector2(150, 130)]);
        yield return new WalkWait(_goat);
        W.Set("goat_moved");
        W.Award(8, "goat_moved");
        yield return W.Say(_goat, "Meeeh!");
    }

    private IEnumerable<IWait> OpenShed()
    {
        if (!W.Flag("goat_moved"))
        {
            yield return W.Narrate("You lift the latch. A huge white head swings round and Biscuit butts you right in the knees.");
            yield return W.Say(Wren, "Ow. Alright, you win. For now.");
            yield break;
        }
        if (W.Flag("shed_open")) { yield return W.Say(Wren, "Already open, and already raided."); yield break; }
        W.Set("shed_open");
        yield return W.Narrate("The door creaks open. Inside, among the cobwebs and tins of tar, hang a tin storm lantern with a cracked handle and a dented bucket.");
        W.AddItem("lantern"); W.AddItem("bucket");
        W.Award(5, "lantern");
        W.Award(3, "bucket");
        yield return W.Narrate("You take the lantern and the bucket. Tamsin won't mind, and Biscuit wouldn't dream of telling.");
    }
}

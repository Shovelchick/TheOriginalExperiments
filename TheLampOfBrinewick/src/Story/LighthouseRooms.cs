using Microsoft.Xna.Framework;
using BrinewickLamp.Engine;

namespace BrinewickLamp.Story;

/// <summary>The hilltop outside Brinewick Light, with its locked door.</summary>
public sealed class LighthouseRoom : Room
{
    public LighthouseRoom(World w) : base(w, "lighthouse", "Brinewick Light")
    {
        YFar = 104; YNear = 140; ScaleFar = 0.9f; ScaleNear = 1.1f; Fog = 0.3f;
        Walk.Add(6, 108, 308, 32);

        ExitSpot("down", "path down to the harbor", 0, 100, 28, 44, 16, 124, "harbor", 296, 124);

        Spot("door", "lighthouse door", 230, 80, 24, 26, 242, 112).Primary(Verb.Open)
            .On(Verb.Look, () => W.Flag("door_open")
                ? Narr("The keeper's door stands unlocked. Warm lamplight leaks out around its edges.")
                : Narr("A stout oak door at the foot of the tower, bolted fast. Above it: KEEPER'S ENTRANCE. Below it: a brass lock the size of your fist."))
            .On(Verb.Open, UseDoor)
            .On(Verb.Use, UseDoor)
            .Using("key", UnlockDoor);

        Spot("tower", "lighthouse", 216, 24, 52, 58, 242, 112)
            .On(Verb.Look, Text("Brinewick Light: ninety feet of red and white stone, standing against the fog like a lost candle. The lamp room at the top is dark."))
            .On(Verb.Use, UseDoor);

        Spot("lamp_windows", "lamp room windows", 222, 2, 36, 22, 242, 112)
            .On(Verb.Look, Text("The great windows at the top of the tower. Dark. Not a flicker."));

        Spot("sign", "sign", 178, 78, 28, 24, 192, 112)
            .On(Verb.Look, Text("BRINEWICK LIGHT. Est. 1862. No visitors. Deliveries to the Drowned Bell. Please do not feed the gulls. (Somebody has, evidently.)"));

        Spot("mailbox", "mailbox", 276, 90, 14, 20, 284, 114)
            .On(Verb.Look, Text("A weatherproof mailbox on a post."))
            .On(Verb.Open, () => Narr("Inside: your own reply to Tamsin's letter, unread. 'On my way!' it says. The postal service remains a mystery."));

        Spot("bench", "bench", 56, 98, 38, 16, 76, 120)
            .On(Verb.Look, Text("A weathered bench facing the sea, a fine place to wait for ships that never ask permission."))
            .On(Verb.Use, Text("You sit for a moment. The sea is a dark, patient shape in the fog. Time to get up."));

        Spot("flowers", "sea thrift", 120, 112, 36, 20, 138, 128)
            .On(Verb.Look, Text("Sea thrift: pink, stubborn and slightly salty, like most of the village."))
            .On(Verb.Take, Quip("They look happier where they are."));

        Spot("fence", "fence", 8, 92, 108, 18, 60, 118)
            .On(Verb.Look, Text("A rickety fence along the cliff edge. It's less a barrier and more a polite suggestion."));
    }

    protected override void Paint(Canvas c)
    {
        c.VGrad(0, 0, 320, 70, P.Navy, P.Indigo, P.Dusk, P.Pink, P.Peach);
        c.Speckle(0, 0, 320, 30, P.White, 34, 31);
        for (int i = 0; i < 4; i++) c.Dither(10 + i * 90, 20 + (i * 11) % 20, 60, 6, default, P.Haze, 5);
        // sea beyond the cliff
        c.VGrad(0, 66, 320, 38, P.Teal, P.Sea, P.SeaDeep);
        c.Rect(0, 66, 320, 1, P.Peach);
        for (int i = 0; i < 36; i++) c.Rect((i * 37) % 320, 70 + (i * 11) % 30, 8, 1, P.Foam);
        // hill
        c.Poly(P.GrassDark, (0, 106), (0, 96), (60, 92), (140, 94), (200, 100), (320, 98), (320, 144), (0, 144));
        c.VGrad(0, 98, 320, 46, P.GrassLight, P.Grass, P.GrassDark);
        c.Speckle(0, 100, 320, 44, P.GrassDark, 200, 2);
        c.Speckle(0, 100, 320, 44, P.GrassLight, 120, 3);
        // path
        c.Poly(P.SandDark, (0, 120), (0, 132), (120, 132), (210, 120), (234, 112), (252, 112), (252, 106), (226, 106), (200, 112), (120, 124));
        c.Dither(0, 118, 260, 16, default, P.Sand, 5);
        // tower
        c.Poly(P.White, (218, 106), (226, 24), (256, 24), (264, 106));
        for (int i = 0; i < 6; i++)
        {
            int y0 = 24 + i * 14;
            if (i % 2 == 0) c.Poly(P.Red, (226 - i * 1, y0), (256 + i * 1, y0), (258 + i * 1, y0 + 14), (224 - i * 1, y0 + 14));
        }
        c.Dither(218, 24, 18, 82, default, P.Haze, 5);
        c.Dither(250, 24, 14, 82, default, P.Slate, 4);
        for (int y = 36; y < 100; y += 22) { c.Rect(238, y, 4, 8, P.Ink); c.Rect(239, y + 1, 2, 5, P.Navy); }
        c.Rect(214, 20, 56, 5, P.StoneDark); c.Rect(214, 20, 56, 1, P.Stone);
        for (int x = 216; x < 268; x += 6) c.Rect(x, 14, 1, 6, P.StoneDark);
        c.Rect(214, 14, 56, 1, P.StoneDark);
        c.Rect(224, 0, 36, 14, P.Navy); c.Frame(224, 0, 36, 14, P.BrassDark);
        c.Rect(240, 0, 2, 14, P.BrassDark); c.Rect(230, 0, 1, 14, P.Slate); c.Rect(250, 0, 1, 14, P.Slate);
        c.Rect(228, 3, 28, 1, P.Slate);
        // door
        c.Rect(230, 80, 24, 28, P.StoneDark); c.Rect(232, 82, 20, 26, P.Wood);
        c.Poly(P.Wood, (232, 82), (252, 82), (242, 76)); c.Rect(242, 82, 1, 26, P.WoodDark);
        c.Rect(232, 92, 20, 1, P.WoodDark); c.Rect(244, 94, 4, 5, P.Brass); c.Rect(245, 95, 2, 2, P.Ink);
        c.Rect(228, 106, 28, 3, P.StoneLight);
        // sign
        c.Rect(190, 90, 3, 14, P.WoodDark);
        c.Rect(178, 78, 26, 18, P.WoodLight); c.Frame(178, 78, 26, 18, P.WoodDark);
        for (int i = 0; i < 4; i++) c.Rect(181, 81 + i * 4, 14 + (i * 5) % 6, 1, P.WoodDark);
        // mailbox
        c.Rect(282, 98, 3, 14, P.WoodDark); c.Rect(276, 90, 14, 10, P.Red); c.Rect(276, 90, 14, 2, P.RoofDark); c.Rect(284, 92, 6, 1, P.White);
        // bench
        c.Rect(58, 104, 36, 4, P.WoodLight); c.Rect(58, 98, 36, 3, P.WoodLight); c.Rect(60, 108, 3, 7, P.WoodDark); c.Rect(88, 108, 3, 7, P.WoodDark);
        c.Rect(58, 101, 3, 4, P.WoodDark); c.Rect(91, 101, 3, 4, P.WoodDark);
        // fence
        for (int x = 10; x < 116; x += 10) { c.Rect(x, 94, 3, 16, P.WoodDark); c.Rect(x, 94, 3, 2, P.WoodLight); }
        c.Rect(8, 99, 110, 2, P.WoodLight); c.Rect(8, 105, 110, 2, P.WoodLight);
        // flowers
        for (int i = 0; i < 22; i++)
        {
            int fx = 120 + (i * 17) % 38, fy = 114 + (i * 7) % 18;
            c.Line(fx, fy, fx, fy + 3, P.GrassDark);
            c.Rect(fx - 1, fy - 1, 3, 2, i % 3 == 0 ? P.Pink : P.White);
        }
        // rocks
        c.Ellipse(30, 136, 9, 4, P.Stone); c.Ellipse(36, 134, 5, 3, P.StoneLight); c.Ellipse(290, 130, 8, 3, P.Stone);
    }

    public override void Animate(Canvas c, float t)
    {
        if (W.Flag("door_open"))
        {
            c.Rect(232, 82, 20, 26, P.Amber); c.Rect(236, 86, 12, 22, P.Lamp);
            c.Dither(224, 76, 36, 40, default, P.Lamp, 3);
        }
        if (W.Flag("lamp_lit"))
        {
            float a = t * 0.9f;
            c.Disc(242, 8, 9, P.Lamp);
            for (int k = 1; k < 40; k++)
            {
                int bx = 242 + (int)(MathF.Cos(a) * k * 8), by = 8 + k / 3;
                c.Dither(bx - k / 2, by - k / 4, k, Math.Max(2, k / 3), default, P.Lamp, 5);
            }
        }
    }

    public override IEnumerable<IWait> Enter(bool first)
    {
        if (!first) yield break;
        yield return W.Narrate("BRINEWICK LIGHT. The tower climbs out of the fog like a lost candle. There's no light, no sound, and no sign of its keeper.");
        yield return W.Say(Wren, "Hello? Keeper Pell?");
    }

    private IEnumerable<IWait> UseDoor()
    {
        if (W.Flag("door_open"))
        {
            yield return W.Do(W.GoTo("inside", 90, 112));
            yield break;
        }
        yield return W.Narrate("It's locked. A brass lock the size of your fist, and a keyhole that stares back at you.");
        yield return W.Say(Wren, "Locked. Of course. Who has a spare?");
    }

    private IEnumerable<IWait> UnlockDoor()
    {
        W.RemoveItem("key");
        W.Set("door_open");
        W.Award(5, "door_open");
        yield return W.Narrate("The key turns with a heavy, satisfying clunk. The door swings open on a warm glow.");
        yield return W.Do(W.GoTo("inside", 90, 112));
    }
}

/// <summary>The ground floor of the tower, where Keeper Pell is laid up.</summary>
public sealed class InsideRoom : Room
{
    private static readonly Color TamsinVoice = new(0xa8, 0xe0, 0xa0);
    private readonly Actor _tamsin;

    public InsideRoom(World w) : base(w, "inside", "The Keeper's Room")
    {
        YFar = 104; YNear = 140; ScaleFar = 0.95f; ScaleNear = 1.12f;
        Walk.Add(8, 106, 304, 34).Block(186, 104, 44, 18).Block(100, 104, 40, 8);

        _tamsin = new Actor("tamsin", "Tamsin", Sprites.Person(Sprites.TamsinLook), TamsinVoice) { X = 48, Y = 104, SpriteScale = 1.15f };
        Actors.Add(_tamsin);

        ExitSpot("door", "door to the hill", 150, 54, 26, 52, 162, 110, "lighthouse", 242, 114);
        ExitSpot("stairs", "spiral stairs", 238, 24, 78, 78, 236, 112, "lamp", 52, 128);

        Spot("tamsin", "Keeper Pell", 34, 56, 30, 48, 74, 112).Primary(Verb.Talk)
            .On(Verb.Look, Text("Tamsin Pell, keeper of Brinewick Light for thirty-one years. Silver hair, sharp eyes, and an ankle the size of a cabbage."))
            .On(Verb.Talk, TalkTamsin)
            .On(Verb.Take, Quip("I don't think she'd go for being carried up a hill."))
            .Giving("oil", () => TamsinSays("Keep it, girl. You'll need it upstairs."))
            .Giving("striker", () => TamsinSays("That's my old tinderbox! Hold on to it. You'll need it at the lamp."))
            .Giving("key", () => TamsinSays("I know the key. You've already used it, haven't you?"));

        Spot("cot", "cot", 12, 82, 76, 28, 92, 112)
            .On(Verb.Look, Text("A narrow cot with a patchwork blanket. It has been slept in grimly for three nights."));

        Spot("stove", "stove", 108, 62, 30, 42, 124, 112)
            .On(Verb.Look, Text("A potbellied stove, ticking as it settles. It's the only warm thing in the tower."))
            .On(Verb.Use, Quip("It's lit already. I'd just be admiring it."));

        Spot("log", "keeper's log", 100, 34, 36, 22, 124, 112)
            .On(Verb.Look, KeepersLog)
            .On(Verb.Take, Quip("It's Tamsin's. She'd hunt me down."));

        Spot("cask", "oil cask", 190, 70, 34, 38, 208, 124)
            .On(Verb.Look, Text("An oil cask for the lamp. It's bone dry; whoever last filled it was an optimist."))
            .On(Verb.Open, Quip("There's nothing in it but echoes."));

        Spot("lantern", "storm lantern", 244, 114, 14, 14, 250, 130).When(() => false);

        Spot("slit", "narrow window", 90, 30, 14, 30, 100, 108)
            .On(Verb.Look, Text("A narrow slit window. Beyond it: fog, with ambitions to be a wall."));
    }

    protected override void Paint(Canvas c)
    {
        // stone wall
        c.Rect(0, 0, 320, 102, P.StoneDark);
        for (int y = 0; y < 102; y += 9)
            for (int x = (y / 9 % 2) * 10; x < 320; x += 20) { c.Frame(x, y, 20, 9, P.Navy); c.Rect(x + 1, y + 1, 18, 2, P.Stone); }
        c.Dither(0, 0, 320, 102, default, P.Ink, 4);
        // floor
        c.Rect(0, 102, 320, 42, P.Shade(P.WoodLight, 0.7f));
        for (int y = 102; y < 144; y += 5) c.Rect(0, y, 320, 1, P.WoodDark);
        c.Rect(0, 100, 320, 3, P.WoodDark);
        // window slit
        c.Rect(90, 30, 14, 30, P.Ink); c.VGrad(93, 33, 8, 24, P.Dusk, P.Haze);
        // stove
        c.Rect(108, 66, 30, 36, P.Ink); c.Rect(110, 68, 26, 32, P.StoneDark);
        c.Rect(116, 76, 14, 10, P.Ember); c.Rect(118, 78, 10, 6, P.Lamp);
        c.Rect(120, 44, 6, 22, P.StoneDark); c.Rect(114, 100, 18, 3, P.StoneDark);
        // logbook shelf
        c.Rect(100, 54, 36, 3, P.WoodLight);
        c.Rect(104, 40, 5, 14, P.Red); c.Rect(110, 36, 5, 18, P.Teal); c.Rect(116, 42, 5, 12, P.Sand); c.Rect(122, 38, 6, 16, P.Brass);
        // door
        c.Rect(148, 52, 30, 52, P.StoneLight); c.Rect(151, 55, 24, 49, P.Wood);
        c.Rect(162, 55, 1, 49, P.WoodDark); c.Rect(151, 76, 24, 1, P.WoodDark); c.Disc(170, 82, 1, P.Brass);
        c.Dither(151, 55, 24, 49, default, P.Fog, 3);
        // cask
        c.Ellipse(207, 100, 14, 4, P.WoodDark);
        c.Rect(193, 72, 28, 28, P.Wood); c.Ellipse(207, 72, 14, 4, P.WoodLight);
        for (int y = 76; y < 98; y += 8) c.Rect(193, y, 28, 2, P.Stone);
        c.Rect(206, 88, 3, 4, P.Brass);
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
        // table + lantern
        c.Ellipse(207, 116, 4, 1, P.WoodDark);
        // rug
        c.Ellipse(160, 126, 40, 8, P.Roof); c.Ellipse(160, 126, 34, 6, P.RoofDark); c.Ellipse(160, 126, 20, 3, P.Roof);
    }

    public override void AnimateFront(Canvas c, float t)
    {
        // cot in front of Tamsin so she seems seated
        c.Rect(12, 94, 76, 14, P.Wood); c.Rect(12, 94, 76, 2, P.WoodLight);
        c.Rect(12, 98, 76, 8, P.Teal); c.Rect(12, 98, 76, 1, P.Foam);
        for (int x = 14; x < 86; x += 12) c.Rect(x, 99, 6, 6, P.Yellow);
        c.Rect(12, 108, 4, 6, P.WoodDark); c.Rect(84, 108, 4, 6, P.WoodDark);
        c.Rect(70, 90, 16, 6, P.White);
    }

    public override void Animate(Canvas c, float t)
    {
        c.Dither(60, 40, 120, 70, default, P.Amber, 1 + (int)(MathF.Sin(t * 8) + 1));
    }

    public override IEnumerable<IWait> Enter(bool first)
    {
        if (!W.Flag("met_tamsin"))
        {
            W.Set("met_tamsin");
            W.Award(5, "met_tamsin");
            yield return W.Narrate("Inside, the tower smells of lamp oil and old books. By the stove, a woman with a bandaged ankle looks up from a cot.");
            yield return W.Say(_tamsin, "Well, don't stand there dripping on my floor. You'll be Wren.");
            yield return W.Say(Wren, "Keeper Pell! The whole village has been worried sick.");
            yield return W.Say(_tamsin, "I turned my ankle on the stair Tuesday night. Couldn't climb to the lamp, couldn't get down to the village.");
            yield return W.Say(_tamsin, "Three nights dark. The Mary Alder is due off the point by morning, and she'll never see the rocks.");
            yield return W.Say(Wren, "Then I'll light it. Tell me what I need.");
            yield return W.Do(TalkTamsin());
        }
    }

    private IEnumerable<IWait> TamsinSays(string text)
    {
        yield return W.Say(_tamsin, text);
    }

    private IEnumerable<IWait> KeepersLog()
    {
        yield return W.Narrate("The keeper's log, open to Tuesday: 'Fog. Oil low. Wick fraying. Lent the tinderbox to Bram AGAIN. Must get it back.'");
        yield return W.Narrate("Below it: 'Note to self: if all else fails, mooring rope shaved fine will do for a wick.' Then a long and increasingly poetic list of weather.");
    }

    private IEnumerable<IWait> TalkTamsin()
    {
        while (true)
        {
            var opts = new List<string> { "How do I relight the lamp?", "Where can I find a wick?", "Where's your tinderbox?", "Why didn't you call for help?", "I'll get it done." };
            var ch = W.Choose([.. opts]);
            yield return ch;
            switch (ch.Index)
            {
                case 0:
                    yield return W.Say(_tamsin, "Three things. Lamp oil in the reservoir, a good strong wick, and a spark to start it. Oil, wick, spark, in that order.");
                    yield return W.Say(_tamsin, "The lamp room's up the stairs. You'll know the lamp when you see it. It's the big shiny thing.");
                    break;
                case 1:
                    yield return W.Say(_tamsin, "Cord, not wool. A twist of mooring rope, shaved down fine, will do if you've a sharp blade. There's rope on the pier, and I'd bet my old fish-knife is still in that crate on the quay.");
                    break;
                case 2:
                    yield return W.Say(_tamsin, "Lent it to Bram Oddie years ago. He's always losing his pipe, so if you find that first, you'll have a bargaining chip.");
                    break;
                case 3:
                    yield return W.Say(_tamsin, "Voice carries nowhere in fog. And Maud can't hear past her own chowder.");
                    break;
                default:
                    yield return W.Say(_tamsin, "Go on, then. Mind the third stair. It bites.");
                    yield break;
            }
        }
    }
}

/// <summary>The lamp room at the top of the tower, and the finale.</summary>
public sealed class LampRoom : Room
{
    private static readonly Color TamsinVoice = new(0xa8, 0xe0, 0xa0);

    public LampRoom(World w) : base(w, "lamp", "The Lamp Room")
    {
        YFar = 106; YNear = 140; ScaleFar = 0.95f; ScaleNear = 1.12f; Fog = 0.15f;
        Walk.Add(10, 108, 300, 32).Block(136, 106, 48, 14);

        ExitSpot("hatch", "stairs down", 8, 100, 50, 44, 54, 124, "inside", 262, 112);

        Spot("lamp", "lamp", 138, 74, 44, 34, 160, 126).Primary(Verb.Use)
            .On(Verb.Look, LookLamp)
            .On(Verb.Use, UseLamp)
            .On(Verb.Take, Quip("It's bolted to the floor and weighs more than I do."))
            .Using("oil", FillLamp)
            .Using("cord", WickLamp)
            .Using("rope", Quip("Far too thick for the wick holder. If only I could shave it down to size..."))
            .Using("striker", LightLamp)
            .Using("knife", Quip("I'm not carving the lamp."));

        Spot("lens", "great lens", 134, 6, 52, 70, 160, 126)
            .On(Verb.Look, () => W.Flag("lamp_lit")
                ? Narr("The great lens turns the lamp's single flame into a river of gold. It's beautiful, and so are you for lighting it.")
                : Narr("The great Fresnel lens: three hundred pieces of cut glass arranged in brass rings. Dust lies on it like grey snow."))
            .On(Verb.Take, Quip("Three hundred pieces of glass. Nope."));

        Spot("telescope", "telescope", 252, 76, 24, 34, 252, 122)
            .On(Verb.Look, Text("Through the eyepiece, a tiny riding light bobs in the murk far out. A ship, heading blindly for the rocks of Gannet Point. On her bow, peeling letters: MARY ALDER."));

        Spot("lever", "foghorn lever", 290, 54, 20, 46, 292, 118)
            .On(Verb.Look, Text("A brass lever marked FOGHORN. It's connected to a pipe that disappears out through the wall."))
            .On(Verb.Use, PullLever)
            .On(Verb.Open, PullLever);

        Spot("barometer", "barometer", 40, 40, 26, 26, 54, 120)
            .On(Verb.Look, Text("A barometer. The needle sits on STORMY and doesn't intend to move."));

        Spot("windows", "windows", 70, 6, 58, 58, 100, 120)
            .On(Verb.Look, () => W.Flag("lamp_lit")
                ? Narr("A beam sweeps the fog, and the fog gives way.")
                : Narr("Black windows, fog beyond, and the faint, endless sound of the sea."));
    }

    protected override void Paint(Canvas c)
    {
        // night through the windows
        c.VGrad(0, 0, 320, 100, P.Ink, P.Navy, P.Indigo, P.Dusk);
        c.Speckle(0, 0, 320, 40, P.White, 30, 41);
        c.VGrad(0, 58, 320, 42, P.Navy, P.SeaDeep, P.Sea);
        c.Rect(0, 58, 320, 1, P.Slate);
        // window frame
        for (int x = 0; x < 320; x += 64)
        {
            c.Rect(x, 0, 6, 100, P.BrassDark); c.Rect(x, 0, 2, 100, P.Brass);
        }
        c.Rect(0, 0, 320, 6, P.BrassDark); c.Rect(0, 62, 320, 3, P.BrassDark);
        c.Rect(0, 96, 320, 8, P.WoodDark); c.Rect(0, 96, 320, 2, P.WoodLight);
        c.Rect(0, 92, 320, 2, P.BrassDark);
        // railing
        for (int x = 3; x < 320; x += 16) c.Rect(x, 84, 2, 10, P.Brass);
        // floor
        c.Rect(0, 104, 320, 40, P.Shade(P.WoodLight, 0.65f));
        for (int y = 104; y < 144; y += 5) c.Rect(0, y, 320, 1, P.WoodDark);
        for (int i = 0; i < 12; i++) c.Line(160, 104, i * 30 - 20, 144, P.WoodDark);
        // hatch
        c.Ellipse(32, 126, 28, 12, P.WoodDark); c.Ellipse(32, 126, 24, 10, P.Ink);
        for (int i = 0; i < 4; i++) c.Rect(12 + i * 6, 118 + i * 3, 22, 3, P.WoodLight);
        // lens pedestal
        c.Rect(140, 96, 40, 12, P.BrassDark); c.Rect(142, 94, 36, 4, P.Brass);
        c.Rect(136, 104, 48, 4, P.BrassDark);
        c.Rect(150, 84, 20, 12, P.Brass); c.Rect(150, 84, 20, 2, P.White);
        c.Rect(152, 90, 16, 4, P.Ink);
        // barometer
        c.Disc(53, 52, 12, P.BrassDark); c.Disc(53, 52, 10, P.White);
        c.Line(53, 52, 48, 46, P.Ink); c.Disc(53, 52, 1, P.Ink);
        c.Rect(43, 52, 20, 1, P.Haze);
        // telescope
        c.Line(264, 112, 258, 128, P.WoodDark); c.Line(264, 112, 270, 128, P.WoodDark); c.Line(264, 112, 264, 130, P.WoodDark);
        c.Poly(P.Brass, (250, 82), (276, 94), (274, 100), (248, 88));
        c.Rect(246, 80, 4, 10, P.BrassDark); c.Rect(272, 92, 4, 8, P.BrassDark);
        // lever
        c.Rect(296, 80, 8, 24, P.StoneDark); c.Rect(290, 54, 4, 40, P.Brass);
        c.Line(300, 84, 304, 62, P.Red); c.Disc(304, 61, 3, P.Red);
        c.Rect(310, 70, 10, 6, P.BrassDark);
    }

    public override void Animate(Canvas c, float t)
    {
        bool lit = W.Flag("lamp_lit");
        // the lens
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
            c.Dither(136, 8, 48, 82, default, P.Navy, 6);
            if (W.Flag("lamp_oiled")) c.Rect(152, 90, 16, 3, P.Amber);
            if (W.Flag("lamp_wicked")) { c.Rect(159, 80, 2, 8, P.White); }
            return;
        }
        // lit: a rotating beam, flame and glow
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
        if (!first) yield break;
        yield return W.Narrate("THE LAMP ROOM. Wind hums in the brass and glass. In the middle of it all stands the great lamp, cold and silent.");
        yield return W.Say(Wren, "There you are. Right, let's get you shining.");
    }

    private IEnumerable<IWait> LookLamp()
    {
        if (W.Flag("lamp_lit")) { yield return W.Narrate("The lamp burns steadily, gold and generous."); yield break; }
        yield return W.Narrate("The lamp: an oil reservoir, a wick holder, and a flint plate for striking a spark. All three need attention.");
        string need = "";
        if (!W.Flag("lamp_oiled")) need += "It needs oil. ";
        if (!W.Flag("lamp_wicked")) need += "It needs a wick. ";
        need += "And a spark, once it's ready.";
        yield return W.Narrate(need);
    }

    private IEnumerable<IWait> UseLamp()
    {
        yield return W.Say(Wren, "I need to give it something. Oil, a wick, and a spark.");
    }

    private IEnumerable<IWait> FillLamp()
    {
        if (W.Flag("lamp_oiled")) { yield return W.Say(Wren, "It's full already."); yield break; }
        W.RemoveItem("oil");
        W.Set("lamp_oiled");
        W.Award(5, "lamp_oiled");
        yield return W.Narrate("You pour the oil into the reservoir. It glugs in, golden and sweet-smelling.");
    }

    private IEnumerable<IWait> WickLamp()
    {
        if (W.Flag("lamp_wicked")) { yield return W.Say(Wren, "It's already got a wick."); yield break; }
        W.RemoveItem("cord");
        W.Set("lamp_wicked");
        W.Award(5, "lamp_wicked");
        yield return W.Narrate("You thread the cord into the wick holder and trim it level. It sits in the oil like it was born there.");
    }

    private IEnumerable<IWait> PullLever()
    {
        W.Play("horn");
        yield return W.Narrate("You haul the lever. A groan like a bored whale rolls out over the water.");
        yield return W.Pause(0.8f);
        yield return W.Narrate("Very faintly, out in the fog, something groans back. The ship is close. It just can't see the rocks.");
    }

    private IEnumerable<IWait> LightLamp()
    {
        if (W.Flag("lamp_lit")) { yield return W.Say(Wren, "Already burning."); yield break; }
        if (!W.Flag("lamp_oiled"))
        {
            yield return W.Narrate("The spark leaps and dies. There's nothing in the reservoir to catch.");
            yield return W.Say(Wren, "Oil first.");
            yield break;
        }
        if (!W.Flag("lamp_wicked"))
        {
            yield return W.Narrate("Sparks spit into the oil and fizzle out. Without a wick, there's nothing to hold a flame.");
            yield return W.Say(Wren, "I need a wick.");
            yield break;
        }
        yield return W.Say(Wren, "Come on... come on...");
        yield return W.Narrate("You strike the steel. A spark leaps, catches the wick, and trembles.");
        W.Set("lamp_lit");
        W.Award(10, "lamp_lit");
        W.Play("light");
        yield return W.Pause(1.2f);
        yield return W.Narrate("The flame climbs. In the great lens, the light swells, gathers, and pours out across the fog.");
        yield return W.Pause(1.2f);
        yield return W.Voice(TamsinVoice, "Wren? Is it burning? I can see it on the stairwell!");
        yield return W.Say(Wren, "It's burning, Keeper! It's burning!");
        W.Play("horn");
        yield return W.Narrate("Far out in the fog, a ship's horn answers. Once. Twice. The Mary Alder turns away from Gannet Point and follows the light home.");
        yield return W.Pause(1f);
        yield return W.Fade(0);
        W.Finish();
    }
}


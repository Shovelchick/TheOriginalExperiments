using BrinewickLamp2.Engine;

namespace BrinewickLamp2.Story;

/// <summary>Wires up the rooms and item combinations of "The Lamp of Brinewick II".</summary>
public static class StoryBuilder
{
    /// <summary>Creates every room and registers them with the world.</summary>
    public static void Build(World w)
    {
        foreach (Room r in new Room[]
        {
            new LampRoom(w), new KeeperRoom(w), new HillRoom(w),
            new HarborRoom(w), new ChandleryRoom(w), new TavernRoom(w), new CrakeRoom(w),
            new CoveRoom(w), new CaveRoom(w), new ChartRoom(w), new SealsRoom(w), new ReefRoom(w),
            new GannetRoom(w), new OldLightRoom(w), new OldTopRoom(w),
        })
            w.Rooms[r.Id] = r;

        w.Combo("striker", "lantern_full", () => LightLantern(w));
        w.Combo("mirror", "blotter", () => ReadBlotter(w));
        w.Combo("chowder", "cure", () => MakeSleepy(w));
    }

    private static IEnumerable<IWait> LightLantern(World w)
    {
        w.RemoveItem("lantern_full");
        w.AddItem("lantern_lit");
        w.Award(6, "lantern_lit");
        yield return w.Narrate("You strike the flint. A spark lands on the wick, takes hold, and swells into a small, brave flame. The lantern glows like a tiny sun in a tin jar.");
    }

    private static IEnumerable<IWait> MakeSleepy(World w)
    {
        w.RemoveItem("chowder");
        w.RemoveItem("cure");
        w.AddItem("sleepy");
        w.Award(6, "sleepy");
        yield return w.Narrate("You prise open the can and tip in a hearty dash of Maud's cough cure. It fizzes, goes a faint shade of lavender, and settles back to looking like perfectly innocent chowder.");
        yield return w.Say(w.Wren, "Two drops would flatten a horse. That's about nine drops. Oh dear.");
    }

    private static IEnumerable<IWait> ReadBlotter(World w)
    {
        if (w.Flag("ledger_read")) { yield return w.Say(w.Wren, "I've read it already. I know it by heart."); yield break; }
        yield return w.Narrate("You prop the little round mirror against a wall and hold the blotting paper up to it. The backwards scrawl swims, flips, and turns into handwriting.");
        yield return w.Narrate("'GANNET: 3 a.m. J.M. on the lamp, white. BELL: cove cave till Friday, then to the Point. NEXT: MARY ALDER, due the 14th: brass, copper. Storm will help. Let the weather do the work. S.C.'");
        w.Set("ledger_read");
        w.Award(12, "ledger_read");
        yield return w.Say(w.Wren, "There it is. In his own hand. The bell's in the cove cave, Jory Mulch minds the light, and the Mary Alder's the next one on the list. Tonight!");
        yield return w.Narrate("You read it three times, and when you look up the light has gone gold and long: it's well into the afternoon. Below the window, you can hear the tide going out.");
        yield return w.Fade(0);
        w.SetPhase(1);
        yield return w.Fade(1);
        yield return w.Say(w.Wren, "Low water at three. The cove cave will be open. Tamsin needs to hear about this.");
    }
}

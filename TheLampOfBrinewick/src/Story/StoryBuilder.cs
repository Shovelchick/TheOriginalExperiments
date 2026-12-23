using BrinewickLamp.Engine;

namespace BrinewickLamp.Story;

/// <summary>Wires up the rooms and item combinations of "The Lamp of Brinewick".</summary>
public static class StoryBuilder
{
    /// <summary>Creates every room and registers them with the world.</summary>
    public static void Build(World w)
    {
        foreach (Room r in new Room[]
        {
            new HarborRoom(w), new CoveRoom(w), new TavernRoom(w),
            new LighthouseRoom(w), new InsideRoom(w), new LampRoom(w),
        })
            w.Rooms[r.Id] = r;

        w.Combo("knife", "rope", () => MakeCord(w));
    }

    private static IEnumerable<IWait> MakeCord(World w)
    {
        w.RemoveItem("rope");
        w.AddItem("cord");
        w.Award(7, "cord");
        yield return w.Narrate("You shave and twist the rope with the fish-knife until it's a neat, lamp-sized cord: a perfect wick.");
    }
}

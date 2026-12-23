using BrinewickLamp.Engine;
using BrinewickLamp.Story;

namespace BrinewickLamp.Fancy;

/// <summary>Writes the Fancy image set (`--genfancy &lt;dir&gt;`). The images are derived from the game's own procedural art, so they are original to this project.</summary>
public static class FancyGen
{
    /// <summary>Generates every Fancy image into <paramref name="dir"/>; returns a process exit code.</summary>
    public static int Run(string dir)
    {
        Directory.CreateDirectory(dir);
        Canvas.NoDither = true;
        var world = new World();
        int n = 0;

        void Save(string name, Canvas c, bool opaque)
        {
            c.SavePng(Path.Combine(dir, name + ".png"), 1, opaque, small: true);
            Console.WriteLine($"  {name}.png  {c.W}x{c.H}");
            n++;
        }

        foreach (var room in world.Rooms.Values)
            Save("room-" + room.Id, Stylizer.Stylize(room.Background, Kind.Scene, Seed(room.Id)), true);

        var title = new Canvas(World.W, World.H);
        Renderer.PaintBackdrop(title);
        Save("title", Stylizer.Stylize(title, Kind.Scene, Seed("title")), true);

        var actors = new Dictionary<string, Actor> { [world.Wren.Id] = world.Wren };
        foreach (var room in world.Rooms.Values)
            foreach (var a in room.Actors) actors.TryAdd(a.Id, a);
        foreach (var a in actors.Values)
            for (int i = 0; i < a.Frames.Length; i++)
                Save($"sprite-{a.Id}-{i}", Stylizer.Stylize(a.Frames[i], a.Id == "pilchard" ? Kind.Animal : Kind.Person, Seed(a.Id)), false);

        foreach (var item in Items.All)
            Save("item-" + item.Id, Stylizer.Stylize(item.Icon, Kind.Object, Seed(item.Id)), false);

        Canvas.NoDither = false;
        Console.WriteLine($"Wrote {n} images to {dir}");
        return 0;
    }

    private static int Seed(string s)
    {
        int h = 17;
        foreach (char c in s) h = h * 31 + c;
        return h & 0xFFFF;
    }
}

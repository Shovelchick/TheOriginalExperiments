using Microsoft.Xna.Framework;
using RacingStreet2.Core;
using RacingStreet2.Render;

namespace RacingStreet2.World;

/// <summary>
/// Hand-modelled Providence landmarks. Positions come from their OpenStreetMap footprints
/// (metres from Kennedy Plaza); massing and materials are modelled from the real buildings.
/// </summary>
public static class Landmarks
{
    private static readonly Color Limestone = new(226, 214, 188);
    private static readonly Color MarbleWhite = new(244, 240, 232);
    private static readonly Color RedBrick = new(172, 86, 66);
    private static readonly Color Brownstone = new(150, 104, 86);
    private static readonly Color Slate = new(96, 100, 110);

    /// <summary>A landmark replaces the OpenStreetMap building with this name, or any within a radius.</summary>
    public record Landmark(string Name, string OsmName, Vector2 Position, float ClearRadius, Action<Context> Build);

    public record Context(Architecture A, MeshBuilder Mesh, Kit Kit, Level Level, Vector2 At, float Ground);

    public static readonly Landmark[] All =
    [
        new("Rhode Island State House", "", new(-190, -775), 62, StateHouse),
        new("Industrial Trust Building", "Industrial National Bank Building", new(150, -48), 30, Superman),
        new("One Financial Plaza", "One Financial Plaza", new(235, -146), 22, OneFinancial),
        new("50 Kennedy Plaza", "50 Kennedy Plaza", new(198, -104), 24, FiftyKennedy),
        new("Textron Tower", "Textron Tower", new(301, -106), 20, Textron),
        new("Omni Providence Hotel", "Omni Providence Hotel", new(-254, -136), 28, Omni),
        new("The Biltmore", "Graduate by Hilton Providence", new(-37, -45), 28, Biltmore),
        new("Providence City Hall", "Providence City Hall", new(9, -14), 26, CityHall),
        new("Turks Head Building", "Turks Head Building", new(244, -68), 18, TurksHead),
        new("Westminster Arcade", "The Arcade", new(206, 7), 22, Arcade),
        new("First Baptist Church", "First Baptist Church in America", new(383, -384), 20, FirstBaptist),
        new("Providence County Courthouse", "Providence County Court House", new(474, -168), 40, Courthouse),
        new("University Hall", "University Hall", new(751, -239), 20, UniversityHall),
        new("Carrie Tower", "Carrie Tower", new(699, -309), 7, CarrieTower),
        new("Sciences Library", "Sciences Library", new(1056, -329), 17, SciencesLibrary),
        new("Union Station", "Union Station", new(-37, -574), 36, UnionStation),
        new("Saints Peter and Paul Cathedral", "Saints Peter and Paul Cathedral", new(-302, 522), 32, Cathedral),
        new("Manchester Street Power Station", "", new(735, 845), 55, PowerStation),
    ];

    private static void Beacon(Context c, float y, Vector3 color, float size = 5f, float blink = 1.1f, Vector2 offset = default) =>
        c.Level.Glows.Add(new Glow(Maths.Flat(c.At + offset, y), size, color, blink));

    private static void Floodlight(Context c, Vector2 offset, float y, float radius, Vector3 color) =>
        c.Level.Lights.Add(new WorldLight(Maths.Flat(c.At + offset, c.Ground + y), radius, color, Vector3.Down, -1f));

    private static void StateHouse(Context c)
    {
        var (a, mesh, kit, _, at, g) = c;
        const float yaw = 0.12f;
        Vector2 Local(float x, float z) => at + new Vector2(x * MathF.Cos(yaw) - z * MathF.Sin(yaw), x * MathF.Sin(yaw) + z * MathF.Cos(yaw));

        // Terrace, the long wings and the central pavilion.
        mesh.Box(kit.Marble, Maths.Flat(at, g + 1), new Vector3(112, 2, 46), yaw, MarbleWhite);
        a.Tower(Local(-35, 0), 34, 26, yaw, g, g + 2, g + 20, Style.Limestone, MarbleWhite, -0.3f);
        a.Tower(Local(35, 0), 34, 26, yaw, g, g + 2, g + 20, Style.Limestone, MarbleWhite, -0.3f);
        a.Tower(at, 38, 36, yaw, g, g + 2, g + 27, Style.Limestone, MarbleWhite, -0.3f);
        a.Portico(Local(0, 20), 26, 6, yaw, g + 2, 17, 8, MarbleWhite);
        a.Portico(Local(-48, 13), 14, 3, yaw, g + 2, 13, 4, MarbleWhite);
        a.Portico(Local(48, 13), 14, 3, yaw, g + 2, 13, 4, MarbleWhite);

        // The marble dome: square base, colonnaded drum, dome, lantern and the Independent Man.
        a.Tower(at, 24, 24, yaw, g, g + 27, g + 33, Style.Limestone, MarbleWhite, -0.3f);
        mesh.Cylinder(kit.Marble, Maths.Flat(at, g + 33), Maths.Flat(at, g + 47), 8.6f, 8.6f, 32, MarbleWhite);
        for (int i = 0; i < 24; i++)
        {
            float t = MathHelper.TwoPi * i / 24;
            var p = at + new Vector2(MathF.Cos(t), MathF.Sin(t)) * 10.4f;
            mesh.Cylinder(kit.Marble, Maths.Flat(p, g + 33), Maths.Flat(p, g + 45), 0.55f, 0.48f, 8, MarbleWhite);
            var w = at + new Vector2(MathF.Cos(t + 0.13f), MathF.Sin(t + 0.13f)) * 8.62f;
            mesh.Box(kit.Glass, Maths.Flat(w, g + 39), new Vector3(0.1f, 6, 1.1f), t + 0.13f, Color.White);
        }
        mesh.Cylinder(kit.Marble, Maths.Flat(at, g + 45), Maths.Flat(at, g + 47), 11.2f, 11.2f, 32, MarbleWhite);
        mesh.Dome(kit.Marble, Maths.Flat(at, g + 47), 9.6f, 13, 32, MarbleWhite, 12);
        mesh.Cylinder(kit.Marble, Maths.Flat(at, g + 59.5f), Maths.Flat(at, g + 65), 2.6f, 2.4f, 12, MarbleWhite);
        mesh.Dome(kit.Marble, Maths.Flat(at, g + 65), 2.6f, 2.8f, 12, MarbleWhite, 5);
        mesh.Cylinder(kit.Gold, Maths.Flat(at, g + 67.5f), Maths.Flat(at, g + 71.5f), 0.55f, 0.3f, 8, Color.White);
        mesh.Dome(kit.Gold, Maths.Flat(at, g + 71.5f), 0.45f, 0.9f, 8, Color.White, 4);
        mesh.Cylinder(kit.Gold, Maths.Flat(at, g + 70), Maths.Flat(at + new Vector2(1.6f, 0), g + 74), 0.1f, 0.06f, 5, Color.White);

        // Four small domed tourelles around the main dome.
        foreach (var corner in new[] { new Vector2(-14, -13), new(14, -13), new(14, 13), new(-14, 13) })
        {
            var p = Local(corner.X, corner.Y);
            mesh.Cylinder(kit.Marble, Maths.Flat(p, g + 27), Maths.Flat(p, g + 34), 2.6f, 2.6f, 12, MarbleWhite);
            mesh.Dome(kit.Marble, Maths.Flat(p, g + 34), 3f, 4f, 16, MarbleWhite);
            mesh.Cylinder(kit.Marble, Maths.Flat(p, g + 38), Maths.Flat(p, g + 40), 0.4f, 0.1f, 6, MarbleWhite);
        }
        Floodlight(c, new Vector2(-30, 30), 4, 45, new Vector3(6, 5.4f, 4.4f) * 7);
        Floodlight(c, new Vector2(30, 30), 4, 45, new Vector3(6, 5.4f, 4.4f) * 7);
        Floodlight(c, new Vector2(0, 14), 36, 30, new Vector3(5, 4.8f, 4.2f) * 6);
    }

    private static void Superman(Context c)
    {
        var (a, mesh, kit, _, at, g) = c;
        const float yaw = 0.62f;
        a.Tower(at, 48, 40, yaw, g, g, g + 26, Style.Limestone, Limestone, 0.11f);
        a.Tower(at, 38, 31, yaw, g, g + 26, g + 72, Style.Limestone, Limestone, 0.11f);
        a.Tower(at, 30, 25, yaw, g, g + 72, g + 98, Style.Limestone, Limestone, 0.11f);
        a.Tower(at, 22, 19, yaw, g, g + 98, g + 114, Style.Limestone, Limestone, 0.11f);
        a.Tower(at, 13, 12, yaw, g, g + 114, g + 122, Style.Limestone, Limestone, 0.11f);
        // The lantern that crowns the building.
        mesh.Cylinder(kit.Marble, Maths.Flat(at, g + 122), Maths.Flat(at, g + 127), 4.4f, 4.4f, 8, Limestone);
        mesh.Cylinder(kit.Lamp, Maths.Flat(at, g + 123), Maths.Flat(at, g + 126), 4.5f, 4.5f, 8, new Color(90, 130, 255));
        mesh.Dome(kit.Copper, Maths.Flat(at, g + 127), 4f, 3.4f, 8, Color.White, 4);
        mesh.Cylinder(kit.Metal, Maths.Flat(at, g + 130), Maths.Flat(at, g + 137), 0.3f, 0.08f, 6, Color.Gray);
        Beacon(c, g + 137, new Vector3(3f, 0.1f, 0.1f));
        Beacon(c, g + 125, new Vector3(0.25f, 0.45f, 1.4f), 14, 0);
        Floodlight(c, new Vector2(0, 22), 76, 30, new Vector3(5, 4.4f, 3.2f) * 8);
    }

    private static void OneFinancial(Context c)
    {
        var (a, mesh, kit, _, at, g) = c;
        const float yaw = 0.62f;
        a.Tower(at, 34, 34, yaw, g, g, g + 122, Style.Glass, new Color(52, 72, 92), 0.71f);
        // Its pale vertical piers.
        var x = new Vector2(MathF.Cos(yaw), MathF.Sin(yaw));
        var z = new Vector2(-x.Y, x.X);
        for (int i = -3; i <= 3; i++)
            foreach (var p in new[] { at + x * (i * 5.6f) + z * 17.2f, at + x * (i * 5.6f) - z * 17.2f, at + z * (i * 5.6f) + x * 17.2f, at + z * (i * 5.6f) - x * 17.2f })
                mesh.Box(kit.Marble, Maths.Flat(p, g + 62), new Vector3(0.55f, 122, 0.55f), yaw, new Color(206, 206, 202));
        a.Tower(at, 22, 22, yaw, g, g + 122, g + 128, Style.Concrete, new Color(180, 180, 178), 0.2f);
        Beacon(c, g + 129, new Vector3(3f, 0.1f, 0.1f));
    }

    private static void FiftyKennedy(Context c)
    {
        var (a, _, kit, _, at, g) = c;
        const float yaw = 0.62f;
        var pink = new Color(198, 158, 142);
        a.Tower(at, 42, 34, yaw, g, g, g + 20, Style.Granite, pink, 0.42f);
        a.Tower(at, 34, 28, yaw, g, g + 20, g + 78, Style.Granite, pink, 0.42f);
        a.Tower(at, 26, 22, yaw, g, g + 78, g + 88, Style.Granite, pink, 0.42f);
        a.Gable(at, 26, 22, yaw, g + 88.5f, 9, new Color(110, 150, 130), Style.Limestone, pink);
        a.Hip(kit.Copper, at, 12, 12, yaw, g + 92, 9, 0f, Color.White);
    }

    private static void Textron(Context c)
    {
        var (a, _, _, _, at, g) = c;
        a.Tower(at, 40, 26, 0.62f, g, g, g + 95, Style.Concrete, new Color(188, 176, 158), 0.55f);
        a.Tower(at, 22, 14, 0.62f, g, g + 95, g + 100, Style.Concrete, new Color(150, 140, 128), 0.55f);
        Beacon(c, g + 101, new Vector3(3f, 0.1f, 0.1f));
    }

    private static void Omni(Context c)
    {
        var (a, _, kit, _, at, g) = c;
        a.Tower(at, 58, 34, 0.15f, g, g, g + 12, Style.Limestone, Limestone, 0.8f);
        a.Tower(at, 44, 24, 0.15f, g, g + 12, g + 88, Style.Brick, new Color(196, 118, 92), 0.8f);
        a.Hip(kit.RoofShingle, at, 44, 24, 0.15f, g + 88.5f, 11, 0.45f, new Color(100, 150, 130));
        a.Lettering(kit.Neon, "OMNI", Maths.Flat(at + new Vector2(-1.8f, 12.5f), g + 84), Vector3.Normalize(new Vector3(-0.15f, 0, 1)), 3.4f, new Color(255, 236, 190));
        Beacon(c, g + 101, new Vector3(3f, 0.1f, 0.1f));
    }

    private static void Biltmore(Context c)
    {
        var (a, mesh, kit, level, at, g) = c;
        a.Tower(at, 44, 38, 0.15f, g, g, g + 11, Style.Limestone, Limestone, 0.63f);
        // Two brick wings joined at the back, the classic U-shaped hotel plan.
        a.Tower(at + new Vector2(-13, 0), 15, 34, 0.15f, g, g + 11, g + 66, Style.Brick, RedBrick, 0.63f);
        a.Tower(at + new Vector2(13, 4), 15, 34, 0.15f, g, g + 11, g + 66, Style.Brick, RedBrick, 0.63f);
        a.Tower(at + new Vector2(1, -9), 14, 14, 0.15f, g, g + 11, g + 70, Style.Brick, RedBrick, 0.63f);
        // The red rooftop sign.
        var facing = Vector3.Normalize(new Vector3(0.45f, 0, -0.89f));
        var sign = Maths.Flat(at + new Vector2(2, -12), g + 76);
        mesh.Box(kit.Metal, sign - facing * 0.4f - Vector3.Up * 3, new Vector3(0.3f, 6, 0.3f), 0, Color.Gray);
        a.Lettering(kit.Neon, "BILTMORE", sign, facing, 4.6f, new Color(255, 48, 32));
        var along = Vector3.Normalize(Vector3.Cross(Vector3.Up, facing)) * 17;
        var board = sign - facing * 0.15f;
        var rise = Vector3.Up * 3;
        mesh.Face(kit.Metal, board - along - rise, board + along - rise, board + along + rise, board - along + rise, new Color(34, 30, 30), facing);
        a.Lettering(kit.Neon, "BILTMORE", sign - facing * 0.3f, -facing, 4.6f, new Color(255, 48, 32));
        level.Lights.Add(new WorldLight(sign + facing * 3, 24, new Vector3(9, 0.7f, 0.4f) * 4, Vector3.Down, -1));
    }

    private static void CityHall(Context c)
    {
        var (a, mesh, kit, _, at, g) = c;
        const float yaw = 0.62f;
        var stone = new Color(204, 196, 178);
        a.Tower(at, 40, 36, yaw, g, g, g + 21, Style.Granite, stone, -0.91f);
        a.Hip(kit.RoofShingle, at, 41, 37, yaw, g + 21.5f, 6.5f, 0.82f, Slate);
        foreach (var p in Architecture.Rectangle(at, 34, 30, yaw))
        {
            a.Tower(p, 8, 8, yaw, g, g + 21, g + 26, Style.Granite, stone, -0.91f);
            a.Hip(kit.RoofShingle, p, 9, 9, yaw, g + 26.5f, 7, 0.5f, Slate);
        }
        a.Tower(at, 11, 11, yaw, g, g + 27, g + 37, Style.Granite, stone, -0.91f);
        a.Hip(kit.RoofShingle, at, 12, 12, yaw, g + 37.5f, 9, 0.35f, Slate);
        mesh.Cylinder(kit.Gold, Maths.Flat(at, g + 46), Maths.Flat(at, g + 51), 0.25f, 0.05f, 6, Color.White);
        Floodlight(c, new Vector2(16, -24), 3, 30, new Vector3(6, 5, 3.6f) * 5);
    }

    private static void TurksHead(Context c)
    {
        var (a, mesh, kit, _, at, g) = c;
        // A wedge that follows the fork of Westminster and Weybosset streets.
        var poly = Architecture.Oriented(
        [
            at + new Vector2(-22, -3), at + new Vector2(-16, -12), at + new Vector2(20, -14),
            at + new Vector2(22, 12), at + new Vector2(-14, 6),
        ]);
        a.Block(poly, g, g, g + 12, Style.Limestone, Limestone, 0.33f);
        a.Block(poly, g, g + 12, g + 54, Style.Brick, new Color(198, 152, 112), 0.33f);
        a.Block(poly, g, g + 54, g + 64, Style.Limestone, Limestone, 0.33f);
        mesh.Dome(kit.Marble, Maths.Flat(at + new Vector2(-20.4f, -4), g + 13), 1.4f, 1.8f, 10, Limestone);
    }

    private static void Arcade(Context c)
    {
        var (a, _, _, _, at, g) = c;
        var granite = new Color(212, 206, 192);
        const float yaw = 0.62f;
        a.Tower(at, 20, 56, yaw, g, g, g + 14, Style.Granite, granite, -0.5f);
        var z = new Vector2(-MathF.Sin(yaw), MathF.Cos(yaw));
        a.Portico(at + z * 29.5f, 20, 3.4f, yaw, g, 11, 6, granite);
        a.Portico(at - z * 29.5f, 20, 3.4f, yaw + MathF.PI, g, 11, 6, granite);
    }

    private static void FirstBaptist(Context c)
    {
        var (a, mesh, kit, _, at, g) = c;
        var white = new Color(242, 240, 234);
        a.Tower(at, 24, 27, 0.2f, g, g, g + 12, Style.Clapboard, white, -0.15f);
        a.Gable(at, 27, 24, 0.2f + MathHelper.PiOver2, g + 12.2f, 6.5f, Slate, Style.Clapboard, white);
        // The tiered steeple facing North Main Street.
        var s = at + new Vector2(-14, -3);
        a.Tower(s, 8.4f, 8.4f, 0.2f, g, g, g + 24, Style.Clapboard, white, -0.15f);
        float y = g + 24;
        foreach (var (size, height) in new[] { (6.4f, 8f), (4.8f, 6.5f), (3.4f, 5f) })
        {
            mesh.Cylinder(kit.Timber, Maths.Flat(s, y), Maths.Flat(s, y + height), size / 2, size / 2, 8, white);
            for (int i = 0; i < 4; i++)
                mesh.Box(kit.Glass, Maths.Flat(s, y + height * 0.5f), new Vector3(size * 1.01f, height * 0.55f, size * 0.24f), i * MathHelper.PiOver4, Color.White);
            mesh.Cylinder(kit.Timber, Maths.Flat(s, y + height), Maths.Flat(s, y + height + 0.7f), size / 2 + 0.5f, size / 2 + 0.5f, 8, white);
            y += height + 0.7f;
        }
        mesh.Cylinder(kit.Timber, Maths.Flat(s, y), Maths.Flat(s, g + 56), 1.5f, 0.1f, 8, white);
        mesh.Dome(kit.Gold, Maths.Flat(s, g + 56), 0.35f, 0.5f, 8, Color.White, 3);
        Floodlight(c, new Vector2(-24, -10), 2, 30, new Vector3(5, 4.8f, 4) * 6);
    }

    private static void Courthouse(Context c)
    {
        var (a, mesh, kit, _, at, g) = c;
        const float yaw = 0.2f;
        a.Tower(at, 66, 28, yaw, g, g, g + 27, Style.Brick, RedBrick, -0.27f);
        a.Hip(kit.RoofShingle, at, 67, 29, yaw, g + 27.5f, 7, 0.6f, Slate);
        a.Tower(at + new Vector2(-24, 8), 16, 38, yaw, g, g, g + 23, Style.Brick, RedBrick, -0.27f);
        a.Tower(at + new Vector2(24, 18), 16, 38, yaw, g, g, g + 23, Style.Brick, RedBrick, -0.27f);
        a.Tower(at, 13, 13, yaw, g, g + 27, g + 46, Style.Brick, RedBrick, -0.27f);
        a.Tower(at, 9, 9, yaw, g, g + 46, g + 54, Style.Limestone, MarbleWhite, -0.27f);
        mesh.Cylinder(kit.Marble, Maths.Flat(at, g + 54), Maths.Flat(at, g + 60), 3.4f, 3.4f, 8, MarbleWhite);
        mesh.Dome(kit.Copper, Maths.Flat(at, g + 60), 3.4f, 4.4f, 12, Color.White);
        mesh.Cylinder(kit.Gold, Maths.Flat(at, g + 64), Maths.Flat(at, g + 70), 0.25f, 0.05f, 6, Color.White);
    }

    private static void UniversityHall(Context c)
    {
        var (a, mesh, kit, _, at, g) = c;
        var brick = new Color(166, 92, 72);
        const float yaw = 0.2f + MathHelper.PiOver2;
        a.Tower(at, 46, 16, yaw, g, g, g + 14, Style.Brick, brick, -0.05f);
        a.Hip(kit.RoofShingle, at, 47, 17, yaw, g + 14.5f, 5, 0.55f, Slate);
        a.Tower(at, 15, 19, yaw, g, g, g + 15.5f, Style.Brick, brick, -0.05f);
        a.Gable(at, 19, 15, yaw + MathHelper.PiOver2, g + 16, 4, Slate, Style.Brick, brick);
        mesh.Cylinder(kit.Timber, Maths.Flat(at, g + 18), Maths.Flat(at, g + 25), 2.6f, 2.6f, 8, MarbleWhite);
        mesh.Dome(kit.Copper, Maths.Flat(at, g + 25), 2.8f, 2.6f, 12, Color.White);
    }

    private static void CarrieTower(Context c)
    {
        var (a, mesh, kit, _, at, g) = c;
        a.Tower(at, 6, 6, 0.2f, g, g, g + 22, Style.Brick, RedBrick, -0.44f);
        a.Tower(at, 7, 7, 0.2f, g, g + 22, g + 25, Style.Limestone, Limestone, -0.44f);
        mesh.Dome(kit.Copper, Maths.Flat(at, g + 25.5f), 3.4f, 3.6f, 12, Color.White);
        foreach (var facing in new[] { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitZ, -Vector3.UnitZ })
        {
            var face = Maths.Flat(at, g + 19) + facing * 3.35f;
            mesh.Cylinder(kit.Lamp, face, face + facing * 0.15f, 1.3f, 1.3f, 20, new Color(120, 110, 86));
            mesh.Cylinder(kit.Lamp, face + facing * 0.16f, face + facing * 0.17f, 1.25f, 0.01f, 20, new Color(150, 140, 110));
        }
    }

    private static void SciencesLibrary(Context c)
    {
        var (a, mesh, kit, _, at, g) = c;
        var concrete = new Color(186, 176, 160);
        const float yaw = 0.2f;
        a.Tower(at, 24, 24, yaw, g, g, g + 53, Style.Concrete, concrete, -0.66f);
        a.Tower(at, 16, 16, yaw, g, g + 53, g + 57, Style.Concrete, concrete, -0.66f);
        foreach (var p in Architecture.Rectangle(at, 24.6f, 24.6f, yaw))
            mesh.Box(kit.Kerb, Maths.Flat(p, g + 28), new Vector3(2.6f, 56, 2.6f), yaw, concrete);
    }

    private static void UnionStation(Context c)
    {
        var (a, mesh, kit, _, at, g) = c;
        var brick = new Color(214, 184, 140);
        a.Tower(at, 62, 24, 0.05f, g, g, g + 15, Style.Brick, brick, -0.37f);
        a.Hip(kit.RoofShingle, at, 63, 25, 0.05f, g + 15.5f, 6, 0.5f, new Color(130, 90, 74));
        a.Tower(at + new Vector2(-48, 4), 26, 18, 0.12f, g, g, g + 12, Style.Brick, brick, -0.37f);
        a.Tower(at + new Vector2(48, -2), 26, 18, -0.02f, g, g, g + 12, Style.Brick, brick, -0.37f);
        mesh.Cylinder(kit.Masonry, Maths.Flat(at, g + 18), Maths.Flat(at, g + 26), 6, 6, 12, brick);
        mesh.Dome(kit.Copper, Maths.Flat(at, g + 26), 6.4f, 5, 16, Color.White);
    }

    private static void Cathedral(Context c)
    {
        var (a, mesh, kit, _, at, g) = c;
        const float yaw = 0.95f;
        var x = new Vector2(MathF.Cos(yaw), MathF.Sin(yaw));
        var z = new Vector2(-x.Y, x.X);
        a.Tower(at, 30, 58, yaw, g, g, g + 21, Style.Granite, Brownstone, -0.77f);
        a.Gable(at, 58, 30, yaw + MathHelper.PiOver2, g + 21.5f, 10, Slate, Style.Limestone, Brownstone);
        foreach (float side in new[] { -1f, 1f })
        {
            var p = at + x * (side * 13) - z * 29;
            a.Tower(p, 11, 11, yaw, g, g, g + 46, Style.Granite, Brownstone, -0.77f);
            a.Hip(kit.RoofShingle, p, 12, 12, yaw, g + 46.5f, 12, 0f, Slate);
        }
        var rose = Maths.Flat(at - z * 29.3f, g + 19);
        var facing = -new Vector3(z.X, 0, z.Y);
        mesh.Cylinder(kit.Neon, rose, rose + facing * 0.2f, 4.2f, 4.2f, 24, new Color(60, 40, 110));
    }

    private static void PowerStation(Context c)
    {
        var (a, mesh, kit, level, at, g) = c;
        a.Tower(at + new Vector2(0, 14), 76, 36, 0.35f, g, g, g + 26, Style.Brick, new Color(158, 84, 64), 0.88f);
        // Three tall stacks, the waterfront's landmark from the interstate.
        for (int i = -1; i <= 1; i++)
        {
            var p = at + new Vector2(i * 22, -14 + i * 8);
            mesh.Cylinder(kit.Masonry, Maths.Flat(p, g), Maths.Flat(p, g + 100), 4.6f, 3.2f, 20, new Color(176, 108, 86));
            mesh.Cylinder(kit.Metal, Maths.Flat(p, g + 100), Maths.Flat(p, g + 104), 3.4f, 3.4f, 20, new Color(70, 70, 74));
            level.Glows.Add(new Glow(Maths.Flat(p, g + 105), 6, new Vector3(3, 0.1f, 0.1f), 0.8f));
            level.Steam.Add(Maths.Flat(p, g + 105));
        }
    }
}

using Microsoft.Xna.Framework;

namespace RacingStreet.World;

/// <summary>Colour scheme for a time of day.</summary>
public sealed class Palette
{
    public string Name = "";
    public Color SkyTop, SkyBottom, Sun, Skyline, SkylineNear;
    public Color GroundA, GroundB, RoadA, RoadB, RumbleA, RumbleB, Lane;
    public float WindowLit;
    public bool Stars;

    public static readonly Palette[] All =
    {
        new Palette
        {
            Name = "SUNSET", SkyTop = new Color(40, 28, 96), SkyBottom = new Color(250, 140, 84), Sun = new Color(255, 224, 150),
            Skyline = new Color(88, 52, 96), SkylineNear = new Color(58, 36, 78),
            GroundA = new Color(96, 98, 90), GroundB = new Color(88, 90, 84),
            RoadA = new Color(70, 68, 80), RoadB = new Color(63, 61, 74),
            RumbleA = new Color(236, 232, 226), RumbleB = new Color(196, 52, 52), Lane = new Color(240, 220, 150),
            WindowLit = 0.45f,
        },
        new Palette
        {
            Name = "DAWN", SkyTop = new Color(70, 110, 176), SkyBottom = new Color(255, 196, 176), Sun = new Color(255, 244, 210),
            Skyline = new Color(120, 126, 160), SkylineNear = new Color(92, 98, 132),
            GroundA = new Color(112, 120, 112), GroundB = new Color(104, 112, 106),
            RoadA = new Color(86, 88, 98), RoadB = new Color(80, 82, 92),
            RumbleA = new Color(238, 238, 238), RumbleB = new Color(200, 60, 56), Lane = new Color(245, 235, 190),
            WindowLit = 0.18f,
        },
        new Palette
        {
            Name = "NIGHT", SkyTop = new Color(6, 8, 28), SkyBottom = new Color(44, 40, 96), Sun = new Color(214, 226, 255),
            Skyline = new Color(16, 18, 42), SkylineNear = new Color(10, 12, 32),
            GroundA = new Color(40, 44, 50), GroundB = new Color(35, 39, 45),
            RoadA = new Color(42, 44, 54), RoadB = new Color(37, 39, 49),
            RumbleA = new Color(184, 184, 196), RumbleB = new Color(150, 42, 46), Lane = new Color(200, 190, 130),
            WindowLit = 0.75f, Stars = true,
        },
        new Palette
        {
            Name = "DAY", SkyTop = new Color(58, 138, 230), SkyBottom = new Color(192, 226, 250), Sun = new Color(255, 255, 232),
            Skyline = new Color(128, 148, 176), SkylineNear = new Color(100, 120, 150),
            GroundA = new Color(122, 132, 114), GroundB = new Color(114, 124, 106),
            RoadA = new Color(98, 100, 108), RoadB = new Color(92, 94, 102),
            RumbleA = new Color(240, 240, 240), RumbleB = new Color(204, 56, 52), Lane = new Color(250, 244, 210),
            WindowLit = 0.08f,
        },
    };

    public static Palette Get(int theme) => All[((theme % All.Length) + All.Length) % All.Length];
}

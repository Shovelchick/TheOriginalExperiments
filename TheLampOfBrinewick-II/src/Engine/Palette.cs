using Microsoft.Xna.Framework;

namespace BrinewickLamp2.Engine;

/// <summary>The game's shared colour palette (dusky, salty, with warm lamplight).</summary>
public static class P
{
    private static Color H(int rgb) => new((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);

    /// <summary>Scales a colour's brightness.</summary>
    public static Color Shade(Color c, float k) => new((byte)Math.Clamp(c.R * k, 0, 255), (byte)Math.Clamp(c.G * k, 0, 255), (byte)Math.Clamp(c.B * k, 0, 255), c.A);

    public static readonly Color Ink = H(0x0b0d1a), Navy = H(0x1a2142), Indigo = H(0x2b3a67), Slate = H(0x3f5b8c);
    public static readonly Color Dusk = H(0x5a6f9a), Haze = H(0x9aa6c0), Pink = H(0xc99aa6), Peach = H(0xe8b79a);
    public static readonly Color Sea = H(0x2f6f8f), SeaDeep = H(0x1d4560), Teal = H(0x3d9aa1), Foam = H(0xcfe9e4);
    public static readonly Color Sand = H(0xd8b27a), SandDark = H(0xa87f4f), SandLight = H(0xeccf9c);
    public static readonly Color Wood = H(0x7a4b2a), WoodDark = H(0x4a2c18), WoodLight = H(0xa8703c);
    public static readonly Color Roof = H(0x8c3b3b), RoofDark = H(0x5e2630);
    public static readonly Color Lamp = H(0xffd45e), Amber = H(0xffa63d), Ember = H(0xe0662a);
    public static readonly Color Stone = H(0x7d8794), StoneDark = H(0x4e5663), StoneLight = H(0xa5afbb), Cobble = H(0x66707e);
    public static readonly Color Grass = H(0x4f7a3a), GrassDark = H(0x2f5230), GrassLight = H(0x7da34f);
    public static readonly Color White = H(0xf4f1e8), Red = H(0xc2453a), Yellow = H(0xf2c230), Skin = H(0xe8b48a);
    public static readonly Color Brass = H(0xc79a3a), BrassDark = H(0x7d5c1d), Glass = H(0x9fd8e0), Fog = H(0xa9bac8);
    public static readonly Color Day = H(0x8cc0dc), DayLight = H(0xd4e8ee), Gold = H(0xf0c070), Storm = H(0x2a2f45), StormLight = H(0x4a5270), Rain = H(0x9fb4d0);
    public static readonly Color Chart = H(0xe6d3a3), ChartInk = H(0x5a4630), Rust = H(0x9a5a35), Moss = H(0x4a6a42), Bell = H(0xd6a845);
    public static readonly Color UiBg = H(0x141a33), UiEdge = H(0x3f5b8c), UiText = H(0xdfe6f2);
}


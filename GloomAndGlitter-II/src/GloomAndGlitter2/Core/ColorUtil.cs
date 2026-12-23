using Microsoft.Xna.Framework;

namespace GloomAndGlitter2.Core;

/// <summary>Colour helpers, including the all-important rainbow.</summary>
public static class ColorUtil
{
    public static Color Hex(uint rgb, byte a = 255) =>
        new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, a);

    /// <summary>HSV to RGB. Hue in [0,1).</summary>
    public static Color Hsv(float h, float s, float v, float a = 1f)
    {
        h = (h % 1f + 1f) % 1f;
        float r, g, b;
        int i = (int)(h * 6);
        float f = h * 6 - i, p = v * (1 - s), q = v * (1 - f * s), t = v * (1 - (1 - f) * s);
        switch (i % 6)
        {
            case 0: r = v; g = t; b = p; break;
            case 1: r = q; g = v; b = p; break;
            case 2: r = p; g = v; b = t; break;
            case 3: r = p; g = q; b = v; break;
            case 4: r = t; g = p; b = v; break;
            default: r = v; g = p; b = q; break;
        }
        return new Color(r, g, b, a);
    }

    /// <summary>The six-stripe pride rainbow.</summary>
    public static readonly Color[] Pride =
    [
        Hex(0xE40303), Hex(0xFF8C00), Hex(0xFFED00), Hex(0x008026), Hex(0x24408E), Hex(0x732982),
    ];

    public static Color Rainbow(float t) => Hsv(t, 0.85f, 1f);

    public static Color Mul(Color c, float k) =>
        new((byte)Math.Clamp(c.R * k, 0, 255), (byte)Math.Clamp(c.G * k, 0, 255), (byte)Math.Clamp(c.B * k, 0, 255), c.A);

    public static Color Lerp(Color a, Color b, float t) => Color.Lerp(a, b, Math.Clamp(t, 0f, 1f));

    public static Color WithAlpha(Color c, float a) => new(c.R, c.G, c.B, (byte)Math.Clamp(a * 255, 0, 255));
}

using Microsoft.Xna.Framework;
using BrinewickLamp2.Engine;

namespace BrinewickLamp2.Story;

/// <summary>Shared painting helpers: skies, seas, rock and a few repeated props, all aware of the time of day.</summary>
public static class Art
{
    /// <summary>Paints a sky for the given phase (0 morning, 1 afternoon, 2 stormy night).</summary>
    public static void Sky(Canvas c, int y, int h, int phase, int seed = 3)
    {
        if (c.Materials is { } fancy)
        {
            fancy.Sky(c, y, h, phase);
            return;
        }
        switch (phase)
        {
            case 0:
                c.VGrad(0, y, 320, h, P.Slate, P.Dusk, P.Haze, P.Fog, P.Peach);
                break;
            case 1:
                c.VGrad(0, y, 320, h, P.Day, P.DayLight, P.Fog);
                break;
            default:
                c.VGrad(0, y, 320, h, P.Ink, P.Storm, P.StormLight, P.Slate);
                break;
        }
        for (int i = 0; i < 5; i++)
        {
            int cx = 10 + i * 66 + (seed * 13 + i * 29) % 30, cy = y + 6 + (i * 11 + seed) % Math.Max(8, h / 2);
            var col = phase == 2 ? P.Storm : (phase == 1 ? P.White : P.Haze);
            c.Dither(cx, cy, 60, 6, default, col, phase == 2 ? 11 : 6);
            c.Dither(cx + 10, cy + 5, 44, 4, default, col, phase == 2 ? 13 : 7);
        }
    }

    /// <summary>Paints sea water with sparkle lines for the given phase.</summary>
    public static void Sea(Canvas c, int y, int h, int phase)
    {
        if (c.Materials is { } fancy)
        {
            fancy.Sea(c, y, h, phase);
            return;
        }
        switch (phase)
        {
            case 0: c.VGrad(0, y, 320, h, P.Teal, P.Sea, P.SeaDeep); break;
            case 1: c.VGrad(0, y, 320, h, P.Glass, P.Teal, P.Sea); break;
            default: c.VGrad(0, y, 320, h, P.Slate, P.SeaDeep, P.Navy); break;
        }
        c.Rect(0, y, 320, 1, phase == 2 ? P.Slate : P.Peach);
        for (int i = 0; i < 36; i++) c.Rect((i * 37) % 320, y + 3 + (i * 11) % Math.Max(4, h - 4), 5 + i % 9, 1, phase == 2 ? P.Dusk : P.Foam);
    }

    /// <summary>Cliffs and stones: a jagged rock mass.</summary>
    public static void Rock(Canvas c, int x, int y, int w, int h, int seed = 1)
    {
        c.Poly(P.StoneDark, (x, y + h), (x + w / 8, y + h / 3), (x + w / 3, y), (x + w * 2 / 3, y + h / 6), (x + w - w / 8, y + h / 3), (x + w, y + h));
        c.Poly(P.Stone, (x + w / 8, y + h), (x + w / 5, y + h / 2), (x + w / 3, y + h / 6), (x + w / 2, y + h / 4), (x + w / 2, y + h));
        if (c.Materials is not null) return;
        c.Speckle(x, y, w, h, P.StoneLight, w * h / 60, seed);
        c.Speckle(x, y, w, h, P.Ink, w * h / 90, seed + 5);
    }

    /// <summary>Plank floor in perspective-less rows.</summary>
    public static void Planks(Canvas c, int y, int h, float shade = 0.7f)
    {
        if (c.Materials is { } fancy)
        {
            fancy.Planks(c, y, h, shade);
            c.Rect(0, y - 2, 320, 2, P.WoodDark);
            return;
        }
        c.Rect(0, y, 320, h, P.Shade(P.WoodLight, shade));
        for (int yy = y; yy < y + h; yy += 5)
        {
            c.Rect(0, yy, 320, 1, P.WoodDark);
            for (int x = ((yy / 5) % 2) * 30; x < 320; x += 60) c.Rect(x, yy, 1, 5, P.WoodDark);
        }
        c.Rect(0, y - 2, 320, 3, P.WoodDark);
    }

    /// <summary>Stone block wall.</summary>
    public static void Wall(Canvas c, int y, int h, Color baseCol, Color joint)
    {
        if (c.Materials is { } fancy)
        {
            fancy.Wall(c, y, h, baseCol);
            return;
        }
        c.Rect(0, y, 320, h, baseCol);
        for (int yy = y; yy < y + h; yy += 9)
            for (int x = ((yy - y) / 9 % 2) * 10; x < 320; x += 20) { c.Frame(x, yy, 20, 9, joint); c.Rect(x + 1, yy + 1, 18, 2, P.Shade(baseCol, 1.12f)); }
        c.Dither(0, y, 320, h, default, P.Ink, 4);
    }

    /// <summary>A small window with a sky-coloured pane.</summary>
    public static void Window(Canvas c, int x, int y, int w, int h, int phase, bool lit = false)
    {
        c.Rect(x, y, w, h, P.WoodDark);
        c.Rect(x + 2, y + 2, w - 4, h - 4, lit ? P.Lamp : (phase == 2 ? P.Navy : (phase == 1 ? P.Day : P.Haze)));
        c.Rect(x + w / 2 - 1, y + 2, 2, h - 4, P.WoodDark); c.Rect(x + 2, y + h / 2 - 1, w - 4, 2, P.WoodDark);
        c.Rect(x - 2, y + h, w + 4, 2, P.WoodLight);
    }

    /// <summary>A barrel.</summary>
    public static void Barrel(Canvas c, int x, int y, int w, int h)
    {
        c.Rect(x, y, w, h, P.Wood); c.Ellipse(x + w / 2, y, w / 2, 3, P.WoodLight);
        c.Rect(x, y + h / 4, w, 2, P.Stone); c.Rect(x, y + h * 3 / 4, w, 2, P.Stone);
        c.Rect(x, y, 1, h, P.WoodDark); c.Rect(x + w - 1, y, 1, h, P.WoodDark);
    }

    /// <summary>A crate.</summary>
    public static void Crate(Canvas c, int x, int y, int w, int h)
    {
        c.Rect(x, y, w, h, P.Wood); c.Frame(x, y, w, h, P.WoodDark);
        c.Rect(x, y, w, 2, P.WoodLight); c.Line(x, y + 2, x + w - 1, y + h - 1, P.WoodDark); c.Line(x + w - 1, y + 2, x, y + h - 1, P.WoodDark);
    }

    /// <summary>Soft lamplight glow centred on a point.</summary>
    public static void Glow(Canvas c, int cx, int cy, int r, Color col, int level)
    {
        if (c.Materials is null) c.Dither(cx - r, cy - r, r * 2, r * 2, default, col, level);
        else FancyArt.Glow(c, cx, cy, r, r, col, level / 16f);
    }

    /// <summary>The scale of rain/waves: a deterministic wobble (0..1) from time.</summary>
    public static float Wave(float t, float speed, float phase = 0) => 0.5f + 0.5f * MathF.Sin(t * speed + phase);
}

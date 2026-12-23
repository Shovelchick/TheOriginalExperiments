using GloomAndGlitter2.Core;
using Microsoft.Xna.Framework;

namespace GloomAndGlitter2.Art;

/// <summary>Props, pickups, projectiles and the friendly shopkeeper.</summary>
public static class MiscArt
{
    private static readonly Color Ink = ColorUtil.Hex(0x07040A);

    public static Canvas Hemlock(int frame)
    {
        var c = new Canvas(32, 32);
        var cloak = ColorUtil.Hex(0x2E3A2A);
        c.FillTriangle(new Vector2(16, 6), new Vector2(5, 31), new Vector2(27, 31), cloak);
        c.FillEllipse(16, 10, 6, 6, cloak);
        c.FillEllipse(17, 12, 3.5f, 4, ColorUtil.Hex(0xB8A890));
        c.Set(16, 11, Ink); c.Set(19, 11, Ink);
        c.Line(16, 14, 19, 14, ColorUtil.Hex(0x6A3030));
        c.FillTriangle(new Vector2(19, 12), new Vector2(23, 15), new Vector2(19, 15), ColorUtil.Hex(0xB8A890)); // nose of great character
        // lantern
        c.Line(22, 18, 26, 20, cloak, 2);
        c.FillRect(24, 20 + frame % 2, 5, 6, ColorUtil.Hex(0x302820));
        c.FillRect(25, 21 + frame % 2, 3, 4, new Color(180, 255, 140));
        // a tiny pride pin she will deny wearing
        for (int i = 0; i < 3; i++) c.Set(12 + i, 20, ColorUtil.Pride[i * 2]);
        c.Outline(Ink);
        return c;
    }

    /// <summary>Gothic vanity mirror save point, framed with candles.</summary>
    public static Canvas Mirror(int frame)
    {
        var c = new Canvas(32, 40);
        var gold = ColorUtil.Hex(0xB8962E);
        c.FillEllipse(16, 16, 10, 14, gold);
        c.FillEllipse(16, 16, 8, 12, ColorUtil.Lerp(ColorUtil.Hex(0x3A2A5A), ColorUtil.Hex(0x7A5AA0), frame / 4f));
        c.Line(12, 8, 10, 16, new Color(255, 255, 255, 120));
        c.FillTriangle(new Vector2(16, 0), new Vector2(12, 4), new Vector2(20, 4), gold);
        c.FillRect(10, 30, 12, 10, ColorUtil.Hex(0x2A1A20));
        c.FillRect(8, 30, 16, 2, gold);
        for (int i = 0; i < 2; i++)
        {
            int x = i == 0 ? 3 : 27;
            c.FillRect(x, 26, 3, 14, ColorUtil.Hex(0xE8E0C8));
            c.FillEllipse(x + 1.5f, 24 - (frame % 2), 1.5f, 2.5f, ColorUtil.Hex(0xFFB040));
        }
        c.Outline(Ink);
        return c;
    }

    /// <summary>A coffin-shaped treasure chest, closed or open.</summary>
    public static Canvas Chest(bool open)
    {
        var c = new Canvas(20, 16);
        var wood = ColorUtil.Hex(0x4A2A2A);
        var trim = ColorUtil.Hex(0xB8962E);
        c.FillTriangle(new Vector2(2, 8), new Vector2(18, 8), new Vector2(15, 15), wood);
        c.FillTriangle(new Vector2(2, 8), new Vector2(5, 15), new Vector2(15, 15), wood);
        if (open)
        {
            c.FillTriangle(new Vector2(3, 8), new Vector2(17, 8), new Vector2(15, 1), ColorUtil.Mul(wood, 0.7f));
            c.FillRect(5, 7, 10, 2, ColorUtil.Hex(0xFF77E1));
        }
        else
        {
            c.FillTriangle(new Vector2(2, 8), new Vector2(18, 8), new Vector2(15, 3), ColorUtil.Mul(wood, 1.2f));
            c.FillTriangle(new Vector2(2, 8), new Vector2(5, 3), new Vector2(15, 3), ColorUtil.Mul(wood, 1.2f));
            c.Line(9, 4, 9, 13, trim);
            c.Line(6, 7, 12, 7, trim);
        }
        c.Outline(Ink);
        return c;
    }

    public static Canvas Torch(int frame)
    {
        var c = new Canvas(12, 20);
        c.FillRect(5, 9, 2, 10, ColorUtil.Hex(0x3A3040));
        c.FillRect(3, 9, 6, 2, ColorUtil.Hex(0x5A5060));
        float h = 4 + (frame % 3);
        c.FillEllipse(6, 8 - h / 2, 2.5f, h, ColorUtil.Hex(0xFF7A20));
        c.FillEllipse(6, 8 - h / 3, 1.3f, h * 0.6f, ColorUtil.Hex(0xFFE080));
        return c;
    }

    public static Canvas Coin(int frame)
    {
        var c = new Canvas(8, 8);
        float w = MathF.Abs(MathF.Cos(frame / 4f * MathHelper.Pi)) * 3 + 0.6f;
        c.FillEllipse(4, 4, w, 3.5f, ColorUtil.Rainbow(frame / 4f));
        c.Set(4, 2, Color.White);
        return c;
    }

    public static Canvas HeartPickup()
    {
        var c = new Canvas(9, 8);
        c.FillCircle(2.5f, 2.5f, 2.3f, ColorUtil.Hex(0xFF2E6A));
        c.FillCircle(6.5f, 2.5f, 2.3f, ColorUtil.Hex(0xFF2E6A));
        c.FillTriangle(new Vector2(0.3f, 3), new Vector2(8.7f, 3), new Vector2(4.5f, 8), ColorUtil.Hex(0xFF2E6A));
        c.Set(2, 2, Color.White);
        return c;
    }

    /// <summary>Soft radial gradient used for lights and glows.</summary>
    public static Canvas RadialLight(int size)
    {
        var c = new Canvas(size, size);
        float r = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                float a = MathF.Max(0, 1 - d);
                a = a * a * (3 - 2 * a);
                byte v = (byte)(a * 255);
                c.Set(x, y, new Color(v, v, v, v));
            }
        return c;
    }

    public static Canvas Vignette(int w, int h)
    {
        var c = new Canvas(w, h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x - w / 2f) / (w / 2f), dy = (y - h / 2f) / (h / 2f);
                float d = MathF.Sqrt(dx * dx * 0.8f + dy * dy);
                float a = Math.Clamp((d - 0.55f) * 1.4f, 0, 0.85f);
                c.Set(x, y, new Color(0, 0, 0, (int)(a * 255)));
            }
        return c;
    }

    public static Canvas Sparkle()
    {
        var c = new Canvas(7, 7);
        c.Line(3, 0, 3, 6, new Color(255, 255, 255, 200));
        c.Line(0, 3, 6, 3, new Color(255, 255, 255, 200));
        c.Set(3, 3, Color.White);
        c.Set(2, 2, new Color(255, 255, 255, 120));
        c.Set(4, 4, new Color(255, 255, 255, 120));
        c.Set(2, 4, new Color(255, 255, 255, 120));
        c.Set(4, 2, new Color(255, 255, 255, 120));
        return c;
    }

    public static Canvas Heart()
    {
        var c = new Canvas(7, 6);
        c.FillCircle(1.8f, 1.8f, 1.8f, Color.White);
        c.FillCircle(5.2f, 1.8f, 1.8f, Color.White);
        c.FillTriangle(new Vector2(0, 2.2f), new Vector2(7, 2.2f), new Vector2(3.5f, 6), Color.White);
        return c;
    }

    /// <summary>Projectile sprites indexed by <see cref="Entities.ProjectileLook"/>.</summary>
    public static Canvas Projectile(int look)
    {
        var c = new Canvas(16, 16);
        switch (look)
        {
            case 0: // glitter bolt
                c.FillCircle(8, 8, 4, Color.White);
                for (int i = 0; i < 6; i++) c.Set(8 + (int)(MathF.Cos(i) * 6), 8 + (int)(MathF.Sin(i) * 6), Color.White);
                break;
            case 1: // bone
                c.Line(3, 8, 12, 8, ColorUtil.Hex(0xE6DCC0), 2);
                c.FillCircle(3, 7, 1.5f, ColorUtil.Hex(0xE6DCC0));
                c.FillCircle(12, 9, 1.5f, ColorUtil.Hex(0xE6DCC0));
                c.Outline(Ink);
                break;
            case 2: // hellfire orb
                c.FillCircle(8, 8, 5, ColorUtil.Hex(0xFF5A10));
                c.FillCircle(8, 8, 3, ColorUtil.Hex(0xFFD040));
                break;
            case 3: // blood orb
                c.FillCircle(8, 8, 5, ColorUtil.Hex(0x9A0010));
                c.FillCircle(7, 7, 2, ColorUtil.Hex(0xFF3040));
                break;
            case 4: // moonlight shard
                c.FillTriangle(new Vector2(2, 8), new Vector2(14, 6), new Vector2(14, 10), ColorUtil.Hex(0xC8D8FF));
                c.Line(4, 8, 13, 8, Color.White);
                break;
            case 5: // arrow of light
                c.Line(1, 8, 14, 8, Color.White, 2);
                c.FillTriangle(new Vector2(11, 5), new Vector2(11, 11), new Vector2(15, 8), Color.White);
                break;
            case 6: // musical note
                c.FillEllipse(5, 11, 3, 2.5f, Color.White);
                c.Line(8, 11, 8, 2, Color.White, 2);
                c.Line(8, 2, 12, 5, Color.White, 2);
                break;
            case 7: // shockwave
                c.FillEllipse(8, 11, 7, 4, new Color(200, 180, 255, 200));
                c.FillEllipse(8, 12, 5, 2, Color.White);
                break;
            case 8: // glitter bomb
                c.FillCircle(8, 9, 5, ColorUtil.Hex(0xFF2E88));
                c.FillCircle(7, 8, 2, ColorUtil.Hex(0xFFD1F7));
                c.Line(8, 4, 10, 1, ColorUtil.Hex(0xFFD700));
                c.Outline(Ink);
                break;
            default: // thorn
                c.FillTriangle(new Vector2(2, 8), new Vector2(14, 6), new Vector2(14, 10), ColorUtil.Hex(0x3A6A3A));
                c.Outline(Ink);
                break;
        }
        return c;
    }
}

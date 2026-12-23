using GloomAndGlitter.Core;
using Microsoft.Xna.Framework;

namespace GloomAndGlitter.Art;

/// <summary>Dialogue portraits. Lux gets a full glamour shot; the villains get grim close-ups.</summary>
public static class PortraitArt
{
    public const int Size = 64;

    public enum LuxFace { Smile, Talk, Wink, Shock }

    private static readonly Color Skin = ColorUtil.Hex(0xC68642);
    private static readonly Color SkinShade = ColorUtil.Hex(0x9A6232);
    private static readonly Color Ink = ColorUtil.Hex(0x1A0A1E);

    public static Canvas Lux(LuxFace face, Color jacket)
    {
        var c = new Canvas(Size, Size);
        // diagonal pride stripes
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                int band = ((x + y) / 11) % 6;
                c.Set(x, y, ColorUtil.Mul(ColorUtil.Pride[band], 0.85f));
            }
        var rng = new Random(7);
        for (int i = 0; i < 24; i++)
        {
            int sx = rng.Next(Size), sy = rng.Next(Size);
            c.Set(sx, sy, Color.White);
            if (i % 3 == 0) { c.Set(sx - 1, sy, new Color(255, 255, 255, 140)); c.Set(sx + 1, sy, new Color(255, 255, 255, 140)); c.Set(sx, sy - 1, new Color(255, 255, 255, 140)); c.Set(sx, sy + 1, new Color(255, 255, 255, 140)); }
        }
        // shoulders: sequin jacket with popped collar
        c.FillEllipse(32, 66, 28, 16, jacket);
        for (int i = 0; i < 40; i++) c.Set(8 + rng.Next(48), 54 + rng.Next(10), ColorUtil.Hex(0xFFE14D));
        c.FillTriangle(new Vector2(16, 52), new Vector2(26, 50), new Vector2(22, 64), ColorUtil.Mul(jacket, 1.3f));
        c.FillTriangle(new Vector2(48, 52), new Vector2(38, 50), new Vector2(42, 64), ColorUtil.Mul(jacket, 1.3f));
        c.FillRect(28, 44, 9, 10, SkinShade); // neck
        // big hair behind
        c.FillEllipse(32, 22, 19, 14, ColorUtil.Hex(0x9B30FF));
        // face
        c.FillEllipse(32, 32, 13, 15, Skin);
        c.FillEllipse(20, 34, 3, 4, Skin);
        c.FillEllipse(44, 34, 3, 4, Skin);
        // pompadour: towering magenta wave with cyan tips
        for (int i = 0; i < 8; i++)
        {
            float t = i / 7f;
            c.FillEllipse(36 - t * 10, 12 + t * 6, 17 - t * 6, 6, ColorUtil.Lerp(ColorUtil.Hex(0xFF3FD0), ColorUtil.Hex(0x9B30FF), t));
        }
        c.Line(26, 6, 44, 4, ColorUtil.Hex(0xFF9BEA), 2);
        c.FillCircle(50, 9, 2, ColorUtil.Hex(0x6FFFE9));
        c.FillCircle(47, 5, 2, ColorUtil.Hex(0x6FFFE9));
        // eyes with dramatic shadow and lashes
        DrawEye(c, 26, 31, face == LuxFace.Wink, face == LuxFace.Shock);
        DrawEye(c, 38, 31, false, face == LuxFace.Shock);
        // brows (arched, of course)
        c.Line(22, 25, 28, 23, Ink, 2);
        c.Line(36, 23, 42, 25, Ink, 2);
        // nose and blush
        c.Line(32, 33, 31, 37, SkinShade);
        c.FillEllipse(23, 38, 3, 1.5f, new Color(255, 100, 150, 120));
        c.FillEllipse(41, 38, 3, 1.5f, new Color(255, 100, 150, 120));
        // mouth
        var lip = ColorUtil.Hex(0xFF1F6B);
        switch (face)
        {
            case LuxFace.Talk:
                c.FillEllipse(32, 42, 4.5f, 2.5f, ColorUtil.Hex(0x5A0020));
                c.Line(28, 40, 36, 40, lip, 2);
                c.Line(29, 44, 35, 44, lip, 2);
                break;
            case LuxFace.Shock:
                c.FillEllipse(32, 42, 3, 3.5f, ColorUtil.Hex(0x5A0020));
                c.Circle(32, 42, 3.5f, lip);
                break;
            default:
                c.Line(27, 41, 32, 43, lip, 2);
                c.Line(32, 43, 38, 40, lip, 2);
                c.Set(38, 39, lip);
                break;
        }
        // earrings: big gold hoops and a tiny rainbow
        c.Circle(19, 42, 3, ColorUtil.Hex(0xFFD700));
        c.Circle(45, 42, 3, ColorUtil.Hex(0xFFD700));
        c.Rect(0, 0, Size, Size, Color.White);
        return c;
    }

    private static void DrawEye(Canvas c, int x, int y, bool closed, bool wide)
    {
        c.FillEllipse(x, y - 3, 5, 3, ColorUtil.Hex(0x00E5FF)); // eyeshadow
        c.FillEllipse(x, y - 4, 4, 1.5f, ColorUtil.Hex(0xFF3FD0));
        if (closed)
        {
            c.Line(x - 4, y, x + 4, y, Ink, 2);
            c.Line(x + 4, y, x + 6, y - 2, Ink);
            return;
        }
        c.FillEllipse(x, y, 4, wide ? 3.5f : 2.6f, Color.White);
        c.FillCircle(x + 1, y, 2, ColorUtil.Hex(0x5A2A10));
        c.Set(x + 1, y, Ink);
        c.Set(x + 2, y - 1, Color.White);
        c.Line(x - 4, y - 2, x + 4, y - 3, Ink);
        c.Line(x + 4, y - 3, x + 6, y - 5, Ink); // flicked lash
        c.Line(x + 2, y - 3, x + 3, y - 5, Ink);
    }

    /// <summary>A close-up crop of a boss sprite on a dark, candle-lit backdrop.</summary>
    public static Canvas Villain(string bossId, bool enraged = false)
    {
        var sprite = BossArt.Build(bossId, enraged)[0];
        var (cx, cy) = bossId switch
        {
            "vesper" => (32, 22),
            "blackfang" => (50, 30),
            "warden" => (32, 16),
            "hollowmere" => (32, 12),
            _ => (32, 13),
        };
        var c = new Canvas(Size, Size);
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(32, 36)) / 46f;
                c.Set(x, y, ColorUtil.Lerp(new Color(52, 22, 40), new Color(6, 3, 8), d));
            }
        // gothic arch window behind
        c.FillRect(22, 10, 20, 54, new Color(14, 8, 16));
        c.FillEllipse(32, 12, 10, 8, new Color(14, 8, 16));
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                var p = sprite.Get(cx - 16 + x / 2, cy - 16 + y / 2);
                if (p.A > 0) c.Blend(x, y, p);
            }
        c.Rect(0, 0, Size, Size, new Color(120, 90, 40));
        c.Rect(1, 1, Size - 2, Size - 2, new Color(40, 24, 16));
        return c;
    }

    /// <summary>Madame Hemlock, purveyor of potions and questionable footwear.</summary>
    public static Canvas Hemlock()
    {
        var sprite = MiscArt.Hemlock(0);
        var c = new Canvas(Size, Size);
        c.Clear(new Color(26, 20, 30));
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                var p = sprite.Get(x / 2, 2 + y / 2);
                if (p.A > 0) c.Blend(x, y, p);
            }
        c.Rect(0, 0, Size, Size, new Color(90, 120, 80));
        return c;
    }
}

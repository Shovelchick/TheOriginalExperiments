using GloomAndGlitter.Core;
using Microsoft.Xna.Framework;

namespace GloomAndGlitter.Art;

public enum EnemyKind { Bat, Ghoul, Skeleton, Gargoyle, Wraith, Spider, Hound, Imp, Knight, Crow }

/// <summary>Paints the gothic rank and file: four animation frames each, 32x32, facing right.</summary>
public static class EnemyArt
{
    public const int Size = 32, Frames = 4;

    private static readonly Color Ink = ColorUtil.Hex(0x07040A);
    private static readonly Color RedEye = ColorUtil.Hex(0xFF2030);

    public static Canvas[] Build(EnemyKind kind) =>
        Enumerable.Range(0, Frames).Select(f =>
        {
            var c = new Canvas(Size, Size);
            float t = f / (float)Frames * MathHelper.TwoPi;
            switch (kind)
            {
                case EnemyKind.Bat: Bat(c, t, ColorUtil.Hex(0x3A2048), 1f); break;
                case EnemyKind.Ghoul: Ghoul(c, t); break;
                case EnemyKind.Skeleton: Skeleton(c, t, f); break;
                case EnemyKind.Gargoyle: Gargoyle(c, t); break;
                case EnemyKind.Wraith: Wraith(c, t); break;
                case EnemyKind.Spider: Spider(c, t); break;
                case EnemyKind.Hound: Hound(c, t); break;
                case EnemyKind.Imp: Imp(c, t, f); break;
                case EnemyKind.Knight: Knight(c, t); break;
                case EnemyKind.Crow: Crow(c, t); break;
            }
            c.Outline(Ink);
            return c;
        }).ToArray();

    internal static void Bat(Canvas c, float t, Color body, float scale)
    {
        float cx = 16, cy = 15;
        float flap = MathF.Sin(t) * 6 * scale;
        var wing = ColorUtil.Mul(body, 0.8f);
        c.FillTriangle(new Vector2(cx, cy), new Vector2(cx - 13 * scale, cy - flap), new Vector2(cx - 6 * scale, cy + 4), wing);
        c.FillTriangle(new Vector2(cx, cy), new Vector2(cx + 13 * scale, cy - flap), new Vector2(cx + 6 * scale, cy + 4), wing);
        c.FillTriangle(new Vector2(cx - 13 * scale, cy - flap), new Vector2(cx - 8 * scale, cy + 2), new Vector2(cx - 10 * scale, cy - flap + 5), wing);
        c.FillTriangle(new Vector2(cx + 13 * scale, cy - flap), new Vector2(cx + 8 * scale, cy + 2), new Vector2(cx + 10 * scale, cy - flap + 5), wing);
        c.FillEllipse(cx, cy, 4 * scale, 4 * scale, body);
        c.FillTriangle(new Vector2(cx - 3, cy - 3), new Vector2(cx - 1, cy - 3), new Vector2(cx - 3, cy - 7), body);
        c.FillTriangle(new Vector2(cx + 3, cy - 3), new Vector2(cx + 1, cy - 3), new Vector2(cx + 3, cy - 7), body);
        c.Set((int)cx - 2, (int)cy - 1, RedEye);
        c.Set((int)cx + 1, (int)cy - 1, RedEye);
        c.Set((int)cx - 1, (int)cy + 2, Color.White);
        c.Set((int)cx + 1, (int)cy + 2, Color.White);
    }

    private static void Ghoul(Canvas c, float t)
    {
        var skin = ColorUtil.Hex(0x6E7A5E);
        var rag = ColorUtil.Hex(0x3A3028);
        float s = MathF.Sin(t);
        // legs
        c.Line(14, 22, 14 + (int)(s * 3), 31, ColorUtil.Mul(skin, 0.7f), 2);
        c.Line(17, 22, 17 - (int)(s * 3), 31, skin, 2);
        // hunched torso
        c.FillEllipse(16, 17, 5, 6, rag);
        c.FillTriangle(new Vector2(11, 20), new Vector2(21, 20), new Vector2(16, 26), rag);
        // head jutting forward
        c.FillEllipse(21, 11 + s * 0.5f, 3.5f, 3.5f, skin);
        c.Set(22, 10, ColorUtil.Hex(0xFFE04A));
        c.Set(24, 10, ColorUtil.Hex(0xFFE04A));
        c.Line(21, 13, 24, 13, Ink);
        // long reaching arms
        c.Line(19, 15, 27, 18 + (int)(s * 2), skin, 2);
        c.Line(26, 18 + (int)(s * 2), 29, 21 + (int)(s * 2), ColorUtil.Mul(skin, 0.8f));
    }

    private static void Skeleton(Canvas c, float t, int f)
    {
        var bone = ColorUtil.Hex(0xE6DCC0);
        var dim = ColorUtil.Mul(bone, 0.7f);
        float s = MathF.Sin(t);
        c.Line(15, 21, 15 + (int)(s * 3), 31, dim);
        c.Line(17, 21, 17 - (int)(s * 3), 31, bone);
        c.Line(16, 12, 16, 21, bone); // spine
        for (int i = 0; i < 3; i++) c.Line(13, 13 + i * 2, 19, 13 + i * 2, i == 0 ? bone : dim);
        c.Line(13, 21, 19, 21, bone); // pelvis
        bool throwing = f == 3;
        c.Line(14, 13, throwing ? 12 : 12 - (int)(s * 2), throwing ? 5 : 19, dim);
        c.Line(18, 13, throwing ? 22 : 21 + (int)(s * 2), throwing ? 10 : 19, bone);
        c.FillEllipse(16, 8, 4, 4, bone);
        c.FillRect(14, 10, 5, 3, bone);
        c.Set(14, 8, Ink); c.Set(15, 8, Ink); c.Set(17, 8, Ink); c.Set(18, 8, Ink);
        c.Set(15, 8, ColorUtil.Hex(0x6CFF6C));
        c.Set(18, 8, ColorUtil.Hex(0x6CFF6C));
        c.Line(15, 12, 17, 12, Ink);
    }

    private static void Gargoyle(Canvas c, float t)
    {
        var stone = ColorUtil.Hex(0x6A6474);
        var dark = ColorUtil.Mul(stone, 0.65f);
        float flap = MathF.Sin(t) * 5;
        c.FillTriangle(new Vector2(14, 14), new Vector2(2, 6 - flap), new Vector2(8, 20), dark);
        c.FillTriangle(new Vector2(18, 14), new Vector2(30, 6 - flap), new Vector2(24, 20), dark);
        c.FillEllipse(16, 18, 6, 6, stone);
        c.FillEllipse(16, 10, 4.5f, 4, stone);
        c.FillTriangle(new Vector2(12, 8), new Vector2(14, 8), new Vector2(11, 2), dark);
        c.FillTriangle(new Vector2(18, 8), new Vector2(20, 8), new Vector2(21, 2), dark);
        c.Set(14, 10, ColorUtil.Hex(0xB060FF));
        c.Set(18, 10, ColorUtil.Hex(0xB060FF));
        c.Line(14, 13, 18, 13, Ink);
        c.Line(12, 24, 11, 27, dark, 2);
        c.Line(20, 24, 21, 27, dark, 2);
    }

    private static void Wraith(Canvas c, float t)
    {
        var cloak = new Color(60, 80, 110, 220);
        var inner = new Color(20, 26, 40, 240);
        c.FillEllipse(16, 9, 6, 6, cloak);
        c.FillTriangle(new Vector2(9, 9), new Vector2(23, 9), new Vector2(16, 30), cloak);
        c.FillTriangle(new Vector2(9, 9), new Vector2(4, 28), new Vector2(16, 20), cloak);
        c.FillTriangle(new Vector2(23, 9), new Vector2(28, 28), new Vector2(16, 20), cloak);
        for (int x = 5; x < 28; x += 3)
        {
            int len = 2 + (int)((MathF.Sin(t + x * 0.8f) * 0.5f + 0.5f) * 4);
            c.FillRect(x, 26, 2, len, cloak);
        }
        c.FillEllipse(17, 10, 3.5f, 4, inner);
        c.Set(16, 10, ColorUtil.Hex(0x9AF6FF));
        c.Set(19, 10, ColorUtil.Hex(0x9AF6FF));
        c.Line(9, 14, 3, 17 + (int)(MathF.Sin(t) * 2), new Color(200, 220, 240, 200));
    }

    private static void Spider(Canvas c, float t)
    {
        var body = ColorUtil.Hex(0x1C1420);
        for (int i = 0; i < 4; i++)
        {
            float wob = MathF.Sin(t + i) * 2;
            int ly = 12 + i * 2;
            c.Line(13, ly, 4, ly - 4 + (int)wob, body, 1);
            c.Line(4, ly - 4 + (int)wob, 2, ly + 4 + (int)wob, body, 1);
            c.Line(19, ly, 28, ly - 4 - (int)wob, body, 1);
            c.Line(28, ly - 4 - (int)wob, 30, ly + 4 - (int)wob, body, 1);
        }
        c.FillEllipse(16, 18, 6, 6, body);
        c.FillEllipse(16, 11, 4, 3, body);
        c.FillTriangle(new Vector2(14, 16), new Vector2(18, 16), new Vector2(16, 19), ColorUtil.Hex(0xC0102A));
        c.FillTriangle(new Vector2(14, 22), new Vector2(18, 22), new Vector2(16, 19), ColorUtil.Hex(0xC0102A));
        for (int i = 0; i < 4; i++) c.Set(14 + i, 10 + (i % 2), RedEye);
    }

    private static void Hound(Canvas c, float t)
    {
        var fur = ColorUtil.Hex(0x1E1A22);
        float s = MathF.Sin(t);
        c.Line(9, 22, 7 + (int)(s * 3), 31, fur, 2);
        c.Line(12, 22, 13 - (int)(s * 3), 31, ColorUtil.Mul(fur, 1.3f), 2);
        c.Line(21, 22, 19 + (int)(s * 3), 31, fur, 2);
        c.Line(24, 22, 25 - (int)(s * 3), 31, ColorUtil.Mul(fur, 1.3f), 2);
        c.FillEllipse(16, 20, 10, 4.5f, fur);
        c.FillEllipse(26, 15, 4, 4, fur);
        c.FillTriangle(new Vector2(28, 14), new Vector2(31, 17), new Vector2(28, 18), fur);
        c.FillTriangle(new Vector2(23, 12), new Vector2(25, 12), new Vector2(23, 7), fur);
        c.Line(6, 18, 2, 14 + (int)(s * 2), fur, 2);
        c.Set(27, 14, RedEye);
        c.Set(29, 17, Color.White);
        for (int i = 0; i < 5; i++) c.Set(10 + i * 3, 16, ColorUtil.Mul(fur, 1.8f)); // bristling spine
    }

    private static void Imp(Canvas c, float t, int f)
    {
        var skin = ColorUtil.Hex(0x8A1A20);
        float bob = MathF.Sin(t) * 1.5f;
        c.FillEllipse(16, 18 + bob, 5, 6, skin);
        c.FillEllipse(16, 11 + bob, 4, 4, skin);
        c.FillTriangle(new Vector2(12, 9 + bob), new Vector2(14, 9 + bob), new Vector2(11, 4 + bob), ColorUtil.Hex(0x2A0A0A));
        c.FillTriangle(new Vector2(18, 9 + bob), new Vector2(20, 9 + bob), new Vector2(21, 4 + bob), ColorUtil.Hex(0x2A0A0A));
        c.Set(14, 11 + (int)bob, ColorUtil.Hex(0xFFE04A));
        c.Set(18, 11 + (int)bob, ColorUtil.Hex(0xFFE04A));
        // little bat wings
        c.FillTriangle(new Vector2(11, 16 + bob), new Vector2(4, 12 + bob - (f % 2) * 3), new Vector2(9, 20 + bob), ColorUtil.Mul(skin, 0.6f));
        c.FillTriangle(new Vector2(21, 16 + bob), new Vector2(28, 12 + bob - (f % 2) * 3), new Vector2(23, 20 + bob), ColorUtil.Mul(skin, 0.6f));
        // candle stub and flame held aloft
        c.FillRect(21, 14 + (int)bob, 3, 6, ColorUtil.Hex(0xE8E0C8));
        c.FillEllipse(22.5f, 11.5f + bob, 1.8f, 2.6f, ColorUtil.Hex(0xFFB040));
        c.Set(22, 12 + (int)bob, ColorUtil.Hex(0xFFF0A0));
        c.Line(16, 24 + (int)bob, 13, 29 + (int)bob, skin);
    }

    private static void Knight(Canvas c, float t)
    {
        var steel = ColorUtil.Hex(0x4E4A58);
        var hi = ColorUtil.Hex(0x8A86A0);
        float s = MathF.Sin(t);
        c.Line(14, 21, 13 + (int)(s * 2), 31, ColorUtil.Mul(steel, 0.8f), 3);
        c.Line(18, 21, 19 - (int)(s * 2), 31, steel, 3);
        c.FillRect(11, 11, 10, 11, steel);
        c.Line(11, 11, 20, 11, hi);
        c.FillRect(12, 4, 8, 7, steel);
        c.FillRect(13, 7, 6, 1, Ink);
        c.Set(15, 7, RedEye);
        c.Set(17, 7, RedEye);
        c.Line(16, 4, 12, 0, ColorUtil.Hex(0xA01020), 2); // plume
        // shield (front) and sword
        c.FillRect(20, 12, 6, 10, ColorUtil.Hex(0x2A1A20));
        c.Rect(20, 12, 6, 10, hi);
        c.FillRect(22, 15, 2, 4, ColorUtil.Hex(0xA01020));
        c.Line(10, 14, 6, 22, hi, 1);
        c.Line(6, 22, 3, 28, ColorUtil.Hex(0xC8C8D8));
    }

    private static void Crow(Canvas c, float t)
    {
        var body = ColorUtil.Hex(0x14121C);
        float flap = MathF.Sin(t) * 6;
        c.FillTriangle(new Vector2(14, 16), new Vector2(6, 10 - flap), new Vector2(18, 18), ColorUtil.Mul(body, 1.4f));
        c.FillEllipse(16, 17, 6, 3.5f, body);
        c.FillEllipse(22, 15, 3, 3, body);
        c.FillTriangle(new Vector2(24, 14), new Vector2(24, 16), new Vector2(28, 15.5f), ColorUtil.Hex(0x4A4030));
        c.FillTriangle(new Vector2(10, 16), new Vector2(4, 14), new Vector2(5, 19), body);
        c.FillTriangle(new Vector2(16, 16), new Vector2(10, 9 - flap), new Vector2(20, 17), body);
        c.Set(23, 14, RedEye);
    }
}

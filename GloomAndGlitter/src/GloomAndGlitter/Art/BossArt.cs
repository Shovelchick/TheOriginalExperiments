using GloomAndGlitter.Core;
using Microsoft.Xna.Framework;

namespace GloomAndGlitter.Art;

/// <summary>Large, grim, very serious boss sprites (64x64, four frames, facing right).</summary>
public static class BossArt
{
    public const int Size = 64, Frames = 4;

    private static readonly Color Ink = ColorUtil.Hex(0x05030A);

    public static Canvas[] Build(string id, bool enraged = false) =>
        Enumerable.Range(0, Frames).Select(f =>
        {
            var c = new Canvas(Size, Size);
            float t = f / (float)Frames * MathHelper.TwoPi;
            switch (id)
            {
                case "vesper": Vesper(c, t); break;
                case "morrowgrave": Morrowgrave(c, t); break;
                case "warden": Warden(c, t); break;
                case "marrow": Marrow(c, t); break;
                case "blackfang": Blackfang(c, t); break;
                case "selenne": Selenne(c, t); break;
                case "hollowmere": Hollowmere(c, t); break;
                default: Vauclair(c, t, enraged); break;
            }
            c.Outline(Ink);
            return c;
        }).ToArray();

    private static void Eyes(Canvas c, int x, int y, int gap, Color col)
    {
        c.FillRect(x, y, 2, 1, col);
        c.FillRect(x + gap, y, 2, 1, col);
        c.Set(x, y - 1, ColorUtil.WithAlpha(col, 0.5f));
        c.Set(x + gap + 1, y - 1, ColorUtil.WithAlpha(col, 0.5f));
    }

    private static void Vesper(Canvas c, float t)
    {
        var stone = ColorUtil.Hex(0x6E6878);
        var dark = ColorUtil.Mul(stone, 0.6f);
        float flap = MathF.Sin(t) * 10;
        c.FillTriangle(new Vector2(28, 26), new Vector2(2, 8 - flap), new Vector2(14, 44), dark);
        c.FillTriangle(new Vector2(36, 26), new Vector2(62, 8 - flap), new Vector2(50, 44), dark);
        for (int i = 0; i < 3; i++)
        {
            c.Line(28, 26, 4 + i * 5, 10 - (int)flap + i * 10, stone);
            c.Line(36, 26, 60 - i * 5, 10 - (int)flap + i * 10, stone);
        }
        c.FillEllipse(32, 36, 11, 13, stone);
        c.FillEllipse(32, 20, 8, 7, stone);
        c.FillTriangle(new Vector2(26, 16), new Vector2(29, 15), new Vector2(22, 3), dark);
        c.FillTriangle(new Vector2(38, 16), new Vector2(35, 15), new Vector2(42, 3), dark);
        Eyes(c, 28, 19, 6, ColorUtil.Hex(0xC070FF));
        c.Line(28, 25, 36, 25, Ink);
        for (int i = 0; i < 4; i++) c.Set(29 + i * 2, 26, Color.White);
        c.Line(26, 48, 24, 56, dark, 3);
        c.Line(38, 48, 40, 56, dark, 3);
        // cracks of age
        c.Line(30, 32, 34, 40, dark);
        c.Line(34, 40, 31, 46, dark);
    }

    private static void Morrowgrave(Canvas c, float t)
    {
        var robe = ColorUtil.Hex(0x1A1420);
        var trim = ColorUtil.Hex(0xB8962E);
        float sway = MathF.Sin(t) * 1.5f;
        c.FillTriangle(new Vector2(32 + sway, 14), new Vector2(14, 63), new Vector2(50, 63), robe);
        c.FillRect(28, 14, 8, 20, robe);
        c.Line(32, 22, 32, 62, trim);
        c.Line(28, 40, 36, 40, trim);
        // mitre
        c.FillTriangle(new Vector2(25 + sway, 12), new Vector2(39 + sway, 12), new Vector2(32 + sway, -4), ColorUtil.Hex(0xE8E0D0));
        c.Line((int)(32 + sway), 0, (int)(32 + sway), 11, trim);
        c.Line((int)(29 + sway), 5, (int)(35 + sway), 5, trim);
        // skeletal face
        c.FillEllipse(32 + sway, 16, 5, 5, ColorUtil.Hex(0xCFC6B0));
        Eyes(c, (int)(29 + sway), 15, 4, ColorUtil.Hex(0xFF9020));
        c.Line((int)(30 + sway), 19, (int)(34 + sway), 19, Ink);
        // arm swinging a smoking censer
        var hand = new Vector2(46 + sway * 2, 30);
        c.Line(36, 24, (int)hand.X, (int)hand.Y, robe, 3);
        var censer = hand + new Vector2(MathF.Sin(t) * 6, 14);
        c.Line((int)hand.X, (int)hand.Y, (int)censer.X, (int)censer.Y, ColorUtil.Hex(0x806020));
        c.FillCircle(censer.X, censer.Y + 2, 3, trim);
        c.FillCircle(censer.X - 2, censer.Y - 4, 3, new Color(160, 150, 140, 90));
        c.FillCircle(censer.X + 1, censer.Y - 9, 4, new Color(160, 150, 140, 60));
    }

    private static void Warden(Canvas c, float t)
    {
        var bone = ColorUtil.Hex(0xD8CCAA);
        var iron = ColorUtil.Hex(0x3E3A44);
        float s = MathF.Sin(t);
        c.Line(26, 44, 22 + (int)(s * 3), 63, bone, 4);
        c.Line(38, 44, 42 - (int)(s * 3), 63, bone, 4);
        c.FillRect(20, 20, 24, 26, iron);
        for (int i = 0; i < 4; i++) c.Line(22, 24 + i * 5, 41, 24 + i * 5, bone);
        c.FillEllipse(32, 14, 8, 8, bone);
        c.FillRect(27, 18, 10, 5, bone);
        Eyes(c, 28, 13, 6, ColorUtil.Hex(0x70FF70));
        c.Line(28, 20, 36, 20, Ink);
        c.FillRect(22, 6, 20, 4, iron); // iron crown band
        // tower shield
        c.FillRect(44, 18, 14, 30, ColorUtil.Hex(0x2A2420));
        c.Rect(44, 18, 14, 30, ColorUtil.Hex(0x7A7060));
        c.FillEllipse(51, 30, 3, 4, bone);
        // lantern
        c.Line(20, 26, 10, 36, bone, 2);
        c.FillRect(6, 36, 8, 10, ColorUtil.Hex(0x2A2A20));
        c.FillRect(8, 38, 4, 6, new Color(120, 255, 120, 220));
    }

    private static void Marrow(Canvas c, float t)
    {
        var bone = ColorUtil.Hex(0xE2D6B8);
        var dim = ColorUtil.Mul(bone, 0.65f);
        for (int i = 0; i < 4; i++)
        {
            float w = MathF.Sin(t + i * 1.3f) * 3;
            int bx = 32 + (i < 2 ? -1 : 1) * (8 + (i % 2) * 6);
            int dir = i < 2 ? -1 : 1;
            c.Line(bx, 44, bx + dir * 12, 34 + (int)w, dim, 2);
            c.Line(bx + dir * 12, 34 + (int)w, bx + dir * 20, 63, dim, 2);
        }
        c.FillEllipse(32, 46, 14, 8, ColorUtil.Hex(0x3A2A2A));
        for (int i = 0; i < 5; i++) c.Line(20 + i * 6, 40, 22 + i * 5, 52, bone);
        // ribcage torso
        c.Line(32, 18, 32, 42, bone, 2);
        for (int i = 0; i < 4; i++) c.Line(24 + i, 22 + i * 4, 40 - i, 22 + i * 4, bone);
        c.FillEllipse(32, 12, 7, 7, bone);
        Eyes(c, 28, 11, 6, ColorUtil.Hex(0xFF2030));
        c.Line(29, 16, 35, 16, Ink);
        // crown of ribs
        for (int i = -3; i <= 3; i++) c.Line(32 + i * 2, 6, 32 + i * 3, 0 - Math.Abs(i), bone);
        c.Line(24, 22, 14, 14 + (int)(MathF.Sin(t) * 3), bone, 2);
        c.Line(40, 22, 50, 14 - (int)(MathF.Sin(t) * 3), bone, 2);
    }

    private static void Blackfang(Canvas c, float t)
    {
        var fur = ColorUtil.Hex(0x16121A);
        var hi = ColorUtil.Hex(0x2E2838);
        float s = MathF.Sin(t);
        c.Line(16, 44, 12 + (int)(s * 5), 63, fur, 4);
        c.Line(22, 44, 24 - (int)(s * 5), 63, hi, 4);
        c.Line(42, 44, 40 + (int)(s * 5), 63, fur, 4);
        c.Line(48, 44, 50 - (int)(s * 5), 63, hi, 4);
        c.FillEllipse(32, 40, 20, 9, fur);
        c.FillEllipse(52, 30, 8, 8, fur);
        c.FillTriangle(new Vector2(56, 28), new Vector2(63, 34), new Vector2(56, 37), fur);
        c.FillTriangle(new Vector2(46, 24), new Vector2(50, 23), new Vector2(46, 12), fur);
        c.FillTriangle(new Vector2(52, 23), new Vector2(55, 24), new Vector2(54, 13), fur);
        Eyes(c, 53, 28, 3, ColorUtil.Hex(0xFF1020));
        for (int i = 0; i < 3; i++) c.Set(58 + i * 2, 36, Color.White);
        c.Line(12, 36, 2, 28 + (int)(s * 4), fur, 3);
        for (int i = 0; i < 8; i++) c.FillTriangle(new Vector2(16 + i * 4, 32), new Vector2(19 + i * 4, 32), new Vector2(17 + i * 4, 26 - (i % 2) * 3), hi);
        // spiked collar
        c.Line(44, 36, 48, 24, ColorUtil.Hex(0x8A8090), 2);
        // smoke
        c.FillCircle(8, 50, 4 + s, new Color(40, 30, 50, 80));
        c.FillCircle(4, 44, 3 - s, new Color(40, 30, 50, 60));
    }

    private static void Selenne(Canvas c, float t)
    {
        var dress = ColorUtil.Hex(0x0E0A18);
        var veil = new Color(60, 60, 90, 170);
        float bob = MathF.Sin(t) * 2;
        // halo moon
        c.FillCircle(32, 10 + bob, 12, new Color(220, 226, 255, 40));
        c.Circle(32, 10 + bob, 12, new Color(220, 226, 255, 120));
        // dress dissolving into mist
        c.FillTriangle(new Vector2(32, 14 + bob), new Vector2(14, 56 + bob), new Vector2(50, 56 + bob), dress);
        for (int x = 14; x < 50; x += 4)
            c.FillRect(x, 56 + (int)bob, 3, 3 + (int)((MathF.Sin(t + x) * 0.5f + 0.5f) * 6), new Color(14, 10, 24, 160));
        c.FillRect(28, 16 + (int)bob, 8, 14, dress);
        // pale face under a black veil
        c.FillEllipse(32, 12 + bob, 5, 6, ColorUtil.Hex(0xE6E4F0));
        c.FillTriangle(new Vector2(24, 8 + bob), new Vector2(40, 8 + bob), new Vector2(32, 30 + bob), veil);
        c.FillEllipse(32, 6 + bob, 7, 4, dress);
        Eyes(c, 29, 12 + (int)bob, 4, ColorUtil.Hex(0xA0C8FF));
        c.Set(32, 16 + (int)bob, ColorUtil.Hex(0x400818));
        // crescent staff
        c.Line(46, 6 + (int)bob, 46, 50 + (int)bob, ColorUtil.Hex(0x9A9AB0), 2);
        c.Circle(46, 6 + bob, 5, ColorUtil.Hex(0xE6E8FF));
        c.FillCircle(48, 5 + bob, 4, new Color(0, 0, 0, 0));
        c.Line(36, 22 + (int)bob, 45, 26 + (int)bob, ColorUtil.Hex(0xE6E4F0));
    }

    private static void Hollowmere(Canvas c, float t)
    {
        var steel = ColorUtil.Hex(0x3C3A4A);
        var hi = ColorUtil.Hex(0x7C7894);
        float s = MathF.Sin(t);
        // tattered cape
        c.FillTriangle(new Vector2(24, 16), new Vector2(10 - s * 2, 60), new Vector2(30, 60), ColorUtil.Hex(0x2A0E1A));
        c.Line(26, 42, 22 + (int)(s * 2), 63, ColorUtil.Mul(steel, 0.8f), 5);
        c.Line(36, 42, 40 - (int)(s * 2), 63, steel, 5);
        c.FillRect(22, 18, 20, 26, steel);
        c.Line(22, 18, 41, 18, hi);
        c.FillRect(18, 16, 8, 6, hi);
        c.FillRect(38, 16, 8, 6, hi);
        // empty helm with blue soul-light
        c.FillRect(25, 2, 14, 14, steel);
        c.FillRect(27, 8, 10, 2, Ink);
        Eyes(c, 28, 8, 6, ColorUtil.Hex(0x60B0FF));
        c.Line(32, 2, 32, 15, hi);
        // greatsword held across the body
        c.Line(44, 28, 62, 4, ColorUtil.Hex(0xC8C8DC), 3);
        c.Line(42, 24, 48, 32, ColorUtil.Hex(0x8A6A20), 2);
        c.Line(38, 30, 44, 28, steel, 3);
    }

    private static void Vauclair(Canvas c, float t, bool enraged)
    {
        var cape = ColorUtil.Hex(0x0A0610);
        var lining = ColorUtil.Hex(0x9A0A1E);
        float s = MathF.Sin(t);
        if (enraged)
        {
            // great bat wings unfurled
            c.FillTriangle(new Vector2(26, 20), new Vector2(0, 4 - s * 6), new Vector2(10, 44), ColorUtil.Hex(0x2A0A16));
            c.FillTriangle(new Vector2(38, 20), new Vector2(63, 4 - s * 6), new Vector2(54, 44), ColorUtil.Hex(0x2A0A16));
        }
        c.FillTriangle(new Vector2(32, 14), new Vector2(12 - s, 62), new Vector2(52 + s, 62), cape);
        c.FillTriangle(new Vector2(32, 18), new Vector2(18 - s, 62), new Vector2(46 + s, 62), lining);
        c.FillRect(26, 18, 12, 30, ColorUtil.Hex(0x16101C));
        c.Line(32, 20, 32, 46, ColorUtil.Hex(0xE8E0E8)); // shirt
        c.FillRect(30, 20, 5, 3, ColorUtil.Hex(0xB00A20)); // cravat jewel
        // high collar
        c.FillTriangle(new Vector2(22, 18), new Vector2(28, 18), new Vector2(20, 4), lining);
        c.FillTriangle(new Vector2(42, 18), new Vector2(36, 18), new Vector2(44, 4), lining);
        // face: pale, sharp, sad
        c.FillEllipse(32, 11, 5.5f, 7, ColorUtil.Hex(0xE8E2EC));
        c.FillTriangle(new Vector2(26, 8), new Vector2(38, 8), new Vector2(32, 13), ColorUtil.Hex(0x101018)); // widow's peak
        c.FillEllipse(32, 5, 6.5f, 3, ColorUtil.Hex(0x101018));
        Eyes(c, 29, 10, 4, enraged ? ColorUtil.Hex(0xFF0020) : ColorUtil.Hex(0xD01030));
        c.Set(31, 15, Color.White);
        c.Set(34, 15, Color.White);
        c.Line(30, 14, 35, 14, ColorUtil.Hex(0x500818));
    }
}

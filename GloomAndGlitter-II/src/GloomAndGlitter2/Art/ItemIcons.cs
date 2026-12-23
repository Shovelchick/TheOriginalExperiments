using GloomAndGlitter2.Core;
using GloomAndGlitter2.Items;
using Microsoft.Xna.Framework;

namespace GloomAndGlitter2.Art;

/// <summary>16x16 inventory icons painted from each item's colours.</summary>
public static class ItemIcons
{
    public const int Size = 16;
    private static readonly Color Ink = ColorUtil.Hex(0x10081A);

    public static Canvas Build(ItemDef d)
    {
        var c = new Canvas(Size, Size);
        var a = d.Color;
        var b = d.Accent;
        switch (d.Id)
        {
            // weapons (diagonal, handle bottom-left)
            case "crop": c.Line(3, 13, 12, 4, ColorUtil.Hex(0x2A1A2A), 2); c.Circle(13, 3, 2, a); c.Set(4, 12, b); c.Set(8, 8, b); break;
            case "daggers":
                c.Line(3, 13, 9, 5, a, 2); c.Line(6, 13, 12, 5, a, 2); c.Line(2, 11, 5, 14, b); c.Line(5, 11, 8, 14, b); break;
            case "sabre":
                c.Line(3, 13, 6, 10, ColorUtil.Hex(0x806020), 2);
                for (int i = 0; i < 8; i++) c.Set(6 + i, 9 - i - (i > 4 ? 1 : 0), a);
                for (int i = 0; i < 7; i++) c.Set(7 + i, 9 - i, b);
                c.Line(4, 9, 8, 13, ColorUtil.Hex(0xFFD700)); break;
            case "boa_whip":
                for (int i = 0; i < 12; i++) c.FillCircle(2 + i, 8 + MathF.Sin(i * 0.9f) * 4, 1.4f, i % 2 == 0 ? a : b);
                c.Line(1, 13, 3, 11, ColorUtil.Hex(0x2A1A2A), 2); break;
            case "blaster":
                c.FillRect(2, 5, 11, 4, a); c.FillRect(3, 9, 3, 5, b); c.FillRect(12, 6, 3, 2, Color.White); c.Set(8, 6, b); c.Set(5, 6, ColorUtil.Hex(0xFFD700)); break;
            case "rapier":
                c.Line(4, 12, 14, 2, Color.White);
                for (int i = 0; i < 6; i++) c.Set(6 + i * 1 + 2, 10 - i - 2, ColorUtil.Pride[i]);
                c.Circle(4, 12, 2, ColorUtil.Hex(0xFFD700)); break;
            case "longbow":
                for (int i = 0; i < 6; i++) c.Line(4 + i / 2, 2 + i * 2, 4 + i / 2, 3 + i * 2, ColorUtil.Pride[i], 2);
                c.Line(6, 2, 6, 14, new Color(255, 255, 255, 160)); c.Line(4, 8, 14, 8, b); c.Set(14, 8, Color.White); break;
            case "flail":
                c.Line(2, 14, 5, 11, ColorUtil.Hex(0x5A4A3A), 2); c.Line(5, 11, 9, 7, ColorUtil.Hex(0x9A9AAA));
                c.FillCircle(11, 5, 4, a);
                for (int i = 0; i < 6; i++) c.Set(9 + (i % 3) * 2, 3 + (i / 3) * 3, i % 2 == 0 ? b : Color.White); break;
            case "lipstick":
                c.FillRect(5, 8, 6, 7, b); c.FillRect(6, 4, 4, 4, a); c.FillTriangle(new Vector2(6, 4), new Vector2(10, 4), new Vector2(10, 1), a); break;
            case "halberd":
                c.Line(3, 14, 12, 2, ColorUtil.Hex(0x6A4A2A), 2);
                c.FillTriangle(new Vector2(10, 3), new Vector2(15, 3), new Vector2(12, 9), Color.LightGray);
                for (int i = 0; i < 6; i++) c.Set(4 + i, 12 - i * 2, ColorUtil.Pride[i]); break;
            case "microphone":
                c.Line(4, 13, 9, 7, b, 3); c.FillCircle(11, 5, 3.5f, a); c.Line(9, 3, 13, 7, ColorUtil.Mul(a, 0.6f)); break;
            case "scythe":
                c.Line(3, 14, 9, 2, ColorUtil.Hex(0x2A1A2A), 2);
                for (int i = 0; i < 9; i++) c.Set(9 - i + (i > 6 ? 1 : 0), 2 + (int)(MathF.Sqrt(i) * 1.5f), a);
                c.Line(9, 2, 2, 4, a, 2); c.Set(3, 4, b); break;
            // head
            case "beret": c.FillEllipse(8, 9, 7, 3, a); c.FillRect(7, 5, 2, 2, b); c.Set(4, 8, b); c.Set(11, 9, b); break;
            case "tiara":
                for (int i = 0; i < 5; i++) c.Line(3 + i * 2 + 1, 11, 3 + i * 2 + 1, 11 - (i == 2 ? 6 : i % 2 == 0 ? 2 : 4), a);
                c.Line(2, 12, 13, 12, a); c.FillCircle(8, 6, 1.5f, b); break;
            case "wig": for (int i = 0; i < 6; i++) c.FillEllipse(8 - i * 0.6f, 4 + i * 1.6f, 6 - i * 0.4f, 1.6f, ColorUtil.Pride[i]); break;
            case "fascinator": c.FillCircle(9, 11, 3, a); c.Line(9, 10, 3, 2, b, 2); c.Line(5, 4, 3, 7, b); break;
            case "crown":
                c.FillRect(3, 8, 10, 5, a);
                for (int i = 0; i < 4; i++) c.FillTriangle(new Vector2(3 + i * 3, 8), new Vector2(6 + i * 3, 8), new Vector2(4.5f + i * 3, 3), a);
                c.FillCircle(8, 10, 1.4f, b); c.Set(5, 10, ColorUtil.Hex(0x40C0FF)); c.Set(11, 10, ColorUtil.Hex(0x40FF80)); break;
            // body
            case "jacket": case "corset": case "harness": case "bodysuit": case "catsuit": case "gown":
                c.FillRect(4, 3, 8, 11, a);
                c.FillRect(1, 3, 3, 7, ColorUtil.Mul(a, 0.8f)); c.FillRect(12, 3, 3, 7, ColorUtil.Mul(a, 0.8f));
                if (d.Id == "gown") { c.FillTriangle(new Vector2(4, 10), new Vector2(12, 10), new Vector2(15, 15), a); c.FillTriangle(new Vector2(4, 10), new Vector2(1, 15), new Vector2(15, 15), a); for (int i = 0; i < 6; i++) c.FillRect(1 + i * 2 + 1, 14, 2, 1, ColorUtil.Pride[i]); }
                if (d.Id == "harness") { c.Line(4, 3, 11, 13, b); c.Line(11, 3, 4, 13, b); }
                if (d.Id == "corset") for (int i = 4; i < 13; i += 2) c.Set(8, i, b);
                if (d.Id == "bodysuit") for (int y = 3; y < 14; y++) for (int x = 4; x < 12; x++) c.Set(x, y, ColorUtil.Hsv(0.45f + (x + y) * 0.04f, 0.5f, 1));
                if (d.Id == "catsuit") { c.Line(9, 4, 6, 8, b); c.Line(6, 8, 10, 8, b); c.Line(10, 8, 7, 12, b); }
                if (d.Id == "jacket") for (int i = 0; i < 6; i++) c.Set(5 + i, 4 + i, ColorUtil.Pride[i]);
                break;
            // feet
            case "platforms": case "disco_boots":
                c.FillRect(5, 2, 5, 9, a); c.FillRect(5, 10, 8, 3, a); c.FillRect(5, 13, 9, 2, b); break;
            case "heels": case "ruby":
                c.FillRect(4, 4, 4, 6, a); c.FillTriangle(new Vector2(4, 10), new Vector2(14, 12), new Vector2(4, 12), a); c.Line(5, 12, 5, 15, b); c.Set(8, 6, Color.White); break;
            case "skates":
                c.FillRect(5, 2, 5, 9, a); c.FillRect(5, 10, 8, 2, a); c.Line(4, 12, 13, 12, b);
                c.FillCircle(6, 14, 1.4f, Ink); c.FillCircle(12, 14, 1.4f, Ink); break;
            // accessories
            case "boa": for (int i = 0; i < 10; i++) c.FillCircle(3 + i, 8 + MathF.Sin(i * 0.8f) * 3, 2, i % 2 == 0 ? a : b); break;
            case "scarf": for (int i = 0; i < 6; i++) c.FillRect(2 + i * 2, 3 + i, 3, 8, ColorUtil.Pride[i]); break;
            case "choker": c.Circle(8, 7, 5, a); c.FillCircle(8, 12, 2, b); c.Set(8, 12, Color.White); break;
            case "earrings": c.Line(5, 2, 5, 6, Color.Gold); c.Line(11, 2, 11, 6, Color.Gold); c.FillCircle(5, 9, 3, a); c.FillCircle(11, 9, 3, a); c.Set(4, 8, b); c.Set(10, 8, b); break;
            case "fan":
                for (int i = 0; i < 7; i++) c.Line(8, 14, 2 + i * 2, 3, i % 2 == 0 ? a : b);
                c.FillTriangle(new Vector2(8, 14), new Vector2(2, 4), new Vector2(14, 4), new Color(a.R, a.G, a.B, (byte)140)); break;
            case "cape": for (int i = 0; i < 6; i++) c.FillRect(3, 2 + i * 2, 10, 2, ColorUtil.Pride[i]); break;
            case "holo_cape": for (int y = 2; y < 14; y++) for (int x = 3 + (14 - y) / 4; x < 13 - (14 - y) / 4; x++) c.Set(x, y, ColorUtil.Hsv(0.45f + (x + y) * 0.05f, 0.5f, 1)); break;
            case "sunglasses":
                c.FillCircle(5, 8, 3, a); c.FillCircle(11, 8, 3, a); c.FillTriangle(new Vector2(2, 9), new Vector2(8, 9), new Vector2(5, 13), a);
                c.FillTriangle(new Vector2(8, 9), new Vector2(14, 9), new Vector2(11, 13), a); c.Line(7, 7, 9, 7, b); break;
            // consumables
            case "rose": Bottle(c, a, b); break;
            case "tonic": Bottle(c, a, b); for (int i = 0; i < 3; i++) c.Set(6 + i * 2, 9 + i % 2, Color.White); break;
            case "cosmo":
                c.FillTriangle(new Vector2(2, 3), new Vector2(14, 3), new Vector2(8, 9), a); c.Line(8, 9, 8, 13, Color.White); c.Line(5, 14, 11, 14, Color.White);
                c.FillCircle(12, 3, 1.5f, b); break;
            case "latte":
                c.FillRect(4, 4, 8, 10, new Color(220, 230, 240, 160)); c.FillRect(4, 7, 8, 7, a); c.Line(9, 1, 9, 8, ColorUtil.Hex(0xFF2E88)); break;
            // key items
            case "heart":
                c.FillCircle(5, 6, 3.5f, a); c.FillCircle(11, 6, 3.5f, a);
                c.FillTriangle(new Vector2(1.5f, 7), new Vector2(14.5f, 7), new Vector2(8, 14), a);
                for (int i = 0; i < 6; i++) c.Line(3, 4 + i, 13, 4 + i, ColorUtil.WithAlpha(ColorUtil.Pride[i], 0.55f)); break;
            case "sashay": case "strut":
                c.Circle(8, 8, 6, a); c.Circle(8, 8, 4, b);
                if (d.Id == "sashay") { c.Line(8, 4, 8, 12, b); c.Line(5, 7, 8, 4, b); c.Line(11, 7, 8, 4, b); }
                else { c.Line(4, 8, 12, 8, b); c.Line(9, 5, 12, 8, b); c.Line(9, 11, 12, 8, b); }
                break;
            case "bomb":
                c.FillEllipse(8, 10, 6, 5, a); c.FillRect(6, 3, 4, 3, b); c.Line(6, 4, 10, 4, Color.White);
                for (int i = 0; i < 5; i++) c.Set(4 + i * 2, 10 + (i % 2), Color.White); break;
            case "diary":
                c.FillRect(3, 2, 10, 13, a); c.FillRect(4, 3, 8, 11, ColorUtil.Mul(a, 1.4f)); c.Line(3, 2, 3, 14, b); c.FillCircle(8, 8, 2, b); break;
            default: c.FillCircle(8, 8, 5, a); break;
        }
        c.Outline(Ink);
        return c;
    }

    private static void Bottle(Canvas c, Color liquid, Color glass)
    {
        c.FillEllipse(8, 10, 5, 5, new Color(200, 220, 255, 120));
        c.FillEllipse(8, 11, 4, 3.5f, liquid);
        c.FillRect(6, 2, 4, 4, new Color(200, 220, 255, 140));
        c.FillRect(6, 1, 4, 2, ColorUtil.Hex(0x6A4A2A));
        c.Set(6, 9, glass);
    }
}

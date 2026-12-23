using Microsoft.Xna.Framework;
using BrinewickLamp2.Engine;

namespace BrinewickLamp2.Story;

/// <summary>Headgear options for the procedural people.</summary>
public enum Hat { None, Souwester, Cap, Beanie, Top }

/// <summary>Colours and features that make one procedural person different from another.</summary>
public sealed record Look(Color Hair, Color Skin, Color Coat, Color Pants, Color Boots, Hat Hat = Hat.None, Color? HatColor = null,
    bool Beard = false, bool Apron = false, bool Bun = false, bool Dress = false, bool LongHair = false);

/// <summary>Procedurally drawn character sprites (no external art files).</summary>
public static class Sprites
{
    /// <summary>Wren: apprentice lamplighter in a yellow oilskin and sou'wester.</summary>
    public static readonly Look WrenLook = new(Color.SaddleBrown, P.Skin, P.Yellow, P.Navy, P.WoodDark, Hat.Souwester, P.Yellow, LongHair: true);

    public static readonly Look BramLook = new(new Color(0xc8, 0xc4, 0xbc), new Color(0xd9, 0x9e, 0x78), new Color(0x3d, 0x5a, 0x6e),
        new Color(0x4a, 0x4a, 0x3a), P.WoodDark, Hat.Cap, new Color(0x2a, 0x2a, 0x30), Beard: true);

    public static readonly Look MaudLook = new(new Color(0xd4, 0x6a, 0x3a), new Color(0xef, 0xc0, 0x9a), new Color(0x8a, 0x3c, 0x62),
        new Color(0x8a, 0x3c, 0x62), P.WoodDark, Apron: true, Bun: true, Dress: true);

    public static readonly Look TamsinLook = new(new Color(0xdd, 0xdd, 0xdd), new Color(0xd0, 0x9a, 0x78), new Color(0x4f, 0x7a, 0x6a),
        new Color(0x4f, 0x7a, 0x6a), P.WoodDark, Bun: true, Dress: true);

    public static readonly Look FerrymanLook = new(Color.DimGray, new Color(0xc9, 0x90, 0x6c), new Color(0x55, 0x3b, 0x2c),
        P.Navy, P.WoodDark, Hat.Beanie, new Color(0xa0, 0x30, 0x30));

    public static readonly Look PipLook = new(new Color(0xc8, 0x50, 0x30), P.Skin, new Color(0x3a, 0x70, 0x9a), P.Navy, P.WoodDark, Hat.Beanie, new Color(0xe0, 0xc0, 0x30), LongHair: true);

    public static readonly Look CrakeLook = new(new Color(0x18, 0x18, 0x1e), new Color(0xe2, 0xc4, 0xac), new Color(0x26, 0x26, 0x34),
        new Color(0x30, 0x30, 0x3a), P.Ink, Hat.Top, new Color(0x14, 0x14, 0x1a));

    public static readonly Look MarrowLook = new(new Color(0xea, 0xea, 0xea), new Color(0xc8, 0x90, 0x70), new Color(0xb0, 0x92, 0x38),
        new Color(0x4a, 0x4a, 0x3a), P.WoodDark, Hat.Souwester, new Color(0xa8, 0x8a, 0x30), Beard: true);

    public static readonly Look DibbleLook = new(new Color(0xc4, 0xc4, 0xc8), P.Skin, new Color(0x3a, 0x7a, 0x5a),
        new Color(0x3a, 0x7a, 0x5a), P.WoodDark, Apron: true, Bun: true, Dress: true);

    public static readonly Look JoryLook = new(new Color(0x6a, 0x4a, 0x30), new Color(0xd0, 0x98, 0x78), new Color(0xa0, 0x40, 0x40),
        new Color(0x30, 0x38, 0x50), P.WoodDark, Hat.Beanie, new Color(0x20, 0x28, 0x38));

    public static readonly Look DunstanLook = new(new Color(0x8a, 0x7a, 0x68), new Color(0xd0, 0x98, 0x78), new Color(0x4a, 0x5a, 0x7a),
        new Color(0x4a, 0x4a, 0x3a), P.WoodDark, Hat.Cap, new Color(0x7a, 0x5a, 0x3a), Beard: true);

    /// <summary>Builds the standard frame set: idle, walk A, walk B, talk A, talk B.</summary>
    public static Canvas[] Person(Look l) =>
        [Frame(l, 0), Frame(l, 1), Frame(l, 2), Frame(l, 3), Frame(l, 0)];

    private static Canvas Frame(Look l, int pose)
    {
        var c = new Canvas(14, 28);
        var shade = P.Shade(l.Coat, 0.7f);

        // legs
        int backX = pose == 1 ? 3 : pose == 2 ? 5 : 4, frontX = pose == 1 ? 8 : pose == 2 ? 6 : 7;
        if (l.Dress)
        {
            c.Poly(l.Coat, (3, 14), (10, 14), (11, 24), (2, 24));
            c.Rect(2, 23, 10, 1, shade);
            c.Rect(backX + 1, 24, 2, 3, l.Skin); c.Rect(frontX, 24, 2, 3, l.Skin);
            c.Rect(backX, 26, 3, 2, l.Boots); c.Rect(frontX - 1, 26, 3, 2, l.Boots);
        }
        else
        {
            c.Rect(backX, 19, 3, 6, P.Shade(l.Pants, 0.8f)); c.Rect(frontX, 19, 3, 6, l.Pants);
            c.Rect(backX, 25, 3, 3, l.Boots); c.Rect(frontX, 25, 4, 3, l.Boots);
        }

        // torso
        if (!l.Dress) c.Rect(3, 9, 8, 11, l.Coat);
        else c.Rect(3, 9, 8, 6, l.Coat);
        c.Rect(3, 9, 8, 1, shade);
        if (!l.Dress) c.Rect(3, 15, 8, 1, shade);
        if (l.Apron) { c.Rect(5, 12, 5, 11, P.White); c.Rect(5, 12, 5, 1, new Color(0xc8, 0xc0, 0xb0)); }

        // arm (front), swinging or raised when talking
        int armY = pose == 3 ? 8 : 10;
        int swing = pose == 1 ? 1 : pose == 2 ? -1 : 0;
        c.Rect(9 + swing, armY, 3, pose == 3 ? 5 : 7, l.Coat);
        c.Rect(9 + swing, armY + (pose == 3 ? 0 : 7), 3, 1, shade);
        c.Rect(10 + swing, armY + (pose == 3 ? -1 : 7), 2, 2, l.Skin);

        // head
        c.Ellipse(7, 5, 3, 3, l.Skin);
        c.Rect(6, 8, 3, 1, l.Skin);
        c.Set(9, 5, P.Ink);
        c.Rect(4, 1, 7, 2, l.Hair);
        c.Rect(4, 2, 2, l.LongHair ? 9 : 4, l.Hair);
        if (l.Bun) c.Disc(5, 0, 2, l.Hair);
        if (l.Beard) { c.Rect(7, 7, 4, 3, l.Hair); c.Set(9, 7, l.Hair); }

        var hc = l.HatColor ?? l.Coat;
        switch (l.Hat)
        {
            case Hat.Souwester:
                c.Rect(4, 0, 7, 3, hc); c.Rect(2, 2, 11, 2, hc); c.Rect(2, 3, 3, 6, hc);
                c.Rect(2, 2, 11, 1, P.Shade(hc, 1.15f));
                break;
            case Hat.Cap:
                c.Rect(4, 0, 7, 3, hc); c.Rect(9, 2, 5, 1, hc);
                break;
            case Hat.Top:
                c.Rect(5, 0, 5, 3, hc); c.Rect(3, 3, 9, 1, hc); c.Rect(5, 2, 5, 1, P.Red);
                break;
            case Hat.Beanie:
                c.Rect(4, 0, 7, 3, hc); c.Rect(4, 2, 7, 1, P.Shade(hc, 0.75f));
                break;
        }
        return c.WithOutline(P.Ink);
    }

    /// <summary>A ginger cat; frames: sitting, walk A, walk B.</summary>
    public static Canvas[] Cat()
    {
        var fur = new Color(0xe8, 0x93, 0x45);
        var dark = new Color(0xb5, 0x62, 0x25);
        Canvas Make(int pose)
        {
            var c = new Canvas(18, 11);
            if (pose == 0)
            {
                c.Ellipse(7, 7, 5, 3, fur);
                c.Disc(12, 4, 3, fur);
                c.Poly(fur, (10, 2), (10, -1), (12, 1)); c.Poly(fur, (13, 1), (15, -1), (15, 2));
                c.Poly(dark, (1, 9), (0, 5), (2, 5), (3, 8));
                c.Set(13, 4, P.Ink); c.Set(11, 4, P.Ink);
                c.Rect(8, 5, 2, 1, dark); c.Rect(5, 5, 2, 1, dark);
            }
            else
            {
                int a = pose == 1 ? 0 : 2;
                c.Ellipse(8, 5, 6, 2, fur);
                c.Disc(14, 3, 2, fur);
                c.Poly(fur, (13, 1), (13, -1), (14, 1)); c.Poly(fur, (15, 1), (16, -1), (16, 2));
                c.Line(2, 4, 0, 1, dark);
                c.Rect(4 + a, 7, 1, 3, fur); c.Rect(11 - a, 7, 1, 3, fur);
                c.Set(15, 3, P.Ink);
            }
            return c.WithOutline(P.Ink);
        }
        return [Make(0), Make(1), Make(2)];
    }

    /// <summary>A grey seal; frames: resting, flap A, flap B.</summary>
    public static Canvas[] Seal()
    {
        var fur = new Color(0x8a, 0x92, 0x9c);
        var belly = new Color(0xc4, 0xca, 0xd0);
        Canvas Make(int pose)
        {
            var c = new Canvas(26, 12);
            c.Ellipse(11, 8, 10, 3, fur);
            c.Rect(4, 9, 14, 1, belly);
            c.Poly(fur, (0, 11), (3, 8), (5, 10), (2, 11));
            c.Disc(21, pose == 1 ? 3 : 5, 3, fur);
            c.Poly(fur, (18, 8), (21, 5), (22, 9));
            c.Set(22, pose == 1 ? 3 : 5, P.Ink); c.Set(24, pose == 1 ? 4 : 6, P.Ink);
            c.Rect(8, pose == 2 ? 9 : 10, 4, 2, belly);
            return c.WithOutline(P.Ink);
        }
        return [Make(0), Make(1), Make(2)];
    }

    /// <summary>A goat; frames: standing, walk A, walk B.</summary>
    public static Canvas[] Goat()
    {
        var wool = new Color(0xe6, 0xe0, 0xd2);
        var grey = new Color(0x9a, 0x92, 0x84);
        Canvas Make(int pose)
        {
            var c = new Canvas(18, 14);
            int a = pose == 1 ? 0 : pose == 2 ? 1 : 0;
            c.Rect(3, 4, 10, 5, wool);
            c.Rect(3 + a, 9, 2, 4, grey); c.Rect(10 - a, 9, 2, 4, grey);
            c.Rect(12, 1, 4, 5, wool);
            c.Rect(15, 3, 2, 3, wool);
            c.Poly(grey, (12, 1), (11, -1), (13, 1)); c.Poly(grey, (14, 1), (15, -1), (16, 1));
            c.Rect(16, 6, 1, 3, wool);
            c.Set(14, 3, P.Ink);
            c.Line(3, 4, 1, 2, grey);
            return c.WithOutline(P.Ink);
        }
        return [Make(0), Make(1), Make(2)];
    }
}

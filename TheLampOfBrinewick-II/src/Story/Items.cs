using Microsoft.Xna.Framework;
using BrinewickLamp2.Engine;

namespace BrinewickLamp2.Story;

/// <summary>Registry of every inventory item and its 16x16 icon.</summary>
public static class Items
{
    private static readonly Dictionary<string, ItemDef> Defs = [];

    /// <summary>Every registered item.</summary>
    public static IEnumerable<ItemDef> All => Defs.Values;

    /// <summary>Looks up an item definition.</summary>
    public static ItemDef Get(string id) => Defs[id];

    private static void Add(string id, string name, string look, Action<Canvas> draw) => Defs[id] = new ItemDef(id, name, look, draw);

    private static readonly Color Silver = new(0xb8, 0xc7, 0xd6);
    private static readonly Color Tan = new(0xb0, 0x8a, 0x55);

    /// <summary>Registers all items (idempotent).</summary>
    public static void Register()
    {
        if (Defs.Count > 0) return;

        Add("striker", "tinderbox", "A battered tinderbox with flint and steel inside. Stamped on the lid: T. PELL, KEEPER.", c =>
        {
            c.Rect(2, 5, 12, 8, P.Stone); c.Rect(2, 5, 12, 3, P.StoneLight); c.Rect(2, 8, 12, 1, P.StoneDark);
            c.Frame(2, 5, 12, 8, P.StoneDark);
            c.Rect(7, 9, 2, 2, P.Lamp);
            c.Set(11, 3, P.Amber); c.Set(12, 2, P.Lamp); c.Set(10, 2, P.Lamp);
        });

        Add("spyglass", "spyglass", "A brass spyglass, dented from a lifetime of being dropped on rocks. Three sections, two scratches, one good lens and one lucky one.", c =>
        {
            c.Poly(P.Brass, (2, 11), (10, 4), (12, 6), (4, 13));
            c.Poly(P.BrassDark, (9, 3), (13, 2), (14, 5), (11, 6));
            c.Line(3, 12, 10, 5, P.Lamp);
            c.Rect(1, 11, 3, 3, P.WoodDark);
        });

        Add("rhubarb", "rhubarb", "A stalk of rhubarb, fat and pink. Goats consider it a form of currency.", c =>
        {
            c.Line(4, 14, 10, 4, P.Red); c.Line(5, 14, 11, 4, P.Red); c.Line(6, 14, 12, 5, P.Pink);
            c.Poly(P.GrassLight, (8, 4), (14, 1), (15, 6), (11, 7)); c.Line(9, 4, 13, 3, P.Grass);
        });

        Add("lantern", "storm lantern", "A tin storm lantern with a cracked handle. The reservoir is bone dry.", c => DrawLantern(c, false, false));
        Add("lantern_full", "full lantern", "The storm lantern, filled with lamp oil. All it needs is a spark.", c => DrawLantern(c, true, false));
        Add("lantern_lit", "lit lantern", "The storm lantern, burning with a small, brave flame. Good for dark places.", c => DrawLantern(c, true, true));

        Add("bucket", "dented bucket", "A dented tin bucket. It has held fish, coal and, at one point, a very unhappy crab.", c => DrawBucket(c, false));
        Add("bucket_full", "bucket of seawater", "A bucket brimming with cold, dark seawater. It slops over your boots at every step.", c => DrawBucket(c, true));

        Add("hook", "boat hook", "A long ash pole with an iron hook on the end. For fending off boats, hooking buoys and, today, anything out of reach.", c =>
        {
            c.Line(1, 14, 12, 3, P.WoodLight); c.Line(2, 14, 13, 3, P.Wood);
            c.Poly(P.StoneLight, (11, 3), (15, 2), (15, 7), (13, 7), (13, 4));
        });

        Add("roomkey", "room key", "A small iron key on a greasy tag: ROOM 2. Pip's thieving has real flair.", c =>
        {
            c.Disc(4, 4, 3, P.StoneLight); c.Disc(4, 4, 1, default);
            c.Rect(6, 7, 2, 8, P.StoneLight); c.Rect(8, 12, 3, 2, P.StoneLight); c.Rect(8, 9, 2, 1, P.StoneLight);
            c.Rect(11, 1, 4, 3, P.Wood);
        });

        Add("fish", "sardine", "A sardine, shiny and very fresh. Every seal's idea of an introduction.", c =>
        {
            c.Ellipse(8, 8, 6, 3, Silver);
            c.Rect(3, 9, 10, 1, new Color(0xe8, 0xef, 0xf5));
            c.Poly(Silver, (13, 8), (15, 4), (15, 12));
            c.Set(4, 7, P.Ink);
            c.Rect(5, 6, 6, 1, P.Slate);
        });

        Add("rope", "mooring rope", "A length of thick mooring rope, tarry and tough. Long enough to be useful, heavy enough to be rude about it.", c =>
        {
            for (int i = 0; i < 3; i++) c.Ellipse(8, 8, 6 - i * 2, 5 - i * 2 + (i == 2 ? 1 : 0), i % 2 == 0 ? Tan : P.SandDark);
            c.Ellipse(8, 8, 1, 1, default);
            c.Line(13, 8, 15, 14, Tan);
        });

        Add("cork", "big cork", "A fat wine cork, scarred from a corkscrew. Roughly the right size to stop a hole in a dinghy.", c =>
        {
            c.Rect(4, 3, 8, 10, new Color(0xc8, 0x9a, 0x60)); c.Rect(4, 3, 8, 1, P.SandLight); c.Rect(4, 12, 8, 1, P.SandDark);
            c.Speckle(4, 3, 8, 10, P.SandDark, 12, 4);
        });

        Add("oars", "pair of oars", "A pair of oars, scrubbed pale, with ALF D. burned into each blade.", c =>
        {
            c.Line(1, 14, 12, 3, P.WoodLight); c.Line(4, 14, 15, 5, P.WoodLight);
            c.Poly(P.Wood, (11, 1), (15, 2), (13, 6), (10, 4)); c.Poly(P.Wood, (13, 8), (15, 11), (12, 13), (10, 10));
        });

        Add("chowder", "can of chowder", "A tin can of Maud's chowder, still warm through the metal. It smells like a hug.", c => DrawCan(c, false));
        Add("cure", "Maud's cough cure", "A brown bottle. The label reads: MAUD'S COUGH CURE. DO NOT USE AS A COUGH CURE. Two drops would flatten a horse.", c =>
        {
            c.Rect(5, 6, 6, 9, new Color(0x6a, 0x3a, 0x1a)); c.Rect(6, 3, 4, 3, new Color(0x6a, 0x3a, 0x1a));
            c.Rect(6, 1, 4, 2, P.Wood); c.Rect(6, 8, 4, 4, P.White); c.Set(8, 10, P.Red);
        });
        Add("sleepy", "doctored chowder", "Maud's chowder with a generous dash of her cough cure. It smells fine. That's the worrying part.", c => DrawCan(c, true));

        Add("mirror", "shaving mirror", "A small round shaving mirror in a tin frame. Silas Crake's initials are scratched into the back.", c =>
        {
            c.Disc(8, 7, 6, P.StoneLight); c.Disc(8, 7, 5, P.Glass); c.Rect(7, 13, 3, 3, P.StoneDark);
            c.Line(4, 4, 7, 3, P.White); c.Line(4, 6, 5, 5, P.White);
        });

        Add("blotter", "blotting paper", "A sheet of pink blotting paper, pressed against a page that was written in a hurry. Everything on it is backwards.", c =>
        {
            c.Rect(2, 2, 12, 12, new Color(0xe8, 0xb8, 0xc0)); c.Frame(2, 2, 12, 12, P.Pink);
            for (int i = 0; i < 4; i++) c.Rect(4, 4 + i * 3, 4 + (i * 5) % 6, 1, P.Navy);
        });

        Add("clapper", "bell clapper", "A heavy iron bell clapper with a leather loop. It's been polished by someone who couldn't bear to throw it away.", c =>
        {
            c.Rect(7, 1, 2, 7, P.StoneDark); c.Disc(8, 11, 3, P.Stone); c.Disc(7, 10, 1, P.StoneLight);
            c.Rect(6, 0, 4, 2, P.Wood);
        });

        Add("prism", "lens prism", "A curved slab of cut glass the size of a loaf. It splits the lamplight into a hundred little suns. One of the Old Light's missing prisms.", c =>
        {
            c.Poly(P.Glass, (2, 12), (5, 3), (13, 3), (14, 12));
            c.Poly(P.White, (5, 4), (8, 4), (6, 11), (4, 11));
            c.Rect(2, 12, 12, 2, P.BrassDark); c.Line(9, 4, 12, 11, P.Haze);
        });

        Add("card", "signal card", "A grubby card in Marrow's cramped writing. 'CHANNEL OPEN: long, short, long. SAY AGAIN: nothing, and look sorry.'", c =>
        {
            c.Rect(2, 3, 12, 10, P.Chart); c.Frame(2, 3, 12, 10, P.ChartInk);
            c.Rect(4, 6, 5, 1, P.ChartInk); c.Rect(4, 9, 1, 1, P.ChartInk); c.Rect(6, 9, 1, 1, P.ChartInk); c.Rect(8, 9, 4, 1, P.ChartInk);
        });

        Add("oil", "flask of lamp oil", "A flask of clean lamp oil with a wrapper reading 'Crake & Daughter, Marine Supply'. There is no daughter.", c =>
        {
            c.Rect(5, 6, 7, 9, P.Amber); c.Rect(5, 6, 2, 9, P.Lamp); c.Rect(7, 3, 3, 3, P.Glass);
            c.Rect(7, 1, 3, 2, P.Wood);
            c.Frame(5, 6, 7, 9, P.WoodDark);
        });

        Add("wick", "lamp wick", "A fat length of braided wick, still warm and smelling of hot oil.", c =>
        {
            var tan = new Color(0xd6, 0xb8, 0x80);
            for (int x = 2; x < 14; x++) c.Set(x, 8 + (int)(Math.Sin(x * 0.9) * 2), tan);
            for (int x = 2; x < 14; x++) c.Set(x, 9 + (int)(Math.Sin(x * 0.9) * 2), P.SandDark);
            c.Rect(12, 4, 2, 3, P.White);
        });
    }

    private static void DrawLantern(Canvas c, bool filled, bool lit)
    {
        c.Rect(5, 1, 6, 2, P.StoneDark); c.Rect(7, 0, 2, 1, P.StoneDark);
        c.Rect(4, 3, 8, 10, lit ? P.Lamp : P.Glass); c.Frame(4, 3, 8, 10, P.StoneDark);
        c.Rect(3, 13, 10, 2, P.StoneDark);
        if (filled && !lit) c.Rect(5, 9, 6, 4, P.Amber);
        if (lit) { c.Rect(7, 6, 2, 5, P.White); c.Rect(7, 7, 2, 4, P.Amber); c.Set(8, 5, P.Lamp); }
        c.Rect(6, 3, 1, 10, P.StoneDark); c.Rect(9, 3, 1, 10, P.StoneDark);
    }

    private static void DrawBucket(Canvas c, bool full)
    {
        c.Poly(P.Stone, (3, 5), (13, 5), (11, 14), (5, 14));
        c.Rect(3, 5, 10, 1, P.StoneLight); c.Rect(5, 12, 6, 1, P.StoneDark);
        c.Line(3, 5, 8, 1, P.StoneDark); c.Line(13, 5, 8, 1, P.StoneDark);
        if (full) { c.Rect(4, 6, 8, 2, P.Sea); c.Rect(4, 6, 8, 1, P.Teal); }
        c.Line(5, 8, 5, 12, P.White);
    }

    private static void DrawCan(Canvas c, bool sleepy)
    {
        c.Rect(4, 4, 8, 10, P.StoneLight); c.Rect(4, 4, 8, 2, P.White); c.Rect(4, 12, 8, 2, P.StoneDark);
        c.Rect(4, 7, 8, 4, sleepy ? new Color(0xb0, 0x70, 0xa0) : P.Amber);
        c.Frame(4, 4, 8, 10, P.StoneDark);
        c.Line(6, 3, 8, 0, P.White); c.Line(10, 3, 9, 0, P.White);
        if (sleepy) { c.Set(13, 2, P.Haze); c.Set(14, 1, P.Haze); c.Set(13, 0, P.Haze); }
    }
}

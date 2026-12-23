using Microsoft.Xna.Framework;
using BrinewickLamp.Engine;

namespace BrinewickLamp.Story;

/// <summary>Registry of every inventory item and its 16x16 icon.</summary>
public static class Items
{
    private static readonly Dictionary<string, ItemDef> Defs = [];

    /// <summary>Every registered item.</summary>
    public static IEnumerable<ItemDef> All => Defs.Values;

    /// <summary>Looks up an item definition.</summary>
    public static ItemDef Get(string id) => Defs[id];

    private static void Add(string id, string name, string look, Action<Canvas> draw) => Defs[id] = new ItemDef(id, name, look, draw);

    /// <summary>Registers all items (idempotent).</summary>
    public static void Register()
    {
        if (Defs.Count > 0) return;

        Add("pipe", "Bram's pipe", "Bram's brass pipe. The stem has been chewed to a fine pulp; this is a man of strong opinions.", c =>
        {
            c.Line(2, 13, 9, 7, P.WoodDark); c.Line(2, 12, 9, 6, P.Wood);
            c.Rect(9, 3, 5, 6, P.Brass); c.Rect(9, 3, 5, 1, P.BrassDark); c.Rect(10, 2, 3, 1, P.Ink);
            c.Rect(13, 4, 1, 4, P.BrassDark);
        });

        Add("fish", "sardine", "A sardine, shiny and very fresh. Every cat's idea of an introduction.", c =>
        {
            var silver = new Color(0xb8, 0xc7, 0xd6);
            c.Ellipse(8, 8, 6, 3, silver);
            c.Rect(3, 9, 10, 1, new Color(0xe8, 0xef, 0xf5));
            c.Poly(silver, (13, 8), (15, 4), (15, 12));
            c.Set(4, 7, P.Ink);
            c.Rect(5, 6, 6, 1, P.Slate);
        });

        Add("striker", "tinderbox", "A battered tinderbox with flint and steel inside. Stamped on the lid: T. PELL, KEEPER.", c =>
        {
            c.Rect(2, 5, 12, 8, P.Stone); c.Rect(2, 5, 12, 3, P.StoneLight); c.Rect(2, 8, 12, 1, P.StoneDark);
            c.Frame(2, 5, 12, 8, P.StoneDark);
            c.Rect(7, 9, 2, 2, P.Lamp);
            c.Set(11, 3, P.Amber); c.Set(12, 2, P.Lamp); c.Set(10, 2, P.Lamp);
        });

        Add("key", "brass key", "A heavy brass key with a little lighthouse stamped on the bow.", c =>
        {
            c.Disc(5, 5, 3, P.Brass); c.Disc(5, 5, 1, default);
            c.Rect(7, 8, 2, 7, P.Brass); c.Rect(9, 12, 3, 2, P.Brass); c.Rect(9, 9, 2, 1, P.Brass);
            c.Rect(7, 8, 1, 7, P.BrassDark);
        });

        Add("oil", "lamp oil", "A flask of clean lamp oil. It smells faintly of lemons and of safety.", c =>
        {
            c.Rect(5, 6, 7, 9, P.Amber); c.Rect(5, 6, 2, 9, P.Lamp); c.Rect(7, 3, 3, 3, P.Glass);
            c.Rect(7, 1, 3, 2, P.Wood);
            c.Frame(5, 6, 7, 9, P.WoodDark);
        });

        Add("rope", "mooring rope", "A length of thick mooring rope, tarry and tough. Too thick for most things but boats.", c =>
        {
            var tan = new Color(0xb0, 0x8a, 0x55);
            for (int i = 0; i < 3; i++) c.Ellipse(8, 8, 6 - i * 2, 5 - i * 2 + (i == 2 ? 1 : 0), i % 2 == 0 ? tan : P.SandDark);
            c.Ellipse(8, 8, 1, 1, default);
            c.Line(13, 8, 15, 14, tan);
        });

        Add("knife", "fish-knife", "A small, keen fish-knife. It smells strongly of fish.", c =>
        {
            c.Poly(P.StoneLight, (2, 12), (11, 3), (12, 6), (4, 13));
            c.Line(3, 12, 11, 4, P.White);
            c.Rect(10, 7, 5, 3, P.Wood); c.Rect(10, 7, 5, 1, P.WoodLight);
        });

        Add("cord", "wick cord", "A neat twist of cord, shaved down to the width of a lamp wick.", c =>
        {
            var tan = new Color(0xd6, 0xb8, 0x80);
            for (int x = 2; x < 14; x++) c.Set(x, 8 + (int)(Math.Sin(x * 0.9) * 2), tan);
            for (int x = 2; x < 14; x++) c.Set(x, 9 + (int)(Math.Sin(x * 0.9) * 2), P.SandDark);
            c.Rect(12, 4, 2, 3, P.White);
        });
    }
}

using Aetherfall.Client.Gfx;
using CardGame.Core;
using Microsoft.Xna.Framework;

namespace Aetherfall.Client.Ui;

public static class DeckStats
{
    /// <summary>Draws a mana-curve histogram (costs 0..7+) and type counts for a deck.</summary>
    public static void Draw(Gx d, CardDatabase db, DeckList deck, Rectangle r)
    {
        if (d.IsFancy) d.Fancy.Panel(r, fill: new Color(10, 18, 25));
        else d.Panel(r, new Color(0, 0, 0, 90), new Color(70, 70, 100), 3);
        var counts = new int[8];
        var types = new Dictionary<CardType, int>();
        var factions = new Dictionary<Faction, int>();
        foreach (var (id, n) in deck.Cards)
        {
            if (!db.TryGet(id, out var def)) continue;
            counts[Math.Min(7, def.Cost)] += n;
            types[def.Type] = types.GetValueOrDefault(def.Type) + n;
            factions[def.Faction] = factions.GetValueOrDefault(def.Faction) + n;
        }
        int max = Math.Max(1, counts.Max());
        int bw = (r.Width - 20) / 8;
        int chartH = r.Height - 56;
        for (int i = 0; i < 8; i++)
        {
            int h = (int)(chartH * counts[i] / (float)max);
            var bar = new Rectangle(r.X + 10 + i * bw + 3, r.Y + 8 + chartH - h, bw - 6, h);
            d.Rect(bar, d.IsFancy ? FancyVisual.Teal * 0.75f : new Color(130, 110, 220));
            d.TextC(counts[i] > 0 ? counts[i].ToString() : "", new Rectangle(bar.X, bar.Y - 12, bar.Width, 12), Gx.Ink, 1);
            d.TextC(i == 7 ? "7+" : i.ToString(), new Rectangle(bar.X, r.Y + 10 + chartH, bar.Width, 12), Gx.Dim, 1);
        }
        string tline = string.Join("  ", types.OrderBy(k => k.Key).Select(k => $"{k.Key.ToString()[..3]} {k.Value}"));
        d.TextC(tline, new Rectangle(r.X, r.Bottom - 30, r.Width, 14), Gx.Ink, 1);
        string fline = string.Join("  ", factions.OrderByDescending(k => k.Value).Select(k => $"{k.Key.Title()[..3]} {k.Value}"));
        d.TextC(fline, new Rectangle(r.X, r.Bottom - 16, r.Width, 14), Gx.Dim, 1);
    }
}

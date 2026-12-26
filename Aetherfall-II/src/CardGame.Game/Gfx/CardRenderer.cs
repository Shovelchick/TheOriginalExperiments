using CardGame.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using GameEngine = CardGame.Core.Game;

namespace Aetherfall.Client.Gfx;

[Flags]
public enum CardFlags
{
    None = 0, Dim = 1, Selected = 2, Target = 4, Attacking = 8, Blocker = 16, Playable = 32, Hover = 64,
}

/// <summary>Renders cards at several sizes from the same layout logic.</summary>
public static class CardRenderer
{
    public static string TypeLine(CardDef def)
    {
        string t = def.Type switch { CardType.Champion => "Champion", _ => def.Type.ToString() };
        string rest = def.Subtype.Length > 0 ? " - " + def.Subtype : "";
        return $"{t}{rest}";
    }

    public static void Back(Gx d, Rectangle r)
    {
        if (d.IsFancy)
        {
            d.Fancy.Panel(r, FancyVisual.Brass, new Color(23, 35, 49));
            var center = r.Center.ToVector2();
            d.RingAt(center, r.Width * 0.3f, FancyVisual.Brass);
            d.Dia(center, r.Width * 0.4f, 0, FancyVisual.Teal);
            return;
        }

        d.Panel(r, new Color(30, 24, 52), new Color(130, 110, 190), 4);
        d.Border(new Rectangle(r.X + 5, r.Y + 5, r.Width - 10, r.Height - 10), 1, new Color(90, 76, 140));
        d.GlowAt(new Vector2(r.Center.X, r.Center.Y), r.Width * 0.45f, new Color(130, 110, 190, 120));
        d.Dia(new Vector2(r.Center.X, r.Center.Y), r.Width * 0.36f, 0, new Color(200, 190, 240));
        d.Dia(new Vector2(r.Center.X, r.Center.Y), r.Width * 0.2f, 0, new Color(30, 24, 52));
    }

    private static void CostGem(Gx d, Vector2 c, float rad, int cost, Color fc, int dot)
    {
        d.Disc(c, rad + 2, Color.Black * 0.8f);
        d.Disc(c, rad, Color.Lerp(fc, Color.White, 0.15f));
        d.Disc(c, rad - 3, Color.Lerp(fc, Color.Black, 0.55f));
        var rect = new Rectangle((int)(c.X - rad), (int)(c.Y - rad), (int)(rad * 2), (int)(rad * 2));
        d.TextC(cost.ToString(), rect, Gx.Ink, dot);
    }

    private static void StatBadge(Gx d, Vector2 c, float rad, int value, Color baseCol, Color textCol, int dot)
    {
        d.Disc(c, rad + 1.5f, Color.Black * 0.85f);
        d.Disc(c, rad, baseCol);
        var rect = new Rectangle((int)(c.X - rad), (int)(c.Y - rad), (int)(rad * 2), (int)(rad * 2));
        d.TextC(value.ToString(), rect, textCol, dot, shadow: true);
    }

    /// <summary>Full-size card used for hover zoom and deck-builder detail.</summary>
    public static void Full(Gx d, CardDef def, Rectangle r, Card? card = null, GameEngine? g = null)
    {
        var fc = Gx.FactionColor(def.Faction);
        if (d.IsFancy)
            d.Fancy.Panel(r, fc, Color.Lerp(FancyVisual.Surface, fc, 0.14f));
        else
        {
            d.Panel(r, Gx.FactionDark(def.Faction), fc, 6);
            d.Border(new Rectangle(r.X + 3, r.Y + 3, r.Width - 6, r.Height - 6), 1, fc * 0.5f);
        }
        // Header
        var head = new Rectangle(r.X + 8, r.Y + 8, r.Width - 16, 34);
        d.Panel(head, new Color(0, 0, 0, 110), null, 3);
        CostGem(d, new Vector2(head.X + 17, head.Center.Y), 15, g is not null && card is not null ? g.CostOf(card.Controller, card) : def.Cost, fc, 2);
        int nameDot = d.Font.Measure(def.Name, 2) <= head.Width - 44 ? 2 : 1;
        d.Font.DrawShadow(d.Sb, d.Font.Truncate(def.Name, head.Width - 44, nameDot), new Vector2(head.X + 38, head.Y + (nameDot == 2 ? 10 : 14)), Gx.Ink, nameDot);
        // Art
        var art = new Rectangle(r.X + 10, r.Y + 48, r.Width - 20, (int)(r.Height * 0.34f));
        CardArt.Paint(d, def, art);
        // Type line
        var tl = new Rectangle(r.X + 8, art.Bottom + 4, r.Width - 16, 20);
        d.Rect(tl, new Color(0, 0, 0, 120));
        d.Text(d.Font.Truncate(TypeLine(def), tl.Width - 30, 1 + (r.Width > 240 ? 1 : 0)), new Vector2(tl.X + 4, tl.Y + 3), Gx.Ink, r.Width > 240 ? 2 : 1);
        d.Disc(new Vector2(tl.Right - 10, tl.Center.Y), 5, Gx.RarityColor(def.Rarity));
        d.RingAt(new Vector2(tl.Right - 10, tl.Center.Y), 7, Color.Black * 0.7f);
        // Rules + flavor
        var box = new Rectangle(r.X + 8, tl.Bottom + 4, r.Width - 16, r.Bottom - tl.Bottom - 8 - 40);
        d.Rect(box, new Color(0, 0, 0, 80));
        var text = new Rectangle(box.X + 5, box.Y + 4, box.Width - 10, box.Height - 8);
        string rules = def.RulesText;
        int dot = 2;
        int needFlavor = def.IsToken ? 0 : 3 * PixelFont.LineHeight(1);
        if (d.Font.Wrap(rules, text.Width, 2).Count * PixelFont.LineHeight(2) > text.Height - needFlavor) dot = 1;
        d.Font.DrawWrapped(d.Sb, rules, text, Gx.Ink, dot);
        if (!def.IsToken)
        {
            var fl = d.Font.Wrap(def.Flavor, text.Width, 1);
            int y = text.Bottom - fl.Count * PixelFont.LineHeight(1);
            foreach (var l in fl) { d.Text(l, new Vector2(text.X, y), Gx.Dim, 1); y += PixelFont.LineHeight(1); }
        }
        // Stats
        if (def.IsCreatureLike)
        {
            int atk = def.Attack, hp = def.Health; var ac = new Color(220, 120, 40); var hc = new Color(200, 50, 60);
            if (card is not null && g is not null && card.Zone == Zone.Battlefield)
            {
                atk = g.EffAttack(card); hp = g.RemainingHealth(card);
            }
            StatBadge(d, new Vector2(r.X + 26, r.Bottom - 26), 20, atk, ac, Color.White, 3);
            StatBadge(d, new Vector2(r.Right - 26, r.Bottom - 26), 20, hp, hc, Color.White, 3);
            d.TextC("ATK", new Rectangle(r.X + 50, r.Bottom - 40, 40, 14), Gx.Dim, 1);
            d.TextC("HP", new Rectangle(r.Right - 90, r.Bottom - 40, 40, 14), Gx.Dim, 1);
        }
        d.TextC(def.Faction.Title() + (def.Rarity >= Rarity.Rare ? " - " + def.Rarity : ""), new Rectangle(r.X + 40, r.Bottom - 28, r.Width - 80, 20), fc, 1);
    }

    /// <summary>Compact card used on the board, in hand and in deck-builder grids.</summary>
    public static void Compact(Gx d, CardDef def, Rectangle r, CardFlags flags = CardFlags.None, Card? card = null, GameEngine? g = null)
    {
        var fc = Gx.FactionColor(def.Faction);
        bool dim = (flags & CardFlags.Dim) != 0;
        var fill = Gx.FactionDark(def.Faction);
        var border = fc;
        if ((flags & CardFlags.Selected) != 0) border = Color.White;
        if ((flags & CardFlags.Attacking) != 0) border = new Color(255, 90, 70);
        if ((flags & CardFlags.Target) != 0) border = Gx.Gold;
        if ((flags & CardFlags.Blocker) != 0) border = new Color(90, 200, 255);
        if ((flags & CardFlags.Playable) != 0 && border == fc) border = Color.Lerp(fc, Color.White, 0.5f);

        // Glow behind highlighted cards.
        if ((flags & (CardFlags.Selected | CardFlags.Target | CardFlags.Attacking | CardFlags.Blocker)) != 0)
            d.GlowAt(new Vector2(r.Center.X, r.Center.Y), MathF.Max(r.Width, r.Height) * 0.75f, border * 0.5f);

        if (d.IsFancy)
        {
            bool hover = (flags & CardFlags.Hover) != 0;
            if (hover) border = Color.Lerp(border, Gx.Ink, 0.44f);
            d.Fancy.Panel(r, border, Color.Lerp(FancyVisual.Surface, fc, hover ? 0.24f : 0.10f));
        }
        else
        {
            d.Panel(r, fill, border, 4);
            d.Border(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), (flags & (CardFlags.Selected | CardFlags.Target | CardFlags.Attacking | CardFlags.Blocker)) != 0 ? 2 : 1, border);
        }

        int w = r.Width;
        int cost = card is not null && g is not null ? g.CostOf(card.Controller, card) : def.Cost;
        // Name strip
        var strip = new Rectangle(r.X + 4, r.Y + 4, w - 8, 16);
        d.Rect(strip, new Color(0, 0, 0, 130));
        int nameDot = 1;
        int nameX = strip.X + (def.Cost >= 0 && !def.IsToken ? 22 : 3);
        d.Text(d.Font.Truncate(def.Name, strip.Right - nameX - 2, nameDot), new Vector2(nameX, strip.Y + 4), Gx.Ink, nameDot);
        if (!def.IsToken) CostGem(d, new Vector2(strip.X + 10, strip.Y + 8), 10, cost, fc, 1);

        // Art
        int artH = (int)(r.Height * (r.Height > 185 ? 0.38f : 0.42f));
        var art = new Rectangle(r.X + 5, strip.Bottom + 3, w - 10, artH);
        CardArt.Paint(d, def, art);

        // Text area
        int ty = art.Bottom + 3;
        int bottomPad = def.IsCreatureLike ? 30 : 16;
        var tb = new Rectangle(r.X + 5, ty, w - 10, r.Bottom - ty - bottomPad);
        if (tb.Height > 8)
        {
            d.Rect(tb, new Color(0, 0, 0, 70));
            string body = r.Height > 185 ? def.RulesText : KeywordLine(def);
            if (body.Length == 0 && r.Height <= 185) body = def.Abilities.Count > 0 ? "Has abilities" : "";
            if (r.Height <= 185 && body.Length > 0) d.Font.DrawWrapped(d.Sb, body, new Rectangle(tb.X + 3, tb.Y + 3, tb.Width - 6, tb.Height - 4), Gx.Ink, 1, 2);
            else if (body.Length > 0) d.Font.DrawWrapped(d.Sb, body, new Rectangle(tb.X + 3, tb.Y + 3, tb.Width - 6, tb.Height - 4), Gx.Ink, 1, tb.Height / 10);
            else d.Text(d.Font.Truncate(TypeLine(def), tb.Width - 6, 1), new Vector2(tb.X + 3, tb.Y + 3), Gx.Dim, 1);
        }
        d.Disc(new Vector2(r.Right - 9, r.Y + 28 + artH - 6), 3, Gx.RarityColor(def.Rarity));

        // Bottom: type + stats
        if (def.IsCreatureLike)
        {
            int atk = def.Attack, hp = def.Health; var hc = new Color(200, 50, 60); var ac = new Color(220, 120, 40);
            Color atxt = Color.White, htxt = Color.White;
            if (card is not null && g is not null && card.Zone == Zone.Battlefield)
            {
                atk = g.EffAttack(card); hp = g.RemainingHealth(card);
                if (atk > def.Attack) atxt = new Color(150, 255, 150);
                if (g.EffHealth(card) > def.Health) htxt = new Color(150, 255, 150);
                if (card.Damage > 0) { hc = new Color(150, 20, 30); htxt = new Color(255, 160, 160); }
            }
            StatBadge(d, new Vector2(r.X + 16, r.Bottom - 16), 12, atk, ac, atxt, 2);
            StatBadge(d, new Vector2(r.Right - 16, r.Bottom - 16), 12, hp, hc, htxt, 2);
            string status = "";
            if (card is not null && g is not null && card.Zone == Zone.Battlefield)
            {
                if (card.Frozen) status = "FROZEN";
                else if (card.Exhausted) status = "TIRED";
                else if (card.EnteredTurn == g.TurnNumber && !g.HasKw(card, Keyword.Swift)) status = "SICK";
            }
            if (status.Length == 0 && card?.Zone == Zone.Battlefield && !card.BarrierUsed && g!.HasKw(card, Keyword.Barrier)) status = "WARDED";
            var tag = status.Length > 0 ? status : def.Type == CardType.Champion ? "CHAMPION" : "";
            if (d.IsFancy && d.Font.Measure(tag, 1) > w - 60)
                tag = status.Length == 0 ? "CHAMP" : d.Font.Truncate(tag, w - 60, 1);
            d.TextC(tag, new Rectangle(r.X + 30, r.Bottom - 20, w - 60, 14), status.Length > 0 ? Gx.Gold : Gx.Dim, 1);
        }
        else
        {
            d.TextC(def.Type.ToString().ToUpperInvariant(), new Rectangle(r.X + 4, r.Bottom - 16, w - 8, 12), fc, 1);
        }

        if (dim) d.Rect(r, new Color(0, 0, 0, 120));
    }

    private static string KeywordLine(CardDef def)
    {
        var kws = RulesText.Flags(def.Keywords).Select(k => k.ToString()).ToList();
        if (def.Overload > 0) kws.Add("Overload");
        if (kws.Count == 0 && def.Type != CardType.Creature && def.Type != CardType.Champion)
            return def.RulesText.Length > 36 ? def.RulesText[..34] + ".." : def.RulesText;
        return string.Join(" ", kws);
    }
}

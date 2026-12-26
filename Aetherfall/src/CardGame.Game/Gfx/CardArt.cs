using CardGame.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Aetherfall.Client.Gfx;

/// <summary>Procedural, fully original card art: seeded shape collages plus a faction glyph. No external assets.</summary>
public static class CardArt
{
    private static uint Hash(string s)
    {
        uint h = 2166136261;
        foreach (var c in s) { h ^= c; h *= 16777619; }
        return h;
    }

    private sealed class Seeded(uint s)
    {
        private uint _s = s == 0 ? 1 : s;
        public float Next() { _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5; return (_s & 0xFFFFFF) / (float)0x1000000; }
    }

    public static void Glyph(Gx d, Faction f, Vector2 c, float size, Color col)
    {
        float s = size;
        switch (f)
        {
            case Faction.Cinderborn: // flame
                d.Disc(c + new Vector2(0, s * 0.18f), s * 0.34f, col);
                d.Tri(c + new Vector2(0, -s * 0.12f), s * 0.8f, 0, col);
                d.Tri(c + new Vector2(s * 0.18f, s * 0.05f), s * 0.42f, 0.3f, col);
                d.Tri(c + new Vector2(-s * 0.2f, s * 0.08f), s * 0.36f, -0.35f, col);
                break;
            case Faction.Tidecallers: // wave
                for (int row = 0; row < 3; row++)
                    for (int i = -6; i <= 6; i++)
                    {
                        float x = i / 6f * s * 0.5f;
                        float y = MathF.Sin(i * 0.9f + row) * s * 0.07f + (row - 1) * s * 0.26f;
                        d.Disc(c + new Vector2(x, y), s * 0.07f, col);
                    }
                break;
            case Faction.Thornwild: // leaf
                d.Dia(c, s * 0.9f, 0.6f, col);
                d.Line(c + new Vector2(-s * 0.32f, s * 0.32f), c + new Vector2(s * 0.3f, -s * 0.3f), MathF.Max(1, s * 0.04f), new Color(0, 0, 0, 120));
                break;
            case Faction.Gravesong: // crescent moon
                d.Disc(c, s * 0.42f, col);
                d.Disc(c + new Vector2(s * 0.18f, -s * 0.06f), s * 0.36f, new Color(18, 12, 26));
                break;
            case Faction.Sunforged: // sun
                d.Disc(c, s * 0.26f, col);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * MathF.PI / 4;
                    d.Tri(c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * s * 0.4f, s * 0.26f, a + MathF.PI / 2, col);
                }
                break;
            default: // unbound star
                d.Dia(c, s * 0.9f, 0, col);
                d.Dia(c, s * 0.9f, MathF.PI / 4, col);
                break;
        }
    }

    /// <summary>Draws the art box for a card definition into <paramref name="r"/>.</summary>
    public static void Paint(Gx d, CardDef def, Rectangle r)
    {
        if (d.IsFancy && d.Fancy.PaintCard(def, r, Hash(def.Id))) return;

        var fc = Gx.FactionColor(def.Faction);
        var dark = Gx.FactionDark(def.Faction);
        var rnd = new Seeded(Hash(def.Id));
        // Sky gradient (3 bands).
        d.Rect(r, Color.Lerp(dark, Color.Black, 0.35f));
        d.Rect(new Rectangle(r.X, r.Y + r.Height / 3, r.Width, r.Height / 3), Color.Lerp(dark, fc, 0.18f));
        d.Rect(new Rectangle(r.X, r.Y + r.Height * 2 / 3, r.Width, r.Height - r.Height * 2 / 3), Color.Lerp(dark, fc, 0.34f));
        var center = new Vector2(r.Center.X, r.Center.Y);
        // Hollowmoon in the background.
        d.Disc(new Vector2(r.X + r.Width * (0.2f + 0.6f * rnd.Next()), r.Y + r.Height * 0.25f), r.Height * 0.16f, new Color(240, 236, 220, 60));
        // Scattered shapes.
        int shapes = 5 + (int)(rnd.Next() * 4);
        for (int i = 0; i < shapes; i++)
        {
            var p = new Vector2(r.X + rnd.Next() * r.Width, r.Y + rnd.Next() * r.Height);
            float sz = r.Height * (0.18f + rnd.Next() * 0.4f);
            var col = Color.Lerp(fc, Color.White, rnd.Next() * 0.35f) * (0.12f + rnd.Next() * 0.25f);
            switch ((int)(rnd.Next() * 3))
            {
                case 0: d.Disc(p, sz * 0.5f, col); break;
                case 1: d.Tri(p, sz, rnd.Next() * MathF.Tau, col); break;
                default: d.Dia(p, sz, rnd.Next() * MathF.Tau, col); break;
            }
        }
        // Ground silhouette for creatures; sparkle for spells; frame for others.
        switch (def.Type)
        {
            case CardType.Creature or CardType.Champion:
                d.GlowAt(center, r.Height * 0.6f, fc * 0.45f);
                Glyph(d, def.Faction, center, MathF.Min(r.Width, r.Height) * 0.78f, Color.Lerp(fc, Color.White, 0.25f) * 0.9f);
                if (def.Type == CardType.Champion) d.RingAt(center, r.Height * 0.46f, Draw_Gold);
                break;
            case CardType.Spell or CardType.Reaction:
                d.GlowAt(center, r.Height * 0.8f, fc * 0.55f);
                for (int i = 0; i < 6; i++)
                    d.Tri(center + new Vector2(MathF.Cos(i * 1.05f), MathF.Sin(i * 1.05f)) * r.Height * 0.28f, r.Height * 0.3f, i * 1.05f + MathF.PI / 2, fc * 0.65f);
                Glyph(d, def.Faction, center, MathF.Min(r.Width, r.Height) * 0.5f, Color.White * 0.9f);
                break;
            default:
                d.Rect(new Rectangle(r.X + r.Width / 5, r.Y + r.Height / 6, r.Width * 3 / 5, r.Height * 2 / 3), new Color(0, 0, 0, 70));
                Glyph(d, def.Faction, center, MathF.Min(r.Width, r.Height) * 0.62f, Color.Lerp(fc, Color.White, 0.3f));
                if (def.Type == CardType.Location) d.Rect(new Rectangle(r.X, r.Bottom - r.Height / 5, r.Width, r.Height / 5), new Color(0, 0, 0, 90));
                break;
        }
        d.Border(r, 1, Color.Black * 0.8f);
    }

    private static readonly Color Draw_Gold = new(240, 200, 90, 200);
}

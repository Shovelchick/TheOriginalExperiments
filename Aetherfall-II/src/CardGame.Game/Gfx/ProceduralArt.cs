using CardGame.Core;
using Microsoft.Xna.Framework;

namespace Aetherfall.Client.Gfx;

/// <summary>
/// Procedural mode's card art: an animated vector scene built only from primitives. Each card gets its own sky,
/// ridge line and emblem, seeded by its id, with an emblem chosen by what the card actually is.
/// </summary>
internal static class ProceduralArt
{
    private sealed class Seeded(uint s)
    {
        private uint _s = s == 0 ? 1 : s;
        public float Next() { _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5; return (_s & 0xFFFFFF) / (float)0x1000000; }
        public int Int(int n) => (int)(Next() * n);
    }

    public static void Paint(Gx d, CardDef def, Rectangle r, uint hash)
    {
        var fc = Gx.FactionColor(def.Faction);
        var dark = Gx.FactionDark(def.Faction);
        var rnd = new Seeded(hash);
        float t = d.Time + (hash % 1000) * 0.01f;
        var center = new Vector2(r.Center.X, r.Y + r.Height * 0.46f);
        float unit = MathF.Min(r.Width, r.Height);

        // Sky gradient.
        const int bands = 14;
        for (int i = 0; i < bands; i++)
        {
            int y0 = r.Y + i * r.Height / bands, y1 = r.Y + (i + 1) * r.Height / bands;
            d.Rect(new Rectangle(r.X, y0, r.Width, y1 - y0), Color.Lerp(Color.Lerp(dark, Color.Black, 0.55f), Color.Lerp(dark, fc, 0.55f), i / (bands - 1f)));
        }
        // Twinkling stars.
        for (int i = 0; i < 14; i++)
        {
            var p = new Vector2(r.X + 2 + rnd.Next() * (r.Width - 4), r.Y + 2 + rnd.Next() * r.Height * 0.6f);
            float tw = 0.5f + 0.5f * MathF.Sin(t * (1 + rnd.Next() * 2) + i);
            d.Rect(new Rectangle((int)p.X, (int)p.Y, 1, 1), Color.White * (0.2f + 0.7f * tw));
        }
        // The cracked moon.
        var moon = new Vector2(r.X + r.Width * (rnd.Next() < 0.5f ? 0.2f : 0.8f), r.Y + r.Height * 0.24f);
        float mr = unit * (0.11f + rnd.Next() * 0.07f);
        d.GlowAt(moon, mr * 2.4f, new Color(230, 225, 255) * 0.18f);
        d.Disc(moon, mr, new Color(214, 210, 232) * 0.55f);
        d.Line(moon + new Vector2(-mr * 0.8f, -mr * 0.2f), moon + new Vector2(mr * 0.1f, mr * 0.15f), 1, dark);
        d.Line(moon + new Vector2(mr * 0.1f, mr * 0.15f), moon + new Vector2(mr * 0.4f, mr * 0.8f), 1, dark);
        // Turning sacred-geometry rings behind the subject.
        int sides = 3 + rnd.Int(5);
        for (int ring = 0; ring < 2; ring++)
        {
            float rad = unit * (0.34f + ring * 0.1f);
            float a0 = t * (ring == 0 ? 0.35f : -0.22f);
            for (int i = 0; i < sides; i++)
                d.Line(Polar(center, a0 + i * MathF.Tau / sides, rad), Polar(center, a0 + (i + 1) * MathF.Tau / sides, rad), 1, Color.Lerp(fc, Color.White, 0.4f) * (0.45f - ring * 0.2f));
        }
        // Two ridge lines.
        for (int layer = 0; layer < 2; layer++)
        {
            float baseY = r.Y + r.Height * (0.72f + layer * 0.14f);
            float phase = rnd.Next() * 9, freq = 0.035f + rnd.Next() * 0.05f;
            var col = Color.Lerp(dark, Color.Black, 0.35f + layer * 0.35f);
            for (int x = 0; x < r.Width; x += 2)
            {
                float y = baseY + MathF.Sin(x * freq + phase) * r.Height * 0.07f + MathF.Sin(x * freq * 2.7f + phase * 2) * r.Height * 0.035f;
                int top = Math.Min((int)y, r.Bottom);
                d.Rect(new Rectangle(r.X + x, top, Math.Min(2, r.Width - x), r.Bottom - top), col);
            }
        }

        float bob = MathF.Sin(t * 1.6f) * unit * 0.02f;
        var c = center + new Vector2(0, bob);
        var ink = Color.Lerp(fc, Color.White, 0.55f);
        d.GlowAt(c, unit * 0.46f, fc * (0.45f + 0.12f * MathF.Sin(t * 2.3f)));
        Emblem(d, def, c, unit * 0.58f, ink, dark, t, rnd);

        // Rising motes.
        for (int i = 0; i < 7; i++)
        {
            float k = (t * (0.12f + rnd.Next() * 0.2f) + rnd.Next()) % 1;
            var p = new Vector2(r.X + 3 + rnd.Next() * (r.Width - 6), r.Bottom - 3 - k * (r.Height - 6));
            d.Dia(p, 3 + rnd.Next() * 3, MathHelper.PiOver4, ink * (1 - k));
        }
        if (def.Type == CardType.Champion)
            for (int i = 0; i < 10; i++)
                d.Dia(Polar(c, t * 0.6f + i * MathF.Tau / 10, unit * 0.4f), 5, 0, Gx.Gold);
        d.Border(r, 1, Color.Black * 0.8f);
    }

    private static Vector2 Polar(Vector2 c, float angle, float radius) => c + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;

    private static void Emblem(Gx d, CardDef def, Vector2 c, float s, Color ink, Color shade, float t, Seeded rnd)
    {
        Vector2 P(float x, float y) => c + new Vector2(x, y) * s;
        void L(float x0, float y0, float x1, float y1, float w, Color col) => d.Line(P(x0, y0), P(x1, y1), MathF.Max(1, w * s), col);
        void Eyes(float y, float gap) { d.GlowAt(P(-gap, y), s * 0.09f, Color.White); d.GlowAt(P(gap, y), s * 0.09f, Color.White); }

        switch (def.Type)
        {
            case CardType.Spell or CardType.Reaction:
                for (int arm = 0; arm < 3; arm++)
                    for (int i = 0; i < 14; i++)
                    {
                        float k = i / 14f;
                        d.Dia(Polar(c, t * 1.4f + arm * MathF.Tau / 3 + k * 3.4f, s * (0.08f + k * 0.45f)), s * 0.13f * (1 - k * 0.6f), k * 4, ink * (1 - k * 0.55f));
                    }
                if (def.Type == CardType.Reaction) { L(-0.3f, -0.3f, 0.3f, 0.3f, 0.04f, Color.White); L(0.3f, -0.3f, -0.3f, 0.3f, 0.04f, Color.White); }
                CardArt.Glyph(d, def.Faction, c, s * 0.34f, Color.White);
                return;
            case CardType.Relic:
                d.Dia(c, s * 0.82f, 0, ink); d.Dia(c, s * 0.6f, 0, shade);
                for (int i = 0; i < 4; i++) d.Dia(Polar(c, t * 0.8f + i * MathHelper.PiOver2, s * 0.44f), s * 0.11f, t, Color.White * 0.85f);
                CardArt.Glyph(d, def.Faction, c, s * 0.36f, Color.Lerp(ink, Color.White, 0.3f));
                return;
            case CardType.Location:
                for (int i = -2; i <= 2; i++)
                {
                    float h = 0.3f + rnd.Next() * 0.3f + (i == 0 ? 0.18f : 0);
                    d.Rect(new Rectangle((int)P(i * 0.2f - 0.07f, 0.42f - h).X, (int)P(0, 0.42f - h).Y, (int)(s * 0.14f), (int)(s * h)), shade);
                    d.Tri(P(i * 0.2f, 0.42f - h - 0.07f), s * 0.17f, 0, ink);
                    d.Rect(new Rectangle((int)P(i * 0.2f - 0.02f, 0).X, (int)P(0, 0.44f - h).Y + 4, Math.Max(2, (int)(s * 0.04f)), Math.Max(2, (int)(s * 0.07f))), Color.White * 0.8f);
                }
                CardArt.Glyph(d, def.Faction, P(0, -0.42f), s * 0.22f, ink);
                return;
        }

        string sub = def.Subtype;
        if (sub is "Drake" or "Wyrm" or "Bird" or "Gryphon" or "Seraph" or "Phoenix")
        {
            float flap = MathF.Sin(t * 3) * 0.12f;
            for (int i = 0; i < 6; i++)
            {
                float x = 0.1f + i * 0.085f;
                L(-0.05f, -0.02f, -x, -0.3f + i * 0.045f - flap * (i / 6f + 0.4f), 0.03f, ink);
                L(0.05f, -0.02f, x, -0.3f + i * 0.045f - flap * (i / 6f + 0.4f), 0.03f, ink);
            }
            L(0, -0.2f, 0, 0.2f, 0.1f, ink);
            d.Dia(P(0, -0.26f), s * 0.22f, 0, ink);
            for (int i = 0; i < 8; i++) d.Disc(P(MathF.Sin(t * 2 + i * 0.6f) * 0.07f, 0.2f + i * 0.035f), s * (0.04f - i * 0.004f), ink);
            Eyes(-0.27f, 0.045f);
        }
        else if (sub is "Serpent" or "Leviathan" or "Fish")
        {
            for (int i = 26; i >= 0; i--)
            {
                float k = i / 26f;
                var p = P(MathF.Sin(k * 7 + t * 1.5f) * 0.28f * k, -0.3f + k * 0.72f);
                d.Disc(p, s * (0.12f * (1 - k * 0.8f)), Color.Lerp(ink, shade, k * 0.6f));
                if (i % 3 == 0) d.Tri(p + new Vector2(s * 0.09f * (1 - k), 0), s * 0.09f * (1 - k), MathHelper.PiOver2, ink);
            }
            Eyes(-0.32f, 0.05f);
        }
        else if (sub is "Hound" or "Beast" or "Riftling")
        {
            d.Disc(P(0, 0.06f), s * 0.25f, ink); d.Disc(P(0, -0.1f), s * 0.18f, ink);
            d.Tri(P(-0.16f, -0.3f), s * 0.22f, -0.35f, ink); d.Tri(P(0.16f, -0.3f), s * 0.22f, 0.35f, ink);
            for (int i = -1; i <= 1; i += 2) { L(i * 0.14f, 0.2f, i * 0.2f, 0.44f, 0.07f, ink); L(i * 0.06f, 0.24f, i * 0.07f, 0.44f, 0.06f, ink); }
            Eyes(-0.13f, 0.07f);
            d.Tri(P(0, -0.01f), s * 0.09f, MathHelper.Pi, shade);
        }
        else if (sub is "Insect" or "Spider")
        {
            for (int i = 0; i < 4; i++)
                for (int side = -1; side <= 1; side += 2)
                {
                    float wig = MathF.Sin(t * 4 + i) * 0.03f;
                    L(side * 0.08f, -0.1f + i * 0.08f, side * 0.34f, -0.26f + i * 0.14f + wig, 0.03f, ink);
                    L(side * 0.34f, -0.26f + i * 0.14f + wig, side * 0.42f, -0.06f + i * 0.14f, 0.025f, ink);
                }
            d.Disc(P(0, 0.1f), s * 0.18f, ink); d.Disc(P(0, -0.13f), s * 0.12f, ink);
            Eyes(-0.15f, 0.045f);
        }
        else if (sub is "Plant" or "Treant" or "Dryad" or "Druid" or "Grovemother")
        {
            L(0, 0.45f, 0, -0.1f, 0.14f, shade);
            L(0, 0.45f, 0, -0.1f, 0.06f, ink);
            for (int i = 0; i < 16; i++)
            {
                float a = -MathHelper.Pi + i / 15f * MathHelper.Pi;
                float len = 0.22f + rnd.Next() * 0.18f;
                float sway = MathF.Sin(t + i) * 0.02f;
                var end = new Vector2(MathF.Cos(a) * len + sway, -0.1f + MathF.Sin(a) * len);
                L(0, -0.05f, end.X, end.Y, 0.022f, ink);
                d.Dia(P(end.X, end.Y), s * 0.13f, a, Color.Lerp(ink, Color.White, rnd.Next() * 0.5f));
            }
            Eyes(0.05f, 0.04f);
        }
        else if (sub is "Eye" or "Horror" or "Spirit" or "Wraith" or "Banshee" or "Lich" or "Queen" or "Titan")
        {
            for (int i = 0; i < 9; i++)
            {
                var prev = P((i - 4) * 0.055f, 0.02f);
                for (int j = 1; j <= 7; j++)
                {
                    var next = P((i - 4) * (0.055f + j * 0.011f) + MathF.Sin(t * 2 + i + j * 0.7f) * 0.03f, 0.02f + j * 0.065f);
                    d.Line(prev, next, MathF.Max(1, s * 0.035f * (1 - j / 9f)), ink * (1 - j / 10f));
                    prev = next;
                }
            }
            d.Disc(P(0, -0.1f), s * 0.25f, ink); d.Disc(P(0, -0.1f), s * 0.17f, shade);
            d.Disc(P(MathF.Sin(t * 0.9f) * 0.05f, -0.1f), s * 0.08f, Color.White);
            d.Disc(P(MathF.Sin(t * 0.9f) * 0.05f, -0.1f), s * 0.03f, shade);
            if (sub is "Queen" or "Titan" or "Lich")
                for (int i = -2; i <= 2; i++) d.Tri(P(i * 0.11f, -0.39f + MathF.Abs(i) * 0.04f), s * 0.14f, i * 0.2f, Gx.Gold);
        }
        else if (sub is "Golem" or "Giant" or "Construct" or "Elemental")
        {
            d.Rect(Box(P(-0.22f, -0.14f), s * 0.44f, s * 0.38f), ink);
            d.Dia(P(0, -0.28f), s * 0.24f, MathHelper.PiOver4, ink);
            for (int i = -1; i <= 1; i += 2)
            {
                float lift = MathF.Sin(t * 1.7f + i) * 0.03f;
                d.Rect(Box(P(i < 0 ? -0.4f : 0.26f, -0.1f + lift), s * 0.14f, s * 0.36f), ink);
                d.Rect(Box(P(i < 0 ? -0.18f : 0.05f, 0.26f), s * 0.13f, s * 0.19f), ink);
            }
            d.Dia(P(0, 0.04f), s * 0.17f, t, Color.White);
            Eyes(-0.29f, 0.05f);
        }
        else
        {
            // Humanoid: cloak, head, and a weapon chosen by calling.
            d.Tri(P(0, 0.14f), s * 0.6f, 0, ink);
            d.Disc(P(0, -0.24f), s * 0.12f, ink);
            L(-0.2f, -0.06f, 0.2f, -0.06f, 0.07f, ink);
            if (sub is "Mage" or "Shaman" or "Seer" or "Necromancer" or "Cleric" or "Acolyte" or "Scholar" or "Cultist" or "Herald" or "Tideweaver" or "Pyromancer")
            {
                L(0.3f, -0.34f, 0.24f, 0.42f, 0.03f, Color.Lerp(ink, Color.White, 0.3f));
                d.GlowAt(P(0.3f, -0.36f), s * (0.16f + 0.03f * MathF.Sin(t * 5)), Color.White);
                d.Dia(P(0.3f, -0.36f), s * 0.1f, t, Color.White);
            }
            else
            {
                L(0.18f, -0.04f, 0.42f, -0.4f, 0.05f, Color.White);
                L(0.14f, -0.12f, 0.28f, -0.02f, 0.04f, Gx.Gold);
                if (sub is "Knight" or "Paragon" or "Sentinel" or "Captain" or "Squire" or "Dwarf")
                { d.Disc(P(-0.24f, 0.07f), s * 0.15f, shade); d.RingAt(P(-0.24f, 0.07f), s * 0.15f, Color.White * 0.8f); }
            }
            Eyes(-0.25f, 0.038f);
        }

        static Rectangle Box(Vector2 p, float w, float h) => new((int)p.X, (int)p.Y, (int)w, (int)h);
    }
}

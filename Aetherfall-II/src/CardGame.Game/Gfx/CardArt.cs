using CardGame.Core;
using Microsoft.Xna.Framework;

namespace Aetherfall.Client.Gfx;

/// <summary>Faction glyphs and the card art entry point.</summary>
public static class CardArt
{
    private static uint Hash(string s)
    {
        uint h = 2166136261;
        foreach (var c in s) { h ^= c; h *= 16777619; }
        return h;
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
            case Faction.Riftborn: // an eye in a crack
                d.Dia(c, s * 0.95f, 0, col);
                d.Disc(c, s * 0.2f, new Color(18, 8, 30));
                d.Disc(c, s * 0.09f, col);
                d.Line(c + new Vector2(0, -s * 0.48f), c + new Vector2(0, -s * 0.2f), MathF.Max(1, s * 0.05f), new Color(18, 8, 30));
                d.Line(c + new Vector2(0, s * 0.2f), c + new Vector2(0, s * 0.48f), MathF.Max(1, s * 0.05f), new Color(18, 8, 30));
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
        if (d.IsFancy && d.Art.Paint(def, r, Hash(def.Id))) return;
        ProceduralArt.Paint(d, def, r, Hash(def.Id));
    }
}

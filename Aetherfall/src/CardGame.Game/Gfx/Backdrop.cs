using Microsoft.Xna.Framework;

namespace Aetherfall.Client.Gfx;

/// <summary>Animated night sky with the broken Hollowmoon and drifting shards.</summary>
public static class Backdrop
{
    private static float _t;

    public static void Update(float dt) => _t += dt;

    public static void Paint(Gx d, float dim = 1f)
    {
        const int W = App.VW, H = App.VH;
        // Vertical gradient bands.
        for (int i = 0; i < 12; i++)
        {
            float k = i / 11f;
            var c = Color.Lerp(new Color(10, 10, 26), new Color(34, 22, 56), k);
            d.Rect(new Rectangle(0, i * H / 12, W, H / 12 + 1), c * dim);
        }
        // Stars.
        var rnd = new Random(7);
        for (int i = 0; i < 140; i++)
        {
            float x = rnd.Next(W), y = rnd.Next(H);
            float tw = 0.5f + 0.5f * MathF.Sin(_t * (0.5f + rnd.NextSingle()) + i);
            d.Rect(new Rectangle((int)x, (int)y, i % 7 == 0 ? 2 : 1, i % 7 == 0 ? 2 : 1), new Color(220, 220, 255) * (0.15f + 0.4f * tw) * dim);
        }
        // Hollowmoon: a cracked disc.
        var m = new Vector2(W * 0.82f, H * 0.2f);
        d.GlowAt(m, 240, new Color(180, 170, 230) * 0.18f * dim);
        d.Disc(m, 92, new Color(206, 202, 226) * dim);
        d.Disc(m + new Vector2(18, -10), 84, new Color(176, 170, 206) * dim);
        d.Line(m + new Vector2(-70, -30), m + new Vector2(10, 20), 3, new Color(30, 22, 52) * dim);
        d.Line(m + new Vector2(10, 20), m + new Vector2(60, 70), 3, new Color(30, 22, 52) * dim);
        d.Line(m + new Vector2(10, 20), m + new Vector2(-10, 80), 2, new Color(30, 22, 52) * dim);
        // Falling shards.
        for (int i = 0; i < 18; i++)
        {
            float sp = 25 + (i * 37 % 60);
            float x = (i * 211 % W) + MathF.Sin(_t * 0.4f + i) * 20;
            float y = (_t * sp + i * 97) % (H + 60) - 30;
            var col = Gx.FactionColor((CardGame.Core.Faction)(1 + i % 5));
            d.Dia(new Vector2(x, y), 10 + i % 4 * 4, _t * 0.5f + i, col * 0.35f * dim);
        }
        // Dark foreground hills.
        for (int i = 0; i < 9; i++)
        {
            float x = i * 220 - 40;
            d.Tri(new Vector2(x + 110, H - 40 + (i % 3) * 8), 340 + (i % 4) * 40, 0, new Color(8, 8, 18) * dim);
        }
        d.Rect(new Rectangle(0, H - 28, W, 28), new Color(8, 8, 18) * dim);
    }
}

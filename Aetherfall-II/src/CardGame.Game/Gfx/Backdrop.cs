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
        // Aurora ribbons from the waking shards.
        for (int band = 0; band < 3; band++)
        {
            var tint = band == 0 ? new Color(60, 220, 210) : band == 1 ? new Color(210, 70, 200) : new Color(100, 110, 240);
            for (int x = 0; x < W; x += 16)
            {
                float y = 150 + band * 95 + MathF.Sin(x * 0.006f + _t * 0.35f + band * 2) * 55 + MathF.Sin(x * 0.017f - _t * 0.5f) * 18;
                float h = 34 + 22 * MathF.Sin(x * 0.011f + _t * 0.8f + band);
                for (int k = 0; k < 4; k++)
                    d.Rect(new Rectangle(x, (int)(y + k * h / 4), 14, (int)(h / 4) + 1), tint * ((0.075f - k * 0.016f) * dim));
            }
        }
        // Constellations.
        var sky = new Random(19);
        for (int c = 0; c < 6; c++)
        {
            var p = new Vector2(120 + c * 250 + sky.Next(-60, 60), 80 + sky.Next(0, 220));
            for (int i = 0; i < 5; i++)
            {
                var next = p + new Vector2(sky.Next(-55, 70), sky.Next(-45, 55));
                d.Line(p, next, 1, new Color(150, 170, 230) * (0.16f * dim));
                d.Dia(next, 6, 0, Color.White * ((0.3f + 0.2f * MathF.Sin(_t * 2 + c + i)) * dim));
                p = next;
            }
        }
        // Hollowmoon: a cracked disc.
        var m = new Vector2(W * 0.82f, H * 0.2f);
        d.GlowAt(m, 240, new Color(180, 170, 230) * 0.18f * dim);
        d.Disc(m, 92, new Color(128, 122, 166) * dim);
        d.Disc(m + new Vector2(-7, -6), 82, new Color(186, 181, 214) * dim);
        foreach (var (x, y, r) in new[] { (-38f, -34f, 17f), (36f, -42f, 9f), (-48f, 26f, 11f), (42f, 30f, 20f), (-6f, 56f, 8f), (8f, -60f, 6f) })
        {
            d.Disc(m + new Vector2(x, y), r, new Color(140, 134, 178) * dim);
            d.Disc(m + new Vector2(x + 2, y + 2), r * 0.76f, new Color(162, 156, 198) * dim);
        }
        // Jagged seams that light up as the moon stirs.
        float pulse = 0.55f + 0.45f * MathF.Sin(_t * 1.1f);
        var seam = Color.Lerp(new Color(110, 240, 230), new Color(236, 90, 214), 0.5f + 0.5f * MathF.Sin(_t * 0.6f));
        var jag = new Random(23);
        foreach (var end in new[] { new Vector2(-76, -40), new Vector2(66, 60), new Vector2(-18, 86), new Vector2(72, -44) })
        {
            var from = new Vector2(6, 8);
            var side = Vector2.Normalize(new Vector2(-(end - from).Y, (end - from).X));
            var last = m + from;
            for (int i = 1; i <= 6; i++)
            {
                var next = m + Vector2.Lerp(from, end, i / 6f) + side * (i == 6 ? 0 : jag.Next(-9, 10));
                float width = 4.5f - i * 0.55f;
                d.Line(last, next, width + 2, new Color(36, 24, 60) * dim);
                d.Line(last, next, MathF.Max(1, width - 1), seam * (pulse * dim));
                last = next;
            }
        }
        d.GlowAt(m + new Vector2(6, 8), 46, seam * (0.45f * pulse * dim));
        // Orbit rings and the pieces riding them.
        for (int ring = 0; ring < 3; ring++)
        {
            float rx = 140 + ring * 55, ry = 34 + ring * 16;
            for (int i = 0; i < 72; i += 2)
            {
                float a = i * MathF.PI / 36, b = a + MathF.PI / 36;
                d.Line(m + new Vector2(MathF.Cos(a) * rx, MathF.Sin(a) * ry), m + new Vector2(MathF.Cos(b) * rx, MathF.Sin(b) * ry), 1, new Color(170, 160, 240) * (0.22f * dim));
            }
            float o = _t * (0.5f - ring * 0.12f) + ring * 2.1f;
            d.Dia(m + new Vector2(MathF.Cos(o) * rx, MathF.Sin(o) * ry), 16, o, new Color(120, 240, 230) * (0.8f * dim));
        }
        // Falling shards.
        for (int i = 0; i < 18; i++)
        {
            float sp = 25 + (i * 37 % 60);
            float x = (i * 211 % W) + MathF.Sin(_t * 0.4f + i) * 20;
            float y = (_t * sp + i * 97) % (H + 60) - 30;
            var col = Gx.FactionColor((CardGame.Core.Faction)(1 + i % 6));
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

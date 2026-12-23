using GloomAndGlitter2.Core;
using GloomAndGlitter2.World;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GloomAndGlitter2.Art;

/// <summary>
/// The moving set dressing between the painted backdrop and the level: neon signs, mirrorballs,
/// chandeliers, lightning. Drawn in virtual-screen space with light parallax.
/// </summary>
internal static class Scenery
{
    private static float Wrap(float value, float length) => (value % length + length) % length;

    private static Color Glow(Color c, float k) => new((int)(c.R * k), (int)(c.G * k), (int)(c.B * k), 0);

    private static void Line(SpriteBatch sb, Assets a, Vector2 from, Vector2 to, Color color, float thickness)
    {
        var d = to - from;
        sb.Draw(a.Pixel, from, null, color, MathF.Atan2(d.Y, d.X), new Vector2(0, 0.5f), new Vector2(d.Length(), thickness), SpriteEffects.None, 0);
    }

    public static void Draw(SpriteBatch sb, Assets a, AreaDef area, Vector2 camera, float time)
    {
        switch (area.Scenery)
        {
            case SceneryKind.Manor: Manor(sb, a, camera, time); break;
            case SceneryKind.Neon: Neon(sb, a, camera, time); break;
            case SceneryKind.Disco: Disco(sb, a, camera, time); break;
            case SceneryKind.Ballroom: Ballroom(sb, a, camera, time); break;
            default: Citadel(sb, a, camera, time); break;
        }
    }

    private static void Manor(SpriteBatch sb, Assets a, Vector2 camera, float time)
    {
        // Paint swatches in gilt frames, hung with great seriousness.
        for (int i = 0; i < 6; i++)
        {
            int x = (int)(Wrap(i * 150 - camera.X * 0.3f, 900) - 80);
            int y = (int)(58 + (i % 3) * 20 - camera.Y * 0.1f);
            var nail = new Vector2(x + 16, y - 13);
            Line(sb, a, nail, new Vector2(x + 4, y), new Color(120, 100, 70), 0.7f);
            Line(sb, a, nail, new Vector2(x + 28, y), new Color(120, 100, 70), 0.7f);
            sb.Draw(a.Pixel, new Rectangle(x - 1, y - 1, 34, 44), new Color(20, 12, 10) * 0.8f);
            sb.Draw(a.Pixel, new Rectangle(x, y, 32, 42), new Color(150, 112, 52));
            sb.Draw(a.Pixel, new Rectangle(x + 1, y + 1, 30, 1), new Color(236, 204, 120));
            sb.Draw(a.Pixel, new Rectangle(x + 3, y + 3, 26, 36), new Color(58, 40, 22));
            foreach (var corner in new[] { new Point(0, 0), new Point(29, 0), new Point(0, 39), new Point(29, 39) })
                sb.Draw(a.Pixel, new Rectangle(x + corner.X, y + corner.Y, 3, 3), new Color(244, 214, 130));
            // three nearly identical beiges; colour keeps trying to get back in
            float leak = MathF.Max(0, MathF.Sin(time * 0.7f + i * 2.1f));
            for (int band = 0; band < 3; band++)
            {
                var beige = new Color(196 - i * 8 - band * 14, 180 - i * 7 - band * 14, 148 - i * 6 - band * 13);
                var shade = ColorUtil.Lerp(beige, ColorUtil.Rainbow(time * 0.2f + i * 0.17f + band * 0.12f), leak * 0.75f);
                sb.Draw(a.Pixel, new Rectangle(x + 4, y + 4 + band * 11, 24, 10), shade * 0.9f);
                sb.Draw(a.Pixel, new Rectangle(x + 6, y + 11 + band * 11, 9, 1), new Color(70, 58, 44) * 0.7f);
            }
        }
    }

    private static readonly string[] Signs = ["SLAY", "24H CRYPT", "BOO-TIQUE", "DRAG BRUNCH", "NO BEIGE", "LIVE! (BARELY)", "VOGUE OR PERISH"];

    private static void Neon(SpriteBatch sb, Assets a, Vector2 camera, float time)
    {
        for (int i = 0; i < 14; i++)
        {
            int x = (int)(Wrap(i * 71 - camera.X * 0.16f, 994) - 120);
            int h = 60 + i * 37 % 90;
            int top = (int)(232 - h - camera.Y * 0.05f);
            int width = 36 + i * 23 % 24;
            var stone = new Color(16, 8, 32) * 0.78f;
            sb.Draw(a.Pixel, new Rectangle(x, top, width, h + 80), stone);
            sb.Draw(a.Pixel, new Rectangle(x, top, width, 1), Glow(ColorUtil.Rainbow(i * 0.13f), 0.35f));
            if (i % 3 == 0) // a gothic spire
                for (int row = 1; row <= 24; row++)
                {
                    int w = Math.Max(1, (width - 12) * (25 - row) / 25);
                    sb.Draw(a.Pixel, new Rectangle(x + (width - w) / 2, top - row, w, 1), stone);
                }
            else // or crenellations
                for (int c = 0; c < width - 4; c += 9)
                    sb.Draw(a.Pixel, new Rectangle(x + c, top - 5, 5, 5), stone);
            for (int w = 0; w < 24; w++)
            {
                int wx = x + 5 + w % 4 * 9, wy = top + 8 + w / 4 * 11;
                if (wx + 3 > x + width || (w * 7 + i * 3) % 7 >= 2) continue;
                var light = Glow(ColorUtil.Rainbow(i * 0.13f + 0.1f), 0.45f);
                sb.Draw(a.Pixel, new Rectangle(wx, wy + 1, 3, 4), light);
                sb.Draw(a.Pixel, new Rectangle(wx + 1, wy, 1, 1), light);
            }
        }
        for (int i = 0; i < Signs.Length; i++)
        {
            float x = Wrap(i * 163 - camera.X * 0.38f, Signs.Length * 163) - 100;
            float y = 54 + i * 41 % 76 - camera.Y * 0.14f;
            var color = ColorUtil.Rainbow(i * 0.29f + 0.5f);
            // most signs hum; each one stutters now and then, out of step with the others
            float power = Wrap(time * 0.37f + i * 0.31f, 1) > 0.94f && (int)(time * 24) % 2 == 0 ? 0.2f : 1;
            var size = a.Font.Measure(Signs[i]);
            FancyArt.Disc(sb, a.Light, new Vector2(x + size.X / 2, y + 4), new Vector2(size.X * 1.9f, 46), Glow(color, 0.34f * power));
            a.Font.Draw(sb, Signs[i], new Vector2(x + 1, y), Glow(color, 0.7f * power));
            a.Font.Draw(sb, Signs[i], new Vector2(x, y), ColorUtil.Lerp(color, Color.White, 0.5f) * power);
            Line(sb, a, new Vector2(x - 4, y + 12), new Vector2(x + size.X + 4, y + 12), Glow(color, power), 1.2f);
        }
    }

    /// <summary>A faceted mirrorball with sweeping beams. Also used by the title screen.</summary>
    public static void MirrorBall(SpriteBatch sb, Assets a, Vector2 at, float radius, float time, float beams = 1)
    {
        for (int i = 0; i < 9; i++)
        {
            float angle = MathHelper.PiOver2 + MathF.Sin(time * 0.6f + i * 0.9f) * 0.5f + (i - 4) * 0.27f;
            var color = ColorUtil.Rainbow(i / 9f + time * 0.08f);
            var dir = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            FancyArt.Disc(sb, a.Light, at + dir * 160, new Vector2(330, 30), Glow(color, 0.3f * beams), angle);
        }
        Line(sb, a, new Vector2(at.X, 0), at - new Vector2(0, radius), new Color(150, 150, 170), 1);
        FancyArt.Disc(sb, a.Light, at, new Vector2(radius * 5), Glow(new Color(190, 210, 255), 0.45f));
        const int rows = 9;
        for (int r = 0; r < rows; r++)
        {
            float lat = ((r + 0.5f) / rows - 0.5f) * MathF.PI;
            float ring = MathF.Cos(lat) * radius;
            float y = at.Y + MathF.Sin(lat) * radius;
            for (int c = 0; c < 18; c++)
            {
                float lon = c * MathHelper.TwoPi / 18 + time * 0.9f;
                float depth = MathF.Cos(lon);
                if (depth <= 0) continue;
                float shine = MathF.Pow(0.5f + 0.5f * MathF.Sin(c * 2.4f + r * 1.7f + time * 3), 3);
                var color = ColorUtil.Lerp(ColorUtil.Lerp(new Color(52, 60, 96), new Color(186, 200, 230), depth),
                    ColorUtil.Rainbow(c / 18f + r * 0.07f), 0.2f + shine * 0.5f);
                color = ColorUtil.Lerp(color, Color.White, shine * 0.7f);
                sb.Draw(a.Pixel, new Vector2(at.X + MathF.Sin(lon) * ring, y), null, color, 0, new Vector2(0.5f),
                    new Vector2(MathF.Max(0.6f, ring * 0.31f * depth), radius * 2f / rows * 0.82f), SpriteEffects.None, 0);
            }
        }
    }

    private static void Disco(SpriteBatch sb, Assets a, Vector2 camera, float time)
    {
        MirrorBall(sb, a, new Vector2(240 - (camera.X * 0.12f % 620 - 310) * 0.6f, 56 - camera.Y * 0.1f), 24, time, 0.8f);
        // rippling light from the water overhead
        for (int i = 0; i < 22; i++)
        {
            float x = Wrap(i * 47 - camera.X * 0.25f + MathF.Sin(time * 0.8f + i) * 18, 520) - 20;
            float y = 20 + i * 29 % 230 + MathF.Sin(time * 1.3f + i * 2) * 6;
            FancyArt.Disc(sb, a.Light, new Vector2(x, y), new Vector2(64 + MathF.Sin(time * 2 + i) * 20, 4), Glow(new Color(90, 240, 220), 0.2f),
                MathF.Sin(time * 0.6f + i) * 0.25f);
        }
        for (int i = 0; i < 28; i++)
        {
            float x = Wrap(i * 67.3f - camera.X * 0.5f, 500) + MathF.Sin(time * 2 + i) * 3;
            float y = 280 - Wrap(time * (12 + i % 5 * 5) + i * 41, 300);
            float r = 1 + i % 3;
            for (int n = 0; n < 8; n++)
                sb.Draw(a.Pixel, new Vector2(x, y) + new Vector2(MathF.Cos(n * 0.785f), MathF.Sin(n * 0.785f)) * r, new Color(160, 250, 255) * 0.45f);
        }
    }

    private static void Ballroom(SpriteBatch sb, Assets a, Vector2 camera, float time)
    {
        var moon = new Vector2(362 - camera.X * 0.03f, 66 - camera.Y * 0.05f);
        FancyArt.Disc(sb, a.Light, moon, new Vector2(210), Glow(new Color(255, 190, 240), 0.42f));
        FancyArt.Disc(sb, a.Light, moon, new Vector2(78), new Color(255, 236, 250));
        FancyArt.Disc(sb, a.Light, moon, new Vector2(52), new Color(255, 244, 252));
        for (int i = 0; i < 5; i++)
        {
            float x = Wrap(i * 190 - camera.X * 0.42f, 950) - 140;
            float sway = MathF.Sin(time * 0.9f + i * 1.7f) * 0.07f;
            var anchor = new Vector2(x, -12 - camera.Y * 0.2f);
            var hub = anchor + new Vector2(MathF.Sin(sway), MathF.Cos(sway)) * 66;
            Line(sb, a, anchor, hub, new Color(170, 140, 90), 1);
            for (int tier = 0; tier < 2; tier++)
                for (int k = -3; k <= 3; k++)
                {
                    var tip = hub + new Vector2(k * (11 - tier * 3), tier * 13 + MathF.Abs(k) * -2);
                    // arms that dip and curl up to the candle
                    var root = hub + new Vector2(0, tier * 13);
                    var dip = Vector2.Lerp(root, tip, 0.55f) + new Vector2(0, 7);
                    Line(sb, a, root, dip, new Color(196, 164, 104), 1);
                    Line(sb, a, dip, tip, new Color(196, 164, 104), 1);
                    sb.Draw(a.Pixel, new Rectangle((int)tip.X, (int)tip.Y - 3, 1, 4), new Color(250, 236, 214));
                    float flicker = 0.75f + 0.25f * MathF.Sin(time * 9 + k * 2 + i + tier);
                    FancyArt.Disc(sb, a.Light, tip - new Vector2(0, 3), new Vector2(17), Glow(new Color(255, 190, 120), flicker * 0.75f));
                    sb.Draw(a.Pixel, tip + new Vector2(0, 2), null, ColorUtil.Rainbow(time * 0.4f + k * 0.11f + i * 0.2f), MathHelper.PiOver4,
                        new Vector2(0.5f), 2, SpriteEffects.None, 0);
                }
        }
        for (int i = 0; i < 34; i++)
        {
            float x = Wrap(i * 53.7f - camera.X * 0.6f + MathF.Sin(time + i) * 14, 500) - 10;
            float y = Wrap(time * (16 + i % 4 * 5) + i * 37, 290) - 10;
            sb.Draw(a.Pixel, new Vector2(x, y), null, new Color(255, 130, 190) * 0.65f, time * 1.5f + i, new Vector2(0.5f),
                new Vector2(3, 1 + MathF.Abs(MathF.Sin(time * 3 + i)) * 1.4f), SpriteEffects.None, 0);
        }
    }

    private static void Citadel(SpriteBatch sb, Assets a, Vector2 camera, float time)
    {
        // lightning: a strike every few seconds, in a different place each time
        float cycle = time / 5.3f;
        float since = (cycle - MathF.Floor(cycle)) * 5.3f;
        if (since < 0.35f)
        {
            var rng = new Random((int)cycle * 7919);
            float fade = 1 - since / 0.35f;
            sb.Draw(a.Pixel, new Rectangle(0, 0, 480, 270), Glow(new Color(200, 205, 255), 0.22f * fade));
            var at = new Vector2(60 + rng.Next(360), -5);
            while (at.Y < 190)
            {
                var next = at + new Vector2(rng.Next(-24, 25), rng.Next(12, 30));
                Line(sb, a, at, next, Glow(new Color(150, 160, 255), fade), 4);
                Line(sb, a, at, next, Color.White * fade, 1.4f);
                at = next;
            }
        }
        for (int i = 0; i < 5; i++)
        {
            float x = Wrap(i * 170 - camera.X * 0.34f, 850) - 90;
            int y = (int)(-8 - camera.Y * 0.14f);
            const int rows = 24, width = 24;
            for (int row = 0; row < rows; row++)
            {
                float ripple = MathF.Sin(time * 2 + row * 0.33f + i) * row * 0.11f;
                int left = (int)(x + ripple), top = y + row * 4;
                int notch = Math.Max(0, row - (rows - 5)) * 2; // swallowtail
                var cloth = new Color(112, 104, 94) * 0.9f;
                if (notch == 0)
                    sb.Draw(a.Pixel, new Rectangle(left, top, width, 4), cloth);
                else
                {
                    sb.Draw(a.Pixel, new Rectangle(left, top, width / 2 - notch, 4), cloth);
                    sb.Draw(a.Pixel, new Rectangle(left + width / 2 + notch, top, width / 2 - notch, 4), cloth);
                }
                sb.Draw(a.Pixel, new Rectangle(left + 2, top, 1, 4), new Color(196, 184, 160));
                sb.Draw(a.Pixel, new Rectangle(left + width - 3, top, 1, 4), new Color(196, 184, 160));
                // the crest of Beige: one perfectly plain diamond
                int crest = 7 - Math.Abs(row - 10);
                if (crest > 0)
                    sb.Draw(a.Pixel, new Rectangle(left + width / 2 - crest, top, crest * 2, 4), new Color(214, 200, 170));
            }
            sb.Draw(a.Pixel, new Rectangle((int)x - 4, y, width + 8, 2), new Color(160, 140, 100));
        }
    }
}

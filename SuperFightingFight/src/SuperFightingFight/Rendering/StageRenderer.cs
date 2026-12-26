using Microsoft.Xna.Framework;
using SuperFightingFight.Core;

namespace SuperFightingFight.Rendering;

/// <summary>Procedural parallax scenery for each stage, drawn in 1280x720 screen space.</summary>
public static class StageRenderer
{
    private const float Width = 1280;
    public const float Horizon = 500;

    // Stable pseudo-random value in [0, 1) for a scenery element.
    private static float Noise(int index, int salt = 0)
    {
        var x = MathF.Sin((index * 127.1f) + (salt * 311.7f)) * 43758.5453f;
        return x - MathF.Floor(x);
    }

    private static float Wrap(float value, float range) => ((value % range) + range) % range;

    public static void Draw(Canvas c, StageTheme theme, float cameraX, int time)
    {
        ArgumentNullException.ThrowIfNull(c);
        switch (theme)
        {
            case StageTheme.NeonHarbor: NeonHarbor(c, cameraX, time); break;
            case StageTheme.MapleTemple: MapleTemple(c, cameraX, time); break;
            case StageTheme.FrozenShrine: FrozenShrine(c, cameraX, time); break;
            case StageTheme.MoonCathedral: MoonCathedral(c, cameraX, time); break;
            case StageTheme.SunkenDunes: SunkenDunes(c, cameraX, time); break;
        }
    }

    private static void Sky(Canvas c, Color top, Color bottom) => c.Gradient(0, 0, Width, Horizon, top, bottom);

    private static void Floor(Canvas c, Color far, Color near, Color line, float cameraX, float spacing)
    {
        c.Gradient(0, Horizon, Width, 720 - Horizon, far, near);
        for (var y = Horizon + 14f; y < 720; y += (y - Horizon) * 0.45f)
        {
            c.Rect(0, y, Width, 2, line);
        }

        var shift = Wrap(-cameraX, spacing);
        for (var i = -8; i < (Width / spacing) + 8; i++)
        {
            var x = (i * spacing) + shift;
            c.Line(new(x, Horizon), new(640 + ((x - 640) * 2.2f), 720), 2, line);
        }
    }

    private static void Mountains(Canvas c, float cameraX, float parallax, float height, Color color, Color? snow, int salt)
    {
        for (var i = -2; i < 8; i++)
        {
            var x = (i * 250) - (cameraX * parallax) + (Noise(i, salt) * 80);
            var h = height * (0.6f + (Noise(i, salt + 1) * 0.6f));
            c.Triangle(new(x - 230, Horizon), new(x, Horizon - h), new(x + 230, Horizon), color);
            if (snow is { } cap)
            {
                c.Polygon(cap, new(x, Horizon - h), new(x + 60, Horizon - (h * 0.74f)), new(x + 20, Horizon - (h * 0.78f)), new(x - 10, Horizon - (h * 0.7f)), new(x - 60, Horizon - (h * 0.74f)));
            }
        }
    }

    private static void NeonHarbor(Canvas c, float cameraX, int time)
    {
        Sky(c, new(8, 8, 36), new(70, 30, 90));
        for (var i = 0; i < 70; i++)
        {
            c.Rect(Noise(i) * Width, Noise(i, 1) * 250, 2, 2, Color.White * (0.3f + (Noise(i, 2) * 0.5f)));
        }

        c.Circle(new(980 - (cameraX * 0.03f), 110), 46, new(240, 236, 210));
        for (var layer = 0; layer < 2; layer++)
        {
            var parallax = 0.15f + (layer * 0.2f);
            var color = layer == 0 ? new Color(30, 24, 66) : new Color(18, 14, 42);
            for (var i = -3; i < 18; i++)
            {
                var x = (i * 105) - (cameraX * parallax) + (layer * 40);
                var h = 90 + (Noise(i, layer + 3) * (layer == 0 ? 230 : 150));
                c.Rect(x, 430 - h, 88, h + 20, color);
                for (var row = 0; row < (int)(h / 22); row++)
                {
                    for (var col = 0; col < 4; col++)
                    {
                        if (Noise((i * 97) + (row * 13) + col, layer) > 0.68f)
                        {
                            c.Rect(x + 10 + (col * 19), 440 - h + (row * 22), 8, 10, new Color(255, 214, 120) * (layer == 0 ? 0.45f : 0.75f));
                        }
                    }
                }
            }
        }

        // Signs.
        ReadOnlySpan<string> signs = ["NOODLES", "ARCADE", "HOTEL", "KARAOKE"];
        for (var i = 0; i < signs.Length; i++)
        {
            var x = 80 + (i * 360) - (cameraX * 0.35f);
            var lit = (time / 40) % 7 != i;
            var color = (i % 2 == 0 ? new Color(255, 60, 160) : new Color(40, 230, 255)) * (lit ? 1 : 0.35f);
            c.Rect(x - 12, 288 + (i % 2 * 40), Canvas.Measure(signs[i], 4) + 24, 48, new Color(10, 8, 24));
            c.Frame(x - 12, 288 + (i % 2 * 40), Canvas.Measure(signs[i], 4) + 24, 48, 3, color);
            c.Text(signs[i], x, 298 + (i % 2 * 40), 4, color, false);
        }

        // Water.
        c.Gradient(0, 430, Width, 70, new(30, 26, 80), new(12, 12, 40));
        for (var i = 0; i < 60; i++)
        {
            var x = Wrap((Noise(i, 5) * 1400) - (cameraX * 0.45f) + (MathF.Sin((time * 0.03f) + i) * 14), 1400) - 60;
            c.Rect(x, 436 + (Noise(i, 6) * 58), 24 + (Noise(i, 7) * 30), 2, (i % 3 == 0 ? new Color(255, 80, 170) : new Color(90, 200, 255)) * 0.45f);
        }

        Floor(c, new(84, 56, 48), new(44, 28, 30), new(30, 18, 22), cameraX, 90);
        Crowd(c, cameraX * 0.8f, time, new(14, 10, 26), 0.9f);
        for (var i = 0; i < 90; i++)
        {
            var x = Wrap((Noise(i, 8) * Width) - (time * 3), Width);
            var y = Wrap((Noise(i, 9) * 720) + (time * 17), 720);
            c.Line(new(x, y), new(x - 4, y + 18), 1.2f, new Color(150, 180, 255) * 0.3f);
        }
    }

    private static void Crowd(Canvas c, float shift, int time, Color color, float alpha)
    {
        for (var i = -6; i < 40; i++)
        {
            var x = (i * 44) - shift + (Noise(i, 11) * 20);
            var y = 478 + (Noise(i, 12) * 14) + (MathF.Max(0, MathF.Sin((time * 0.12f) + (i * 1.7f))) * -6);
            c.Circle(new(x, y - 26), 12, color * alpha);
            c.Capsule(new(x, y - 6), new(x, y + 20), 17, 19, color * alpha);
        }
    }

    private static void MapleTemple(Canvas c, float cameraX, int time)
    {
        Sky(c, new(92, 56, 120), new(255, 160, 80));
        c.Glow(new(430 - (cameraX * 0.03f), 300), 190, 190, new Color(255, 230, 150) * 0.7f, Color.Transparent);
        c.Circle(new(430 - (cameraX * 0.03f), 300), 84, new(255, 224, 140));
        Mountains(c, cameraX, 0.1f, 230, new(120, 70, 110), null, 20);
        Mountains(c, cameraX, 0.2f, 150, new(86, 46, 80), null, 30);

        // Pagoda.
        var px = 900 - (cameraX * 0.35f);
        var wood = new Color(70, 26, 34);
        for (var i = 0; i < 4; i++)
        {
            var y = 440 - (i * 74);
            var w = 200 - (i * 34);
            c.Rect(px - (w * 0.33f), y - 50, w * 0.66f, 64, wood);
            c.Rect(px - 8, y - 34, 16, 24, new(255, 190, 90));
            c.Polygon(new(40, 18, 30), new(px - (w / 2) - 24, y - 46), new(px - (w * 0.3f), y - 70), new(px + (w * 0.3f), y - 70), new(px + (w / 2) + 24, y - 46));
        }

        // Torii.
        var tx = 260 - (cameraX * 0.55f);
        var red = new Color(186, 44, 40);
        c.Rect(tx - 120, 270, 24, 230, red);
        c.Rect(tx + 96, 270, 24, 230, red);
        c.Rect(tx - 140, 294, 280, 18, red);
        c.Polygon(new(150, 30, 34), new(tx - 172, 250), new(tx + 172, 250), new(tx + 156, 274), new(tx - 156, 274));

        for (var i = -1; i < 5; i++)
        {
            var x = (i * 420) + 60 - (cameraX * 0.7f);
            c.Capsule(new(x, 500), new(x + 14, 340), 16, 7, new(60, 30, 30));
            for (var j = 0; j < 14; j++)
            {
                var color = (j % 3) switch { 0 => new Color(214, 60, 34), 1 => new Color(240, 120, 30), _ => new Color(176, 34, 40) };
                c.Circle(new(x + 14 + ((Noise((i * 20) + j, 2) - 0.5f) * 170), 320 + ((Noise((i * 20) + j, 3) - 0.5f) * 100)), 24 + (Noise(j, i) * 16), color);
            }
        }

        Floor(c, new(150, 110, 100), new(92, 64, 70), new(70, 46, 52), cameraX, 150);
        for (var i = 0; i < 70; i++)
        {
            var y = Wrap((Noise(i, 40) * 720) + (time * (1 + Noise(i, 41))), 720);
            var x = Wrap((Noise(i, 42) * Width) + (MathF.Sin((time * 0.03f) + i) * 40) - (time * 0.6f) - cameraX, Width);
            var spin = MathF.Sin((time * 0.08f) + i);
            c.Polygon(new Color(232, 90, 30), new(x - 6, y), new(x, y - (5 * spin)), new(x + 6, y), new(x, y + (5 * spin)));
        }
    }

    private static void FrozenShrine(Canvas c, float cameraX, int time)
    {
        Sky(c, new(12, 24, 58), new(130, 180, 214));
        for (var band = 0; band < 3; band++)
        {
            for (var i = 0; i < 64; i++)
            {
                var x = i * 20;
                var y = 70 + (band * 46) + (MathF.Sin((i * 0.14f) + (time * 0.012f) + (band * 2)) * 36);
                var color = (band == 1 ? new Color(120, 90, 230) : new Color(60, 240, 180)) * 0.2f;
                c.Gradient(x, y, 20, 70, color, Color.Transparent);
            }
        }

        Mountains(c, cameraX, 0.08f, 330, new(84, 112, 156), new(232, 240, 252), 50);
        Mountains(c, cameraX, 0.2f, 200, new(60, 84, 130), new(206, 220, 244), 60);

        var sx = 640 - (cameraX * 0.4f);
        c.Rect(sx - 170, 350, 340, 150, new(96, 44, 52));
        for (var i = 0; i < 6; i++)
        {
            c.Rect(sx - 168 + (i * 66), 350, 12, 150, new(60, 24, 34));
        }

        c.Rect(sx - 40, 390, 80, 110, new(30, 16, 28));
        c.Polygon(new(44, 56, 80), new(sx - 240, 362), new(sx - 130, 290), new(sx + 130, 290), new(sx + 240, 362));
        c.Polygon(new(236, 244, 255), new(sx - 204, 336), new(sx - 130, 286), new(sx + 130, 286), new(sx + 204, 336), new(sx + 130, 306), new(sx - 130, 306));

        for (var i = -2; i < 7; i++)
        {
            var x = (i * 280) + 100 - (cameraX * 0.7f);
            var pulse = 0.8f + (MathF.Sin((time * 0.07f) + i) * 0.2f);
            c.Rect(x - 8, 430, 16, 70, new(110, 118, 140));
            c.Glow(new(x, 420), 46, 46, new Color(255, 190, 90) * (0.6f * pulse), Color.Transparent);
            c.Rect(x - 17, 404, 34, 30, new(130, 138, 160));
            c.Rect(x - 9, 410, 18, 18, new(255, 204, 120));
            c.Polygon(new(236, 244, 255), new(x - 30, 406), new(x, 386), new(x + 30, 406));
        }

        Floor(c, new(196, 218, 242), new(130, 164, 204), new(170, 196, 230), cameraX, 200);
        for (var i = 0; i < 140; i++)
        {
            var y = Wrap((Noise(i, 70) * 720) + (time * (0.7f + Noise(i, 71))), 720);
            var x = Wrap((Noise(i, 72) * Width) + (MathF.Sin((time * 0.02f) + i) * 24) - cameraX, Width);
            c.Circle(new(x, y), 1 + (Noise(i, 73) * 2.6f), Color.White * 0.8f);
        }
    }

    private static void MoonCathedral(Canvas c, float cameraX, int time)
    {
        Sky(c, new(16, 4, 30), new(106, 36, 76));
        var moon = new Vector2(660 - (cameraX * 0.04f), 180);
        c.Glow(moon, 260, 260, new Color(255, 180, 180) * 0.35f, Color.Transparent);
        c.Circle(moon, 130, new(246, 226, 214));
        c.Circle(moon + new Vector2(-36, -20), 24, new(222, 196, 192));
        c.Circle(moon + new Vector2(40, 34), 36, new(226, 202, 196));

        var x0 = 640 - (cameraX * 0.3f);
        var stone = new Color(30, 16, 40);
        c.Rect(x0 - 260, 290, 520, 210, stone);
        c.Triangle(new(x0 - 120, 292), new(x0, 170), new(x0 + 120, 292), stone);
        for (var side = -1; side <= 1; side += 2)
        {
            var tx = x0 + (side * 270);
            c.Rect(tx - 44, 220, 88, 280, stone);
            c.Triangle(new(tx - 56, 224), new(tx, 80), new(tx + 56, 224), stone);
        }

        var rose = new Vector2(x0, 270);
        c.Circle(rose, 46, new(200, 90, 40));
        for (var i = 0; i < 8; i++)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * i / 8);
            c.Line(rose, rose + (new Vector2(cos, sin) * 46), 4, stone);
        }

        c.Ring(rose, 50, 7, stone);
        for (var i = -3; i <= 3; i++)
        {
            var wx = x0 + (i * 68);
            c.Rect(wx - 10, 370, 20, 74, new Color(230, 150, 60) * (0.75f + (Noise(i + (time / 30), 80) * 0.25f)));
            c.Circle(new(wx, 370), 10, new(230, 150, 60));
        }

        for (var i = -4; i < 22; i++)
        {
            var x = (i * 96) - (cameraX * 0.65f) + (Noise(i, 81) * 40);
            var h = 30 + (Noise(i, 82) * 40);
            var grey = new Color(52, 40, 66);
            if (i % 3 == 0)
            {
                c.Rect(x - 5, 490 - h - 20, 10, h + 30, grey);
                c.Rect(x - 18, 490 - h - 6, 36, 10, grey);
            }
            else
            {
                c.Rect(x - 18, 500 - h, 36, h, grey);
                c.Circle(new(x, 500 - h), 18, grey);
            }
        }

        for (var i = 0; i < 9; i++)
        {
            var x = Wrap((Noise(i, 83) * 1500) + (time * (1.2f + Noise(i, 84))), 1500) - 100;
            var y = 90 + (Noise(i, 85) * 200) + (MathF.Sin((time * 0.05f) + i) * 24);
            var flap = MathF.Sin((time * 0.4f) + i) * 9;
            c.Triangle(new(x, y), new(x - 20, y - flap), new(x - 6, y + 5), Color.Black);
            c.Triangle(new(x, y), new(x + 20, y - flap), new(x + 6, y + 5), Color.Black);
        }

        Floor(c, new(72, 58, 90), new(36, 26, 48), new(24, 16, 34), cameraX, 120);
        for (var i = 0; i < 18; i++)
        {
            var x = Wrap((i * 110) + (time * 0.4f * (1 + Noise(i, 86))) - cameraX, 1600) - 160;
            c.Glow(new(x, 505 + (Noise(i, 87) * 20)), 130, 26, new Color(170, 140, 220) * 0.22f, Color.Transparent);
        }
    }

    private static void SunkenDunes(Canvas c, float cameraX, int time)
    {
        Sky(c, new(40, 130, 196), new(250, 216, 150));
        c.Glow(new(1030, 100), 150, 150, new Color(255, 250, 200) * 0.8f, Color.Transparent);
        c.Circle(new(1030, 100), 44, new(255, 250, 220));
        for (var i = 0; i < 3; i++)
        {
            var x = 260 + (i * 370) - (cameraX * (0.07f + (i * 0.03f)));
            var h = 230 - (i * 40);
            c.Triangle(new(x - h, Horizon), new(x, Horizon - h), new(x, Horizon), new(214, 162, 92));
            c.Triangle(new(x, Horizon), new(x, Horizon - h), new(x + h, Horizon), new(160, 108, 70));
        }

        // A colossal head, half buried.
        var hx = 820 - (cameraX * 0.4f);
        var stone = new Color(184, 132, 82);
        c.Polygon(new(36, 118, 150), new(hx - 130, 500), new(hx - 90, 300), new(hx + 90, 300), new(hx + 130, 500));
        c.Ellipse(new(hx, 390), 74, 100, stone);
        for (var i = 0; i < 5; i++)
        {
            c.Rect(hx - 100 + (i * 4), 336 + (i * 30), 26, 10, new(232, 180, 50));
            c.Rect(hx + 74 - (i * 4), 336 + (i * 30), 26, 10, new(232, 180, 50));
        }

        c.Ellipse(new(hx - 28, 368), 16, 8, new(70, 44, 36));
        c.Ellipse(new(hx + 28, 368), 16, 8, new(70, 44, 36));
        c.Line(new(hx, 372), new(hx, 414), 10, new(150, 104, 66));
        c.Line(new(hx - 26, 442), new(hx + 26, 442), 8, new(96, 60, 44));
        c.Ellipse(new(hx, 510), 240, 50, new(220, 176, 112));

        for (var i = -1; i < 6; i++)
        {
            var x = (i * 330) + 120 - (cameraX * 0.75f);
            var h = 90 + (Noise(i, 90) * 150);
            c.Rect(x - 26, 500 - h, 52, h, new(196, 146, 94));
            c.Rect(x - 16, 500 - h, 8, h, new(160, 112, 76));
            c.Rect(x + 8, 500 - h, 8, h, new(160, 112, 76));
            c.Polygon(new(214, 166, 108), new(x - 36, 500 - h - 18), new(x + 14, 500 - h - 24), new(x + 36, 500 - h), new(x - 36, 500 - h));
        }

        Floor(c, new(226, 184, 116), new(166, 118, 76), new(188, 144, 92), cameraX, 170);
        for (var i = 0; i < 80; i++)
        {
            var x = Wrap((Noise(i, 91) * 1500) + (time * (4 + (Noise(i, 92) * 6))) - cameraX, 1500) - 100;
            var y = 340 + (Noise(i, 93) * 370) + (MathF.Sin((time * 0.04f) + i) * 8);
            c.Line(new(x, y), new(x + 14 + (Noise(i, 94) * 22), y), 1.5f, new Color(255, 232, 180) * 0.45f);
        }
    }
}

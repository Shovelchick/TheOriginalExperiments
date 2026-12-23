using GloomAndGlitter.Core;
using GloomAndGlitter.World;
using Microsoft.Xna.Framework;

namespace GloomAndGlitter.Art;

/// <summary>Paints horizontally tileable parallax layers for each setting.</summary>
public static class BackgroundArt
{
    public const int W = 512, H = 288;

    /// <summary>Far layer: sky, moon and distant architecture.</summary>
    public static Canvas Far(AreaDef a)
    {
        var c = new Canvas(W, H);
        var rng = new Random(a.MusicSeed);
        for (int y = 0; y < H; y++)
        {
            var col = ColorUtil.Lerp(a.SkyTop, a.SkyBottom, y / (float)H);
            for (int x = 0; x < W; x++) c.Set(x, y, col);
        }
        // faint stars
        for (int i = 0; i < 70; i++)
            c.Set(rng.Next(W), rng.Next(H / 2), new Color(200, 190, 230, rng.Next(40, 140)));

        switch (a.Id)
        {
            case "cathedral": CathedralFar(c, a, rng); break;
            case "catacombs": CatacombFar(c, a, rng); break;
            case "cemetery": CemeteryFar(c, a, rng); break;
            default: SpireFar(c, a, rng); break;
        }
        return c;
    }

    /// <summary>Mid layer: closer silhouettes with transparency.</summary>
    public static Canvas Mid(AreaDef a)
    {
        var c = new Canvas(W, H);
        var rng = new Random(a.MusicSeed + 99);
        var sil = ColorUtil.Mul(a.Mortar, 0.9f);
        switch (a.Id)
        {
            case "cathedral":
                for (int x = 0; x < W; x += 128)
                {
                    Pillar(c, x + 20, 0, 22, H, sil, ColorUtil.Mul(a.StoneDark, 0.8f));
                    Arch(c, x + 42, 40, 106, 120, sil);
                    Chain(c, x + 95, 0, 60 + rng.Next(60), new Color(40, 34, 46));
                }
                break;
            case "catacombs":
                for (int x = 0; x < W; x += 64)
                {
                    c.FillRect(x, 0, 14, H, sil);
                    for (int y = 60; y < H; y += 36) SkullNiche(c, x + 22, y, a, rng);
                }
                break;
            case "cemetery":
                for (int x = 0; x < W; x += 40 + rng.Next(30))
                {
                    int h = 20 + rng.Next(26);
                    if (rng.Next(3) == 0) Cross(c, x, H - 40 - h, h, sil);
                    else Tombstone(c, x, H - 40 - h / 2, 12 + rng.Next(6), h / 2 + 8, sil);
                }
                DeadTree(c, 90, H - 40, 120, sil, rng);
                DeadTree(c, 360, H - 40, 90, sil, rng);
                c.FillRect(0, H - 40, W, 40, sil);
                break;
            default:
                for (int x = 0; x < W; x += 128)
                {
                    Pillar(c, x + 10, 0, 18, H, sil, ColorUtil.Mul(a.StoneDark, 0.7f));
                    Portrait(c, x + 52, 70, a, rng);
                    Banner(c, x + 100, 20, new Color(90, 10, 25));
                }
                break;
        }
        return c;
    }

    private static void CathedralFar(Canvas c, AreaDef a, Random rng)
    {
        var wall = ColorUtil.Mul(a.Mortar, 1.2f);
        c.FillRect(0, 0, W, H, ColorUtil.WithAlpha(wall, 0.85f));
        for (int x = 0; x < W; x += 128)
        {
            // tall lancet window with dim stained glass
            int wx = x + 44, wy = 40, ww = 40, wh = 150;
            Lancet(c, wx, wy, ww, wh, new Color(12, 8, 16));
            for (int y = wy + 20; y < wy + wh; y += 6)
                for (int xx = wx + 3; xx < wx + ww - 3; xx += 6)
                {
                    var glass = ColorUtil.Pride[rng.Next(6)];
                    c.FillRect(xx, y, 5, 5, ColorUtil.WithAlpha(ColorUtil.Mul(glass, 0.35f), 0.9f));
                }
            // rose window above
            c.FillCircle(wx + ww / 2f, wy + 10, 14, new Color(14, 10, 18));
            for (int k = 0; k < 8; k++)
            {
                float t = k / 8f * MathHelper.TwoPi;
                c.FillCircle(wx + ww / 2f + MathF.Cos(t) * 8, wy + 10 + MathF.Sin(t) * 8, 3, ColorUtil.Mul(ColorUtil.Pride[k % 6], 0.4f));
            }
        }
        c.FillRect(0, H - 30, W, 30, ColorUtil.Mul(wall, 0.7f));
    }

    private static void CatacombFar(Canvas c, AreaDef a, Random rng)
    {
        var wall = ColorUtil.Mul(a.Mortar, 1.4f);
        c.FillRect(0, 0, W, H, wall);
        for (int y = 0; y < H; y += 10)
            for (int x = (y / 10 % 2) * 6; x < W; x += 12)
            {
                var col = ColorUtil.Lerp(ColorUtil.Mul(a.StoneDark, 0.9f), wall, (float)rng.NextDouble());
                c.FillRect(x, y, 11, 9, col);
                if (rng.Next(9) == 0) Skull(c, x + 2, y + 1, new Color(120, 110, 90, 160));
            }
        for (int i = 0; i < 6; i++)
        {
            int x = rng.Next(W);
            c.FillRect(x, 0, 2, H, new Color(20, 30, 20, 120)); // water streaks: the catacombs weep
        }
    }

    private static void CemeteryFar(Canvas c, AreaDef a, Random rng)
    {
        // big pale moon with a halo
        for (int r = 60; r > 34; r -= 2) c.FillCircle(380, 70, r, new Color(150, 170, 220, 6));
        c.FillCircle(380, 70, 32, new Color(220, 226, 240));
        c.FillCircle(370, 62, 6, new Color(196, 200, 220));
        c.FillCircle(392, 80, 4, new Color(196, 200, 220));
        // hills and a distant chapel
        for (int x = 0; x < W; x++)
        {
            int h = (int)(40 + 18 * MathF.Sin(x / 512f * MathHelper.TwoPi * 2) + 8 * MathF.Sin(x / 37f));
            c.FillRect(x, H - 60 - h, 1, h + 60, new Color(20, 26, 40));
        }
        Lancet(c, 120, 130, 30, 60, new Color(14, 18, 30));
        c.FillTriangle(new Vector2(120, 136), new Vector2(150, 136), new Vector2(135, 96), new Color(14, 18, 30));
        c.FillRect(134, 86, 2, 12, new Color(14, 18, 30));
        c.FillRect(130, 90, 10, 2, new Color(14, 18, 30));
    }

    private static void SpireFar(Canvas c, AreaDef a, Random rng)
    {
        for (int r = 70; r > 40; r -= 2) c.FillCircle(120, 80, r, new Color(255, 40, 40, 5));
        c.FillCircle(120, 80, 38, new Color(170, 20, 30));
        c.FillCircle(110, 70, 8, new Color(140, 12, 24));
        var tower = new Color(18, 6, 12);
        for (int x = 0; x < W; x += 64)
        {
            int h = 120 + rng.Next(100);
            int w = 20 + rng.Next(16);
            c.FillRect(x + 20, H - h, w, h, tower);
            c.FillTriangle(new Vector2(x + 16, H - h), new Vector2(x + 24 + w, H - h), new Vector2(x + 20 + w / 2f, H - h - 40), tower);
            for (int k = 0; k < 3; k++)
                c.FillRect(x + 24 + rng.Next(w - 6), H - h + 20 + rng.Next(h - 40), 3, 5, new Color(255, 180, 80, 180));
        }
        // bats against the moon
        for (int i = 0; i < 8; i++) Bat(c, 80 + rng.Next(90), 50 + rng.Next(60), new Color(10, 2, 6));
    }

    private static void Lancet(Canvas c, int x, int y, int w, int h, Color col)
    {
        c.FillRect(x, y + w / 2, w, h - w / 2, col);
        c.FillTriangle(new Vector2(x, y + w / 2f), new Vector2(x + w, y + w / 2f), new Vector2(x + w / 2f, y - 6), col);
        c.FillEllipse(x + w / 2f, y + w / 2f, w / 2f, w / 2.5f, col);
    }

    private static void Pillar(Canvas c, int x, int y, int w, int h, Color col, Color shade)
    {
        c.FillRect(x, y, w, h, col);
        c.FillRect(x + w - 4, y, 4, h, shade);
        for (int yy = y; yy < y + h; yy += 48) c.FillRect(x - 2, yy, w + 4, 4, shade);
    }

    private static void Arch(Canvas c, int x, int y, int w, int h, Color col)
    {
        for (int i = 0; i < w; i++)
        {
            float t = i / (float)w;
            int top = y + (int)(MathF.Pow(MathF.Abs(t - 0.5f) * 2, 1.6f) * h * 0.5f);
            c.FillRect(x + i, y - 40, 1, top - y + 40, col);
        }
    }

    private static void Chain(Canvas c, int x, int y, int len, Color col)
    {
        for (int yy = y; yy < y + len; yy += 4)
            if ((yy / 4) % 2 == 0) c.Rect(x - 1, yy, 3, 4, col);
            else c.FillRect(x, yy, 1, 4, col);
        c.FillCircle(x, y + len + 3, 3, col);
    }

    private static void SkullNiche(Canvas c, int x, int y, AreaDef a, Random rng)
    {
        c.FillEllipse(x + 10, y + 10, 12, 10, ColorUtil.Mul(a.Mortar, 0.6f));
        Skull(c, x + 5, y + 4, new Color(150, 140, 110));
        if (rng.Next(2) == 0) Skull(c, x + 13, y + 8, new Color(130, 120, 95));
    }

    private static void Skull(Canvas c, int x, int y, Color col)
    {
        c.FillEllipse(x + 3, y + 3, 3.5f, 3, col);
        c.FillRect(x + 1, y + 5, 5, 2, col);
        c.Set(x + 2, y + 3, new Color(10, 8, 6));
        c.Set(x + 4, y + 3, new Color(10, 8, 6));
    }

    private static void Tombstone(Canvas c, int x, int y, int w, int h, Color col)
    {
        c.FillRect(x, y + w / 2, w, h - w / 2, col);
        c.FillEllipse(x + w / 2f, y + w / 2f, w / 2f, w / 2f, col);
    }

    private static void Cross(Canvas c, int x, int y, int h, Color col)
    {
        c.FillRect(x + 4, y, 4, h, col);
        c.FillRect(x, y + h / 4, 12, 3, col);
    }

    private static void DeadTree(Canvas c, int x, int ground, int h, Color col, Random rng)
    {
        c.Line(x, ground, x + 4, ground - h, col, 5);
        for (int i = 0; i < 6; i++)
        {
            int by = ground - h / 3 - rng.Next(h * 2 / 3);
            int dir = rng.Next(2) == 0 ? -1 : 1;
            int len = 16 + rng.Next(24);
            c.Line(x + 2, by, x + 2 + dir * len, by - len / 2, col, 2);
            c.Line(x + 2 + dir * len, by - len / 2, x + 2 + dir * (len + 8), by - len / 2 - 10, col);
        }
    }

    private static void Portrait(Canvas c, int x, int y, AreaDef a, Random rng)
    {
        var gold = new Color(110, 84, 30);
        c.FillRect(x, y, 34, 44, gold);
        c.FillRect(x + 3, y + 3, 28, 38, new Color(30, 10, 16));
        c.FillEllipse(x + 17, y + 18, 7, 9, new Color(70, 50, 56));
        c.FillRect(x + 8, y + 27, 18, 14, new Color(20, 6, 10));
        c.Set(x + 14, y + 17, new Color(200, 20, 30));
        c.Set(x + 20, y + 17, new Color(200, 20, 30));
        // the paintings bleed
        for (int i = 0; i < 3; i++)
        {
            int dx = x + 6 + rng.Next(22);
            c.FillRect(dx, y + 41, 1, 6 + rng.Next(10), new Color(120, 0, 10, 200));
        }
    }

    private static void Banner(Canvas c, int x, int y, Color col)
    {
        c.FillRect(x, y, 18, 70, col);
        c.FillTriangle(new Vector2(x, y + 70), new Vector2(x + 18, y + 70), new Vector2(x + 9, y + 60), new Color(0, 0, 0, 0));
        c.FillRect(x - 2, y, 22, 3, new Color(90, 70, 30));
        c.FillCircle(x + 9, y + 30, 4, new Color(150, 120, 40));
    }

    private static void Bat(Canvas c, int x, int y, Color col)
    {
        c.FillEllipse(x, y, 2, 2, col);
        c.FillTriangle(new Vector2(x, y), new Vector2(x - 7, y - 3), new Vector2(x - 4, y + 2), col);
        c.FillTriangle(new Vector2(x, y), new Vector2(x + 7, y - 3), new Vector2(x + 4, y + 2), col);
    }
}

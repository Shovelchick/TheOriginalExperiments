using GloomAndGlitter.Core;
using GloomAndGlitter.World;
using Microsoft.Xna.Framework;

namespace GloomAndGlitter.Art;

/// <summary>Paints a 16x16 tileset per area: weathered gothic stone, iron and ghostly veils.</summary>
public static class TileArt
{
    public const int Size = 16;

    public enum Id { BrickA, BrickB, BrickTop, Deep, Platform, Spikes, Cracked, VeilA, VeilB, Barrier, BrickTopB, Count }

    public static Rectangle Source(Id id) => new((int)id * Size, 0, Size, Size);

    public static Canvas Build(AreaDef area)
    {
        var c = new Canvas((int)Id.Count * Size, Size);
        var rng = new Random(area.MusicSeed * 31 + 7);
        Brick(c, Id.BrickA, area, rng, 0);
        Brick(c, Id.BrickB, area, rng, 4);
        Brick(c, Id.BrickTop, area, rng, 0);
        TopLip(c, Id.BrickTop, area, rng);
        Brick(c, Id.BrickTopB, area, rng, 4);
        TopLip(c, Id.BrickTopB, area, rng);
        Deep(c, Id.Deep, area, rng);
        Platform(c, Id.Platform, area);
        Spikes(c, Id.Spikes);
        Brick(c, Id.Cracked, area, rng, 2);
        Cracks(c, Id.Cracked);
        Veil(c, Id.VeilA, 0);
        Veil(c, Id.VeilB, 1);
        Barrier(c, Id.Barrier);
        return c;
    }

    private static int Ox(Id id) => (int)id * Size;

    private static void Brick(Canvas c, Id id, AreaDef a, Random rng, int offset)
    {
        int ox = Ox(id);
        c.FillRect(ox, 0, Size, Size, a.Mortar);
        for (int row = 0; row < 2; row++)
        {
            int y = row * 8;
            int shift = (row % 2 == 0 ? offset : offset + 8) % 16;
            for (int bx = -16; bx < 32; bx += 16)
            {
                int x0 = bx + shift;
                for (int yy = y + 1; yy < y + 8; yy++)
                    for (int xx = x0 + 1; xx < x0 + 16; xx++)
                    {
                        if (xx < 0 || xx >= Size) continue;
                        float n = (float)rng.NextDouble();
                        var col = ColorUtil.Lerp(a.Stone, a.StoneDark, 0.25f + n * 0.35f + (yy - y) / 14f);
                        if (yy == y + 1) col = ColorUtil.Mul(a.Stone, 1.15f); // chiselled highlight
                        c.Set(ox + xx, yy, col);
                    }
            }
        }
        // grime and pits
        for (int i = 0; i < 6; i++) c.Set(ox + rng.Next(Size), rng.Next(Size), ColorUtil.Mul(a.StoneDark, 0.7f));
    }

    private static void TopLip(Canvas c, Id id, AreaDef a, Random rng)
    {
        int ox = Ox(id);
        for (int x = 0; x < Size; x++)
        {
            c.Set(ox + x, 0, ColorUtil.Mul(a.Stone, 1.35f));
            c.Set(ox + x, 1, ColorUtil.Mul(a.Stone, 1.1f));
            // moss / grime drips hanging from the lip
            int drip = rng.Next(4) == 0 ? rng.Next(2, 5) : rng.Next(2);
            for (int y = 0; y < drip; y++) c.Set(ox + x, 1 + y, ColorUtil.Lerp(a.Moss, a.StoneDark, y / 5f));
        }
    }

    private static void Deep(Canvas c, Id id, AreaDef a, Random rng)
    {
        int ox = Ox(id);
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                c.Set(ox + x, y, ColorUtil.Lerp(a.Mortar, a.StoneDark, (float)rng.NextDouble() * 0.3f));
    }

    private static void Platform(Canvas c, Id id, AreaDef a)
    {
        int ox = Ox(id);
        var iron = new Color(70, 62, 78);
        var wood = ColorUtil.Lerp(new Color(70, 44, 30), a.Stone, 0.2f);
        c.FillRect(ox, 0, Size, 4, wood);
        for (int x = 0; x < Size; x++) c.Set(ox + x, 0, ColorUtil.Mul(wood, 1.4f));
        c.FillRect(ox, 4, Size, 1, iron);
        // wrought-iron bracket with a little gothic curl
        c.Line(ox + 3, 5, ox + 3, 9, iron);
        c.Line(ox + 12, 5, ox + 12, 9, iron);
        c.Line(ox + 3, 9, ox + 6, 6, iron);
        c.Line(ox + 12, 9, ox + 9, 6, iron);
    }

    private static void Spikes(Canvas c, Id id)
    {
        int ox = Ox(id);
        var steel = new Color(150, 150, 165);
        var dark = new Color(60, 55, 70);
        var blood = new Color(110, 10, 20);
        for (int i = 0; i < 4; i++)
        {
            int bx = ox + i * 4;
            c.FillTriangle(new Vector2(bx, 16), new Vector2(bx + 4, 16), new Vector2(bx + 2, 6), dark);
            c.Line(bx + 2, 7, bx + 2, 15, steel);
            c.Set(bx + 2, 7, blood);
            c.Set(bx + 2, 8, blood);
        }
    }

    private static void Cracks(Canvas c, Id id)
    {
        int ox = Ox(id);
        var dark = new Color(10, 6, 12);
        var glow = new Color(255, 200, 255, 140);
        c.Line(ox + 2, 1, ox + 7, 6, dark);
        c.Line(ox + 7, 6, ox + 5, 11, dark);
        c.Line(ox + 7, 6, ox + 13, 8, dark);
        c.Line(ox + 13, 8, ox + 12, 14, dark);
        c.Line(ox + 5, 11, ox + 9, 15, dark);
        c.Set(ox + 7, 7, glow);
        c.Set(ox + 12, 9, glow);
    }

    private static void Veil(Canvas c, Id id, int phase)
    {
        int ox = Ox(id);
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float w = MathF.Sin((y + phase * 4) * 0.7f + x * 0.4f) * 0.5f + 0.5f;
                float edge = 1f - MathF.Abs(x - 7.5f) / 8f;
                c.Set(ox + x, y, new Color(90, 40, 140, (int)(40 + 150 * w * edge)));
            }
        for (int y = phase; y < Size; y += 3) c.Set(ox + 7 + (y % 2), y, new Color(220, 180, 255, 200));
    }

    private static void Barrier(Canvas c, Id id)
    {
        int ox = Ox(id);
        var iron = new Color(55, 50, 60);
        var hi = new Color(110, 100, 120);
        for (int x = 1; x < Size; x += 5)
        {
            c.FillRect(ox + x, 0, 2, Size, iron);
            c.Set(ox + x, 0, hi);
        }
        c.FillRect(ox, 6, Size, 2, iron);
        for (int x = 0; x < Size; x++) c.Set(ox + x, 6, hi);
    }
}

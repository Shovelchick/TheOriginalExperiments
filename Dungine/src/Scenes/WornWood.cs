// 261207_code
// 261207_documentation

using Microsoft.Xna.Framework;

namespace Dungine.Scenes;

/// <summary>
/// Paints the picture of old wooden boards, pixel by pixel from numbers alone, so it needs no graphics device and gives
/// the same boards for the same seed. The boards have grain running along them, a few knots, gaps between planks, scratches
/// and cracks, grey weathered patches, chipped and darkened edges and dirt in the corners.
/// </summary>
internal static class WornWood
{
    /// <summary>Paints a board.</summary>
    /// <param name="width">The picture's width in pixels.</param>
    /// <param name="height">The picture's height in pixels.</param>
    /// <param name="seed">Chooses the grain, knots, scratches and wear; the same seed gives the same board.</param>
    /// <param name="wood">The colour of the wood.</param>
    /// <param name="dark">The colour of its darkest grain, gaps and edges.</param>
    /// <param name="words">Where words will be written: no gap between planks, crack or scratch is painted behind them.</param>
    /// <returns>The pixels, row by row from the top left, all opaque.</returns>
    public static Color[] Paint(int width, int height, int seed, Color wood, Color dark, IReadOnlyList<Rectangle>? words = null)
    {
        var pixels = new Color[width * height];
        var random = new Random(seed);
        Vector3 light = wood.ToVector3(), shadow = dark.ToVector3();
        Vector3 grey = new(0.66f, 0.62f, 0.56f);

        int[] tops = PlankTops(height, words);
        int planks = tops.Length;
        float[] tone = new float[planks];
        float[] grainShift = new float[planks];
        for (int i = 0; i < planks; i++)
        {
            tone[i] = 0.88f + 0.24f * (float)random.NextDouble();
            grainShift[i] = 100 * (float)random.NextDouble();
        }

        var knots = new List<(float X, float Y, float Radius)>();
        for (int i = 0, count = Math.Max(1, width * height / 9000); i < count; i++)
            knots.Add((width * (0.1f + 0.8f * (float)random.NextDouble()), height * (0.15f + 0.7f * (float)random.NextDouble()),
                3 + 4 * (float)random.NextDouble()));

        // One jagged crack down a random plank, as the column it is in for each row.
        int crackPlank = random.Next(planks);
        float[] crack = new float[height];
        bool hasCrack = random.NextDouble() < 0.7;
        float crackX = width * (0.2f + 0.6f * (float)random.NextDouble());
        for (int y = 0; y < height; y++)
        {
            crackX += (float)(random.NextDouble() - 0.5) * 1.6f;
            crack[y] = crackX;
        }

        for (int y = 0; y < height; y++)
        {
            int plank = planks - 1;
            while (y < tops[plank])
                plank--;
            int plankTop = tops[plank];
            for (int x = 0; x < width; x++)
            {
                // Grain: streaks along the board, with faint rings that wander.
                float streak = Fractal(x * 0.018f, y * 0.45f + grainShift[plank], seed);
                float rings = 0.5f + 0.5f * MathF.Sin(y * 0.55f + 5f * Fractal(x * 0.01f, grainShift[plank], seed + 1));
                float shade = (0.6f + 0.24f * streak + 0.16f * rings) * tone[plank];
                Vector3 colour = Vector3.Lerp(shadow, light, Math.Clamp(shade, 0, 1.15f));

                foreach ((float knotX, float knotY, float radius) in knots)
                {
                    float dx = x - knotX, dy = (y - knotY) * 1.6f;
                    float distance = MathF.Sqrt(dx * dx + dy * dy) / radius;
                    if (distance < 2.2f)
                    {
                        float ring = 0.5f + 0.5f * MathF.Sin(distance * 4.5f);
                        colour = Vector3.Lerp(colour, shadow * 0.7f, (1 - distance / 2.2f) * (0.5f + 0.4f * ring));
                    }
                }

                // Weathering turns patches of the wood silver-grey.
                float wear = Smooth(0.52f, 0.8f, Fractal(x * 0.02f + 31, y * 0.05f + 17, seed + 2));
                colour = Vector3.Lerp(colour, grey * (0.8f + 0.25f * streak), 0.55f * wear);

                // The gap between planks: a dark line with a lit lip below it.
                int fromTop = y - plankTop;
                if (plank > 0 && fromTop < 2)
                    colour *= 0.45f;
                else if (plank > 0 && fromTop == 2)
                    colour *= 1.15f;

                if (hasCrack && plank == crackPlank && MathF.Abs(x - crack[y]) < 0.8f && !Behind(words, x, y))
                    colour *= 0.35f;

                // Edges: a dark rim, then a worn, sometimes chipped, band inside it, and dirt gathered at the corners.
                int edge = Math.Min(Math.Min(x, y), Math.Min(width - 1 - x, height - 1 - y));
                if (edge < 2)
                {
                    colour = Vector3.Lerp(colour, shadow * 0.5f, 0.8f);
                }
                else if (edge < 6)
                {
                    colour *= 0.85f + 0.04f * edge;
                    if (Hash(x, y, seed + 3) < 0.28f * (6 - edge) / 4f)
                        colour = Vector3.Lerp(colour, grey, 0.5f);
                }

                float nearness = Math.Clamp(1 - edge / (0.3f * Math.Min(width, height)), 0, 1);
                colour *= 1 - 0.3f * nearness * (0.4f + 0.6f * Fractal(x * 0.05f, y * 0.05f + 7, seed + 4));
                colour *= 0.96f + 0.08f * Hash(x, y, seed + 5);
                pixels[y * width + x] = Opaque(colour);
            }
        }

        // Scratches: thin pale lines along the grain, a little askew.
        for (int i = 0, count = 3 + width / 60; i < count; i++)
        {
            float x = width * (float)random.NextDouble(), y = height * (float)random.NextDouble();
            float angle = (float)(random.NextDouble() - 0.5) * 0.6f, length = 15 + 35 * (float)random.NextDouble();
            for (float step = 0; step < length; step += 0.5f)
            {
                int px = (int)MathF.Round(x + MathF.Cos(angle) * step), py = (int)MathF.Round(y + MathF.Sin(angle) * step);
                if (px < 2 || py < 2 || px >= width - 2 || py >= height - 2 || Behind(words, px, py))
                    continue;

                Vector3 lit = Vector3.Lerp(pixels[py * width + px].ToVector3(), grey * 1.2f, 0.45f);
                pixels[py * width + px] = Opaque(lit);
            }
        }

        return pixels;
    }

    /// <summary>How many rows a gap between planks and the lit lip under it take.</summary>
    internal const int SeamRows = 3;

    /// <summary>
    /// The row each plank starts on. The planks are even, but a gap that would run through words moves to the nearest rows
    /// clear of them, or is left out when there are none nearby.
    /// </summary>
    /// <param name="height">The board's height.</param>
    /// <param name="words">Where words will be written, or null for none.</param>
    /// <returns>The rows, from the top; the first is 0.</returns>
    internal static int[] PlankTops(int height, IReadOnlyList<Rectangle>? words)
    {
        int planks = Math.Clamp(height / 45, 1, 3);
        var tops = new List<int> { 0 };
        for (int i = 1; i < planks; i++)
        {
            int wanted = i * height / planks;
            for (int away = 0; away <= height / (2 * planks); away++)
            {
                int row = Clear(wanted - away) ? wanted - away : Clear(wanted + away) ? wanted + away : -1;
                if (row < 0)
                    continue;

                tops.Add(row);
                break;
            }
        }

        return [.. tops];

        bool Clear(int row) => words is null || words.All(line => row + SeamRows <= line.Top || row >= line.Bottom);
    }

    private static bool Behind(IReadOnlyList<Rectangle>? words, int x, int y) => words is not null && words.Any(line => line.Contains(x, y));

    private static Color Opaque(Vector3 colour) => new(Math.Clamp(colour.X, 0, 1), Math.Clamp(colour.Y, 0, 1), Math.Clamp(colour.Z, 0, 1));

    private static float Smooth(float from, float to, float value)
    {
        float t = Math.Clamp((value - from) / (to - from), 0, 1);
        return t * t * (3 - 2 * t);
    }

    // A number from 0 to 1 that is always the same for the same place and seed.
    internal static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }
    }

    // Smooth noise: the hashes of the four corners of the square the point is in, blended.
    private static float Noise(float x, float y, int seed)
    {
        int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
        float fx = x - ix, fy = y - iy;
        fx = fx * fx * (3 - 2 * fx);
        fy = fy * fy * (3 - 2 * fy);
        float top = MathHelper.Lerp(Hash(ix, iy, seed), Hash(ix + 1, iy, seed), fx);
        float bottom = MathHelper.Lerp(Hash(ix, iy + 1, seed), Hash(ix + 1, iy + 1, seed), fx);
        return MathHelper.Lerp(top, bottom, fy);
    }

    // Three layers of noise, each twice as fine and half as strong, from 0 to 1.
    internal static float Fractal(float x, float y, int seed) =>
        (Noise(x, y, seed) * 4 + Noise(x * 2, y * 2, seed + 11) * 2 + Noise(x * 4, y * 4, seed + 23)) / 7;
}

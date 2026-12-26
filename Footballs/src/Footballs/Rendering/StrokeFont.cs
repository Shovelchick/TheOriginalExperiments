using Microsoft.Xna.Framework;

namespace Footballs.Rendering;

/// <summary>A small vector font, rasterised with smooth edges, so no font files or content pipeline are needed.</summary>
internal static class StrokeFont
{
    // Strokes on a 4 wide by 6 tall grid; each string is a polyline of "xy" points.
    private static readonly Dictionary<char, string[]> Glyphs = new()
    {
        ['A'] = ["06 02 20 42 46", "04 44"], ['B'] = ["00 06 36 45 44 33 03", "33 42 41 30 00"],
        ['C'] = ["41 30 10 01 05 16 36 45"], ['D'] = ["00 06 26 44 42 20 00"], ['E'] = ["40 00 06 46", "03 33"],
        ['F'] = ["40 00 06", "03 33"], ['G'] = ["41 30 10 01 05 16 36 45 43 23"], ['H'] = ["00 06", "40 46", "03 43"],
        ['I'] = ["10 30", "20 26", "16 36"], ['J'] = ["40 45 36 16 05"], ['K'] = ["00 06", "40 04", "13 46"],
        ['L'] = ["00 06 46"], ['M'] = ["06 00 23 40 46"], ['N'] = ["06 00 46 40"],
        ['O'] = ["10 30 41 45 36 16 05 01 10"], ['P'] = ["06 00 30 41 42 33 03"],
        ['Q'] = ["10 30 41 45 36 16 05 01 10", "24 46"], ['R'] = ["06 00 30 41 42 33 03", "23 46"],
        ['S'] = ["41 30 10 01 02 13 33 44 45 36 16 05"], ['T'] = ["00 40", "20 26"], ['U'] = ["00 05 16 36 45 40"],
        ['V'] = ["00 26 40"], ['W'] = ["00 16 23 36 40"], ['X'] = ["00 46", "40 06"], ['Y'] = ["00 23 40", "23 26"],
        ['Z'] = ["00 40 06 46"],
        ['0'] = ["10 30 41 45 36 16 05 01 10"], ['1'] = ["11 20 26", "16 36"], ['2'] = ["01 10 30 41 42 06 46"],
        ['3'] = ["01 10 30 41 42 33 13", "33 44 45 36 16 05"], ['4'] = ["30 04 44", "30 36"],
        ['5'] = ["40 00 03 33 44 45 36 16 05"], ['6'] = ["40 10 01 05 16 36 45 44 33 03"], ['7'] = ["00 40 16"],
        ['8'] = ["10 30 41 42 33 13 02 01 10", "13 04 05 16 36 45 44 33"], ['9'] = ["06 36 45 41 30 10 01 02 13 43"],
        ['.'] = ["26 26"], [','] = ["26 17"], [':'] = ["22 22", "25 25"], ['!'] = ["20 24", "26 26"],
        ['?'] = ["01 10 30 41 42 23 24", "26 26"], ['-'] = ["13 33"], ['+'] = ["13 33", "22 24"], ['/'] = ["06 40"],
        ['&'] = ["46 12 11 20 31 32 04 05 16 26 44"], ['\''] = ["20 21"], ['('] = ["30 21 25 36"],
        [')'] = ["10 21 25 16"], ['|'] = ["20 26"], ['<'] = ["41 03 45"], ['>'] = ["01 43 05"],
    };

    private const float Advance = 5.6f;

    public static float Width(string text, float height) => MathF.Max(0f, text.Length * Advance - 1.6f) * height / 6f;

    /// <summary>
    /// Coverage (0..1) painting: calls <paramref name="plot"/> for each pixel the text touches.
    /// (x, y) is the top left in pixels and <paramref name="weight"/> the stroke width.
    /// </summary>
    public static void Rasterize(string text, float x, float y, float height, float weight, Action<int, int, float> plot)
    {
        float unit = height / 6f;
        foreach (char c in text.ToUpperInvariant())
        {
            if (Glyphs.TryGetValue(c, out var strokes))
            {
                var segments = new List<(Vector2 A, Vector2 B)>();
                foreach (var stroke in strokes)
                {
                    var points = stroke.Split(' ')
                        .Select(s => new Vector2(x + (s[0] - '0') * unit, y + (s[1] - '0') * unit)).ToArray();
                    for (int i = 1; i < points.Length; i++)
                    {
                        segments.Add((points[i - 1], points[i]));
                    }
                }

                float half = weight * 0.5f;
                for (int py = (int)(y - half - 1); py <= (int)(y + height + half + 1); py++)
                {
                    for (int px = (int)(x - half - 1); px <= (int)(x + unit * 4 + half + 1); px++)
                    {
                        var at = new Vector2(px + 0.5f, py + 0.5f);
                        float best = float.MaxValue;
                        foreach (var (a, b) in segments)
                        {
                            var ab = b - a;
                            float t = ab == Vector2.Zero ? 0f : Math.Clamp(Vector2.Dot(at - a, ab) / ab.LengthSquared(), 0f, 1f);
                            best = MathF.Min(best, Vector2.DistanceSquared(at, a + ab * t));
                        }

                        float coverage = Math.Clamp(half - MathF.Sqrt(best) + 0.5f, 0f, 1f);
                        if (coverage > 0f)
                        {
                            plot(px, py, coverage);
                        }
                    }
                }
            }

            x += Advance * unit;
        }
    }
}

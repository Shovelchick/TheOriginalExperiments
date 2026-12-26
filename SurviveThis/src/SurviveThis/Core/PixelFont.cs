using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SurviveThis;

/// <summary>A tiny built-in 5x7 bitmap font baked into a texture atlas at startup.</summary>
public sealed class PixelFont
{
    private const string Order = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.,:!?-+%/()'>*";

    private static readonly string[] Glyphs =
    [
        ".###./#...#/#...#/#####/#...#/#...#/#...#", // A
        "####./#...#/#...#/####./#...#/#...#/####.", // B
        ".###./#...#/#..../#..../#..../#...#/.###.", // C
        "####./#...#/#...#/#...#/#...#/#...#/####.", // D
        "#####/#..../#..../####./#..../#..../#####", // E
        "#####/#..../#..../####./#..../#..../#....", // F
        ".###./#...#/#..../#.###/#...#/#...#/.###.", // G
        "#...#/#...#/#...#/#####/#...#/#...#/#...#", // H
        ".###./..#../..#../..#../..#../..#../.###.", // I
        "..###/...#./...#./...#./...#./#..#./.##..", // J
        "#...#/#..#./#.#../##.../#.#../#..#./#...#", // K
        "#..../#..../#..../#..../#..../#..../#####", // L
        "#...#/##.##/#.#.#/#.#.#/#...#/#...#/#...#", // M
        "#...#/##..#/#.#.#/#..##/#...#/#...#/#...#", // N
        ".###./#...#/#...#/#...#/#...#/#...#/.###.", // O
        "####./#...#/#...#/####./#..../#..../#....", // P
        ".###./#...#/#...#/#...#/#.#.#/#..#./.##.#", // Q
        "####./#...#/#...#/####./#.#../#..#./#...#", // R
        ".####/#..../#..../.###./....#/....#/####.", // S
        "#####/..#../..#../..#../..#../..#../..#..", // T
        "#...#/#...#/#...#/#...#/#...#/#...#/.###.", // U
        "#...#/#...#/#...#/#...#/#...#/.#.#./..#..", // V
        "#...#/#...#/#...#/#.#.#/#.#.#/##.##/#...#", // W
        "#...#/#...#/.#.#./..#../.#.#./#...#/#...#", // X
        "#...#/#...#/.#.#./..#../..#../..#../..#..", // Y
        "#####/....#/...#./..#../.#.../#..../#####", // Z
        ".###./#...#/#..##/#.#.#/##..#/#...#/.###.", // 0
        "..#../.##../..#../..#../..#../..#../.###.", // 1
        ".###./#...#/....#/...#./..#../.#.../#####", // 2
        ".###./#...#/....#/..##./....#/#...#/.###.", // 3
        "...#./..##./.#.#./#..#./#####/...#./...#.", // 4
        "#####/#..../####./....#/....#/#...#/.###.", // 5
        ".###./#..../#..../####./#...#/#...#/.###.", // 6
        "#####/....#/...#./..#../.#.../.#.../.#...", // 7
        ".###./#...#/#...#/.###./#...#/#...#/.###.", // 8
        ".###./#...#/#...#/.####/....#/....#/.###.", // 9
        "...../...../...../...../...../.##../.##..", // .
        "...../...../...../...../.##../..#../.#...", // ,
        "...../.##../.##../...../.##../.##../.....", // :
        "..#../..#../..#../..#../..#../...../..#..", // !
        ".###./#...#/....#/...#./..#../...../..#..", // ?
        "...../...../...../#####/...../...../.....", // -
        "...../..#../..#../#####/..#../..#../.....", // +
        "##..#/##..#/...#./..#../.#.../#..##/#..##", // %
        "....#/....#/...#./..#../.#.../#..../#....", // /
        "...#./..#../.#.../.#.../.#.../..#../...#.", // (
        ".#.../..#../...#./...#./...#./..#../.#...", // )
        "..#../..#../.#.../...../...../...../.....", // '
        "#..../.#.../..#../...#./..#../.#.../#....", // >
        "...../#.#.#/.###./#####/.###./#.#.#/.....", // *
    ];

    private const int CellW = 6, CellH = 7;
    private readonly Texture2D _atlas;

    public PixelFont(GraphicsDevice gd)
    {
        int w = Glyphs.Length * CellW;
        var data = new Color[w * CellH];
        for (int g = 0; g < Glyphs.Length; g++)
        {
            string[] rows = Glyphs[g].Split('/');
            for (int y = 0; y < CellH; y++)
                for (int x = 0; x < 5; x++)
                    if (rows[y][x] == '#') data[y * w + g * CellW + x] = Color.White;
        }
        _atlas = new Texture2D(gd, w, CellH);
        _atlas.SetData(data);
    }

    public int Measure(string text, int scale) => text.Length == 0 ? 0 : text.Length * CellW * scale - scale;

    public void Draw(SpriteBatch sb, string text, Vector2 pos, int scale, Color color, bool shadow = true)
    {
        if (shadow) DrawRaw(sb, text, pos + new Vector2(scale, scale), scale, Color.Black * 0.65f * (color.A / 255f));
        DrawRaw(sb, text, pos, scale, color);
    }

    public void DrawCentered(SpriteBatch sb, string text, Vector2 centerTop, int scale, Color color, bool shadow = true) =>
        Draw(sb, text, new Vector2(MathF.Round(centerTop.X - Measure(text, scale) / 2f), centerTop.Y), scale, color, shadow);

    private void DrawRaw(SpriteBatch sb, string text, Vector2 pos, int scale, Color color)
    {
        float x = MathF.Round(pos.X), y = MathF.Round(pos.Y);
        foreach (char raw in text)
        {
            int idx = Order.IndexOf(char.ToUpperInvariant(raw));
            if (idx >= 0)
                sb.Draw(_atlas, new Rectangle((int)x, (int)y, 5 * scale, CellH * scale), new Rectangle(idx * CellW, 0, 5, CellH), color);
            x += CellW * scale;
        }
    }

    public List<string> Wrap(string text, int maxWidth, int scale)
    {
        var lines = new List<string>();
        string current = "";
        foreach (string word in text.Split(' '))
        {
            string trial = current.Length == 0 ? word : current + " " + word;
            if (Measure(trial, scale) > maxWidth && current.Length > 0)
            {
                lines.Add(current);
                current = word;
            }
            else current = trial;
        }
        if (current.Length > 0) lines.Add(current);
        return lines;
    }
}

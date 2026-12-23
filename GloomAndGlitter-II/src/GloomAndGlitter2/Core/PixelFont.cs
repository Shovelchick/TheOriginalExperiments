using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GloomAndGlitter2.Core;

/// <summary>
/// A hand-made proportional 5x8 bitmap font, built into a texture at start-up so the
/// game needs no content pipeline. Each glyph is 8 rows of 5 columns; row 7 is the descender.
/// </summary>
public sealed class PixelFont
{
    public const int CellW = 5, CellH = 8, LineHeight = 10;

    // Glyph rows, top to bottom, separated by '/'.
    private static readonly Dictionary<char, string> Glyphs = new()
    {
        [' '] = "...../...../...../...../...../...../...../.....",
        ['!'] = "..#../..#../..#../..#../..#../...../..#../.....",
        ['"'] = ".#.#./.#.#./...../...../...../...../...../.....",
        ['#'] = ".#.#./#####/.#.#./.#.#./#####/.#.#./...../.....",
        ['$'] = "..#../.####/#.#../.###./..#.#/####./..#../.....",
        ['%'] = "##..#/##.#./...#./..#../.#.../.#.##/#..##/.....",
        ['&'] = ".##../#..#./#.#../.#.../#.#.#/#..#./.##.#/.....",
        ['\''] = "..#../..#../...../...../...../...../...../.....",
        ['('] = "...#./..#../.#.../.#.../.#.../..#../...#./.....",
        [')'] = ".#.../..#../...#./...#./...#./..#../.#.../.....",
        ['*'] = "...../..#../#.#.#/.###./#.#.#/..#../...../.....",
        ['+'] = "...../..#../..#../#####/..#../..#../...../.....",
        [','] = "...../...../...../...../...../..#../..#../.#...",
        ['-'] = "...../...../...../####./...../...../...../.....",
        ['.'] = "...../...../...../...../...../...../#..../.....",
        ['/'] = "....#/...#./...#./..#../.#.../.#.../#..../.....",
        ['0'] = ".###./#...#/#..##/#.#.#/##..#/#...#/.###./.....",
        ['1'] = "..#../.##../..#../..#../..#../..#../.###./.....",
        ['2'] = ".###./#...#/....#/...#./..#../.#.../#####/.....",
        ['3'] = "####./....#/....#/.###./....#/....#/####./.....",
        ['4'] = "...#./..##./.#.#./#..#./#####/...#./...#./.....",
        ['5'] = "#####/#..../####./....#/....#/#...#/.###./.....",
        ['6'] = ".###./#..../#..../####./#...#/#...#/.###./.....",
        ['7'] = "#####/....#/...#./..#../.#.../.#.../.#.../.....",
        ['8'] = ".###./#...#/#...#/.###./#...#/#...#/.###./.....",
        ['9'] = ".###./#...#/#...#/.####/....#/....#/.###./.....",
        [':'] = "...../#..../...../...../...../#..../...../.....",
        [';'] = "...../.#.../...../...../...../.#.../.#.../#....",
        ['<'] = "...#./..#../.#.../#..../.#.../..#../...#./.....",
        ['='] = "...../...../#####/...../#####/...../...../.....",
        ['>'] = "#..../.#.../..#../...#./..#../.#.../#..../.....",
        ['?'] = ".###./#...#/....#/...#./..#../...../..#../.....",
        ['@'] = ".###./#...#/#.###/#.#.#/#.###/#..../.###./.....",
        ['A'] = ".###./#...#/#...#/#####/#...#/#...#/#...#/.....",
        ['B'] = "####./#...#/#...#/####./#...#/#...#/####./.....",
        ['C'] = ".###./#...#/#..../#..../#..../#...#/.###./.....",
        ['D'] = "####./#...#/#...#/#...#/#...#/#...#/####./.....",
        ['E'] = "#####/#..../#..../####./#..../#..../#####/.....",
        ['F'] = "#####/#..../#..../####./#..../#..../#..../.....",
        ['G'] = ".###./#...#/#..../#.###/#...#/#...#/.####/.....",
        ['H'] = "#...#/#...#/#...#/#####/#...#/#...#/#...#/.....",
        ['I'] = "###../.#.../.#.../.#.../.#.../.#.../###../.....",
        ['J'] = "..###/...#./...#./...#./#..#./#..#./.##../.....",
        ['K'] = "#...#/#..#./#.#../##.../#.#../#..#./#...#/.....",
        ['L'] = "#..../#..../#..../#..../#..../#..../#####/.....",
        ['M'] = "#...#/##.##/#.#.#/#.#.#/#...#/#...#/#...#/.....",
        ['N'] = "#...#/##..#/#.#.#/#..##/#...#/#...#/#...#/.....",
        ['O'] = ".###./#...#/#...#/#...#/#...#/#...#/.###./.....",
        ['P'] = "####./#...#/#...#/####./#..../#..../#..../.....",
        ['Q'] = ".###./#...#/#...#/#...#/#.#.#/#..#./.##.#/.....",
        ['R'] = "####./#...#/#...#/####./#.#../#..#./#...#/.....",
        ['S'] = ".####/#..../#..../.###./....#/....#/####./.....",
        ['T'] = "#####/..#../..#../..#../..#../..#../..#../.....",
        ['U'] = "#...#/#...#/#...#/#...#/#...#/#...#/.###./.....",
        ['V'] = "#...#/#...#/#...#/#...#/#...#/.#.#./..#../.....",
        ['W'] = "#...#/#...#/#...#/#.#.#/#.#.#/#.#.#/.#.#./.....",
        ['X'] = "#...#/#...#/.#.#./..#../.#.#./#...#/#...#/.....",
        ['Y'] = "#...#/#...#/.#.#./..#../..#../..#../..#../.....",
        ['Z'] = "#####/....#/...#./..#../.#.../#..../#####/.....",
        ['['] = "###../#..../#..../#..../#..../#..../###../.....",
        ['\\'] = "#..../.#.../.#.../..#../...#./...#./....#/.....",
        [']'] = "###../..#../..#../..#../..#../..#../###../.....",
        ['^'] = "..#../.#.#./#...#/...../...../...../...../.....",
        ['_'] = "...../...../...../...../...../...../#####/.....",
        ['`'] = "#..../.#.../...../...../...../...../...../.....",
        ['a'] = "...../...../.###./....#/.####/#...#/.####/.....",
        ['b'] = "#..../#..../####./#...#/#...#/#...#/####./.....",
        ['c'] = "...../...../.###./#..../#..../#..../.###./.....",
        ['d'] = "....#/....#/.####/#...#/#...#/#...#/.####/.....",
        ['e'] = "...../...../.###./#...#/#####/#..../.###./.....",
        ['f'] = ".##../#..../#..../###../#..../#..../#..../.....",
        ['g'] = "...../...../.####/#...#/#...#/.####/....#/.###.",
        ['h'] = "#..../#..../####./#...#/#...#/#...#/#...#/.....",
        ['i'] = "#..../...../#..../#..../#..../#..../#..../.....",
        ['j'] = "..#../...../..#../..#../..#../..#../#.#../.#...",
        ['k'] = "#..../#..../#..#./#.#../##.../#.#../#..#./.....",
        ['l'] = "#..../#..../#..../#..../#..../#..../.#.../.....",
        ['m'] = "...../...../##.#./#.#.#/#.#.#/#.#.#/#...#/.....",
        ['n'] = "...../...../####./#...#/#...#/#...#/#...#/.....",
        ['o'] = "...../...../.###./#...#/#...#/#...#/.###./.....",
        ['p'] = "...../...../####./#...#/#...#/####./#..../#....",
        ['q'] = "...../...../.####/#...#/#...#/.####/....#/....#",
        ['r'] = "...../...../#.##./##..#/#..../#..../#..../.....",
        ['s'] = "...../...../.####/#..../.###./....#/####./.....",
        ['t'] = ".#.../.#.../###../.#.../.#.../.#.../..#../.....",
        ['u'] = "...../...../#...#/#...#/#...#/#..##/.##.#/.....",
        ['v'] = "...../...../#...#/#...#/#...#/.#.#./..#../.....",
        ['w'] = "...../...../#...#/#...#/#.#.#/#.#.#/.#.#./.....",
        ['x'] = "...../...../#...#/.#.#./..#../.#.#./#...#/.....",
        ['y'] = "...../...../#...#/#...#/#...#/.####/....#/.###.",
        ['z'] = "...../...../#####/...#./..#../.#.../#####/.....",
        ['{'] = "..#../.#.../.#.../#..../.#.../.#.../..#../.....",
        ['|'] = "#..../#..../#..../#..../#..../#..../#..../.....",
        ['}'] = "#..../.#.../.#.../..#../.#.../.#.../#..../.....",
        ['~'] = "...../...../.#..#/#.##./...../...../...../.....",
        ['\u00e9'] = "...#./..#../.###./#...#/#####/#..../.###./.....", // e-acute, for the Rose
        ['♥'] = "...../.#.#./#####/#####/.###./..#../...../.....", // heart
        ['★'] = "..#../..#../#####/.###./.#.#./#...#/...../.....", // star
        ['…'] = "...../...../...../...../...../...../#.#.#/.....", // ellipsis
    };

    private readonly Dictionary<char, (Rectangle src, int advance)> _map = new();

    public PixelFont(GraphicsDevice gd)
    {
        var canvas = Build(out var map);
        foreach (var kv in map) _map[kv.Key] = kv.Value;
        Texture = canvas.ToTexture(gd);
    }

    private PixelFont(Canvas c, Dictionary<char, (Rectangle, int)> map)
    {
        foreach (var kv in map) _map[kv.Key] = kv.Value;
        Texture = null!;
    }

    /// <summary>Creates a font with metrics only (no texture) for measuring text in tests.</summary>
    internal static PixelFont MetricsOnly()
    {
        var c = Build(out var map);
        return new PixelFont(c, map);
    }

    public Texture2D Texture { get; }

    public static IReadOnlyCollection<char> SupportedChars => Glyphs.Keys;

    private static Canvas Build(out Dictionary<char, (Rectangle, int)> map)
    {
        map = new();
        var chars = Glyphs.Keys.ToArray();
        int cols = 16, rows = (chars.Length + cols - 1) / cols;
        var c = new Canvas(cols * (CellW + 1), rows * CellH);
        for (int n = 0; n < chars.Length; n++)
        {
            var lines = Glyphs[chars[n]].Split('/');
            int ox = n % cols * (CellW + 1), oy = n / cols * CellH;
            int width = 0;
            for (int y = 0; y < CellH; y++)
                for (int x = 0; x < CellW; x++)
                    if (lines[y][x] == '#')
                    {
                        c.Set(ox + x, oy + y, Color.White);
                        width = Math.Max(width, x + 1);
                    }
            if (chars[n] == ' ') width = 3;
            map[chars[n]] = (new Rectangle(ox, oy, CellW, CellH), width + 1);
        }
        return c;
    }

    private (Rectangle src, int advance) Glyph(char ch) =>
        _map.TryGetValue(ch, out var g) ? g : _map['?'];

    public Vector2 Measure(string text, int scale = 1)
    {
        int w = 0, maxW = 0, lines = 1;
        foreach (var ch in text)
        {
            if (ch == '\n') { maxW = Math.Max(maxW, w); w = 0; lines++; continue; }
            w += Glyph(ch).advance;
        }
        maxW = Math.Max(maxW, w);
        return new Vector2(Math.Max(0, maxW - 1) * scale, lines * LineHeight * scale);
    }

    public void Draw(SpriteBatch sb, string text, Vector2 pos, Color color, int scale = 1)
    {
        float x = pos.X, y = pos.Y;
        foreach (var ch in text)
        {
            if (ch == '\n') { x = pos.X; y += LineHeight * scale; continue; }
            var g = Glyph(ch);
            sb.Draw(Texture, new Rectangle((int)x, (int)y, CellW * scale, CellH * scale), g.src, color);
            x += g.advance * scale;
        }
    }

    /// <summary>Draws text with a 1px drop shadow for legibility on dark, busy backgrounds.</summary>
    public void DrawShadow(SpriteBatch sb, string text, Vector2 pos, Color color, int scale = 1, Color? shadow = null)
    {
        Draw(sb, text, pos + new Vector2(scale, scale), shadow ?? new Color(0, 0, 0, 200), scale);
        Draw(sb, text, pos, color, scale);
    }

    /// <summary>Draws each character in a cycling rainbow. Extremely necessary.</summary>
    public void DrawRainbow(SpriteBatch sb, string text, Vector2 pos, float time, int scale = 1, bool wave = true)
    {
        float x = pos.X;
        int i = 0;
        foreach (var ch in text)
        {
            var g = Glyph(ch);
            float dy = wave ? MathF.Round(MathF.Sin(time * 6 + i * 0.6f) * scale) : 0;
            var col = ColorUtil.Rainbow(time * 0.5f + i * 0.07f);
            sb.Draw(Texture, new Rectangle((int)x + scale, (int)(pos.Y + dy) + scale, CellW * scale, CellH * scale), g.src, new Color(0, 0, 0, 200));
            sb.Draw(Texture, new Rectangle((int)x, (int)(pos.Y + dy), CellW * scale, CellH * scale), g.src, col);
            x += g.advance * scale;
            i++;
        }
    }

    public void DrawCentered(SpriteBatch sb, string text, float cx, float y, Color color, int scale = 1)
    {
        var size = Measure(text, scale);
        DrawShadow(sb, text, new Vector2(MathF.Round(cx - size.X / 2), y), color, scale);
    }

    /// <summary>Greedy word wrap to a pixel width.</summary>
    public List<string> Wrap(string text, int maxWidth)
    {
        var result = new List<string>();
        foreach (var para in text.Split('\n'))
        {
            var line = "";
            foreach (var word in para.Split(' '))
            {
                var attempt = line.Length == 0 ? word : line + " " + word;
                if (Measure(attempt).X > maxWidth && line.Length > 0)
                {
                    result.Add(line);
                    line = word;
                }
                else line = attempt;
            }
            result.Add(line);
        }
        return result;
    }
}

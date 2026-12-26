using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Aetherfall.Client.Gfx;

/// <summary>
/// Draws and measures the procedural pixel font and the Fancy presentation's smooth bitmap font.
/// </summary>
public sealed class PixelFont
{
    // Classic 5x7 ASCII font, 5 column bytes per glyph for characters 32..126. Bit 0 = top row, bit 7 = descender row.
    private static readonly byte[] Data =
    [
        0x00,0x00,0x00,0x00,0x00, 0x00,0x00,0x5F,0x00,0x00, 0x00,0x07,0x00,0x07,0x00, 0x14,0x7F,0x14,0x7F,0x14,
        0x24,0x2A,0x7F,0x2A,0x12, 0x23,0x13,0x08,0x64,0x62, 0x36,0x49,0x56,0x20,0x50, 0x00,0x08,0x07,0x03,0x00,
        0x00,0x1C,0x22,0x41,0x00, 0x00,0x41,0x22,0x1C,0x00, 0x2A,0x1C,0x7F,0x1C,0x2A, 0x08,0x08,0x3E,0x08,0x08,
        0x00,0x80,0x70,0x30,0x00, 0x08,0x08,0x08,0x08,0x08, 0x00,0x00,0x60,0x60,0x00, 0x20,0x10,0x08,0x04,0x02,
        0x3E,0x51,0x49,0x45,0x3E, 0x00,0x42,0x7F,0x40,0x00, 0x72,0x49,0x49,0x49,0x46, 0x21,0x41,0x49,0x4D,0x33,
        0x18,0x14,0x12,0x7F,0x10, 0x27,0x45,0x45,0x45,0x39, 0x3C,0x4A,0x49,0x49,0x31, 0x41,0x21,0x11,0x09,0x07,
        0x36,0x49,0x49,0x49,0x36, 0x46,0x49,0x49,0x29,0x1E, 0x00,0x00,0x14,0x00,0x00, 0x00,0x40,0x34,0x00,0x00,
        0x00,0x08,0x14,0x22,0x41, 0x14,0x14,0x14,0x14,0x14, 0x00,0x41,0x22,0x14,0x08, 0x02,0x01,0x59,0x09,0x06,
        0x3E,0x41,0x5D,0x59,0x4E, 0x7C,0x12,0x11,0x12,0x7C, 0x7F,0x49,0x49,0x49,0x36, 0x3E,0x41,0x41,0x41,0x22,
        0x7F,0x41,0x41,0x41,0x3E, 0x7F,0x49,0x49,0x49,0x41, 0x7F,0x09,0x09,0x09,0x01, 0x3E,0x41,0x41,0x51,0x73,
        0x7F,0x08,0x08,0x08,0x7F, 0x00,0x41,0x7F,0x41,0x00, 0x20,0x40,0x41,0x3F,0x01, 0x7F,0x08,0x14,0x22,0x41,
        0x7F,0x40,0x40,0x40,0x40, 0x7F,0x02,0x1C,0x02,0x7F, 0x7F,0x04,0x08,0x10,0x7F, 0x3E,0x41,0x41,0x41,0x3E,
        0x7F,0x09,0x09,0x09,0x06, 0x3E,0x41,0x51,0x21,0x5E, 0x7F,0x09,0x19,0x29,0x46, 0x26,0x49,0x49,0x49,0x32,
        0x03,0x01,0x7F,0x01,0x03, 0x3F,0x40,0x40,0x40,0x3F, 0x1F,0x20,0x40,0x20,0x1F, 0x3F,0x40,0x38,0x40,0x3F,
        0x63,0x14,0x08,0x14,0x63, 0x03,0x04,0x78,0x04,0x03, 0x61,0x59,0x49,0x4D,0x43, 0x00,0x7F,0x41,0x41,0x41,
        0x02,0x04,0x08,0x10,0x20, 0x00,0x41,0x41,0x41,0x7F, 0x04,0x02,0x01,0x02,0x04, 0x40,0x40,0x40,0x40,0x40,
        0x00,0x03,0x07,0x08,0x00, 0x20,0x54,0x54,0x78,0x40, 0x7F,0x28,0x44,0x44,0x38, 0x38,0x44,0x44,0x44,0x28,
        0x38,0x44,0x44,0x28,0x7F, 0x38,0x54,0x54,0x54,0x18, 0x00,0x08,0x7E,0x09,0x02, 0x18,0xA4,0xA4,0x9C,0x78,
        0x7F,0x08,0x04,0x04,0x78, 0x00,0x44,0x7D,0x40,0x00, 0x20,0x40,0x40,0x3D,0x00, 0x7F,0x10,0x28,0x44,0x00,
        0x00,0x41,0x7F,0x40,0x00, 0x7C,0x04,0x78,0x04,0x78, 0x7C,0x08,0x04,0x04,0x78, 0x38,0x44,0x44,0x44,0x38,
        0xFC,0x18,0x24,0x24,0x18, 0x18,0x24,0x24,0x18,0xFC, 0x7C,0x08,0x04,0x04,0x08, 0x48,0x54,0x54,0x54,0x24,
        0x04,0x04,0x3F,0x44,0x24, 0x3C,0x40,0x40,0x20,0x7C, 0x1C,0x20,0x40,0x20,0x1C, 0x3C,0x40,0x30,0x40,0x3C,
        0x44,0x28,0x10,0x28,0x44, 0x4C,0x90,0x90,0x90,0x7C, 0x44,0x64,0x54,0x4C,0x44, 0x00,0x08,0x36,0x41,0x00,
        0x00,0x00,0x77,0x00,0x00, 0x00,0x41,0x36,0x08,0x00, 0x02,0x01,0x02,0x04,0x02,
    ];

    private const int Glyphs = 95;
    private const int SmoothCellWidth = 42, SmoothCellHeight = 44;
    private readonly GraphicsDevice _device;
    private readonly Dictionary<int, Texture2D> _atlas = [];
    private readonly Texture2D? _smooth;
    private readonly byte[]? _smoothAdvances;
    internal bool UseSmooth { get; set; }
    private bool HasSmoothFont => UseSmooth && _smooth is not null && _smoothAdvances is not null;

    public PixelFont(GraphicsDevice device)
    {
        if (Data.Length != Glyphs * 5) throw new InvalidOperationException($"Font table has {Data.Length} bytes, expected {Glyphs * 5}");
        _device = device;
        string path = FancyVisual.AssetPath("type.adv");
        if (File.Exists(path))
        {
            var advances = File.ReadAllBytes(path);
            if (advances.Length == Glyphs)
            {
                _smooth = FancyVisual.LoadTexture(device, "type.png");
                _smoothAdvances = advances;
            }
        }
    }

    internal void Dispose()
    {
        foreach (var texture in _atlas.Values) texture.Dispose();
        _smooth?.Dispose();
    }

    private Texture2D Atlas(int dot)
    {
        if (_atlas.TryGetValue(dot, out var t)) return t;
        int cw = 6 * dot, ch = 9 * dot;
        var px = new Color[cw * Glyphs * ch];
        int stride = cw * Glyphs;
        for (int g = 0; g < Glyphs; g++)
            for (int col = 0; col < 5; col++)
            {
                byte bits = Data[g * 5 + col];
                for (int row = 0; row < 8; row++)
                {
                    if ((bits >> row & 1) == 0) continue;
                    for (int dy = 0; dy < dot; dy++)
                        for (int dx = 0; dx < dot; dx++)
                            px[(row * dot + dy) * stride + g * cw + col * dot + dx] = Color.White;
                }
            }
        t = new Texture2D(_device, stride, ch);
        t.SetData(px);
        return _atlas[dot] = t;
    }

    public static int LineHeight(int dot) => 10 * dot;
    public static int Advance(int dot) => 6 * dot;

    private static int SmoothSize(int dot) => dot == 1 ? 14 : dot * 12;

    private float GlyphAdvance(char glyph, int dot) =>
        HasSmoothFont ? _smoothAdvances![glyph - 32] * SmoothSize(dot) / (float)SmoothCellWidth : Advance(dot);

    private float LineWidth(ReadOnlySpan<char> text, int dot)
    {
        if (!HasSmoothFont) return text.Length * Advance(dot);
        float width = 0;
        foreach (char glyph in text) width += GlyphAdvance(glyph, dot);
        return width;
    }

    public static string Normalize(string s)
    {
        if (s.All(c => c is >= ' ' and <= '~' or '\n')) return s;
        var sb = new System.Text.StringBuilder(s.Length);
        foreach (var c in s)
            sb.Append(c switch
            {
                '×' => 'x', '—' or '–' => '-', '’' or '‘' => '\'', '“' or '”' => '"', '…' => '.', '≤' => '<', '≥' => '>',
                '•' or '·' => '*', '\n' => '\n', _ when c is >= ' ' and <= '~' => c, _ => '?',
            });
        return sb.ToString();
    }

    public int Measure(string text, int dot)
    {
        text = Normalize(text);
        int best = 0;
        foreach (var line in text.Split('\n')) best = Math.Max(best, (int)MathF.Ceiling(LineWidth(line, dot)));
        return best;
    }

    public void Draw(SpriteBatch sb, string text, Vector2 pos, Color color, int dot = 2)
    {
        text = Normalize(text);
        var smooth = HasSmoothFont ? _smooth : null;
        var atlas = smooth ?? Atlas(dot);
        int cw = 6 * dot, chh = 9 * dot;
        int size = SmoothSize(dot);
        float y = pos.Y;
        foreach (var line in text.Split('\n'))
        {
            float x = pos.X;
            foreach (var c in line)
            {
                int g = c - 32;
                if (g > 0 && g < Glyphs)
                {
                    if (smooth is null)
                        sb.Draw(atlas, new Vector2(MathF.Round(x), MathF.Round(y)), new Rectangle(g * cw, 0, cw, chh), color);
                    else
                        sb.Draw(atlas, new Rectangle((int)MathF.Round(x), (int)MathF.Round(y) - (dot == 1 ? 2 : dot),
                            size, size * SmoothCellHeight / SmoothCellWidth),
                            new Rectangle(g % 16 * SmoothCellWidth, g / 16 * SmoothCellHeight, SmoothCellWidth, SmoothCellHeight), color);
                }
                x += GlyphAdvance(c, dot);
            }
            y += LineHeight(dot);
        }
    }

    public void DrawShadow(SpriteBatch sb, string text, Vector2 pos, Color color, int dot = 2, Color? shadow = null)
    {
        Draw(sb, text, pos + new Vector2(dot, dot), shadow ?? new Color(0, 0, 0, 170), dot);
        Draw(sb, text, pos, color, dot);
    }

    public void DrawCentered(SpriteBatch sb, string text, Rectangle area, Color color, int dot = 2, bool shadow = false)
    {
        text = Normalize(text);
        int lines = text.Count(c => c == '\n') + 1;
        var size = new Vector2(Measure(text, dot), lines * LineHeight(dot) - dot);
        var p = new Vector2(area.X + (area.Width - size.X) / 2f, area.Y + (area.Height - size.Y) / 2f);
        if (shadow) DrawShadow(sb, text, p, color, dot); else Draw(sb, text, p, color, dot);
    }

    public string Truncate(string text, int maxWidth, int dot)
    {
        text = Normalize(text);
        if (HasSmoothFont)
        {
            text = text.Replace('\n', ' ');
            if (LineWidth(text, dot) <= maxWidth) return text;
            int count = Fit(text, maxWidth - GlyphAdvance('.', dot), dot);
            return text[..count] + ".";
        }
        int maxChars = Math.Max(1, maxWidth / Advance(dot));
        return text.Length <= maxChars ? text : text[..Math.Max(1, maxChars - 1)] + ".";
    }

    /// <summary>Word-wraps text into lines that fit <paramref name="maxWidth"/> pixels.</summary>
    public List<string> Wrap(string text, int maxWidth, int dot)
    {
        text = Normalize(text);
        var lines = new List<string>();
        foreach (var para in text.Split('\n'))
        {
            var cur = "";
            foreach (var word in para.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (cur.Length == 0) cur = word;
                else if (LineWidth(cur, dot) + GlyphAdvance(' ', dot) + LineWidth(word, dot) <= maxWidth) cur += " " + word;
                else { lines.Add(cur); cur = word; }
                int fit;
                while ((fit = Fit(cur, maxWidth, dot)) < cur.Length) { lines.Add(cur[..fit]); cur = cur[fit..]; }
            }
            lines.Add(cur);
        }
        return lines;
    }

    private int Fit(ReadOnlySpan<char> text, float maxWidth, int dot)
    {
        if (!HasSmoothFont) return Math.Min(text.Length, Math.Max(1, (int)maxWidth / Advance(dot)));
        float width = 0;
        int count = 0;
        while (count < text.Length)
        {
            width += GlyphAdvance(text[count], dot);
            if (width > maxWidth && count > 0) break;
            count++;
        }
        return count;
    }

    public void DrawWrapped(SpriteBatch sb, string text, Rectangle area, Color color, int dot = 2, int maxLines = int.MaxValue)
    {
        var lines = Wrap(text, area.Width, dot);
        int y = area.Y, n = 0;
        foreach (var l in lines)
        {
            if (n++ >= maxLines || y + LineHeight(dot) > area.Bottom + dot * 2) break;
            Draw(sb, l, new Vector2(area.X, y), color, dot);
            y += LineHeight(dot);
        }
    }
}

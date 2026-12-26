// 261130_code
// 261130_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheRogue.Data;

namespace TheRogue;

/// <summary>
/// Draws text from the font images made by tools/make-ui-font.ps1. For a size between the images, it makes
/// one of exactly that many screen pixels from the largest image, so text is never stretched or squeezed
/// much by the sprite batch and stays sharp, however large a card or the window is.
/// </summary>
internal sealed class UiFont : IDisposable
{
    private readonly GraphicsDevice _device;
    private readonly (FontAtlas Atlas, Texture2D Image, Dictionary<char, FontGlyph> Glyphs)[] _atlases;
    // Images made from the largest one, by the whole number of screen pixels the text is.
    private readonly Dictionary<int, (FontAtlas Atlas, Texture2D Image, Dictionary<char, FontGlyph> Glyphs)> _made = [];
    private Color[]? _source;

    /// <summary>
    /// Screen pixels per unit of text size, so that a scaled screen picks a large enough font image.
    /// </summary>
    public float PixelScale { get; set; } = 1;

    /// <summary>Loads a font file and its images.</summary>
    /// <param name="device">The graphics device to load the images on.</param>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="file">The font file's path inside AppData.</param>
    public UiFont(GraphicsDevice device, GameData data, string file)
    {
        _device = device;
        _atlases = [.. data.Load<FontFile>(file).Atlases
            .OrderBy(atlas => atlas.Size)
            .Select(atlas => (atlas, data.LoadTexture(device, atlas.Image),
                atlas.Glyphs.ToDictionary(glyph => (char)glyph.Code)))];
    }

    /// <summary>Measures a line of text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="size">The text size.</param>
    /// <returns>The width of the line.</returns>
    public float Width(string text, float size)
    {
        var (atlas, _, glyphs) = Pick(size);
        return text.Sum(c => Glyph(glyphs, c).Advance) * size / atlas.Size;
    }

    /// <summary>Draws one line centred on a point, shrunk if needed to fit the width.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="text">The text.</param>
    /// <param name="centre">The point to centre on.</param>
    /// <param name="size">The text size.</param>
    /// <param name="color">The text colour.</param>
    /// <param name="maxWidth">The width the text is shrunk to fit.</param>
    public void DrawCentred(SpriteBatch sprites, string text, Vector2 centre, float size, Color color,
        float maxWidth = float.MaxValue)
    {
        float width = Width(text, size);
        if (width > maxWidth)
        {
            size *= maxWidth / width;
            width = maxWidth;
        }

        var (atlas, image, glyphs) = Pick(size);
        float scale = size / atlas.Size;
        var position = new Vector2(
            MathF.Round(centre.X - width / 2), MathF.Round(centre.Y - atlas.LineHeight * scale / 2));
        foreach (char c in text)
        {
            FontGlyph glyph = Glyph(glyphs, c);
            sprites.Draw(image, position - new Vector2(atlas.Padding * scale, 0),
                new Rectangle(glyph.X, glyph.Y, glyph.Width, atlas.LineHeight), color, 0, Vector2.Zero,
                scale, SpriteEffects.None, 0);
            position.X += glyph.Advance * scale;
        }
    }

    /// <summary>Draws one line from its top left corner, shrunk if needed to fit the width.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="text">The text.</param>
    /// <param name="topLeft">The line's top left corner.</param>
    /// <param name="size">The text size.</param>
    /// <param name="color">The text colour.</param>
    /// <param name="maxWidth">The width the text is shrunk to fit.</param>
    public void DrawLeft(SpriteBatch sprites, string text, Vector2 topLeft, float size, Color color,
        float maxWidth = float.MaxValue)
    {
        float width = Math.Min(Width(text, size), maxWidth);
        var (atlas, _, _) = Pick(size);
        DrawCentred(sprites, text, topLeft + new Vector2(width / 2, atlas.LineHeight * size / atlas.Size / 2),
            size, color, maxWidth);
    }

    /// <summary>Breaks text into lines at its spaces.</summary>
    /// <param name="text">The text.</param>
    /// <param name="size">The text size.</param>
    /// <param name="maxWidth">The width of a line.</param>
    /// <param name="maxLines">The most lines; the last takes whatever is left.</param>
    /// <returns>The lines. A single word wider than a line is not broken.</returns>
    public List<string> Wrap(string text, float size, float maxWidth, int maxLines)
    {
        List<string> lines = [];
        foreach (string word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (lines.Count > 0 && (lines.Count == maxLines || Width($"{lines[^1]} {word}", size) <= maxWidth))
                lines[^1] = $"{lines[^1]} {word}";
            else
                lines.Add(word);
        }

        return lines;
    }

    // The smallest image at least as large as the text, so letters are only ever scaled down.
    /// <summary>Chooses the font image for a text size.</summary>
    /// <param name="size">The text size.</param>
    /// <returns>The smallest image at least that size, or the largest there is.</returns>
    private (FontAtlas Atlas, Texture2D Image, Dictionary<char, FontGlyph> Glyphs) Pick(float size)
    {
        int wanted = (int)MathF.Round(size * PixelScale);
        var largest = _atlases[^1];
        if (wanted < 4 || wanted >= largest.Atlas.Size)
        {
            foreach (var entry in _atlases)
            {
                if (entry.Atlas.Size >= size * PixelScale)
                    return entry;
            }

            return largest;
        }

        // An image of exactly that size, if the font has one; otherwise one made from the largest.
        foreach (var entry in _atlases)
        {
            if (entry.Atlas.Size == wanted)
                return entry;
        }

        if (!_made.TryGetValue(wanted, out var made))
            _made[wanted] = made = Make(largest, wanted);
        return made;
    }

    /// <summary>
    /// Shrinks a font image to a smaller size, averaging the pixels each new one covers, so thin strokes stay
    /// even and clear.
    /// </summary>
    /// <param name="from">The image to shrink.</param>
    /// <param name="size">The new text size in pixels.</param>
    /// <returns>The smaller font image, with its characters placed again.</returns>
    private (FontAtlas Atlas, Texture2D Image, Dictionary<char, FontGlyph> Glyphs) Make(
        (FontAtlas Atlas, Texture2D Image, Dictionary<char, FontGlyph> Glyphs) from, int size)
    {
        FontAtlas source = from.Atlas;
        _source ??= GetPixels(from.Image);
        int sourceWidth = from.Image.Width;
        float k = size / (float)source.Size;
        int lineHeight = Math.Max(1, (int)MathF.Ceiling(source.LineHeight * k));
        int width = Math.Max(64, (int)MathF.Ceiling(from.Image.Width * k));

        // Lay the characters out in rows, with a clear pixel between them.
        var placed = new List<(FontGlyph Old, int X, int Y, int Width)>();
        int x = 0;
        int y = 0;
        foreach (FontGlyph glyph in source.Glyphs)
        {
            int cell = Math.Max(1, (int)MathF.Round(glyph.Width * k));
            if (x + cell > width)
            {
                x = 0;
                y += lineHeight + 1;
            }

            placed.Add((glyph, x, y, cell));
            x += cell + 1;
        }

        int height = y + lineHeight;
        var pixels = new Color[width * height];
        foreach ((FontGlyph old, int gx, int gy, int cell) in placed)
        {
            for (int dy = 0; dy < lineHeight; dy++)
            {
                float y0 = old.Y + dy * (float)source.LineHeight / lineHeight;
                float y1 = old.Y + (dy + 1) * (float)source.LineHeight / lineHeight;
                for (int dx = 0; dx < cell; dx++)
                {
                    float x0 = old.X + dx * (float)old.Width / cell;
                    float x1 = old.X + (dx + 1) * (float)old.Width / cell;
                    pixels[(gy + dy) * width + gx + dx] = Average(_source, sourceWidth, x0, x1, y0, y1);
                }
            }
        }

        var image = new Texture2D(_device, width, height);
        image.SetData(pixels);
        FontGlyph[] glyphs = [.. placed.Select(p => new FontGlyph(p.Old.Code, p.X, p.Y, p.Width, p.Old.Advance * k))];
        var atlas = new FontAtlas("", size, lineHeight, (int)MathF.Round(source.Padding * k), glyphs);
        return (atlas, image, glyphs.ToDictionary(glyph => (char)glyph.Code));
    }

    private static Color[] GetPixels(Texture2D image)
    {
        var pixels = new Color[image.Width * image.Height];
        image.GetData(pixels);
        return pixels;
    }

    // The average of the pixels in a box, where the edges may cut pixels. The pixels are premultiplied.
    private static Color Average(Color[] pixels, int width, float x0, float x1, float y0, float y1)
    {
        float r = 0, g = 0, b = 0, a = 0, total = 0;
        for (int py = (int)MathF.Floor(y0); py < (int)MathF.Ceiling(y1); py++)
        {
            float wy = MathF.Min(py + 1, y1) - MathF.Max(py, y0);
            for (int px = (int)MathF.Floor(x0); px < (int)MathF.Ceiling(x1); px++)
            {
                float weight = wy * (MathF.Min(px + 1, x1) - MathF.Max(px, x0));
                Color c = pixels[py * width + px];
                r += c.R * weight;
                g += c.G * weight;
                b += c.B * weight;
                a += c.A * weight;
                total += weight;
            }
        }

        return total <= 0
            ? Color.Transparent
            : new Color((byte)MathF.Round(r / total), (byte)MathF.Round(g / total), (byte)MathF.Round(b / total),
                (byte)MathF.Round(a / total));
    }

    /// <summary>Frees the font images this font made. The ones loaded from files belong to the loader.</summary>
    public void Dispose()
    {
        foreach (var entry in _made.Values)
            entry.Image.Dispose();
        _made.Clear();
    }

    /// <summary>Finds a character in a font image.</summary>
    /// <param name="glyphs">The image's characters.</param>
    /// <param name="c">The character wanted.</param>
    /// <returns>The character, or <c>?</c> if the font does not have it.</returns>
    private static FontGlyph Glyph(Dictionary<char, FontGlyph> glyphs, char c) =>
        glyphs.TryGetValue(c, out FontGlyph? glyph) ? glyph : glyphs['?'];
}

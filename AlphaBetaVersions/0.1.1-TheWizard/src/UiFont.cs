// 261130_code
// 261130_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheWizard.Data;

namespace TheWizard;

/// <summary>Draws text from the font images made by tools/make-ui-font.ps1.</summary>
internal sealed class UiFont
{
    private readonly (FontAtlas Atlas, Texture2D Image, Dictionary<char, FontGlyph> Glyphs)[] _atlases;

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
        foreach (var entry in _atlases)
        {
            if (entry.Atlas.Size >= size * PixelScale)
                return entry;
        }

        return _atlases[^1];
    }

    /// <summary>Finds a character in a font image.</summary>
    /// <param name="glyphs">The image's characters.</param>
    /// <param name="c">The character wanted.</param>
    /// <returns>The character, or <c>?</c> if the font does not have it.</returns>
    private static FontGlyph Glyph(Dictionary<char, FontGlyph> glyphs, char c) =>
        glyphs.TryGetValue(c, out FontGlyph? glyph) ? glyph : glyphs['?'];
}

// 261130_code
// 261130_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace TheWizard;

/// <summary>
/// Draws rectangles with rounded corners: straight strips, joined by quarter circles made at the size
/// they appear on screen so that their edges stay smooth.
/// </summary>
/// <param name="device">The graphics device to draw with.</param>
internal sealed class RoundedShapes(GraphicsDevice device) : IDisposable
{
    // Corner images by their radius and line width in screen pixels; a width of the radius is solid.
    private readonly Dictionary<(int Radius, int Width), Texture2D> _corners = [];
    private Texture2D? _pixel;

    /// <summary>Screen pixels per drawing unit.</summary>
    public float PixelScale { get; set; } = 1;

    /// <summary>Draws a filled rounded rectangle.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="area">The rectangle.</param>
    /// <param name="radius">The corner radius.</param>
    /// <param name="color">The fill colour.</param>
    public void Fill(SpriteBatch sprites, Rectangle area, int radius, Color color)
    {
        radius = Math.Clamp(radius, 0, Math.Min(area.Width, area.Height) / 2);
        Strip(sprites, new Rectangle(area.X + radius, area.Y, area.Width - 2 * radius, area.Height), color);
        Strip(sprites, new Rectangle(area.X, area.Y + radius, radius, area.Height - 2 * radius), color);
        Strip(sprites, new Rectangle(area.Right - radius, area.Y + radius, radius, area.Height - 2 * radius), color);
        Corners(sprites, area, radius, radius, color);
    }

    /// <summary>Draws the border of a rounded rectangle, inside its edges.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="area">The rectangle.</param>
    /// <param name="radius">The corner radius of the outer edge.</param>
    /// <param name="width">The border thickness.</param>
    /// <param name="color">The border colour.</param>
    public void Outline(SpriteBatch sprites, Rectangle area, int radius, int width, Color color)
    {
        // A corner is at least as large as the border is thick, so the straight parts do not overlap.
        radius = Math.Clamp(Math.Max(radius, width), 0, Math.Min(area.Width, area.Height) / 2);
        int across = area.Width - 2 * radius;
        int down = area.Height - 2 * radius;
        Strip(sprites, new Rectangle(area.X + radius, area.Y, across, width), color);
        Strip(sprites, new Rectangle(area.X + radius, area.Bottom - width, across, width), color);
        Strip(sprites, new Rectangle(area.X, area.Y + radius, width, down), color);
        Strip(sprites, new Rectangle(area.Right - width, area.Y + radius, width, down), color);
        Corners(sprites, area, radius, width, color);
    }

    /// <summary>Draws a plain rectangle, skipping an empty one.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="area">The rectangle.</param>
    /// <param name="color">The fill colour.</param>
    private void Strip(SpriteBatch sprites, Rectangle area, Color color)
    {
        if (area.Width <= 0 || area.Height <= 0)
            return;

        if (_pixel is null)
        {
            _pixel = new Texture2D(device, 1, 1);
            _pixel.SetData([Color.White]);
        }

        sprites.Draw(_pixel, area, color);
    }

    /// <summary>Draws the four corners from one quarter circle, mirrored as needed.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="area">The rounded rectangle.</param>
    /// <param name="radius">The corner radius.</param>
    /// <param name="width">The line width; the radius itself gives a solid corner.</param>
    /// <param name="color">The colour.</param>
    private void Corners(SpriteBatch sprites, Rectangle area, int radius, int width, Color color)
    {
        if (radius <= 0)
            return;

        int pixels = Math.Max(1, (int)MathF.Round(radius * PixelScale));
        int line = Math.Clamp((int)MathF.Round(width * PixelScale), 1, pixels);
        Texture2D corner = Corner(pixels, line);
        var size = new Point(radius, radius);
        Draw(area.Left, area.Top, SpriteEffects.None);
        Draw(area.Right - radius, area.Top, SpriteEffects.FlipHorizontally);
        Draw(area.Left, area.Bottom - radius, SpriteEffects.FlipVertically);
        Draw(area.Right - radius, area.Bottom - radius,
            SpriteEffects.FlipHorizontally | SpriteEffects.FlipVertically);

        void Draw(int x, int y, SpriteEffects flip) => sprites.Draw(
            corner, new Rectangle(new Point(x, y), size), null, color, 0, Vector2.Zero, flip, 0);
    }

    /// <summary>Gets the top left quarter of a circle or ring, making it the first time.</summary>
    /// <param name="radius">The outer radius in screen pixels.</param>
    /// <param name="width">The line width in screen pixels.</param>
    /// <returns>The image, which this object disposes.</returns>
    private Texture2D Corner(int radius, int width)
    {
        if (_corners.TryGetValue((radius, width), out Texture2D? texture))
            return texture;

        var pixels = new Color[radius * radius];
        for (int y = 0; y < radius; y++)
        {
            for (int x = 0; x < radius; x++)
            {
                // How much of the pixel is inside the outer circle and outside the inner one.
                float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius));
                float cover = Math.Clamp(radius - distance + 0.5f, 0, 1);
                if (width < radius)
                    cover *= Math.Clamp(distance - (radius - width) + 0.5f, 0, 1);
                pixels[y * radius + x] = Color.White * cover;
            }
        }

        texture = new Texture2D(device, radius, radius);
        texture.SetData(pixels);
        _corners.Add((radius, width), texture);
        return texture;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _pixel?.Dispose();
        foreach (Texture2D texture in _corners.Values)
            texture.Dispose();
        _corners.Clear();
    }
}

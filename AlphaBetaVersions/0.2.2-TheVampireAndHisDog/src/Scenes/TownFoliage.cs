// 261206_code
// 261205_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheVampireAndHisDog.Data;

namespace TheVampireAndHisDog.Scenes;

/// <summary>Animates selected foliage in the town painting using feathered copies of treetops.</summary>
internal sealed class TownFoliage : IDisposable
{
    private readonly (Rectangle Bounds, Texture2D Texture)[] _trees;

    /// <summary>Copies the treetop areas and feathers them into the painting.</summary>
    /// <param name="art">The original town artwork.</param>
    /// <param name="regions">The treetop bounds in artwork pixels.</param>
    public TownFoliage(Texture2D art, ButtonBox[] regions)
    {
        Rectangle[] bounds = [.. regions.Select(region => region.Bounds)];
        foreach (Rectangle region in bounds)
        {
            if (region.Width <= 0 || region.Height <= 0 || !art.Bounds.Contains(region))
                throw new InvalidDataException("Game/Town/Town.json: each windTrees area must fit inside the artwork.");
        }

        var source = new Color[art.Width * art.Height];
        art.GetData(source);
        _trees = new (Rectangle, Texture2D)[bounds.Length];
        for (int i = 0; i < bounds.Length; i++)
        {
            Rectangle region = bounds[i];
            var pixels = new Color[region.Width * region.Height];
            for (int y = 0; y < region.Height; y++)
            {
                for (int x = 0; x < region.Width; x++)
                {
                    float across = (x + 0.5f) * 2 / region.Width - 1;
                    float down = (y + 0.5f) * 2 / region.Height - 1;
                    float edge = 1 - MathF.Sqrt(across * across + down * down);
                    float opacity = MathHelper.SmoothStep(0, 1, MathHelper.Clamp(edge * 3, 0, 1));
                    pixels[y * region.Width + x] = source[(region.Y + y) * art.Width + region.X + x] * opacity;
                }
            }

            var texture = new Texture2D(art.GraphicsDevice, region.Width, region.Height);
            texture.SetData(pixels);
            _trees[i] = (region, texture);
        }
    }

    /// <summary>Draws the foliage bending and settling in rolling gusts.</summary>
    /// <param name="sprites">The active town artwork batch.</param>
    /// <param name="area">The displayed artwork area.</param>
    /// <param name="artSize">The source artwork size.</param>
    /// <param name="seconds">The weather animation time.</param>
    /// <param name="tint">The current town lighting tint.</param>
    public void Draw(SpriteBatch sprites, Rectangle area, Point artSize, double seconds, Color tint)
    {
        var scale = new Vector2(area.Width / (float)artSize.X, area.Height / (float)artSize.Y);
        for (int i = 0; i < _trees.Length; i++)
        {
            var (bounds, texture) = _trees[i];
            float gust = (float)(Math.Sin(seconds * 1.45 - i * 0.7) * 0.65 + Math.Sin(seconds * 2.8 + i) * 0.35);
            var pivot = new Vector2(bounds.Width / 2f, bounds.Height * 0.82f);
            var position = area.Location.ToVector2() +
                (bounds.Location.ToVector2() + pivot + new Vector2(gust * 4, 0)) * scale;
            sprites.Draw(texture, position, null, tint, gust * 0.065f, pivot, scale, SpriteEffects.None, 0);
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var (_, texture) in _trees)
            texture.Dispose();
    }
}

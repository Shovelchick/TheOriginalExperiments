// 261206_code
// 261205_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheVampireAndHisDog.Data;

namespace TheVampireAndHisDog.Scenes;

/// <summary>Builds lit and unlit versions of Maude’s time-of-day lantern designs.</summary>
internal sealed class TownLanternArt : IDisposable
{
    private const int Width = 28;
    private const int Height = 37;
    private readonly Dictionary<TownLanternStyle, (Texture2D Dark, Texture2D Lit)> _designs = [];

    /// <summary>Creates the scene-owned lantern textures.</summary>
    /// <param name="device">The graphics device.</param>
    public TownLanternArt(GraphicsDevice device)
    {
        foreach (TownLanternStyle style in Enum.GetValues<TownLanternStyle>())
            _designs.Add(style, (Create(device, style, false), Create(device, style, true)));
    }

    /// <summary>Draws the selected fixture over the doorway masonry.</summary>
    /// <param name="sprites">The active sprite batch.</param>
    /// <param name="position">The center of the lantern glass.</param>
    /// <param name="scale">The artwork scale.</param>
    /// <param name="lighting">The current time and tint.</param>
    /// <param name="lit">Whether the lantern's circuit is active.</param>
    public void Draw(SpriteBatch sprites, Vector2 position, Vector2 scale, TownLighting lighting, bool lit)
    {
        var design = _designs[lighting.LanternStyle];
        sprites.Draw(lit ? design.Lit : design.Dark, position, null, lit ? Color.White : lighting.Tint,
            0, new Vector2(Width / 2f, 21), scale, SpriteEffects.None, 0);
    }

    /// <summary>Rasterizes a fixture silhouette, metal frame and shaded glass.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="style">The fixture profile and metal finish.</param>
    /// <param name="lit">Whether the glass is illuminated.</param>
    /// <returns>The finished fixture texture.</returns>
    private static Texture2D Create(GraphicsDevice device, TownLanternStyle style, bool lit)
    {
        var (halfWidth, top, bottom, roof, metal) = style switch
        {
            TownLanternStyle.Copper => (9, 15, 29, 7, new Color(138, 78, 44)),
            TownLanternStyle.BronzeGlobe => (11, 12, 31, 9, new Color(120, 83, 46)),
            TownLanternStyle.Brass => (7, 10, 31, 5, new Color(169, 131, 57)),
            TownLanternStyle.Gothic => (6, 12, 34, 1, new Color(70, 69, 75)),
            _ => (8, 12, 29, 8, new Color(82, 77, 66))
        };

        var pixels = new Color[Width * Height];
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                float side = x + 0.5f - Width / 2f;
                float across = MathF.Abs(side);
                float depth = (y - top) / (float)(bottom - top);
                float bodyWidth = style switch
                {
                    TownLanternStyle.Copper => halfWidth - 3 * depth,
                    TownLanternStyle.BronzeGlobe => halfWidth * MathF.Sqrt(MathF.Max(0.24f, 1 - MathF.Pow(depth * 2 - 1, 2))),
                    TownLanternStyle.Brass => halfWidth - MathF.Max(0, MathF.Abs(depth - 0.5f) - 0.24f) * 11,
                    TownLanternStyle.Gothic => halfWidth + (1 - depth) * 2,
                    _ => halfWidth
                };

                Color pixel = Color.Transparent;
                bool housing = y >= top && y <= bottom && across <= bodyWidth;
                if (housing)
                {
                    bool frame = across >= bodyWidth - 1.8f || y <= top + 2 || y >= bottom - 2 || across < 1;
                    float fire = MathF.Max(0, 1 - MathF.Abs(depth - 0.55f) * 1.7f - across * 0.035f);
                    pixel = frame ? metal * (side < 0 ? 0.88f : 0.69f) :
                        lit ? Color.Lerp(new Color(171, 84, 24), new Color(255, 223, 124), fire) : new Color(51, 44, 40);
                }
                else if ((y >= roof && y < top && across <= 1 + (halfWidth + 1) * (y - roof) / (float)(top - roof)) ||
                    (y > bottom && y <= bottom + 2 && across < halfWidth - 2) ||
                    (y <= roof + 2 && y >= 3 && across <= 1.5f))
                {
                    pixel = metal * (side < 0 ? 1f : 0.67f);
                }
                pixels[y * Width + x] = pixel;
            }
        }

        // Keep dark metal opaque in an alpha-blended batch.
        for (int i = 0; i < pixels.Length; i++)
        {
            if (pixels[i].A != 0)
                pixels[i] = new Color((int)pixels[i].R, pixels[i].G, pixels[i].B);
        }
        var texture = new Texture2D(device, Width, Height);
        texture.SetData(pixels);
        return texture;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var (dark, lit) in _designs.Values)
        {
            dark.Dispose();
            lit.Dispose();
        }
    }
}

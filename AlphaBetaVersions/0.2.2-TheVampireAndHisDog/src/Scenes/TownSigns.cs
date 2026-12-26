// 261206_code
// 261206_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheVampireAndHisDog.Data;

namespace TheVampireAndHisDog.Scenes;

/// <summary>Draws weathered white emblems painted on building doors.</summary>
internal sealed class TownSigns : IDisposable
{
    private readonly TownSign[] _signs;
    private readonly Texture2D _paint;

    /// <summary>Creates the worn paint texture used for the ground emblems.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="signs">The emblem positions and perspective settings.</param>
    public TownSigns(GraphicsDevice device, TownSign[] signs)
    {
        _signs = signs;
        const int width = 64;
        const int height = 7;
        var pixels = new Color[width * height];
        var random = new Random(3147);
        for (int y = 0; y < height; y++)
        {
            float edge = 1f - MathF.Abs(y - 3) / 3;
            for (int x = 0; x < width; x++)
            {
                float grain = random.NextSingle();
                float opacity = Math.Min(1, edge * 1.8f) * (0.88f + grain * 0.12f);
                pixels[y * width + x] = Color.White * opacity;
            }
        }

        _paint = new Texture2D(device, width, height);
        _paint.SetData(pixels);
    }

    /// <summary>Draws the emblems against the door panels before weather.</summary>
    /// <param name="sprites">The town sprite batch, closed on entry.</param>
    /// <param name="area">The fitted artwork rectangle.</param>
    /// <param name="artSize">The source artwork size.</param>
    public void Draw(SpriteBatch sprites, Rectangle area, Point artSize)
    {
        Vector2 scale = new(area.Width / (float)artSize.X, area.Height / (float)artSize.Y);
        foreach (TownSign sign in _signs)
        {
            if (sign.Emblem == TownSignEmblem.None)
                continue;

            var perspective = Matrix.Identity;
            perspective.M12 = sign.Slope;
            perspective.M21 = sign.Lean;
            perspective.M22 = 0.93f;
            Rectangle outline = EmblemBounds(sign.Emblem);
            Vector2 center = outline.Location.ToVector2() + outline.Size.ToVector2() * 0.5f;
            float fit = 50f / Math.Max(outline.Width, outline.Height);
            Matrix transform = Matrix.CreateTranslation(-center.X, -center.Y, 0) *
                Matrix.CreateScale(fit, fit, 1) * perspective *
                Matrix.CreateScale(scale.X * sign.Scale, scale.Y * sign.Scale, 1) *
                Matrix.CreateTranslation(area.X + sign.X * scale.X, area.Y + sign.Y * scale.Y, 0);
            sprites.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: transform);
            DrawEmblem(sprites, sign.Emblem);
            sprites.End();
        }
    }

    /// <summary>Returns the outline bounds used to align and size the emblem without stretching it.</summary>
    /// <param name="emblem">The outline to measure.</param>
    /// <returns>The bounds in the emblem's drawing coordinates.</returns>
    private static Rectangle EmblemBounds(TownSignEmblem emblem) => emblem switch
    {
        TownSignEmblem.Stein => new(9, 4, 46, 49),
        TownSignEmblem.Bed => new(6, 12, 49, 37),
        TownSignEmblem.CelticCross => new(13, 4, 36, 50),
        TownSignEmblem.CrossedSwords => new(5, 3, 51, 52),
        TownSignEmblem.Shield => new(9, 6, 42, 48),
        TownSignEmblem.Potion => new(10, 6, 40, 48),
        _ => new(0, 0, 50, 50)
    };

    /// <summary>Paints an outline emblem in its local coordinates.</summary>
    /// <param name="sprites">The active, transformed sprite batch.</param>
    /// <param name="emblem">The requested symbol.</param>
    private void DrawEmblem(SpriteBatch sprites, TownSignEmblem emblem)
    {
        switch (emblem)
        {
            case TownSignEmblem.Stein:
                Path([(11, 13), (40, 13), (39, 48), (35, 53), (16, 53), (12, 48), (11, 13)]);
                Path([(40, 21), (46, 19), (53, 22), (55, 28), (54, 37), (50, 43), (39, 44)]);
                Path([(40, 28), (46, 25), (49, 28), (49, 35), (46, 38), (40, 38)]);
                Path([(9, 13), (13, 9), (22, 8), (24, 4), (29, 4), (31, 8), (39, 9), (42, 13)]);
                Path([(20, 22), (20, 45)]);
                Path([(31, 22), (31, 45)]);
                break;
            case TownSignEmblem.Bed:
                Path([(6, 49), (6, 14), (8, 12), (12, 12), (14, 15), (14, 25), (49, 25), (55, 30),
                    (55, 49), (50, 49), (50, 43), (11, 43), (11, 49), (6, 49)]);
                Path([(14, 35), (54, 35)]);
                Path([(15, 25), (16, 20), (19, 18), (27, 18), (31, 21), (32, 25)]);
                Path([(35, 26), (35, 35)]);
                break;
            case TownSignEmblem.CelticCross:
                Path([(26, 4), (36, 4), (36, 19), (49, 19), (49, 29), (36, 29), (36, 54),
                    (26, 54), (26, 29), (13, 29), (13, 19), (26, 19), (26, 4)]);
                Path([(26, 11), (21, 12), (17, 15), (15, 19)]);
                Path([(36, 11), (41, 12), (45, 15), (47, 19)]);
                Path([(15, 29), (18, 34), (22, 37), (26, 38)]);
                Path([(47, 29), (44, 34), (40, 37), (36, 38)]);
                break;
            case TownSignEmblem.CrossedSwords:
                Sword(mirror: false);
                Sword(mirror: true);
                break;
            case TownSignEmblem.Shield:
                Path([(9, 12), (20, 11), (30, 6), (40, 11), (51, 12), (50, 28), (47, 38),
                    (41, 46), (30, 54), (19, 46), (13, 38), (10, 28), (9, 12)]);
                break;
            case TownSignEmblem.Potion:
                Path([(23, 6), (37, 6), (37, 13), (34, 13), (34, 22), (45, 31), (50, 41),
                    (48, 49), (42, 54), (18, 54), (12, 49), (10, 41), (15, 31), (26, 22),
                    (26, 13), (23, 13), (23, 6)]);
                Path([(13, 37), (21, 35), (30, 39), (39, 42), (48, 39)]);
                break;
        }

        void Sword(bool mirror)
        {
            Path([(48, 5), (56, 3), (55, 12), (30, 41), (24, 36), (48, 5)], mirror);
            Path([(20, 33), (33, 44)], mirror);
            Path([(24, 37), (15, 47), (20, 52), (29, 42)], mirror);
            Path([(14, 46), (11, 49), (17, 55), (20, 52)], mirror);
        }

        void Path(ReadOnlySpan<(int X, int Y)> points, bool mirror = false)
        {
            for (int i = 1; i < points.Length; i++)
            {
                var a = points[i - 1];
                var b = points[i];
                var start = new Vector2(mirror ? 61 - a.X : a.X, a.Y);
                var end = new Vector2(mirror ? 61 - b.X : b.X, b.Y);
                Vector2 delta = end - start;
                sprites.Draw(_paint, start, null, Color.White, MathF.Atan2(delta.Y, delta.X),
                    new Vector2(0, _paint.Height / 2f), new Vector2((delta.Length() + 0.8f) / _paint.Width, 4.6f / _paint.Height),
                    SpriteEffects.None, 0);
            }
        }
    }

    /// <inheritdoc/>
    public void Dispose() => _paint.Dispose();
}

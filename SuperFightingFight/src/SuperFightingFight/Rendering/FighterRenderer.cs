using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SuperFightingFight.Core;

namespace SuperFightingFight.Rendering;

public static class ColorExtensions
{
    public static Color ToColor(this Rgb rgb) => new(rgb.R, rgb.G, rgb.B);

    public static Color Shade(this Color color, float factor) => new(
        Math.Min(255, (int)(color.R * factor)),
        Math.Min(255, (int)(color.G * factor)),
        Math.Min(255, (int)(color.B * factor)),
        color.A);
}

/// <summary>Sculpts an articulated fighter from a pose and draws it as a lit sprite.</summary>
public sealed class FighterRenderer : IDisposable
{
    // The area around the feet that any pose fits inside, in pose units.
    private static readonly Rectangle Stage = new(-170, -300, 340, 345);

    private readonly GraphicsDevice _device;
    private readonly Sculptor _sculptor = new();
    private readonly Texture2D?[] _textures = new Texture2D?[4];
    private readonly Dictionary<(string, int, int), Texture2D> _portraits = [];
    private int _next;

    private readonly FancyArt _art;

    public FighterRenderer(GraphicsDevice device, FancyArt art) => (_device, _art) = (device, art);

    /// <summary>Whether to draw the rendered pictures, where a fighter has them.</summary>
    public bool Fancy { get; set; }

    /// <summary>Light that edges the figures; screens set it to suit their backdrop.</summary>
    public Color Rim { get; set; } = new(150, 170, 255);

    /// <summary>Ambient colour tint applied to Fancy-mode sprites so they sit naturally in each stage.</summary>
    public Color LightTint { get; set; } = Color.White;

    /// <summary>Draws a fighter standing at <paramref name="feet"/> under the canvas's current camera.</summary>
    public Sprite Draw(Canvas canvas, Character character, Vector2 feet, int facing, Pose pose, int time, bool mirrorColors = false, Color? wash = null)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(character);
        if (Fancy && _art.Fighter(character.Id) is { } set)
        {
            return DrawRendered(canvas, set, character, feet, facing, pose, mirrorColors, wash is not null, LightTint);
        }

        var scale = canvas.Scale * character.Height;
        var width = (int)(Stage.Width * scale);
        var height = (int)(Stage.Height * scale);
        _sculptor.Begin(width, height);
        var origin = new Vector2(-Stage.X * scale, -Stage.Y * scale);
        new Figure(_sculptor, character, origin, scale, facing, pose, time, mirrorColors).Build();
        _sculptor.Light(Rim, wash);

        var slot = _next++ % _textures.Length;
        var texture = _textures[slot];
        if (texture is null || texture.Width != width || texture.Height != height)
        {
            texture?.Dispose();
            _textures[slot] = texture = new Texture2D(_device, width, height);
        }

        texture.SetData(_sculptor.Pixels);
        var sprite = new Sprite(texture, (feet * canvas.Scale) + canvas.Offset - origin);
        canvas.Image(sprite.Texture, sprite.Position, Color.White);
        return sprite;
    }

    private static Sprite DrawRendered(Canvas canvas, SpriteSet set, Character character, Vector2 feet, int facing, Pose pose, bool mirrorColors, bool flash, Color lightTint)
    {
        var frame = set.Closest(pose);

        // Screen pixels per pose unit, and per pixel of the rendered picture.
        var unit = canvas.Scale * character.Height;
        var scale = unit * set.Size / frame.SquarePixels;
        var across = facing < 0 ? frame.SquarePixels - frame.Corner.X - frame.Texture.Width : frame.Corner.X;
        var left = facing < 0 ? -(set.MinX + set.Size) : set.MinX;
        var position = (feet * canvas.Scale) + canvas.Offset
            + new Vector2((left * unit) + (across * scale), (-(set.MinY + set.Size) * unit) + (frame.Corner.Y * scale));
        var sprite = new Sprite(frame.Texture, position, scale, facing < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None);

        // Match the sprite to the stage lighting; mirror matches shift cooler to tell the two fighters apart.
        var tint = mirrorColors ? new Color(lightTint.ToVector3() * new Vector3(0.65f, 0.75f, 1f)) : lightTint;
        canvas.Image(sprite.Texture, position, tint, scale, sprite.Flip);
        if (flash)
        {
            canvas.Image(sprite.Texture, position, Color.White * 0.7f, scale, sprite.Flip, blend: BlendState.Additive);
        }

        return sprite;
    }

    /// <summary>A head-and-shoulders picture filling a tile, built once and cached.</summary>
    public void Portrait(Canvas canvas, Character character, Rectangle tile)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(character);
        if (Fancy && _art.Fighter(character.Id) is { } set)
        {
            RenderedPortrait(canvas, set, tile);
            return;
        }

        var key = (character.Id, tile.Width, tile.Height);
        if (!_portraits.TryGetValue(key, out var texture))
        {
            var scale = tile.Height / 58f;
            var pose = Poses.Stance with { Lean = 4, HandFront = new(34, 92), HandBack = new(-18, 92) };
            var head = Figure.HeadCentre(pose);
            var origin = new Vector2((tile.Width / 2f) - (head.X * scale), (tile.Height * 0.42f) + (head.Y * scale));
            _sculptor.Begin(tile.Width, tile.Height);
            new Figure(_sculptor, character, origin, scale, 1, pose, 0, false).Build();
            _sculptor.Light(Rim);
            _portraits[key] = texture = new Texture2D(_device, tile.Width, tile.Height);
            texture.SetData(_sculptor.Pixels);
        }

        canvas.Image(texture, (new Vector2(tile.X, tile.Y) * canvas.Scale) + canvas.Offset, Color.White);
    }

    // Cuts the head and shoulders out of the standing picture.
    private static void RenderedPortrait(Canvas canvas, SpriteSet set, Rectangle tile)
    {
        var frame = set.Closest(Poses.Stance);
        var unitsPerPixel = set.Size / frame.SquarePixels;
        var zoom = tile.Height / 58f;
        var head = Figure.HeadCentre(Poses.Stance);

        // The wanted region in the trimmed picture's pixels.
        var width = (int)(tile.Width / zoom / unitsPerPixel);
        var height = (int)(tile.Height / zoom / unitsPerPixel);
        var x = (int)((head.X - set.MinX) / unitsPerPixel) - (width / 2) - frame.Corner.X;
        var y = (int)((set.MinY + set.Size - head.Y) / unitsPerPixel) - (int)(height * 0.42f) - frame.Corner.Y;
        var wanted = new Rectangle(x, y, width, height);
        var source = Rectangle.Intersect(wanted, frame.Texture.Bounds);
        var scale = zoom * unitsPerPixel;
        var position = new Vector2(tile.X, tile.Y) + (new Vector2(source.X - x, source.Y - y) * scale);
        canvas.Image(frame.Texture, (position * canvas.Scale) + canvas.Offset, Color.White, scale * canvas.Scale, source: source);
    }

    public void Dispose()
    {
        foreach (var texture in _textures)
        {
            texture?.Dispose();
        }

        foreach (var texture in _portraits.Values)
        {
            texture.Dispose();
        }
    }
}

/// <summary>A drawn fighter, kept so trails can reuse it.</summary>
public readonly record struct Sprite(Texture2D Texture, Vector2 Position, float Scale = 1, SpriteEffects Flip = SpriteEffects.None);

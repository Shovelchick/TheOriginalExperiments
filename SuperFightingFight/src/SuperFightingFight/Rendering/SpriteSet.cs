using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SuperFightingFight.Rendering;

/// <summary>
/// One fighter's pre-rendered pictures, made by <c>tools/render_sprites.py</c>.
/// Each picture was rendered from a pose, and the closest one stands in for any pose asked for.
/// </summary>
public sealed class SpriteSet : IDisposable
{
    private readonly GraphicsDevice _device;
    private readonly string _folder;
    private readonly float[][] _poses;
    private readonly Frame?[] _frames;

    private SpriteSet(GraphicsDevice device, string folder, Index index)
    {
        _device = device;
        _folder = folder;
        _poses = index.Poses;
        _frames = new Frame?[_poses.Length];
        MinX = index.MinX;
        MinY = index.MinY;
        Size = index.Size;
    }

    /// <summary>The left edge of the rendered square, in pose units from the feet.</summary>
    public float MinX { get; }

    /// <summary>The bottom edge of the rendered square, in pose units above the floor.</summary>
    public float MinY { get; }

    /// <summary>The width and height of the rendered square, in pose units.</summary>
    public float Size { get; }

    /// <summary>Reads a sprite folder, or returns null when it holds no sprite set.</summary>
    public static SpriteSet? Load(GraphicsDevice device, string folder)
    {
        var path = Path.Combine(folder, "poses.json");
        if (!File.Exists(path))
        {
            return null;
        }

        var index = JsonSerializer.Deserialize<Index>(File.ReadAllText(path), JsonSerializerOptions.Web);
        return index is { Poses.Length: > 0, Size: > 0 } ? new SpriteSet(device, folder, index) : null;
    }

    /// <summary>The picture whose pose is nearest to the one given.</summary>
    public Frame Closest(Pose pose)
    {
        var best = 0;
        var bestDistance = float.MaxValue;
        for (var i = 0; i < _poses.Length; i++)
        {
            var distance = Distance(pose, _poses[i]);
            if (distance < bestDistance)
            {
                (best, bestDistance) = (i, distance);
            }
        }

        return _frames[best] ??= Read(best);
    }

    public void Dispose()
    {
        foreach (var frame in _frames)
        {
            frame?.Texture.Dispose();
        }
    }

    private static float Distance(Pose pose, float[] sample)
    {
        static float Square(float x, float y) => (x * x) + (y * y);

        // Tumbling matters most: an upright picture never passes for an upside-down one.
        var spin = MathF.IEEERemainder(pose.Spin - sample[11], 360);
        return (Square(pose.Hip.X - sample[0], pose.Hip.Y - sample[1]) * 3)
            + (Square(pose.Lean - sample[2], 0) * 2)
            + Square(pose.HandFront.X - sample[3], pose.HandFront.Y - sample[4])
            + Square(pose.HandBack.X - sample[5], pose.HandBack.Y - sample[6])
            + Square(pose.FootFront.X - sample[7], pose.FootFront.Y - sample[8])
            + Square(pose.FootBack.X - sample[9], pose.FootBack.Y - sample[10])
            + (spin * spin * 4);
    }

    // Trims the empty border and premultiplies alpha, which PNG files leave to the reader.
    private Frame Read(int number)
    {
        using var stream = File.OpenRead(Path.Combine(_folder, $"{number:000}.png"));
        using var full = Texture2D.FromStream(_device, stream);
        var pixels = new Color[full.Width * full.Height];
        full.GetData(pixels);

        int left = full.Width, top = full.Height, right = 0, bottom = 0;
        for (var y = 0; y < full.Height; y++)
        {
            for (var x = 0; x < full.Width; x++)
            {
                if (pixels[(y * full.Width) + x].A > 2)
                {
                    (left, right) = (Math.Min(left, x), Math.Max(right, x + 1));
                    (top, bottom) = (Math.Min(top, y), Math.Max(bottom, y + 1));
                }
            }
        }

        if (right <= left)
        {
            (left, top, right, bottom) = (0, 0, 1, 1);
        }

        var width = right - left;
        var height = bottom - top;
        var cropped = new Color[width * height];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var c = pixels[((y + top) * full.Width) + x + left];
                cropped[(y * width) + x] = Color.FromNonPremultiplied(c.R, c.G, c.B, c.A);
            }
        }

        var texture = new Texture2D(_device, width, height);
        texture.SetData(cropped);
        return new Frame(texture, new Point(left, top), full.Width);
    }

    /// <summary>A trimmed picture, where it sat in the rendered square, and that square's width in pixels.</summary>
    public sealed record Frame(Texture2D Texture, Point Corner, int SquarePixels);

    private sealed record Index(float MinX, float MinY, float Size, float[][] Poses);
}

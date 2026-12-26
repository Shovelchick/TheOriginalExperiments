// 261206_code
// 261205_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheVampireAndHisDog.Data;

namespace TheVampireAndHisDog.Scenes;

/// <summary>The picture holding one square tile for each turn phase, with where the ink is in each tile.</summary>
/// <param name="Texture">The atlas image.</param>
/// <param name="Sources">For each phase, the smallest area of its tile that holds all its ink.</param>
/// <param name="Loops">For each phase, the closed loops of ink edge the light travels along.</param>
internal sealed record PhaseIconAtlas(Texture2D Texture, Rectangle[] Sources, Point[][][] Loops)
{
    /// <summary>Loads the atlas and finds the ink in each tile.</summary>
    /// <param name="device">The graphics device to load the image on.</param>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="file">The atlas image's file in AppData.</param>
    /// <param name="phaseCount">The number of phases, which is the number of tiles.</param>
    /// <returns>The atlas.</returns>
    /// <exception cref="InvalidDataException">The image is not one square tile for each phase, or a tile is empty.</exception>
    public static PhaseIconAtlas Load(GraphicsDevice device, GameData data, string file, int phaseCount)
    {
        Texture2D texture = data.LoadTexture(device, file);
        if (texture.Width != texture.Height * phaseCount)
            throw new InvalidDataException($"{file} must contain one square tile per turn phase.");

        int tileSize = texture.Height;
        var pixels = new Color[texture.Width * tileSize];
        texture.GetData(pixels);
        var sources = new Rectangle[phaseCount];
        var loops = new Point[phaseCount][][];
        for (int phase = 0; phase < phaseCount; phase++)
        {
            sources[phase] = InkBounds(pixels, texture.Width, phase * tileSize, tileSize)
                ?? throw new InvalidDataException($"{file} phase icon {phase + 1} is empty.");
            loops[phase] = PhaseIconContours.TraceLoops(pixels, texture.Width, sources[phase]);
        }

        return new PhaseIconAtlas(texture, sources, loops);
    }

    /// <summary>Finds the smallest area of a tile that holds every pixel that is not fully transparent.</summary>
    /// <param name="pixels">The whole atlas's pixels.</param>
    /// <param name="stride">The atlas's width.</param>
    /// <param name="start">The x position of the tile's left edge.</param>
    /// <param name="tileSize">The tile's width and height.</param>
    /// <returns>The area, or <see langword="null"/> if the tile has no ink.</returns>
    internal static Rectangle? InkBounds(Color[] pixels, int stride, int start, int tileSize)
    {
        int left = start + tileSize, top = tileSize, right = start - 1, bottom = -1;
        for (int y = 0; y < tileSize; y++)
        {
            for (int x = start; x < start + tileSize; x++)
            {
                if (pixels[y * stride + x].A == 0)
                    continue;

                left = Math.Min(left, x);
                top = Math.Min(top, y);
                right = Math.Max(right, x);
                bottom = Math.Max(bottom, y);
            }
        }

        return bottom < 0 ? null : new Rectangle(left, top, right - left + 1, bottom - top + 1);
    }
}

// 261206_code
// 261205_documentation

using Microsoft.Xna.Framework;
using TheVampireAndHisDog.Scenes;
using Xunit;

namespace TheVampireAndHisDog.Tests;

/// <summary>Tests how the ink in a phase icon's tile is found.</summary>
public class PhaseIconAtlasTests
{
    private const int TileSize = 8;

    /// <summary>Makes an atlas of two tiles, side by side, with the given pixels of ink set in the second.</summary>
    /// <param name="ink">The positions of the ink, counted from the second tile's top left corner.</param>
    private static Color[] TwoTiles(params (int X, int Y)[] ink)
    {
        var pixels = new Color[2 * TileSize * TileSize];
        foreach ((int x, int y) in ink)
            pixels[y * 2 * TileSize + TileSize + x] = Color.White;

        return pixels;
    }

    /// <summary>The bounds run from the first to the last pixel of ink in the tile, in atlas pixels.</summary>
    [Fact]
    public void TheInkBoundsHoldEveryPixelOfInkInTheTile()
    {
        Color[] pixels = TwoTiles((2, 1), (5, 6), (3, 3));

        Rectangle? bounds = PhaseIconAtlas.InkBounds(pixels, 2 * TileSize, TileSize, TileSize);

        // The tile's pixels are numbered across the whole atlas, so its left edge is the tile size.
        Assert.Equal(new Rectangle(TileSize + 2, 1, 4, 6), bounds);
    }

    /// <summary>A tile with nothing drawn in it has no bounds, so loading the atlas can refuse it.</summary>
    [Fact]
    public void AnEmptyTileHasNoInkBounds()
    {
        Assert.Null(PhaseIconAtlas.InkBounds(TwoTiles((1, 1)), 2 * TileSize, 0, TileSize));
    }

    /// <summary>A pixel with no opacity is not ink, whatever its colour.</summary>
    [Fact]
    public void AFullyTransparentPixelIsNotInk()
    {
        Color[] pixels = TwoTiles();
        pixels[TileSize] = new Color(255, 255, 255, 0);

        Assert.Null(PhaseIconAtlas.InkBounds(pixels, 2 * TileSize, TileSize, TileSize));
    }
}

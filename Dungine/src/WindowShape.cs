// 261207_code
// 261207_documentation

using Microsoft.Xna.Framework;

namespace Dungine;

/// <summary>The arithmetic of window sizes.</summary>
internal static class WindowShape
{
    /// <summary>The largest window of a ratio that fits in an area, such as the desktop less the task bar.</summary>
    /// <param name="areaWidth">The area's width in pixels.</param>
    /// <param name="areaHeight">The area's height in pixels.</param>
    /// <param name="ratio">The window's width divided by its height.</param>
    /// <returns>The window's width and height in pixels.</returns>
    public static Point LargestFit(int areaWidth, int areaHeight, double ratio)
    {
        int width = (int)Math.Min(areaWidth, Math.Floor(Math.Min(areaHeight, (double)int.MaxValue / 2) * ratio));
        return new Point(width, (int)Math.Round(width / ratio));
    }

    /// <summary>A wanted size, cut down on either side to what the desktop has room for.</summary>
    /// <param name="wanted">The size asked for.</param>
    /// <param name="areaWidth">The widest the window can be.</param>
    /// <param name="areaHeight">The tallest the window can be.</param>
    /// <returns>The window's width and height in pixels.</returns>
    public static Point Within(Point wanted, int areaWidth, int areaHeight) =>
        new(Math.Min(wanted.X, areaWidth), Math.Min(wanted.Y, areaHeight));
}

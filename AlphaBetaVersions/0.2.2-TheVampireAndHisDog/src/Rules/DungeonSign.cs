// 261207_code
// 261207_documentation

namespace TheVampireAndHisDog.Rules;

/// <summary>
/// The board of a message in the dungeon: its text split into lines, and how big the board is, which grows with the
/// text. Sizes are in cells, for a board that stands in a cell of the first-person view; the picture painted on the board
/// has <see cref="PixelsPerCell"/> pixels to a cell.
/// </summary>
/// <param name="Lines">The message split into lines; at least one, possibly empty.</param>
/// <param name="HalfWidth">Half the board's width.</param>
/// <param name="Top">The board's top, from the middle of the wall's height (up is negative).</param>
/// <param name="Bottom">The board's bottom, on the same scale.</param>
internal sealed record DungeonSign(string[] Lines, float HalfWidth, float Top, float Bottom)
{
    /// <summary>The most letters on a line; a longer word is broken.</summary>
    public const int MaxLineLength = 14;

    /// <summary>The most lines; a longer message ends in three dots.</summary>
    public const int MaxLines = 5;

    /// <summary>The pixels in a cell's width of a board's picture.</summary>
    public const int PixelsPerCell = 256;

    /// <summary>The board's height.</summary>
    public float Height => Bottom - Top;

    /// <summary>The size of the board's picture in pixels.</summary>
    public (int Width, int Height) PixelSize => (
        Math.Max(8, (int)MathF.Round(2 * HalfWidth * PixelsPerCell)), Math.Max(8, (int)MathF.Round(Height * PixelsPerCell)));

    /// <summary>Lays out a message.</summary>
    /// <param name="message">The message, which may be empty.</param>
    /// <returns>The board for it: wider for a longer line and taller for more lines, within the cell.</returns>
    public static DungeonSign Of(string message)
    {
        string[] lines = Wrap(message);
        int longest = lines.Max(line => line.Length);
        float halfWidth = Math.Clamp(0.1f + 0.024f * longest, 0.2f, 0.46f);
        float height = Math.Clamp(0.1f + 0.075f * lines.Length, 0.2f, 0.5f);
        const float top = -0.4f;
        return new DungeonSign(lines, halfWidth, top, top + height);
    }

    /// <summary>Splits a message into lines of at most <see cref="MaxLineLength"/> letters at its spaces.</summary>
    /// <param name="message">The message.</param>
    /// <returns>The lines, at most <see cref="MaxLines"/>, the last ending in three dots if the message was cut.</returns>
    public static string[] Wrap(string message)
    {
        var lines = new List<string>();
        foreach (string word in message.Split([' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries))
        {
            string rest = word;
            while (rest.Length > MaxLineLength)
            {
                lines.Add(rest[..MaxLineLength]);
                rest = rest[MaxLineLength..];
            }

            if (lines.Count > 0 && lines[^1].Length + 1 + rest.Length <= MaxLineLength)
                lines[^1] += " " + rest;
            else
                lines.Add(rest);
        }

        if (lines.Count == 0)
            return [""];
        if (lines.Count <= MaxLines)
            return [.. lines];

        string last = lines[MaxLines - 1];
        lines = lines.GetRange(0, MaxLines);
        lines[MaxLines - 1] = (last.Length > MaxLineLength - 3 ? last[..(MaxLineLength - 3)] : last) + "...";
        return [.. lines];
    }
}

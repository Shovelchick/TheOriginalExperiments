// 261206_code
// 261203_documentation

using Microsoft.Xna.Framework;
using TheVampireAndHisDog.Data;

namespace TheVampireAndHisDog.Scenes;

/// <summary>
/// The arithmetic of the board's layout that needs nothing but numbers: how the design-sized board sits in a window,
/// and how the player's hand is sized, fanned and spread. Sizes are design pixels unless said.
/// </summary>
internal static class BoardGeometry
{
    /// <summary>Works out how the design-sized board sits in a window: as large as fits without stretching, centred.</summary>
    /// <param name="viewWidth">The window's drawing width in pixels.</param>
    /// <param name="viewHeight">The window's drawing height in pixels.</param>
    /// <param name="designWidth">The board's design width.</param>
    /// <param name="designHeight">The board's design height.</param>
    /// <returns>Window pixels per design pixel, and where the board's top left corner goes.</returns>
    public static (float Scale, Vector2 Offset) Fit(int viewWidth, int viewHeight, int designWidth, int designHeight)
    {
        float scale = Math.Min((float)viewWidth / designWidth, (float)viewHeight / designHeight);
        return (scale, new Vector2((viewWidth - designWidth * scale) / 2, (viewHeight - designHeight * scale) / 2));
    }

    /// <summary>
    /// The height of the board for a window: as tall as the window's shape asks for at the design width, never less than
    /// the design height (the board is not squeezed) and never more than the greatest height (what is left is surround).
    /// </summary>
    /// <param name="viewWidth">The window's drawing width in pixels.</param>
    /// <param name="viewHeight">The window's drawing height in pixels.</param>
    /// <param name="designWidth">The board's design width.</param>
    /// <param name="minHeight">The least design height.</param>
    /// <param name="maxHeight">The greatest design height.</param>
    /// <returns>The board's height in design pixels.</returns>
    public static int DesignHeightFor(int viewWidth, int viewHeight, int designWidth, int minHeight, int maxHeight)
    {
        if (viewWidth <= 0 || viewHeight <= 0)
            return minHeight;

        return Math.Clamp((int)MathF.Round((float)viewHeight * designWidth / viewWidth), minHeight, maxHeight);
    }

    /// <summary>The top of the player's slots: as low as leaves the hand its clearance.</summary>
    /// <param name="slotHeight">A slot's height.</param>
    /// <param name="handTop">The top of the hand's cards at rest.</param>
    /// <param name="clearance">The space between the bottom of the slots and the hand.</param>
    /// <returns>The top of the player's slots.</returns>
    public static int PlayerSlotsTop(int slotHeight, int handTop, int clearance) => handTop - clearance - slotHeight;

    /// <summary>Converts a window position to design pixels.</summary>
    /// <param name="window">A position in the window.</param>
    /// <param name="scale">Window pixels per design pixel.</param>
    /// <param name="offset">Where the board's top left corner is in the window.</param>
    /// <returns>The same position on the design-sized board.</returns>
    public static Point ToDesign(Point window, float scale, Vector2 offset) =>
        ((window.ToVector2() - offset) / scale).ToPoint();

    /// <summary>How wide a row of slots is.</summary>
    /// <param name="layout">The board's layout.</param>
    /// <param name="slots">The number of slots.</param>
    public static int SlotsRowWidth(BoardLayout layout, int slots) =>
        slots * layout.SlotWidth + (slots - 1) * layout.SlotGap;

    /// <summary>The width of a card in hand: that of <c>handFullCount</c> cards and the gaps between them filling the row of slots.</summary>
    /// <param name="layout">The board's layout.</param>
    /// <param name="slotsRowWidth">How wide the row of slots is.</param>
    public static int HandCardWidth(BoardLayout layout, int slotsRowWidth) => (int)MathF.Round(
        (slotsRowWidth - (layout.HandFullCount - 1) * layout.HandGap) / (float)layout.HandFullCount);

    /// <summary>The height of a card in hand, in the proportions of a slot.</summary>
    /// <param name="layout">The board's layout.</param>
    /// <param name="cardWidth">The width of a card in hand.</param>
    public static int HandCardHeight(BoardLayout layout, int cardWidth) =>
        (int)MathF.Round(cardWidth * (float)layout.SlotHeight / layout.SlotWidth);

    /// <summary>How a card in hand is turned and lowered at rest, so the hand makes a fan.</summary>
    /// <param name="layout">The board's layout.</param>
    /// <param name="index">The card's position in the hand.</param>
    /// <param name="count">The number of cards in the hand.</param>
    /// <returns>The turn in radians, clockwise, and the drop in design pixels.</returns>
    public static (float Angle, float Drop) Fan(BoardLayout layout, int index, int count)
    {
        float step = index - (count - 1) / 2f;
        return (MathHelper.ToRadians(step * layout.HandFanDegrees), step * step * layout.HandFanDrop);
    }

    /// <summary>
    /// The distance from one card's left edge to the next's: cards overlap as far as the part the hand is sorted by stays
    /// visible, but never less than the least spread, and the row never grows past the slots.
    /// </summary>
    /// <param name="layout">The board's layout.</param>
    /// <param name="cardWidth">The width of a card in hand.</param>
    /// <param name="visibleWidth">How much of each card must show for the sort to be seen.</param>
    /// <param name="count">The number of cards in the hand.</param>
    /// <param name="slotsRowWidth">How wide the row of slots is.</param>
    public static float HandStep(BoardLayout layout, int cardWidth, float visibleWidth, int count, int slotsRowWidth)
    {
        float full = cardWidth + layout.HandGap;
        float step = Math.Clamp(visibleWidth, full * layout.HandMinSpreadFraction, full);
        return count > 1 ? Math.Min(step, (slotsRowWidth - cardWidth) / (float)(count - 1)) : step;
    }

    /// <summary>The left edge of a card in a row that is centred on a point.</summary>
    /// <param name="middle">The point the row is centred on.</param>
    /// <param name="cardWidth">The width of a card.</param>
    /// <param name="step">The distance between neighbouring cards' left edges.</param>
    /// <param name="index">The card's position in the row.</param>
    /// <param name="count">The number of cards in the row.</param>
    public static int RowLeft(float middle, int cardWidth, float step, int index, int count) =>
        (int)(middle - (cardWidth + step * (count - 1)) / 2 + index * step);

    /// <summary>
    /// Where the row of colour circles goes: an arc up the left of the portrait, from just above the top of the deck box
    /// to just left of the shards band's left end, in the largest circles that fit with the buffer left at each end.
    /// </summary>
    /// <param name="centreRadius">How far the circles' centres are from the portrait's centre.</param>
    /// <param name="buffer">The space between the first circle and the shards band, and between the last circle and the deck box.</param>
    /// <param name="shrink">How many pixels narrower each circle is than the largest that fits.</param>
    /// <param name="spacing">The space between neighbouring circles that the fitted size allows for.</param>
    /// <param name="count">The number of circles.</param>
    /// <param name="deckReach">How far above the portrait's centre the top of the deck box is.</param>
    /// <param name="shardReach">How far left of the portrait's centre the shards band's left end is.</param>
    /// <returns>The circles' diameter, and the angles of the first and last.</returns>
    public static ColorCircleRow ColorCircles(float centreRadius, float buffer, int shrink, float spacing,
        int count, float deckReach, float shardReach)
    {
        // Angles are in radians up from straight left. The arc's ends are worked out on the circles' centre line; the 0.98
        // keeps a box that reaches the line from making the arc empty.
        float radius = centreRadius;
        float lower = MathF.Asin(Math.Min(deckReach, radius * 0.98f) / radius);
        float upper = MathF.Acos(Math.Min(shardReach, radius * 0.98f) / radius);
        float span = Math.Max(0, upper - lower);

        // count * d + (count - 1) * spacing + 2 * buffer = span * radius, solved for d.
        float fitted = (span * radius - (count - 1) * spacing - 2 * buffer) / count;
        int diameter = Math.Max(1, (int)MathF.Round(fitted) - shrink);

        // The first circle's edge is the buffer from the shards band's left end and the last circle's edge the buffer from
        // the deck box's top, each measured straight across, so the row is centred between the two counters.
        float half = diameter / 2f;
        float firstAngle = MathF.Acos(Math.Min(1, (shardReach + buffer + half) / radius));
        float lastAngle = MathF.Asin(Math.Min(1, (deckReach + buffer + half) / radius));
        return count > 1
            ? new ColorCircleRow(diameter, radius, firstAngle, lastAngle)
            : new ColorCircleRow(diameter, radius, (firstAngle + lastAngle) / 2, (firstAngle + lastAngle) / 2);
    }
}

/// <summary>Where the row of colour circles goes, from <see cref="BoardGeometry.ColorCircles"/>.</summary>
/// <param name="Diameter">Each circle's width in pixels.</param>
/// <param name="CentreRadius">How far each circle's centre is from the portrait's centre.</param>
/// <param name="FirstAngle">The first circle's angle, in radians up from straight left (the circle nearest the shards band).</param>
/// <param name="LastAngle">The last circle's angle, in the same terms (the circle nearest the deck box).</param>
internal readonly record struct ColorCircleRow(int Diameter, float CentreRadius, float FirstAngle, float LastAngle)
{
    /// <summary>Where a circle's centre is: the circles are evenly spread from the first angle to the last.</summary>
    /// <param name="portraitCentre">The portrait's centre.</param>
    /// <param name="index">The circle's position, 0 being the first.</param>
    /// <param name="count">The number of circles.</param>
    /// <returns>The circle's centre.</returns>
    public Vector2 CentreOf(Vector2 portraitCentre, int index, int count)
    {
        float angle = count > 1 ? FirstAngle + (LastAngle - FirstAngle) * index / (count - 1) : FirstAngle;
        return portraitCentre + CentreRadius * new Vector2(-MathF.Cos(angle), -MathF.Sin(angle));
    }
}

// 261206_code
// 261205_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheVampireAndHisDog.Data;
using TheVampireAndHisDog.Rules;

namespace TheVampireAndHisDog.Scenes;

/// <summary>The End Turn, Next Phase, sort and play again buttons.</summary>
internal sealed partial class GameBoardScene
{

    /// <summary>The End Turn button, just after the strip of phases, on the line between the two sides.</summary>
    /// <returns>Where the button is, in design pixels.</returns>
    private Rectangle EndTurnBox()
    {
        EndTurnButtonBox box = Layout.EndTurnButton;
        (float left, float total) = PhaseStrip();
        return new Rectangle((int)MathF.Round(left + total + 2 * Style.Phases.Gap), SplitY() - box.Height / 2,
            box.Width, box.Height);
    }

    /// <summary>The Next Phase button, just before the strip of phases, on the line between the two sides.</summary>
    /// <returns>Where the button is, in design pixels.</returns>
    private Rectangle NextPhaseBox()
    {
        (float left, _) = PhaseStrip();
        int width = Layout.EndTurnButton.Width + 14;
        int height = Layout.EndTurnButton.Height;
        return new Rectangle((int)MathF.Round(left - 2 * Style.Phases.Gap) - width, SplitY() - height / 2,
            width, height);
    }

    /// <summary>
    /// Makes the picture of the sort arrow, pointing up, large and with smooth edges, with smaller copies of itself
    /// so that it stays smooth when it is drawn small.
    /// </summary>
    /// <param name="device">The graphics device to make it on.</param>
    /// <returns>The picture, white, to be tinted when drawn.</returns>
    private static Texture2D MakeArrow(GraphicsDevice device)
    {
        const int width = 128, height = 102, samples = 8;
        var pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                // The share of the pixel inside the triangle, from a grid of points in it.
                int inside = 0;
                for (int sy = 0; sy < samples; sy++)
                {
                    for (int sx = 0; sx < samples; sx++)
                    {
                        float px = x + (sx + 0.5f) / samples;
                        float py = y + (sy + 0.5f) / samples;
                        // The triangle is as wide as the picture at its bottom and a point at its top.
                        if (MathF.Abs(px - width / 2f) <= width / 2f * py / height)
                            inside++;
                    }
                }

                float alpha = inside / (float)(samples * samples);
                pixels[y * width + x] = new Color(alpha, alpha, alpha, alpha);
            }
        }

        return GameData.CreateMipped(device, width, height, pixels);
    }

    /// <summary>Checks whether a point is inside the End Turn button.</summary>
    /// <param name="point">The point, in design pixels.</param>
    /// <returns>True if the point is inside the rectangle.</returns>
    private bool OverEndTurn(Point point) => EndTurnBox().Contains(point);

    /// <summary>Draws the Next Phase button, dim while the player cannot move on.</summary>
    private void DrawNextPhase()
    {
        Rectangle box = NextPhaseBox();
        EndTurnStyle style = Style.EndTurn;
        Color ink = CanAdvancePhase ? Color.White : _settings.Colors.DisabledInk;
        _rounded.Outline(_sprites, box, style.CornerRadius, style.BorderWidth, ink);
        Text(_settings.Text.NextPhase, box.Center.ToVector2(), style.TextSize, ink, box.Width - 10);
    }

    /// <summary>Draws the sort direction arrow and the name of the sort.</summary>
    private void DrawSortButtons()
    {
        BoardColors colors = _settings.Colors;
        HandSortButtonBox box = Layout.HandSortButton;
        Rectangle space = DirectionBox();

        // An arrow pointing up for ascending, down for descending, with smooth edges.
        int across = box.TriangleSize;
        int tall = (int)MathF.Round(across * 0.8f);
        Vector2 middle = space.Center.ToVector2();
        var arrow = new Rectangle((int)MathF.Round(middle.X - across / 2f), (int)MathF.Round(middle.Y - tall / 2f), across, tall);
        _sprites.Draw(_arrowImage, arrow, null, colors.Text, 0, Vector2.Zero,
            _sortDescending ? SpriteEffects.FlipVertically : SpriteEffects.None, 0);

        // The name starts at the button's left edge, next to the arrow.
        Rectangle name = SortBox();
        Text(_sortLabel, new Vector2(name.Left + box.Padding + _font.Width(_sortLabel, box.TextSize) / 2f, name.Center.Y),
            box.TextSize, colors.Text);
    }

    /// <summary>Draws End Turn with a light that travels around the border when the turn can end.</summary>
    private void DrawEndTurn()
    {
        BoardColors colors = _settings.Colors;
        EndTurnStyle style = Style.EndTurn;
        Rectangle box = EndTurnBox();
        bool canEnd = CanEndTurn;
        Color ink = canEnd
            ? (HasMoves ? _settings.Colors.MovesLeftInk : Color.White)
            : _settings.Colors.DisabledInk;

        int radius = Math.Clamp(Math.Max(style.CornerRadius, style.BorderWidth), 0, Math.Min(box.Width, box.Height) / 2);
        if (canEnd)
            _rounded.Fill(_sprites, box, radius, colors.ButtonText);
        _rounded.Outline(_sprites, box, radius, style.BorderWidth, ink);
        Text(_settings.Text.EndTurn, box.Center.ToVector2(), style.TextSize,
            ink, box.Width - 2 * (style.BorderWidth + 4));

        if (!canEnd)
            return;

        int segments = style.OrbitSegments;
        float secondsPerLap = style.OrbitSecondsPerLap;
        float head = _clock / secondsPerLap;
        for (int i = 0; i < segments; i++)
        {
            float lap = head - i / 60f;
            Vector2 point = EndTurnBorderPoint(box, radius, style.BorderWidth, lap - MathF.Floor(lap));
            float fade = 1 - i / (float)segments;
            _sprites.Draw(_pixel, point, null, colors.Glow * fade, 0, new Vector2(.5f), style.OrbitThickness,
                SpriteEffects.None, 0);
        }
    }

    /// <summary>Finds a point along the centre of the rounded button's border, by fraction of the perimeter.</summary>
    private static Vector2 EndTurnBorderPoint(Rectangle box, int radius, int borderWidth, float lap)
    {
        float inset = borderWidth / 2f;
        float arcRadius = radius - inset;
        float across = box.Width - 2 * radius;
        float down = box.Height - 2 * radius;
        float arc = arcRadius * MathHelper.PiOver2;
        float half = across + down + 2 * arc;
        bool secondHalf = lap >= .5f;
        float distance = (2 * lap - (secondHalf ? 1 : 0)) * half;

        Vector2 point;
        if (distance < across)
            point = new Vector2(radius + distance, inset);
        else if ((distance -= across) < arc)
        {
            float angle = distance / arcRadius - MathHelper.PiOver2;
            point = new Vector2(box.Width - radius, radius) + arcRadius * new Vector2(MathF.Cos(angle), MathF.Sin(angle));
        }
        else if ((distance -= arc) < down)
            point = new Vector2(box.Width - inset, radius + distance);
        else
        {
            float angle = (distance - down) / arcRadius;
            point = new Vector2(box.Width - radius, box.Height - radius)
                + arcRadius * new Vector2(MathF.Cos(angle), MathF.Sin(angle));
        }

        return box.Location.ToVector2() + (secondHalf ? box.Size.ToVector2() - point : point);
    }

    /// <summary>Draws the end of game overlay and its button.</summary>
    /// <param name="winner">The side that won.</param>
    private void DrawResult(Side winner)
    {
        BoardColors colors = _settings.Colors;
        BoardText text = _settings.Text;
        var centre = new Vector2(_settings.DesignWidth / 2, DesignHeight / 2);

        ResultStyle result = Style.Result;
        Fill(Visible(),
            colors.Overlay * result.OverlayOpacityFraction);
        Text(winner == Side.Player ? text.Victory : text.Defeat, centre - new Vector2(0, result.TitleRise),
            result.TitleTextSize, colors.OverlayText);
        string loser = _sides[Match.Other(winner)].Character.Name;
        Text(Template.Fill(_match.LostByEmptyDeck ? text.OutOfCards : text.OutOfLife, ("loser", loser)),
            centre, result.ReasonTextSize, colors.OverlayText);
        DrawButton(Layout.PlayAgainButton.Bounds,
            _campaign.HasNextBattle(winner) ? text.NextBattle : text.PlayAgain);
    }

    /// <summary>Draws a button.</summary>
    /// <param name="bounds">Where to draw it.</param>
    /// <param name="label">The words on it.</param>
    private void DrawButton(Rectangle bounds, string label)
    {
        Fill(bounds, _settings.Colors.Button);
        Outline(bounds, _settings.Colors.ButtonText, Style.Borders.Button);
        Text(label, bounds.Center.ToVector2(), Style.Button.TextSize, _settings.Colors.ButtonText,
            bounds.Width - 2 * Style.Button.TextMargin);
    }
}

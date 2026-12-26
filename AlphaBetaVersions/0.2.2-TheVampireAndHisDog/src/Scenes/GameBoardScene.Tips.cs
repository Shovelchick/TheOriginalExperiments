// 261206_code
// 261205_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheVampireAndHisDog.Data;
using TheVampireAndHisDog.Rules;

namespace TheVampireAndHisDog.Scenes;

/// <summary>The tips that appear when the pointer rests on a counter, a portrait or a phase.</summary>
internal sealed partial class GameBoardScene
{
    /// <summary>Follows how long the pointer has rested on something with a tip.</summary>
    /// <param name="seconds">Time since the previous update.</param>
    private void FollowTip(float seconds)
    {
        TipText? now = _zoom is null && _dragged is null && _match.Phase != TurnPhase.Over ? TipAt(_pointer) : null;
        if (now != _tip)
        {
            _tip = now;
            _tipSeconds = 0;
        }
        else
        {
            _tipSeconds += seconds;
        }
    }

    /// <summary>The words of the tip for what is under a point: a counter beside a portrait or a phase's icon.</summary>
    /// <param name="point">The point in design pixels.</param>
    private TipText? TipAt(Point point)
    {
        CounterTips tips = _settings.Text.Tooltips;
        foreach (Side side in SidesTopFirst)
        {
            foreach ((Rectangle area, TipText words) in CounterAreas(side, tips))
            {
                if (area.Contains(point))
                    return words;
            }
        }

        // The portrait inside its outer ring: the character's name and description.
        foreach (Side side in SidesTopFirst)
        {
            var middle = new Vector2(ColumnX(), PortraitCentreY(side));
            if (Vector2.Distance(middle, point.ToVector2()) <= RingRadii(side).Outer
                && _sides[side].Character is { Description: { Length: > 0 } description } who)
            {
                return new TipText(who.Name, description);
            }
        }

        (float left, _) = PhaseStrip();
        int iconHeight = PhaseIconHeight();
        for (int i = 0; i < _settings.Text.Phases.Length; i++)
        {
            float width = PhaseWidth(i);
            var icon = new Rectangle((int)left, SplitY() - iconHeight / 2, (int)width, iconHeight);
            if (icon.Contains(point))
                return _settings.Text.Phases[i].Tooltip;

            left += width + (i < _settings.Text.Phases.Length - 1 ? PhaseSpacing() : 0);
        }

        return null;
    }

    /// <summary>
    /// Where a side's counters are, as the boxes that hold each curved band, with the tip for each: the shards band
    /// above the portrait, the life band below it, and the deck, discard and removed boxes at its left.
    /// </summary>
    /// <param name="side">The side.</param>
    /// <param name="tips">What each counter's tip says.</param>
    private List<(Rectangle Area, TipText Words)> CounterAreas(Side side, CounterTips tips)
    {
        PlayerState state = _match[side];
        LifeBadge badge = Style.LifeBadge;
        ShardBadge shardBox = Style.ShardBadge;
        float pictureRadius = RingRadii(side).Ring - Style.PortraitRing.Width / 2f;
        float centreX = ColumnX(), centreY = PortraitCentreY(side);
        // The ends of a band curve towards the middle: its box ends at the inner edge of its ends.
        float Inner(float halfLength) => MathF.Sqrt(MathF.Max(0, pictureRadius * pictureRadius - halfLength * halfLength));
        var areas = new List<(Rectangle, TipText)>();

        float shardHalf = (_shardFont.Width(ShardsText(state), shardBox.TextSize) + 2 * shardBox.Padding) / 2;
        areas.Add((Box(centreX - shardHalf, centreY - pictureRadius - ShardBandThickness(), centreX + shardHalf,
            centreY - Inner(shardHalf)), _match.Rules.CastingSpendsShards ? tips.Shards : tips.ShardWell));

        float lifeHalf = (_shardFont.Width(LifeText(state), badge.TextSize) + 2 * badge.Padding) / 2;
        areas.Add((Box(centreX - lifeHalf, centreY + Inner(lifeHalf), centreX + lifeHalf,
            centreY + pictureRadius + LifeBandThickness()), tips.Life));

        if (Style.PileBadges.Combined)
        {
            float thickness = PileThickness(PileTexts(state));
            float length = PileBoxLength();
            float pitch = PileBoxPitch();
            TipText[] meanings = [tips.Deck, tips.Discard, tips.Destroyed];
            for (int index = 0; index < meanings.Length; index++)
            {
                float down = PileRow(index) * pitch;
                float reach = MathF.Abs(down) + length / 2;
                areas.Add((Box(centreX - pictureRadius - thickness, centreY + down - length / 2, centreX - Inner(reach),
                    centreY + down + length / 2), meanings[index]));
            }
        }

        return areas;
    }

    /// <summary>Makes the whole-pixel rectangle that holds a rectangle given by its edges.</summary>
    /// <param name="left">The left edge.</param>
    /// <param name="top">The top edge.</param>
    /// <param name="right">The right edge.</param>
    /// <param name="bottom">The bottom edge.</param>
    private static Rectangle Box(float left, float top, float right, float bottom) => new((int)MathF.Floor(left), (int)MathF.Floor(top),
        (int)MathF.Ceiling(right - left), (int)MathF.Ceiling(bottom - top));

    /// <summary>
    /// Draws the tip for what the pointer has rested on, in a box beside the pointer that stays inside the window. It is
    /// drawn in window pixels, not design pixels, with its size and every position on whole pixels, so the words are
    /// sharp at any window size.
    /// </summary>
    private void DrawTip()
    {
        if (_tip is not null && _tipSeconds >= Style.Tooltip.DelaySeconds)
            DrawNote(_tip, _pointerWindow);
    }

    /// <summary>
    /// Draws a note, a tip or the caption of a spoken line, in the tip's look, in a box beside a point that stays inside the window.
    /// </summary>
    /// <param name="note">The topic and the words.</param>
    /// <param name="anchor">The point in the window that the box sits beside.</param>
    private void DrawNote(TipText note, Point anchor)
    {
        TooltipStyle style = Style.Tooltip;
        float scale = Fit().Scale;
        float size = style.TextSize * scale;
        int padding = (int)MathF.Round(style.Padding * scale);
        float maxWidth = style.MaxWidth * scale;
        // The topic in bold, then the description on the next lines, wrapped no wider than the most allowed.
        var lines = new List<string>();
        string line = "";
        // The description starts with a capital, whatever the data says.
        string description = note.Text.Length > 0 ? char.ToUpperInvariant(note.Text[0]) + note.Text[1..] : note.Text;
        foreach (string word in description.Split(' '))
        {
            string tried = line.Length == 0 ? word : $"{line} {word}";
            if (line.Length > 0 && _shardFont.Width(tried, size) > maxWidth)
            {
                lines.Add(line);
                line = word;
            }
            else
            {
                line = tried;
            }
        }

        lines.Add(line);
        int lineHeight = (int)MathF.Round(_shardFont.LineHeightFraction * size);
        int titleHeight = (int)MathF.Round(_font.LineHeightFraction * size);
        int width = (int)MathF.Ceiling(Math.Max(_font.Width(note.Title, size), lines.Max(row => _shardFont.Width(row, size)))) + 2 * padding;
        int height = titleHeight + lines.Count * lineHeight + 2 * padding;
        Viewport view = _device.Viewport;
        int gap = (int)MathF.Round(style.PointerGap * scale);
        int x = Math.Clamp(anchor.X + gap, 0, Math.Max(0, view.Width - width));
        int y = Math.Clamp(anchor.Y + gap, 0, Math.Max(0, view.Height - height));
        var box = new Rectangle(x, y, width, height);
        int radius = (int)MathF.Round(style.CornerRadius * scale);
        _rounded.Fill(_sprites, box, radius, style.Fill);
        _rounded.Outline(_sprites, box, radius, 1, style.Border);
        _font.DrawLeft(_sprites, note.Title, new Vector2(x + padding, y + padding), size, style.TextColor);
        for (int i = 0; i < lines.Count; i++)
            _shardFont.DrawLeft(_sprites, lines[i], new Vector2(x + padding, y + padding + titleHeight + i * lineHeight), size, style.TextColor);
    }
}

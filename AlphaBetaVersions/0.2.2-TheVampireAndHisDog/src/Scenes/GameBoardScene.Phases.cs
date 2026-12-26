// 261206_code
// 261205_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheVampireAndHisDog.Data;
using TheVampireAndHisDog.Rules;

namespace TheVampireAndHisDog.Scenes;

/// <summary>The strip of turn phases across the board's divider: what it shows, where it is and the triangles between phases.</summary>
internal sealed partial class GameBoardScene
{
    /// <summary>Flips whether a phase goes on by itself, when the pointer is over the triangle after it.</summary>
    /// <param name="pointer">The pointer, in design pixels.</param>
    /// <returns><see langword="true"/> if a triangle was toggled, so the click is used up.</returns>
    private bool TogglePhaseSeparator(Point pointer)
    {
        (float left, _) = PhaseStrip();
        for (int i = 0; i < AutoAdvancePhase.Length; i++)
        {
            left += PhaseWidth(i);
            if (PhaseSeparatorBox(left).Contains(pointer))
            {
                AutoAdvancePhase[i] = !AutoAdvancePhase[i];
                _preferences.Save();
                _wait = TimeSpan.Zero;
                return true;
            }
            left += PhaseSpacing();
        }

        return false;
    }

    /// <summary>The game's turn state a listed phase is lit during, if it has one.</summary>
    /// <param name="name">The phase as listed in the board's data.</param>
    private static TurnPhase? StateOf(TurnPhaseName name)
    {
        if (name.During is null)
            return null;

        return Enum.TryParse(name.During, out TurnPhase phase)
            ? phase
            : throw new InvalidDataException(
                $"GameBoard/GameBoard.json text.phases \"{name.Label}\" is during \"{name.During}\", which is not a turn state.");
    }

    /// <summary>
    /// Draws the turn's phases across the board divider.
    /// </summary>
    private void DrawPhases()
    {
        TurnPhaseStyle style = Style.Phases;
        BoardColors colors = _settings.Colors;
        (float left, _) = PhaseStrip();
        float separatorScale = (float)Style.Phases.SeparatorWidth / _arrowImage.Height;
        var separatorOrigin = new Vector2(_arrowImage.Width / 2f, _arrowImage.Height / 2f);
        (string Words, TurnPhase? Phase)[] phases = PhaseNames();
        int middleY = SplitY();
        int iconHeight = PhaseIconHeight();
        for (int i = 0; i < phases.Length; i++)
        {
            (string words, TurnPhase? phase) = phases[i];
            float width = PhaseWidth(i);
            float centerX = left + width / 2;
            if (_phaseIcons is { } icons && iconHeight > 0)
            {
                Rectangle source = icons.Sources[i];
                var destination = new Rectangle((int)left, middleY - iconHeight / 2, (int)width, iconHeight);
                bool active = phase == _match.Phase;
                Color ink = active ? Color.Lerp(colors.Glow, colors.ButtonText, .22f) : Color.White;
                _sprites.Draw(icons.Texture, destination, source, ink);
                if (active)
                {
                    foreach (Point[] loop in icons.Loops[i])
                        DrawPhaseLight(destination, source, loop);
                }
            }
            else if (_phaseIcons is null)
            {
                bool active = phase is not null && _match.Phase == phase;
                Color color = active ? colors.Glow : colors.Text * style.InactiveOpacityFraction;
                _font.DrawMiddle(_sprites, words, new Vector2(centerX, middleY), style.TextSize, color);
            }
            left += width;
            if (i < phases.Length - 1)
            {
                var separatorCenter = new Vector2(left + PhaseSpacing() / 2f, middleY);
                _sprites.Draw(_arrowImage, separatorCenter,
                    null, AutoAdvancePhase[i] ? Color.White : colors.PhaseTriangleOff, MathHelper.PiOver2, separatorOrigin,
                    separatorScale, SpriteEffects.None, 0);
                left += PhaseSpacing();
            }
        }

        // The player asked to discard, above their hand.
        if (PlayerDiscarding)
        {
            float handTop = Visible().Bottom - (int)MathF.Round(HandCardHeight * Layout.HandShownFraction);
            _font.DrawMiddle(_sprites, Template.Fill(_settings.Text.DiscardPrompt, ("count", _match.MustDiscard)),
                new Vector2(SlotsMiddle(), handTop - style.PromptTextSize), style.PromptTextSize, colors.Glow);
        }
    }

    /// <summary>Animates a short gold trail along a closed loop in the active phase icon.</summary>
    /// <param name="bounds">Where the icon is drawn, in design pixels.</param>
    /// <param name="source">The part of the atlas the icon is from.</param>
    /// <param name="contour">The loop of ink edge, in pixels of the icon.</param>
    private void DrawPhaseLight(Rectangle bounds, Rectangle source, Point[] contour)
    {
        if (contour.Length == 0)
            return;

        TurnPhaseStyle style = Style.Phases;
        var scale = new Vector2((float)bounds.Width / source.Width, (float)bounds.Height / source.Height);
        float step = 1 / Math.Max(scale.X, scale.Y);
        float head = _clock * style.LightSpeed * step;
        int length = Math.Min(style.LightTrailLength, Math.Max(1, (int)(contour.Length / (2 * step))));
        for (int trail = length - 1; trail >= 0; trail--)
        {
            float distance = head - trail * step;
            distance -= MathF.Floor(distance / contour.Length) * contour.Length;
            int index = (int)distance;
            Vector2 point = Vector2.Lerp(contour[index % contour.Length].ToVector2(),
                contour[(index + 1) % contour.Length].ToVector2(), distance - index);
            Color gold = _settings.Colors.Glow * (1 - trail / (float)length);
            _sprites.Draw(_pixel, bounds.Location.ToVector2() + point * scale, null, gold, 0,
                new Vector2(.5f), style.LightThickness, SpriteEffects.None, 0);
        }
    }

    /// <summary>The phases to show, each with the game's turn state it is lit during, if it has one.</summary>
    private (string Words, TurnPhase? Phase)[] PhaseNames() => _phaseNames ??= [.. _settings.Text.Phases.Select(
        name => (name.Label, StateOf(name)))];

    /// <summary>The height of every phase icon, which is the same on both sides of the dividing line.</summary>
    /// <returns>The height in design pixels.</returns>
    private int PhaseIconHeight()
    {
        int halfHeight = Math.Max(0, PlayerSlotsTop() - SplitY() - Style.Phases.SlotClearance);
        return 2 * (int)MathF.Round(halfHeight * Style.Phases.IconFillFraction);
    }

    /// <summary>The width a phase takes in the strip: its icon's, kept in proportion, or its label's.</summary>
    /// <param name="index">The phase's position in the strip.</param>
    /// <returns>The width in design pixels.</returns>
    private float PhaseWidth(int index)
    {
        if (_phaseIcons is not { } atlas)
            return _font.Width(PhaseNames()[index].Words, Style.Phases.TextSize);

        Rectangle source = atlas.Sources[index];
        return Math.Max(1, MathF.Round(PhaseIconHeight() * (float)source.Width / source.Height));
    }

    /// <summary>The room a triangle between two phases takes, with the space either side of it.</summary>
    private int PhaseSpacing() => 2 * (Style.Phases.SeparatorEdgeDistance - 1) + Style.Phases.SeparatorWidth;

    /// <summary>The area that toggles a phase's automatic advance, round the triangle after it.</summary>
    /// <param name="left">The left edge of the room the triangle takes.</param>
    /// <returns>The area in design pixels.</returns>
    private Rectangle PhaseSeparatorBox(float left) =>
        new((int)MathF.Round(left), SplitY() - Style.Phases.SeparatorClickHeight / 2, PhaseSpacing(), Style.Phases.SeparatorClickHeight);

    /// <summary>Where the strip of phases starts, centred across the slots, and how long it is.</summary>
    /// <returns>The left edge and the length in design pixels.</returns>
    private (float Left, float Total) PhaseStrip() => _phaseStrip ??= ComputePhaseStrip();

    /// <summary>Works out <see cref="PhaseStrip"/>, which is then kept until the layout changes.</summary>
    private (float Left, float Total) ComputePhaseStrip()
    {
        int phaseCount = PhaseNames().Length;
        float total = Enumerable.Range(0, phaseCount).Sum(PhaseWidth) + PhaseSpacing() * (phaseCount - 1);
        return (MathF.Round(SlotsMiddle() - total / 2), total);
    }
}

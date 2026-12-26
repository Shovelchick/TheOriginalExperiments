// 261206_code
// 261205_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheVampireAndHisDog.Data;
using TheVampireAndHisDog.Rules;

namespace TheVampireAndHisDog.Scenes;

/// <summary>Drawing the board as a whole: the halves, slots, stack, enlarged card, surround and plain shapes and text.</summary>
internal sealed partial class GameBoardScene
{
    /// <summary>Where the enlarged card is: its exact size in screen pixels, in the middle of the window.</summary>
    /// <returns>The area in window pixels.</returns>
    private Rectangle ZoomBounds()
    {
        Viewport view = _device.Viewport;
        return new Rectangle((view.Width - Layout.ZoomWidth) / 2, (view.Height - Layout.ZoomHeight) / 2,
            Layout.ZoomWidth, Layout.ZoomHeight);
    }

    /// <summary>Tells the fonts and shapes how the sprite batch places things, so they draw at screen size.</summary>
    /// <param name="transform">The matrix the sprite batch is begun with.</param>
    private void SetTextTransform(Matrix transform)
    {
        _font.SetTransform(transform);
        _cardFont.SetTransform(transform);
        _shardFont.SetTransform(transform);
        _rounded.SetTransform(transform);
    }

    /// <inheritdoc/>
    public void Draw()
    {
        _ = DesignHeight;
        if (_reportedHeight != _designHeight)
        {
            _reportedHeight = _designHeight;
            BoardDiagnostics.Say($"layout at board height {_designHeight}: split {SplitY()}; opponent slots {OpponentSlotsTop()} to "
                + $"{OpponentSlotsTop() + Layout.SlotHeight}; player slots {PlayerSlotsTop()} to {PlayerSlotsTop() + Layout.SlotHeight}; "
                + $"hand cards resting from {Visible().Bottom - (int)MathF.Round(HandCardHeight * Layout.HandShownFraction)} "
                + $"({HandCardWidth}x{HandCardHeight}); board bottom {Visible().Bottom}; portrait centres "
                + $"{PortraitCentreY(Side.Opponent):0.#} and {PortraitCentreY(Side.Player):0.#}");
        }

        BoardColors colors = _settings.Colors;
        Viewport view = _device.Viewport;
        float scale = Fit().Scale;
        // Text picks its font image by the size it will really be on screen.
        SetTextTransform(BoardTransform());

        _device.Clear(colors.Background);
        _sprites.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: BoardTransform());

        // The halves fill the board.
        Rectangle all = Visible();
        int middle = SplitY();
        Fill(new Rectangle(all.Left, all.Top, all.Width, middle - all.Top), colors.OpponentHalf);
        Fill(new Rectangle(all.Left, middle, all.Width, all.Bottom - middle), colors.PlayerHalf);

        DrawSidePanel(Side.Opponent);
        DrawSidePanel(Side.Player);
        DrawSlots(Side.Opponent);
        DrawSlots(Side.Player);
        DrawHand();
        _sleep.Draw((side, slot) => SlotBounds(side, slot).Center.ToVector2());

        DrawPhases();
        DrawNextPhase();
        DrawEndTurn();
        DrawSortButtons();
        DrawStack();
        DrawDragged();
        _animation?.Draw(_sprites, _pixel);
        if (_match.Winner is { } winner)
            DrawResult(winner);

        _sprites.End();

        // The raised card in hand and the enlarged card are drawn at exact screen sizes, so on a pass of their
        // own with a transform that does not scale.
        SetTextTransform(Matrix.Identity);
        _sprites.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: Matrix.Identity);
        DrawBars(view);
        DrawHovered();
        DrawZoomed();
        DrawTip();
        DrawSpeech();
        _sprites.End();
    }

    /// <summary>Covers whatever lies outside the board, at its own ratio, with the surround (a colour or a picture from data), in window pixels.</summary>
    /// <param name="view">The window's drawing area.</param>
    private void DrawBars(Viewport view)
    {
        (float scale, Vector2 offset) = Fit();
        int left = (int)MathF.Round(offset.X);
        int top = (int)MathF.Round(offset.Y);
        int right = left + (int)MathF.Round(_settings.DesignWidth * scale);
        int bottom = top + (int)MathF.Round(DesignHeight * scale);
        Rectangle[] surround =
        [
            new(0, 0, left, view.Height), new(right, 0, view.Width - right, view.Height),
            new(left, 0, right - left, top), new(left, bottom, right - left, view.Height - bottom),
        ];
        foreach (Rectangle area in surround)
        {
            if (area.Width <= 0 || area.Height <= 0)
                continue;

            if (_surround is null)
            {
                _sprites.Draw(_pixel, area, _settings.Colors.Bars);
                continue;
            }

            // The picture covers the whole window, cut at its edges; each part is the piece of it that lies under that area.
            float cover = Math.Max((float)view.Width / _surround.Width, (float)view.Height / _surround.Height);
            float shiftX = (view.Width - _surround.Width * cover) / 2;
            float shiftY = (view.Height - _surround.Height * cover) / 2;
            var source = new Rectangle((int)MathF.Floor((area.X - shiftX) / cover), (int)MathF.Floor((area.Y - shiftY) / cover),
                Math.Max(1, (int)MathF.Ceiling(area.Width / cover)), Math.Max(1, (int)MathF.Ceiling(area.Height / cover)));
            source.Width = Math.Min(source.Width, _surround.Width - source.X);
            source.Height = Math.Min(source.Height, _surround.Height - source.Y);
            _sprites.Draw(_surround, area, source, Color.White);
        }
    }

    /// <summary>Draws one side's row of slots and the cards in them.</summary>
    /// <param name="side">The side to draw.</param>
    private void DrawSlots(Side side)
    {
        BoardColors colors = _settings.Colors;
        (Side Row, int? Slot)? target = _dragged is { } hand && _match[Side.Player].Hand[hand] is { NeedsTarget: true } or { IsSpell: false }
            ? (TargetRow(hand), TargetSlot(hand)) : null;
        for (int slot = 0; slot < _match.Rules.BoardSlots; slot++)
        {
            Rectangle bounds = SlotBounds(side, slot);
            if (target is { } aim && aim.Row == side && aim.Slot == slot)
                Glow(bounds, Style.Corners.Slot);
            bool incoming = _animation is { Impacted: false } && _struck is { } aimed
                && aimed.Side == side && aimed.Slot == slot;
            if (incoming)
            {
                _cards.Draw(bounds, _struck!.Value.Card, _struck.Value.Defense, colors.Card.Face);
            }
            else if (_match[side].CardAt(slot) is { } card)
            {
                bool turn = _match.Current == side && _match.Casting;
                bool asleep = _match.IsAsleep(side, slot);
                _cards.Draw(bounds, card, _match[side].DefenseAt(slot),
                    _match[side].Tired[slot] ? colors.Card.Spent : colors.Card.Face, ready: turn && !asleep);
            }
            else if (_attack is { AttackerDestroyed: true } && _attack.Attacker == side && _attack.Slot == slot)
            {
                // An attacker destroyed by its blocker stays in view while the attack is shown.
                _cards.Draw(bounds, _attack.Card, 0, colors.Card.Dimmed);
                _rounded.Outline(_sprites, bounds, Style.Corners.Card, Style.Borders.Hit, colors.Hit);
            }
            else if (_attack is { BlockerDestroyed: true } && _attack.Attacker != side && _attack.Slot == slot)
            {
                // The card just destroyed stays in view while the attack is shown.
                _cards.Draw(bounds, _attack.Blocker!, 0, colors.Card.Dimmed);
                _rounded.Outline(_sprites, bounds, Style.Corners.Card, Style.Borders.Hit, colors.Hit);
            }
            else
            {
                _rounded.DashedOutline(_sprites, bounds, Style.Corners.Slot, Style.SlotOutline.Width,
                    Style.SlotOutline.Dash, Style.SlotOutline.Gap, colors.Slot);
            }

            if (!incoming && _spell is { Spell.Damage: > 0 } cast && cast.TargetSide == side && cast.Slot == slot)
                _rounded.Outline(_sprites, bounds, Style.Corners.Card, Style.Borders.Hit, colors.Hit);
            if (_attack is { } attack && attack.Attacker == side && attack.Slot == slot)
                _rounded.Outline(_sprites, bounds, Style.Corners.Card, Style.Borders.Attacking, colors.Attacking);
        }
    }

    /// <summary>Draws the card a right click enlarged, at its exact size in the middle of the window.</summary>
    private void DrawZoomed()
    {
        if (_zoom is not { } zoom)
            return;

        // Everything behind the card is darkened.
        Viewport view = _device.Viewport;
        _sprites.Draw(_pixel, new Rectangle(0, 0, view.Width, view.Height),
            _settings.Colors.Shadow * Layout.ZoomDimFraction);
        Rectangle bounds = ZoomBounds();
        Glow(bounds, Style.Corners.Card, _settings.Colors.ZoomGlow);
        // A card from the hand that cannot be cast has a black cost circle here too.
        IReadOnlyList<CardDefinition> hand = _match[Side.Player].Hand;
        int inHand = -1;
        for (int i = 0; i < hand.Count && inHand < 0; i++)
        {
            if (hand[i] == zoom.Card)
                inHand = i;
        }

        CardLook look = inHand >= 0 && !CanDrag(inHand) ? CardLook.Large | CardLook.CostBlocked : CardLook.Large;
        _cards.Draw(bounds, zoom.Card, zoom.Defense, _settings.Colors.Card.Face, look: look);
    }

    /// <summary>Draws a soft light spreading out from a rounded rectangle.</summary>
    /// <param name="area">The rectangle.</param>
    /// <param name="radius">Its corner radius.</param>
    /// <param name="color">The glow colour, or the board's default glow.</param>
    private void Glow(Rectangle area, int radius, Color? color = null)
    {
        GlowStyle glow = Style.Glow;
        Color light = color ?? _settings.Colors.Glow;
        for (int i = 1; i <= glow.Size; i++)
        {
            Rectangle ring = area;
            ring.Inflate(i, i);
            float strength = glow.OpacityFraction * (1 - (i - 1f) / glow.Size);
            _rounded.Outline(_sprites, ring, radius + i, glow.LineWidth, light * strength);
        }
    }

    /// <summary>Draws the interrupts waiting on the stack, the newest on top, in the middle of the board.</summary>
    private void DrawStack()
    {
        IReadOnlyList<StackItem> stack = _match.Stack;
        if (stack.Count == 0)
            return;

        StackStyle style = Style.Stack;
        int middle = _settings.DesignWidth / 2;
        int left = middle - (style.CardWidth + style.Step * (stack.Count - 1)) / 2;
        int top = SplitY() - style.CardHeight / 2;
        for (int i = 0; i < stack.Count; i++)
        {
            var bounds = new Rectangle(left + i * style.Step, top, style.CardWidth, style.CardHeight);
            Glow(bounds, Style.Corners.Card);
            _cards.Draw(bounds, stack[i].Card, 0, _settings.Colors.Card.Face);
        }
    }

    /// <summary>Draws one line of text centred on a point.</summary>
    /// <param name="words">The text.</param>
    /// <param name="centre">The point to centre on.</param>
    /// <param name="size">The text size in design pixels.</param>
    /// <param name="color">The text colour.</param>
    /// <param name="maxWidth">The width the text is shrunk to fit.</param>
    private void Text(string words, Vector2 centre, float size, Color color, float maxWidth = float.MaxValue) =>
        _font.DrawCentred(_sprites, words, centre, size, color, maxWidth);

    /// <summary>Draws a filled rectangle.</summary>
    /// <param name="area">The area to fill.</param>
    /// <param name="color">The fill colour.</param>
    private void Fill(Rectangle area, Color color) => _sprites.Draw(_pixel, area, color);

    /// <summary>Draws the border of a rectangle, inside its edges.</summary>
    /// <param name="area">The rectangle.</param>
    /// <param name="color">The border colour.</param>
    /// <param name="width">The border thickness.</param>
    private void Outline(Rectangle area, Color color, int width)
    {
        Fill(new Rectangle(area.X, area.Y, area.Width, width), color);
        Fill(new Rectangle(area.X, area.Bottom - width, area.Width, width), color);
        Fill(new Rectangle(area.X, area.Y, width, area.Height), color);
        Fill(new Rectangle(area.Right - width, area.Y, width, area.Height), color);
    }
}

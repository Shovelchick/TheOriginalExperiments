// 261206_code
// 261205_documentation

using Microsoft.Xna.Framework;
using TheVampireAndHisDog.Data;
using TheVampireAndHisDog.Rules;

namespace TheVampireAndHisDog.Scenes;

/// <summary>The player's hand: how it fans, rises and sorts, and where each card is.</summary>
internal sealed partial class GameBoardScene
{
    /// <summary>How a card in hand is turned and lowered at rest, so the hand makes a fan.</summary>
    /// <param name="index">The card's position in the hand.</param>
    /// <param name="count">The number of cards in the hand.</param>
    /// <returns>The turn in radians, clockwise, and the drop in design pixels.</returns>
    private (float Angle, float Drop) Fan(int index, int count) => BoardGeometry.Fan(Layout, index, count);

    /// <summary>Raises the card under the pointer and lowers the rest.</summary>
    /// <param name="seconds">The time since the previous update.</param>
    private void RaiseHand(float seconds)
    {
        int count = _match[Side.Player].Hand.Count;
        while (_raise.Count < count)
            _raise.Add(0);
        if (_raise.Count > count)
            _raise.RemoveRange(count, _raise.Count - count);

        _hovered = _dragged is null && _match.Phase != TurnPhase.Over ? HandCardAt(_pointer) : null;
        float step = seconds / Math.Max(_settings.Timing.HandRaiseSeconds, 0.001f);
        for (int i = 0; i < count; i++)
            _raise[i] = Math.Clamp(_raise[i] + (i == _hovered ? step : -step), 0, 1);
    }

    /// <summary>The arrow that flips the sort direction: just right of the sort name's button.</summary>
    /// <returns>Where the button is, in design pixels.</returns>
    private Rectangle DirectionBox()
    {
        HandSortButtonBox box = Layout.HandSortButton;
        Rectangle name = SortBox();
        return new Rectangle(name.Right + box.Gap, name.Top, box.Height, box.Height);
    }

    /// <summary>
    /// The button that shows the current sort, with its name left-justified, and sorts again. It starts where the
    /// widest name would, so it stays put as the name changes, and it ends just after the name it shows, which is
    /// where the arrow follows.
    /// </summary>
    /// <returns>Where the button is, in design pixels.</returns>
    private Rectangle SortBox()
    {
        HandSortButtonBox box = Layout.HandSortButton;
        float widest = box.Order.Max(name => _font.Width(_settings.Text.SortLabels[name], box.TextSize));
        // Where the arrow would end, just left of where the hand starts, with the widest name before it.
        int right = SlotBounds(Side.Player, 0).Left - box.OffsetX;
        int left = right - box.Height - box.Gap - ((int)MathF.Ceiling(widest) + 2 * box.Padding);
        int width = (int)MathF.Ceiling(_font.Width(_sortLabel, box.TextSize)) + 2 * box.Padding;
        return new Rectangle(left, Visible().Bottom - box.BottomMargin - box.Height, width, box.Height);
    }

    /// <summary>Sorts the hand by the next key; each click moves on, and after the last it starts again.</summary>
    private void SortHand() => ApplySort(_sortStep);

    /// <summary>
    /// Sorts the hand by one key first, the rest of the keys, in the file's order, settling ties, upwards or
    /// downwards as the triangle shows.
    /// </summary>
    /// <param name="step">Which key to sort by first.</param>
    private void ApplySort(int step)
    {
        string[] keys = Layout.HandSortButton.Order;
        int first = (step % keys.Length + keys.Length) % keys.Length;
        _sortKey = keys[first];
        _sortLabel = _settings.Text.SortLabels[keys[first]];
        _sortStep = (first + 1) % keys.Length;
        // Cards the key does not tell apart are put in order by name, then by the remaining keys.
        _match[Side.Player].SortHand(HandSort.Order(HandSort.Priority(keys, first), _sortDescending, _rarities));
        _hovered = null;
        _raise.Clear();
    }

    /// <summary>The width of a card in hand: that of <c>handFullCount</c> cards and the gaps between them filling the row of slots.</summary>
    private int HandCardWidth => BoardGeometry.HandCardWidth(Layout, SlotsRowWidth());

    /// <summary>The height of a card in hand, in the proportions of a slot.</summary>
    private int HandCardHeight => BoardGeometry.HandCardHeight(Layout, HandCardWidth);

    /// <summary>
    /// A card in the player's hand now: part of it showing at the window's lower edge, or on its way up.
    /// </summary>
    private Rectangle HandBounds(int index, int count)
    {
        Rectangle raised = RaisedBounds(index, count);
        // At rest a card of the fan sits lower the further it is from the middle; a raised card is level.
        int resting = Visible().Bottom - (int)MathF.Round(HandCardHeight * Layout.HandShownFraction)
            + (int)MathF.Round(Fan(index, count).Drop);
        float up = index < _raise.Count ? MathHelper.SmoothStep(0, 1, _raise[index]) : 0;
        raised.Y = (int)MathF.Round(MathHelper.Lerp(resting, raised.Y, up));

        // A card that rises also grows, from its bottom edge, and stays inside the window.
        float scale = Fit().Scale;
        if (up > 0)
        {
            Rectangle view = Visible();
            int width = (int)MathF.Round(MathHelper.Lerp(raised.Width, Layout.HandHoverWidth / scale, up));
            int height = (int)MathF.Round(MathHelper.Lerp(raised.Height, Layout.HandHoverHeight / scale, up));
            int x = Math.Clamp(raised.Center.X - width / 2, view.Left, Math.Max(view.Left, view.Right - width));
            raised = new Rectangle(x, raised.Bottom - height, width, height);
        }

        return raised;
    }

    /// <summary>Where a card in the player's hand is once fully raised.</summary>
    private Rectangle RaisedBounds(int index, int count) => RowBounds(index, count,
        Visible().Bottom - Layout.HandRaisedMargin - HandCardHeight,
        HandCardWidth, HandCardHeight);

    /// <summary>Locates one card in a row centred under the slots, whose cards overlap once they no longer fit side by side.</summary>
    /// <param name="index">The card's position in the row.</param>
    /// <param name="count">The number of cards in the row.</param>
    /// <param name="y">The top of the row.</param>
    /// <param name="width">The width of a card.</param>
    /// <param name="height">The height of a card.</param>
    /// <returns>The card's area in design pixels.</returns>
    private Rectangle RowBounds(int index, int count, int y, int width, int height)
    {
        // Cards may overlap as far as what the hand is sorted by stays visible, and the row never grows past the slots.
        float step = BoardGeometry.HandStep(Layout, width, HandVisibleWidth(width), count, SlotsRowWidth());
        // The hand is centred under the slots, wherever they are.
        float middle = SlotsMiddle();
        return new Rectangle(BoardGeometry.RowLeft(middle, width, step, index, count), y, width, height);
    }

    /// <summary>
    /// How much of the left of each card in hand must show for what the hand is sorted by to be seen on every card:
    /// the furthest right that any card's name, cost, type or stats reach, from its left edge, plus the padding.
    /// </summary>
    /// <param name="width">The width of a card in hand, in design pixels.</param>
    /// <returns>The distance, in design pixels, between one card's left edge and the next's.</returns>
    private float HandVisibleWidth(int width)
    {
        IReadOnlyList<CardDefinition> hand = _match[Side.Player].Hand;
        // Asked many times a frame, so the answer is kept for as long as the hand and the sort stay the same.
        if (_spreadKey == _sortKey && _spreadHand.Length == hand.Count && _spreadHandWidth == width && SameCards(hand))
            return _spread;

        _spreadHand = [.. hand];
        _spreadKey = _sortKey;
        _spreadHandWidth = width;
        return _spread = WorkOutHandVisibleWidth(hand, width);
    }

    /// <summary>Tells whether the hand holds the very cards the spread was last worked out for, in the same order.</summary>
    private bool SameCards(IReadOnlyList<CardDefinition> hand)
    {
        for (int i = 0; i < _spreadHand.Length; i++)
        {
            if (!ReferenceEquals(_spreadHand[i], hand[i]))
                return false;
        }

        return true;
    }

    /// <summary>Works out <see cref="HandVisibleWidth"/> for a hand and a sort.</summary>
    /// <param name="hand">The cards in the hand.</param>
    /// <param name="width">The width of a card in hand, in design pixels.</param>
    private float WorkOutHandVisibleWidth(IReadOnlyList<CardDefinition> hand, int width)
    {
        // A sort that tells no card from another shows nothing, so the hand keeps its full fan.
        if (hand.All(card => HandSort.Compare(_sortKey, card, hand[0], _rarities) == 0))
            return width;

        float most = 0;
        foreach (CardDefinition card in hand)
        {
            if (!_visible.TryGetValue((card.Id, _sortKey), out float reach))
                _visible[(card.Id, _sortKey)] = reach = VisibleReach(card, width);

            most = Math.Max(most, reach);
        }

        return Math.Min(width, most + Layout.HandVisiblePadding);
    }

    /// <summary>How far right of a card's left edge the part the hand is sorted by reaches.</summary>
    /// <param name="card">The card.</param>
    /// <param name="width">The card's width in design pixels.</param>
    /// <returns>The distance in design pixels.</returns>
    private float VisibleReach(CardDefinition card, int width)
    {
        CardFrameSettings frame = _frames;
        float scale = width / frame.Width;
        float units = _sortKey switch
        {
            "Name" => frame.Name.X + Math.Min(_cardFont.Width(card.Name, frame.Name.Size),
                frame.Name.MaxWidth > 0 ? frame.Name.MaxWidth : float.MaxValue),
            "Cost" => frame.Cost.X + frame.Cost.Size,
            "Type" => frame.Type.X + Math.Min(_cardFont.Width(_cards.Text.KindText(card), frame.Type.Size),
                frame.Type.MaxWidth > 0 ? frame.Type.MaxWidth : float.MaxValue),
            "Attack" or "Defense" => frame.Stats.X + _cardFont.Width(
                Template.Fill(_settings.Text.Stats, ("attack", card.Attack)) + card.Defense, frame.Stats.Size) / 2,
            // The card's colour and rarity show along its whole edge, or nowhere, so only the margin is needed.
            _ => frame.Name.X
        };
        return units * scale;
    }
}

// 261206_code
// 261205_documentation

using Microsoft.Xna.Framework;
using TheVampireAndHisDog.Data;
using TheVampireAndHisDog.Rules;

namespace TheVampireAndHisDog.Scenes;

/// <summary>What the player does on the board: picking up, dropping and casting cards, the stack, the computer's pace and moving through the turn's phases.</summary>
internal sealed partial class GameBoardScene
{
    /// <summary>Finds the card in the player's hand or on the board under a point.</summary>
    /// <param name="point">The point in design pixels.</param>
    /// <returns>The card and its current defense, or nothing.</returns>
    private (CardDefinition Card, int Defense)? CardUnder(Point point)
    {
        if (HandCardAt(point) is { } i)
        {
            CardDefinition card = _match[Side.Player].Hand[i];
            return (card, card.Defense);
        }

        foreach (Side side in Match.BothSides)
        {
            for (int slot = 0; slot < _match.Rules.BoardSlots; slot++)
            {
                if (SlotBounds(side, slot).Contains(point) && _match[side].CardAt(slot) is { } onBoard)
                    return (onBoard, _match[side].DefenseAt(slot));
            }
        }

        return null;
    }

    /// <summary>Handles phase, turn, and hand controls.</summary>
    private void Press()
    {
        PlayerState player = _match[Side.Player];

        if (NextPhaseBox().Contains(_pointer))
        {
            if (CanAdvancePhase)
                AdvancePlayerPhase();
            return;
        }

        if (OverEndTurn(_pointer))
        {
            if (CanEndTurn)
            {
                _endingTurn = true;
                if (_match.CanAdvancePlayerPhase)
                    AdvancePlayerPhase();
            }
            return;
        }

        // During cleanup a click on a card in hand discards it.
        if (PlayerDiscarding)
        {
            if (HandCardAt(_pointer) is { } discarded)
            {
                _match.Discard(discarded);
                _wait = TimeSpan.Zero;
            }

            return;
        }

        if (SortBox().Contains(_pointer))
        {
            SortHand();
            return;
        }

        if (DirectionBox().Contains(_pointer))
        {
            _sortDescending = !_sortDescending;
            ApplySort(_sortStep - 1);
            return;
        }

        if (HandCardAt(_pointer) is not { } i)
            return;

        if (CanDrag(i))
        {
            _attack = null;
            _spell = null;
            _dragged = i;
            _afloat = 0;
            // A raised card is larger than the dragged one, so the grip is kept in proportion.
            Rectangle held = HandBounds(i, player.Hand.Count);
            _grab = ((_pointer - held.Location).ToVector2() * HandCardWidth / held.Width).ToPoint();
        }
    }

    /// <summary>Checks whether a card in the player's hand can be picked up now.</summary>
    /// <param name="index">The card's position in the hand.</param>
    /// <returns>True for an interrupt that can be cast, or any card the player can cast on their own turn.</returns>
    private bool CanDrag(int index) => _animation is null
        && ((PlayersShardMove && !_endingTurn && _match.CanPutInShardwell(index))
            || (_match[Side.Player].Hand[index].Type == CardType.Interrupt
                ? _match.CanCastInterrupt(Side.Player, index)
                : PlayersMove && !_endingTurn && _match.Stack.Count == 0 && _match.CanCast(index)));

    /// <summary>Casts the dragged card if it was let go over a valid slot; otherwise it returns to the hand.</summary>
    /// <param name="hand">The card's position in the hand.</param>
    private void Drop(int hand)
    {
        _dragged = null;
        // In the Shard phase, a card let go over the player's portrait goes into the Shardwell.
        if (PlayersShardMove && OverPlayerPortrait(_pointer) && _match.CanPutInShardwell(hand))
        {
            _match.PutInShardwell(hand);
            if (hand < _raise.Count)
                _raise.RemoveAt(hand);
            _hovered = null;
            _wait = TimeSpan.Zero;
            return;
        }

        if (TargetSlot(hand) is not { } slot)
            return;

        if (_match[Side.Player].Hand[hand].Type == CardType.Interrupt)
            CastInterrupt(hand, slot);
        else
            Cast(hand, slot);
    }

    /// <summary>Casts a card for whoever's turn it is, and starts its animation if it has one.</summary>
    /// <param name="hand">The card's position in the hand.</param>
    /// <param name="slot">The slot it is played on.</param>
    /// <returns><see langword="false"/> if the rules do not allow it.</returns>
    private bool Cast(int hand, int slot)
    {
        if (!_match.CanCastAt(hand, slot))
            return false;

        // What is on screen now, before the cast changes it.
        Side caster = _match.Current;
        int count = _match[caster].Hand.Count;
        CardDefinition card = _match[caster].Hand[hand];
        Side target = _match.TargetSide(hand);
        CardDefinition? targetCard = card.NeedsTarget || !card.IsSpell ? _match[target].CardAt(slot) : null;
        int defense = _match[target].DefenseAt(slot);

        _match.Cast(hand, slot);
        // The cards after the one that left keep their own heights.
        if (caster == Side.Player && hand < _raise.Count)
        {
            _raise.RemoveAt(hand);
            _hovered = null;
        }

        _spell = _match.LastSpell;
        // The opponent's hand is not shown, so their spells leave from one place.
        Point from = caster == Side.Player
            ? RaisedBounds(hand, count).Center
            : new Point(Layout.OpponentCastX, Layout.OpponentCastY);
        StartEffect(card, from, target, slot, targetCard, defense);
        return true;
    }

    /// <summary>Casts one of the player's interrupts. It waits on the stack until the stack resolves.</summary>
    /// <param name="hand">The card's position in the hand.</param>
    /// <param name="slot">The slot of the creature it is cast on.</param>
    private void CastInterrupt(int hand, int slot)
    {
        int count = _match[Side.Player].Hand.Count;
        Point from = RaisedBounds(hand, count).Center;
        if (!_match.CastInterrupt(Side.Player, hand, slot))
            return;

        _stackFrom.Add(from);
        _stackWait = TimeSpan.Zero;
        if (hand < _raise.Count)
        {
            _raise.RemoveAt(hand);
            _hovered = null;
        }
    }

    /// <summary>
    /// Lets the stack wait, then resolves its newest interrupt. Every new interrupt starts the wait again, so the
    /// other side may answer.
    /// </summary>
    /// <param name="elapsed">Time since the previous update.</param>
    private void AdvanceStack(TimeSpan elapsed)
    {
        // Nothing resolves while a card is being dragged, or under an attack that is still being shown.
        if (_dragged is not null)
        {
            _stackWait = TimeSpan.Zero;
            return;
        }

        _stackWait += elapsed;
        if (_stackWait < TimeSpan.FromSeconds(_settings.Timing.StackSeconds))
            return;

        _stackWait = TimeSpan.Zero;
        StackItem item = _match.Stack[^1];
        // Only the player's interrupts are tracked; if the two lists differ, the newest one is not known to be tracked.
        bool tracked = _stackFrom.Count == _match.Stack.Count;
        Point from = tracked ? _stackFrom[^1] : new Point(Layout.OpponentCastX, Layout.OpponentCastY);
        if (tracked)
            _stackFrom.RemoveAt(_stackFrom.Count - 1);
        int defense = item.Target is not null ? _match[item.TargetSide].DefenseAt(item.Slot) : 0;
        _attack = null;
        _spell = _match.ResolveStack();
        if (_spell is { Fizzled: false })
            StartEffect(item.Card, from, item.TargetSide, item.Slot, item.Target, defense);
    }

    /// <summary>Starts a spell's animation, if its card has one and there is a creature to hit.</summary>
    /// <param name="card">The spell.</param>
    /// <param name="from">Where it leaves from, in design pixels.</param>
    /// <param name="target">The side of the creature it hits.</param>
    /// <param name="slot">The creature's slot.</param>
    /// <param name="targetCard">The creature, or <see langword="null"/> for a spell with no target.</param>
    /// <param name="defense">The creature's defense before the spell.</param>
    private void StartEffect(CardDefinition card, Point from, Side target, int slot, CardDefinition? targetCard,
        int defense)
    {
        if (card.Effect is not { } file || targetCard is null)
            return;

        if (!_effects.TryGetValue(file, out SpellEffect? effect))
            _effects[file] = effect = _data.Load<SpellEffect>(file).Validate(file);

        _animation = new SpellAnimation(effect, from.ToVector2(), SlotBounds(target, slot).Center.ToVector2(),
            image => _data.LoadTexture(_device, image),
            effect.ImpactSound is { } sound ? _data.LoadSound(sound) : null);
        _struck = (target, slot, targetCard, defense);
    }

    /// <summary>The side whose slots the player's card in hand is cast on.</summary>
    /// <param name="hand">The card's position in the hand.</param>
    private Side TargetRow(int hand) =>
        _match.TargetSideOf(Side.Player, _match[Side.Player].Hand[hand]);

    /// <summary>Checks whether the player's card in hand can be cast at a slot.</summary>
    /// <param name="hand">The card's position in the hand.</param>
    /// <param name="slot">The slot.</param>
    private bool CanCastAt(int hand, int slot) => _match[Side.Player].Hand[hand].Type == CardType.Interrupt
        ? _match.CanCastInterruptAt(Side.Player, hand, slot)
        : PlayersMove && _match.CanCastAt(hand, slot);

    /// <summary>Finds the slot under the pointer that can take a card.</summary>
    /// <param name="hand">The card's position in the hand.</param>
    /// <returns>
    /// The slot, or <see langword="null"/> if the pointer is not over a valid one. A spell with no target goes
    /// anywhere on the player's row of slots, which counts as slot zero.
    /// </returns>
    private int? TargetSlot(int hand)
    {
        CardDefinition card = _match[Side.Player].Hand[hand];
        if (card.IsSpell && !card.NeedsTarget)
        {
            Rectangle first = SlotBounds(Side.Player, 0);
            Rectangle last = SlotBounds(Side.Player, _match.Rules.BoardSlots - 1);
            return Rectangle.Union(first, last).Contains(_pointer) && CanCastAt(hand, 0) ? 0 : null;
        }

        Side row = TargetRow(hand);
        for (int slot = 0; slot < _match.Rules.BoardSlots; slot++)
        {
            if (SlotBounds(row, slot).Contains(_pointer))
                return CanCastAt(hand, slot) ? slot : null;
        }

        return null;
    }

    /// <summary>Finds the card in the player's hand under a point.</summary>
    /// <param name="point">The point, in design pixels.</param>
    /// <returns>The card's position in the hand, or null.</returns>
    private int? HandCardAt(Point point)
    {
        int count = _match[Side.Player].Hand.Count;
        // The card already raised lies on top of its neighbours, so it keeps the pointer while it is over it.
        if (_hovered is { } raised && raised < count && Reach(raised).Contains(point))
            return raised;

        // Later cards overlap earlier ones, so look from the right.
        for (int i = count - 1; i >= 0; i--)
        {
            if (Reach(i).Contains(point))
                return i;
        }

        return null;

        // From a card's top down to the window's edge, so a rising card does not slip out from under the pointer.
        Rectangle Reach(int index)
        {
            Rectangle card = HandBounds(index, count);
            return new Rectangle(card.X, card.Y, card.Width, Math.Max(card.Height, Visible().Bottom - card.Y));
        }
    }

    /// <summary>Runs the battle and the computer's turn one visible step at a time.</summary>
    /// <param name="elapsed">Time since the previous update.</param>
    private void Pace(TimeSpan elapsed)
    {
        BoardTiming timing = _settings.Timing;
        _wait += elapsed;
        float needed = _match.Phase == TurnPhase.Battle ? timing.AttackSeconds : timing.OpponentActionSeconds;
        if (_wait < TimeSpan.FromSeconds(needed))
            return;

        _wait = TimeSpan.Zero;
        _spell = null;
        // In its Shard phase the computer puts a card into its Shardwell, then moves on at the next step.
        if (_match.Current == Side.Opponent && _match.Phase == TurnPhase.Shard
            && SimpleOpponent.ChooseShard(_match, _behavior) is int shard)
        {
            _match.PutInShardwell(shard);
            return;
        }

        if (_match.AdvanceOpponentOpeningPhase())
            return;

        if (_match.Phase == TurnPhase.End)
        {
            _attack = null;
            _match.Discard(SimpleOpponent.ChooseDiscard(_match, _behavior));
        }
        else if (_match.Phase == TurnPhase.Battle)
        {
            _attack = _match.StepBattle();
        }
        else
        {
            _attack = null;
            if (SimpleOpponent.ChooseCast(_match, _behavior) is not var (hand, slot) || !Cast(hand, slot))
                _match.BeginBattle();
        }
    }

    /// <summary>True while the player may end the turn.</summary>
    private bool CanEndTurn => !_endingTurn && _match.Current == Side.Player && _match.Phase != TurnPhase.Over
        && _match.Stack.Count == 0 && _animation is null && _dragged is null;

    /// <summary>True while the player may move on to the next phase now.</summary>
    private bool CanAdvancePhase => !_endingTurn && CurrentPhaseIndex() is not null && _match.CanAdvancePlayerPhase
        && _animation is null && _dragged is null;

    /// <summary>Finds the phase in the strip that the match is in.</summary>
    /// <returns>The phase's position in the strip, or <see langword="null"/> if the strip does not show this state.</returns>
    private int? CurrentPhaseIndex()
    {
        var phases = PhaseNames();
        for (int i = 0; i < AutoAdvancePhase.Length; i++)
            if (phases[i].Phase == _match.Phase)
                return i;
        return null;
    }

    /// <summary>Moves the player on to their next phase, putting away what the last one showed.</summary>
    private void AdvancePlayerPhase()
    {
        _attack = null;
        _spell = null;
        _wait = TimeSpan.Zero;
        _match.AdvancePlayerPhase();
        if (_match.Current != Side.Player)
            _endingTurn = false;
    }

    /// <summary>True while the player may still cast a card.</summary>
    private bool HasMoves => (PlayersMove
        && Enumerable.Range(0, _match[Side.Player].Hand.Count).Any(_match.CanCast))
        || (PlayersShardMove && Enumerable.Range(0, _match[Side.Player].Hand.Count).Any(_match.CanPutInShardwell));
}

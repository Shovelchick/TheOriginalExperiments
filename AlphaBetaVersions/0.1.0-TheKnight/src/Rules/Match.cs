// 261130_code
// 261130_documentation

namespace TheKnight.Rules;

/// <summary>What the current turn is doing.</summary>
internal enum TurnPhase
{
    /// <summary>Cards are being cast.</summary>
    Play,
    /// <summary>Cards are attacking.</summary>
    Battle,
    /// <summary>The game has ended.</summary>
    Over
}

/// <summary>One side's cards and life.</summary>
internal sealed class PlayerState
{
    private readonly List<CardDefinition> _deck;
    private readonly List<CardDefinition> _hand = [];
    private readonly List<CardDefinition> _discard = [];

    /// <summary>Sets up a side with an unshuffled deck, an empty hand and an empty board.</summary>
    /// <param name="rules">The rules giving the starting life and the number of slots.</param>
    /// <param name="deck">The cards in the deck.</param>
    internal PlayerState(GameRules rules, IEnumerable<CardDefinition> deck)
    {
        _deck = [.. deck];
        Life = rules.StartingLife;
        Slots = new CardDefinition?[rules.BoardSlots];
        CastThisTurn = new bool[rules.BoardSlots];
    }

    /// <summary>Life points left. A side with none has lost.</summary>
    public int Life { get; internal set; }

    /// <summary>The number in this side's Mana Well. Zero until its first turn.</summary>
    public int ManaWell { get; internal set; }

    /// <summary>Mana left to cast with this turn.</summary>
    public int Mana { get; internal set; }

    /// <summary>The cards held, oldest first.</summary>
    public IReadOnlyList<CardDefinition> Hand => _hand;

    /// <summary>The destroyed cards, in the order they were destroyed.</summary>
    public IReadOnlyList<CardDefinition> Discard => _discard;

    /// <summary>The cards left to draw. The last one is the top of the deck.</summary>
    public IReadOnlyList<CardDefinition> Deck => _deck;

    /// <summary>The board, one entry per slot. An empty slot is <see langword="null"/>.</summary>
    internal CardDefinition?[] Slots { get; }

    /// <summary>Marks the slots filled during the current turn.</summary>
    internal bool[] CastThisTurn { get; }

    /// <summary>Looks at one slot on the board.</summary>
    /// <param name="slot">The slot, counted from zero.</param>
    /// <returns>The card in the slot, or <see langword="null"/> if it is empty.</returns>
    public CardDefinition? CardAt(int slot) => Slots[slot];

    /// <summary>Puts the deck in a random order.</summary>
    /// <param name="random">The source of randomness.</param>
    internal void Shuffle(Random random)
    {
        for (int i = _deck.Count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (_deck[i], _deck[j]) = (_deck[j], _deck[i]);
        }
    }

    /// <summary>Moves the top card of the deck to the hand.</summary>
    /// <returns><see langword="false"/> if the deck is empty; otherwise, <see langword="true"/>.</returns>
    internal bool Draw()
    {
        if (_deck.Count == 0)
            return false;

        _hand.Add(_deck[^1]);
        _deck.RemoveAt(_deck.Count - 1);
        return true;
    }

    /// <summary>Removes a card from the hand.</summary>
    /// <param name="index">The card's position in the hand.</param>
    /// <returns>The card removed.</returns>
    internal CardDefinition TakeFromHand(int index)
    {
        CardDefinition card = _hand[index];
        _hand.RemoveAt(index);
        return card;
    }

    /// <summary>Moves the card in a slot to the discard pile.</summary>
    /// <param name="slot">A slot that holds a card.</param>
    internal void DiscardFromSlot(int slot)
    {
        _discard.Add(Slots[slot]!);
        Slots[slot] = null;
    }
}

/// <summary>One card's attack, as resolved.</summary>
/// <param name="Attacker">The side that attacked.</param>
/// <param name="Slot">The slot the attack came from, counted from zero.</param>
/// <param name="Card">The attacking card.</param>
/// <param name="Blocker">The card opposite, or <see langword="null"/> if the attack hit the other side.</param>
/// <param name="BlockerDestroyed">True if the attack sent the blocker to the discard pile.</param>
internal sealed record AttackResult(
    Side Attacker, int Slot, CardDefinition Card, CardDefinition? Blocker, bool BlockerDestroyed);

/// <summary>
/// A game between the two sides. Each turn the well rises and a card is drawn, the current side
/// casts cards, then its cards attack one at a time from the first slot to the last.
/// </summary>
internal sealed class Match
{
    private readonly PlayerState _player;
    private readonly PlayerState _opponent;
    private int _nextAttackSlot;
    private int _turnsStarted;

    /// <summary>Shuffles both decks, deals the opening hands and starts the first turn.</summary>
    /// <param name="rules">The rules of the game.</param>
    /// <param name="playerDeck">The player's cards.</param>
    /// <param name="opponentDeck">The opponent's cards.</param>
    /// <param name="random">The source of randomness for shuffling.</param>
    public Match(GameRules rules, IEnumerable<CardDefinition> playerDeck,
        IEnumerable<CardDefinition> opponentDeck, Random random)
    {
        Rules = rules;
        _player = new PlayerState(rules, playerDeck);
        _opponent = new PlayerState(rules, opponentDeck);

        foreach (PlayerState side in new[] { _player, _opponent })
        {
            side.Shuffle(random);
            for (int i = 0; i < rules.OpeningHandSize; i++)
                side.Draw();
        }

        Current = rules.FirstSide;
        StartTurn();
    }

    /// <summary>The rules of this game.</summary>
    public GameRules Rules { get; }

    /// <summary>The side whose turn it is.</summary>
    public Side Current { get; private set; }

    /// <summary>What the current turn is doing.</summary>
    public TurnPhase Phase { get; private set; }

    /// <summary>The side that won, or <see langword="null"/> while the game is running.</summary>
    public Side? Winner { get; private set; }

    /// <summary>True when the game ended because the loser could not draw.</summary>
    public bool LostByEmptyDeck { get; private set; }

    /// <summary>The cards and life of one side.</summary>
    /// <param name="side">The side to look at.</param>
    /// <returns>That side's state.</returns>
    public PlayerState this[Side side] => side == Side.Player ? _player : _opponent;

    /// <summary>Finds the opposing side.</summary>
    /// <param name="side">One side.</param>
    /// <returns>The other side.</returns>
    public static Side Other(Side side) => side == Side.Player ? Side.Opponent : Side.Player;

    /// <summary>Checks whether the current side may cast a card from its hand into some slot.</summary>
    /// <param name="handIndex">The card's position in the hand.</param>
    /// <returns><see langword="true"/> if the card can be cast now; otherwise, <see langword="false"/>.</returns>
    public bool CanCast(int handIndex)
    {
        PlayerState side = this[Current];
        return Phase == TurnPhase.Play
            && handIndex >= 0 && handIndex < side.Hand.Count
            && side.Hand[handIndex].Cost <= side.Mana
            && Array.IndexOf(side.Slots, null) >= 0;
    }

    /// <summary>Casts a card from the current side's hand into an empty slot.</summary>
    /// <param name="handIndex">The card's position in the hand.</param>
    /// <param name="slot">The slot to fill, counted from zero.</param>
    /// <returns><see langword="false"/>, changing nothing, if the rules do not allow it.</returns>
    public bool Cast(int handIndex, int slot)
    {
        PlayerState side = this[Current];
        if (!CanCast(handIndex) || slot < 0 || slot >= Rules.BoardSlots || side.Slots[slot] is not null)
            return false;

        CardDefinition card = side.TakeFromHand(handIndex);
        side.Slots[slot] = card;
        side.CastThisTurn[slot] = true;
        if (Rules.CastingSpendsMana)
            side.Mana -= card.Cost;

        return true;
    }

    /// <summary>Ends the current side's casting. Does nothing outside the play phase.</summary>
    public void BeginBattle()
    {
        if (Phase != TurnPhase.Play)
            return;

        Phase = TurnPhase.Battle;
        _nextAttackSlot = 0;
    }

    /// <summary>Resolves the next attack, or passes the turn when no card is left to attack.</summary>
    /// <returns>
    /// The attack resolved, or <see langword="null"/> if the turn passed or there is no battle.
    /// </returns>
    public AttackResult? StepBattle()
    {
        if (Phase != TurnPhase.Battle)
            return null;

        PlayerState attacker = this[Current];
        PlayerState defender = this[Other(Current)];
        while (_nextAttackSlot < Rules.BoardSlots)
        {
            int slot = _nextAttackSlot++;
            if (attacker.Slots[slot] is not { } card
                || (attacker.CastThisTurn[slot] && !Rules.NewCardsCanAttack))
            {
                continue;
            }

            CardDefinition? blocker = defender.Slots[slot];
            bool destroyed = false;
            if (blocker is null)
            {
                defender.Life -= card.Attack;
                if (defender.Life <= 0)
                    End(winner: Current);
            }
            else if (card.Attack >= blocker.Defense)
            {
                // The blocker takes all the damage; damage that does not destroy it is not kept.
                defender.DiscardFromSlot(slot);
                destroyed = true;
            }

            return new AttackResult(Current, slot, card, blocker, destroyed);
        }

        Current = Other(Current);
        StartTurn();
        return null;
    }

    /// <summary>Raises the current side's Mana Well and draws, ending the game if it cannot draw.</summary>
    private void StartTurn()
    {
        PlayerState side = this[Current];
        side.ManaWell = side.ManaWell == 0 ? Rules.ManaWellStart : side.ManaWell + Rules.ManaWellIncrease;
        side.Mana = side.ManaWell;
        Array.Clear(side.CastThisTurn);
        Phase = TurnPhase.Play;

        if (_turnsStarted++ == 0 && !Rules.FirstSideDrawsOnFirstTurn)
            return;

        for (int i = 0; i < Rules.CardsDrawnPerTurn; i++)
        {
            if (!side.Draw())
            {
                LostByEmptyDeck = true;
                End(winner: Other(Current));
                return;
            }
        }
    }

    /// <summary>Finishes the game.</summary>
    /// <param name="winner">The side that won.</param>
    private void End(Side winner)
    {
        Winner = winner;
        Phase = TurnPhase.Over;
    }
}

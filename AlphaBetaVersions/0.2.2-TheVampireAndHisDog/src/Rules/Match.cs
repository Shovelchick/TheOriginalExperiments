// 261206_code
// 261205_documentation

namespace TheVampireAndHisDog.Rules;

/// <summary>What the current turn is doing.</summary>
internal enum TurnPhase
{
    Start,
    Draw,
    /// <summary>The side may put a card from its hand into its Shardwell.</summary>
    Shard,
    /// <summary>Cards are being cast.</summary>
    Play,
    /// <summary>Cards are attacking.</summary>
    Battle,
    Secondary,
    Cleanup,
    /// <summary>The turn is over except for discarding down to the hand size.</summary>
    End,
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
        ShardWell = rules.ShardWellStart;
        Shards = rules.ShardWellStart;
        Slots = new CardDefinition?[rules.BoardSlots];
        CastThisTurn = new bool[rules.BoardSlots];
        Tired = new bool[rules.BoardSlots];
        Damage = new int[rules.BoardSlots];
        Bonus = new int[rules.BoardSlots];
        Occupants = new int[rules.BoardSlots];
    }

    /// <summary>Life points left. A side with none has lost.</summary>
    public int Life { get; internal set; }

    /// <summary>The number in this side's Shardwell: how many shards it fills back up to at the start of its turn.</summary>
    public int ShardWell { get; internal set; }

    /// <summary>Shards left to cast with. They can be spent the turn they are added.</summary>
    public int Shards { get; internal set; }

    /// <summary>
    /// The colours whose circle by this side's portrait is lit. The board lights the colours of the side's portrait at the start of a match; nothing else lights one yet.
    /// </summary>
    public HashSet<string> LitShardColors { get; } = [];

    /// <summary>How many cards this side has put into its Shardwell in this turn's Shard phase.</summary>
    public int ShardCardsPutThisTurn { get; internal set; }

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

    /// <summary>Marks the creatures that are tired: they cannot attack until their side's next turn begins.</summary>
    internal bool[] Tired { get; }

    /// <summary>The damage on the card in each slot.</summary>
    internal int[] Damage { get; }

    /// <summary>
    /// Which creature is in each slot, as a number given when it was cast, unique in the game; zero for an empty slot.
    /// Copies of one card are the same object, so this is what tells one creature from another copy cast later.
    /// </summary>
    internal int[] Occupants { get; }

    /// <summary>The defense a spell has added to the card in each slot, until this side's next turn.</summary>
    internal int[] Bonus { get; }

    /// <summary>The damage it would now take to destroy the card in a slot.</summary>
    /// <param name="slot">The slot, counted from zero.</param>
    /// <returns>The card's defense, less its damage, plus any bonus; zero if the slot is empty.</returns>
    public int DefenseAt(int slot) => Slots[slot] is { } card ? card.Defense - Damage[slot] + Bonus[slot] : 0;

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

    /// <summary>Puts the hand in order; cards that compare equal keep their places.</summary>
    /// <param name="order">How two cards compare.</param>
    internal void SortHand(Comparison<CardDefinition> order)
    {
        // OrderBy is stable, unlike List.Sort.
        CardDefinition[] sorted = [.. _hand.OrderBy(card => card, Comparer<CardDefinition>.Create(order))];
        _hand.Clear();
        _hand.AddRange(sorted);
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

    /// <summary>Puts a card that never reached the board, such as a spell, on the discard pile.</summary>
    /// <param name="card">The card.</param>
    internal void AddToDiscard(CardDefinition card) => _discard.Add(card);

    /// <summary>Moves the card in a slot to the discard pile.</summary>
    /// <param name="slot">A slot that holds a card.</param>
    internal void DiscardFromSlot(int slot)
    {
        _discard.Add(Slots[slot]!);
        Slots[slot] = null;
        Damage[slot] = 0;
        Bonus[slot] = 0;
        Occupants[slot] = 0;
        Tired[slot] = false;
    }
}

/// <summary>One card's attack, as resolved.</summary>
/// <param name="Attacker">The side that attacked.</param>
/// <param name="Slot">The slot the attack came from, counted from zero.</param>
/// <param name="Card">The attacking card.</param>
/// <param name="Blocker">The card opposite, or <see langword="null"/> if the attack hit the other side.</param>
/// <param name="BlockerDestroyed">True if the attack sent the blocker to the discard pile.</param>
/// <param name="ExcessDamage">The damage beyond the blocker that went to the other side.</param>
/// <param name="BlockerRevived">True if the blocker would have been destroyed, and was kept by paying for its Revive.</param>
/// <param name="LifeGained">The life the attacker's side gained from the attack, from Lifedrain.</param>
/// <param name="AttackerDestroyed">True if the blocker's damage sent the attacker to the discard pile.</param>
/// <param name="AttackerRevived">True if the attacker would have been destroyed, and was kept by paying for its Revive.</param>
/// <param name="BlockerLifeGained">The life the blocker's side gained from the blocker's damage, from Lifedrain.</param>
internal sealed record AttackResult(
    Side Attacker, int Slot, CardDefinition Card, CardDefinition? Blocker, bool BlockerDestroyed,
    int ExcessDamage = 0, bool BlockerRevived = false, int LifeGained = 0, bool AttackerDestroyed = false,
    bool AttackerRevived = false, int BlockerLifeGained = 0);

/// <summary>A spell, as resolved.</summary>
/// <param name="Caster">The side that cast it.</param>
/// <param name="TargetSide">The side of the creature it was cast on.</param>
/// <param name="Slot">That creature's slot, counted from zero.</param>
/// <param name="Spell">The spell.</param>
/// <param name="Target">The creature, or <see langword="null"/> for a spell that has no target.</param>
/// <param name="Destroyed">True if it sent the creature to the discard pile.</param>
/// <param name="Fizzled">True if its creature was gone when it resolved, so it did nothing.</param>
internal sealed record SpellResult(
    Side Caster, Side TargetSide, int Slot, CardDefinition Spell, CardDefinition? Target, bool Destroyed,
    bool Fizzled = false);

/// <summary>An interrupt waiting on the stack.</summary>
/// <param name="Caster">The side that cast it.</param>
/// <param name="Card">The interrupt.</param>
/// <param name="TargetSide">The side its creature belongs to.</param>
/// <param name="Slot">The creature's slot; unused for an interrupt with no target.</param>
/// <param name="Target">The creature it was cast on, or <see langword="null"/> if it has no target.</param>
/// <param name="TargetOccupant">Which creature that was, as in <see cref="PlayerState.Occupants"/>; zero if it has no target.</param>
internal sealed record StackItem(
    Side Caster, CardDefinition Card, Side TargetSide, int Slot, CardDefinition? Target, int TargetOccupant = 0);

/// <summary>
/// A game between the two sides. Each turn the well rises and a card is drawn, the current side
/// casts creatures and spells, then its creatures attack one at a time from the first slot to the last.
/// The numbers and choices come from <see cref="GameRules"/>.
/// </summary>
internal sealed class Match
{
    private readonly PlayerState _player;
    private readonly PlayerState _opponent;
    private readonly List<StackItem> _stack = [];
    private int _nextAttackSlot;
    private int _turnsStarted;
    private int _lastOccupant;
    private readonly bool _stepPlayerPhases;
    private bool _battleFinished;

    /// <summary>Shuffles both decks, deals the opening hands and starts the first turn.</summary>
    /// <param name="rules">The rules of the game.</param>
    /// <param name="playerDeck">The player's cards.</param>
    /// <param name="opponentDeck">The opponent's cards.</param>
    /// <param name="random">The source of randomness for shuffling.</param>
    /// <param name="stepPlayerPhases">Whether the player advances each displayed phase separately.</param>
    public Match(GameRules rules, IEnumerable<CardDefinition> playerDeck,
        IEnumerable<CardDefinition> opponentDeck, Random random, bool stepPlayerPhases = false)
    {
        Rules = rules;
        _stepPlayerPhases = stepPlayerPhases;
        _player = new PlayerState(rules, playerDeck);
        _opponent = new PlayerState(rules, opponentDeck);

        foreach (PlayerState side in new[] { _player, _opponent })
        {
            side.Shuffle(random);
            for (int i = 0; i < rules.OpeningHandSize; i++)
                side.Draw();
        }

        Current = rules.FirstSide switch
        {
            FirstSide.Player => Side.Player,
            FirstSide.Opponent => Side.Opponent,
            _ => random.Next(2) == 0 ? Side.Player : Side.Opponent,
        };
        StartTurn();
    }

    /// <summary>The rules of this game.</summary>
    public GameRules Rules { get; }

    /// <summary>The side whose turn it is.</summary>
    public Side Current { get; private set; }

    /// <summary>What the current turn is doing.</summary>
    public TurnPhase Phase { get; private set; }

    public bool Casting => Phase is TurnPhase.Play or TurnPhase.Secondary;

    private bool StepPlayerPhases => _stepPlayerPhases && Current == Side.Player;

    public bool CanAdvancePlayerPhase => StepPlayerPhases && _stack.Count == 0 && (Phase switch
    {
        TurnPhase.Start or TurnPhase.Draw or TurnPhase.Shard or TurnPhase.Play or TurnPhase.Secondary => true,
        TurnPhase.Battle => _battleFinished,
        TurnPhase.Cleanup => MustDiscard == 0,
        TurnPhase.End => true,
        _ => false,
    });

    public void AdvancePlayerPhase()
    {
        if (CanAdvancePlayerPhase)
            AdvancePhase();
    }

    /// <summary>Advances one phase of the computer's opening (Start, Draw or Shard) on a board that steps through the phases.</summary>
    public bool AdvanceOpponentOpeningPhase()
    {
        if (Current != Side.Opponent || Phase is not (TurnPhase.Start or TurnPhase.Draw or TurnPhase.Shard)
            || _stack.Count != 0)
            return false;

        AdvancePhase();
        return true;
    }

    private void AdvancePhase()
    {
        switch (Phase)
        {
            case TurnPhase.Start:
                Phase = TurnPhase.Draw;
                DrawForTurn();
                break;
            case TurnPhase.Draw:
                Phase = TurnPhase.Shard;
                break;
            case TurnPhase.Shard:
                Phase = TurnPhase.Play;
                break;
            case TurnPhase.Play:
                BeginBattle();
                break;
            case TurnPhase.Battle:
                Phase = TurnPhase.Secondary;
                break;
            case TurnPhase.Secondary:
                Phase = TurnPhase.Cleanup;
                break;
            case TurnPhase.Cleanup:
                Phase = TurnPhase.End;
                break;
            case TurnPhase.End:
                PassTurn();
                break;
        }
    }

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

    /// <summary>Both sides, the player first. Shared, so that going through them does not make a new array each time.</summary>
    public static IReadOnlyList<Side> BothSides { get; } = [Side.Player, Side.Opponent];

    /// <summary>The spell cast by the latest <see cref="Cast"/>, or <see langword="null"/> if it was a creature.</summary>
    public SpellResult? LastSpell { get; private set; }

    /// <summary>Finds whose slots a card in the current side's hand is played on.</summary>
    /// <param name="handIndex">The card's position in the hand.</param>
    /// <returns>The opponent for a damaging spell; otherwise the current side.</returns>
    public Side TargetSide(int handIndex) => TargetSideOf(Current, this[Current].Hand[handIndex]);

    /// <summary>Finds whose slots a card is played on, when a side casts it.</summary>
    /// <param name="caster">The side casting the card.</param>
    /// <param name="card">The card.</param>
    /// <returns>The opponent for a damaging spell; otherwise the caster.</returns>
    public Side TargetSideOf(Side caster, CardDefinition card) =>
        card.IsSpell && card.NeedsTarget
        && (card.Damage > 0 ? Rules.DamageSpellsTarget : Rules.BonusSpellsTarget) == SpellTarget.Enemy
            ? Other(caster)
            : caster;

    /// <summary>The interrupts waiting to resolve, oldest first. The last one resolves first.</summary>
    public IReadOnlyList<StackItem> Stack => _stack;

    /// <summary>Checks whether the current side may cast a card from its hand now.</summary>
    /// <param name="handIndex">The card's position in the hand.</param>
    /// <returns><see langword="true"/> if the card can be cast now; otherwise, <see langword="false"/>.</returns>
    public bool CanCast(int handIndex)
    {
        PlayerState side = this[Current];
        if (!Casting || handIndex < 0 || handIndex >= side.Hand.Count
            || side.Hand[handIndex].Cost > side.Shards || side.Hand[handIndex].Type == CardType.Interrupt)
        {
            return false;
        }

        // A creature needs room; a spell that is cast on a creature needs something to hit.
        CardDefinition card = side.Hand[handIndex];
        return card.Type == CardType.Creature ? Array.IndexOf(side.Slots, null) >= 0
            : !card.NeedsTarget || HasTarget(card, this[TargetSide(handIndex)]);
    }

    /// <summary>Checks whether a side may cast an interrupt from its hand now, on either side's turn.</summary>
    /// <param name="side">The side casting.</param>
    /// <param name="handIndex">The card's position in that side's hand.</param>
    /// <returns><see langword="true"/> if the card is an interrupt, affordable, with a target if it needs one.</returns>
    public bool CanCastInterrupt(Side side, int handIndex)
    {
        PlayerState caster = this[side];
        if (Phase == TurnPhase.Over || handIndex < 0 || handIndex >= caster.Hand.Count
            || caster.Hand[handIndex].Type != CardType.Interrupt
            || caster.Hand[handIndex].Cost > (Rules.CastingSpendsShards ? caster.Shards : caster.ShardWell))
        {
            return false;
        }

        CardDefinition card = caster.Hand[handIndex];
        return !card.NeedsTarget || HasTarget(card, this[TargetSideOf(side, card)]);
    }

    /// <summary>Checks whether a side may cast an interrupt at a particular slot.</summary>
    /// <param name="side">The side casting.</param>
    /// <param name="handIndex">The card's position in that side's hand.</param>
    /// <param name="slot">The slot of the creature it is cast on; ignored for an interrupt with no target.</param>
    /// <returns><see langword="true"/> if <see cref="CastInterrupt"/> would succeed.</returns>
    public bool CanCastInterruptAt(Side side, int handIndex, int slot)
    {
        if (!CanCastInterrupt(side, handIndex))
            return false;

        CardDefinition card = this[side].Hand[handIndex];
        return !card.NeedsTarget
            || (slot >= 0 && slot < Rules.BoardSlots && CanTarget(card, this[TargetSideOf(side, card)].Slots[slot]));
    }

    /// <summary>Casts an interrupt. It joins the stack and does nothing until <see cref="ResolveStack"/>.</summary>
    /// <param name="side">The side casting.</param>
    /// <param name="handIndex">The card's position in that side's hand.</param>
    /// <param name="slot">The slot of the creature it is cast on; ignored for an interrupt with no target.</param>
    /// <returns><see langword="false"/>, changing nothing, if the rules do not allow it.</returns>
    public bool CastInterrupt(Side side, int handIndex, int slot)
    {
        if (!CanCastInterruptAt(side, handIndex, slot))
            return false;

        PlayerState caster = this[side];
        CardDefinition card = caster.Hand[handIndex];
        Side targetSide = TargetSideOf(side, card);
        CardDefinition? target = card.NeedsTarget ? this[targetSide].Slots[slot] : null;
        caster.TakeFromHand(handIndex);
        if (Rules.CastingSpendsShards)
            caster.Shards -= card.Cost;
        _stack.Add(new StackItem(side, card, targetSide, card.NeedsTarget ? slot : 0, target,
            card.NeedsTarget ? this[targetSide].Occupants[slot] : 0));
        return true;
    }

    /// <summary>Resolves the newest interrupt on the stack: last in, first out.</summary>
    /// <returns>What it did, or <see langword="null"/> if the stack is empty.</returns>
    public SpellResult? ResolveStack()
    {
        if (_stack.Count == 0)
            return null;

        StackItem item = _stack[^1];
        _stack.RemoveAt(_stack.Count - 1);
        PlayerState caster = this[item.Caster];
        // A game that has ended, or a creature that is gone, leaves the interrupt with nothing to do.
        bool gone = Phase == TurnPhase.Over
            || (item.Target is not null && this[item.TargetSide].Occupants[item.Slot] != item.TargetOccupant);
        SpellResult result = gone
            ? new SpellResult(item.Caster, item.TargetSide, item.Slot, item.Card, item.Target, false, Fizzled: true)
            : Apply(item.Caster, item.Card, item.TargetSide, item.Slot);
        caster.AddToDiscard(item.Card);
        LastSpell = result;
        return result;
    }

    /// <summary>Does what a ritual or interrupt says.</summary>
    /// <param name="caster">The side that cast it.</param>
    /// <param name="card">The spell.</param>
    /// <param name="targetSide">The side its creature belongs to.</param>
    /// <param name="slot">The creature's slot.</param>
    /// <returns>What it did.</returns>
    private SpellResult Apply(Side caster, CardDefinition card, Side targetSide, int slot)
    {
        PlayerState owner = this[targetSide];
        PlayerState self = this[caster];
        CardDefinition? target = card.NeedsTarget ? owner.Slots[slot] : null;
        bool destroyed = false;
        if (card.Damage > 0)
            destroyed = Hit(owner, slot, card.Damage, card, out _);
        else if (card.DefenseBonus > 0)
            owner.Bonus[slot] += card.DefenseBonus;
        self.Life += card.Heal;
        self.ShardWell += card.Shards;
        self.Shards += card.Shards;
        DrawCards(caster, card.Draw);

        return new SpellResult(caster, targetSide, slot, card, target, destroyed);
    }

    /// <summary>Checks whether the current side may cast a card from its hand at a particular slot.</summary>
    /// <param name="handIndex">The card's position in the hand.</param>
    /// <param name="slot">The slot, as for <see cref="Cast"/>.</param>
    /// <returns><see langword="true"/> if <see cref="Cast"/> would succeed.</returns>
    public bool CanCastAt(int handIndex, int slot)
    {
        if (!CanCast(handIndex))
            return false;

        CardDefinition card = this[Current].Hand[handIndex];
        if (card.IsSpell && !card.NeedsTarget)
            return true;

        return slot >= 0 && slot < Rules.BoardSlots && (card.IsSpell
            ? CanTarget(card, this[TargetSide(handIndex)].Slots[slot])
            : this[Current].Slots[slot] is null);
    }

    /// <summary>Tells whether a spell may be cast on a creature: there is one, and it is not protected from the spell's colour.</summary>
    /// <param name="spell">The spell.</param>
    /// <param name="creature">The creature in the slot, or <see langword="null"/> if it is empty.</param>
    /// <returns><see langword="true"/> if the spell may target the creature.</returns>
    public static bool CanTarget(CardDefinition spell, CardDefinition? creature) =>
        creature is not null && !IsProtectedFrom(creature, spell);

    /// <summary>Tells whether a creature has Ward against a card's colour, as in Magic's protection.</summary>
    /// <param name="creature">The creature that may be protected.</param>
    /// <param name="source">The card that would damage, block or target it.</param>
    /// <returns><see langword="true"/> if the creature's Ward names the source's colour.</returns>
    public static bool IsProtectedFrom(CardDefinition creature, CardDefinition source) =>
        source.Color is { } color && creature.KeywordOf(KeywordRule.Ward)?.Color == color;

    /// <summary>Finds whether a spell has a creature it may target on a side.</summary>
    private static bool HasTarget(CardDefinition spell, PlayerState side) =>
        Array.Exists(side.Slots, creature => CanTarget(spell, creature));

    /// <summary>Checks whether a creature cannot attack now: it was cast this turn without Swift, or it is tired.</summary>
    /// <param name="side">The side the slot belongs to.</param>
    /// <param name="slot">The slot, counted from zero.</param>
    /// <returns>True until that turn ends for a new card, if new cards cannot attack; until its side's next turn for a tired one.</returns>
    public bool IsAsleep(Side side, int slot) =>
        this[side].Slots[slot] is { } card && Phase != TurnPhase.Over
        && (this[side].Tired[slot] || (side == Current && this[side].CastThisTurn[slot] && !CanAttackWhenCast(card)));

    /// <summary>Tells whether a card may attack on the turn it is cast: the rules allow it, or it has Swift.</summary>
    private bool CanAttackWhenCast(CardDefinition card) => Rules.NewCardsCanAttack || card.Has(KeywordRule.Swift);

    /// <summary>Casts a card from the current side's hand.</summary>
    /// <param name="handIndex">The card's position in the hand.</param>
    /// <param name="slot">
    /// Counted from zero: for a creature, the empty slot to fill; for a spell, the slot of the creature it is
    /// cast on, which belongs to <see cref="TargetSide"/>.
    /// </param>
    /// <returns><see langword="false"/>, changing nothing, if the rules do not allow it.</returns>
    public bool Cast(int handIndex, int slot)
    {
        if (!CanCastAt(handIndex, slot))
            return false;

        PlayerState side = this[Current];
        Side targetSide = TargetSide(handIndex);
        CardDefinition card = side.Hand[handIndex];
        bool spell = card.IsSpell;
        side.TakeFromHand(handIndex);
        if (Rules.CastingSpendsShards)
            side.Shards -= card.Cost;

        if (spell)
        {
            LastSpell = Apply(Current, card, targetSide, slot);
            side.AddToDiscard(card);
        }
        else
        {
            side.Slots[slot] = card;
            side.Occupants[slot] = ++_lastOccupant;
            side.CastThisTurn[slot] = true;
            LastSpell = null;
        }

        return true;
    }

    /// <summary>Damages the creature in a slot. A creature with Ward against the damage's colour takes none.</summary>
    /// <param name="owner">The side the creature belongs to.</param>
    /// <param name="slot">A slot that holds a creature.</param>
    /// <param name="damage">The damage done.</param>
    /// <param name="source">The card doing the damage.</param>
    /// <param name="revived">True if the creature would have been destroyed and was kept by its Revive.</param>
    /// <returns>True if the creature was destroyed.</returns>
    private bool Hit(PlayerState owner, int slot, int damage, CardDefinition source, out bool revived)
    {
        revived = false;
        if (IsProtectedFrom(owner.Slots[slot]!, source))
            return false;

        if (damage >= owner.DefenseAt(slot))
        {
            if (TryRevive(owner, slot))
            {
                revived = true;
                return false;
            }

            owner.DiscardFromSlot(slot);
            return true;
        }

        if (Rules.DamageCarriesOver)
            owner.Damage[slot] += damage;
        return false;
    }

    /// <summary>
    /// Finds which of a side's creatures takes the damage aimed at a slot. A creature with Formation forms a band with
    /// the creatures next to it that also have Formation and up to one next to it that does not, as Magic's banding does:
    /// the damage dealt to any of them is assigned by their side, which gives it to the member that can best take it.
    /// </summary>
    /// <param name="side">The side the damage is aimed at.</param>
    /// <param name="slot">The slot aimed at.</param>
    /// <param name="source">The creature dealing the damage.</param>
    /// <param name="attacking">True if the slot's side is the one attacking, so a band is made of its attackers.</param>
    /// <returns>The slot that takes the damage: the slot aimed at unless it is in a band.</returns>
    private int DamageTarget(PlayerState side, int slot, CardDefinition source, bool attacking)
    {
        bool InFight(int s) => side.Slots[s] is { } member
            && (!attacking || (!member.Has(KeywordRule.Guardian) && (!side.Tired[s] || s < _nextAttackSlot)
                && (!side.CastThisTurn[s] || CanAttackWhenCast(member))));
        bool Banded(int s) => side.Slots[s]!.Has(KeywordRule.Formation);

        var band = new List<int> { slot };
        bool plainJoined = !Banded(slot);
        bool grew = true;
        while (grew)
        {
            grew = false;
            foreach (int next in new[] { band.Min() - 1, band.Max() + 1 })
            {
                if (next < 0 || next >= Rules.BoardSlots || !InFight(next))
                    continue;
                if (Banded(next))
                {
                    band.Add(next);
                    grew = true;
                }
                else if (!plainJoined && band.Any(Banded))
                {
                    band.Add(next);
                    plainJoined = grew = true;
                }
            }
        }

        if (band.Count < 2 || !band.Any(Banded))
            return slot;

        // The side puts the damage where it is not lost: not on a creature that is protected from the source, and on the toughest.
        return band.Where(member => !IsProtectedFrom(side.Slots[member]!, source)).DefaultIfEmpty(slot)
            .OrderByDescending(side.DefenseAt).ThenBy(member => member).First();
    }

    /// <summary>
    /// Keeps a creature that would be destroyed if it has Revive and its side can pay for it, as Magic's regenerate does:
    /// the Shards is spent, its damage is removed, and it is tired. It may be paid again for each time it would be destroyed.
    /// </summary>
    /// <param name="owner">The side the creature belongs to.</param>
    /// <param name="slot">The creature's slot.</param>
    /// <returns>True if the creature was kept.</returns>
    private bool TryRevive(PlayerState owner, int slot)
    {
        if (owner.Slots[slot]!.KeywordOf(KeywordRule.Revive)?.Cost is not { } cost)
            return false;

        if (cost > (Rules.CastingSpendsShards ? owner.Shards : owner.ShardWell))
            return false;

        if (Rules.CastingSpendsShards)
            owner.Shards -= cost;
        owner.Damage[slot] = 0;
        owner.Tired[slot] = true;
        return true;
    }

    /// <summary>Ends the current side's casting. Does nothing outside the play phase.</summary>
    public void BeginBattle()
    {
        if (Phase != TurnPhase.Play)
            return;

        Phase = TurnPhase.Battle;
        _nextAttackSlot = 0;
        _battleFinished = false;
    }

    /// <summary>Resolves the next attack, or passes the turn when no card is left to attack.</summary>
    /// <returns>
    /// The attack resolved, or <see langword="null"/> if the turn passed or there is no battle.
    /// </returns>
    public AttackResult? StepBattle()
    {
        if (Phase != TurnPhase.Battle || _battleFinished)
            return null;

        PlayerState attacker = this[Current];
        PlayerState defender = this[Other(Current)];
        while (_nextAttackSlot < Rules.BoardSlots)
        {
            int slot = _nextAttackSlot++;
            if (attacker.Slots[slot] is not { } card || attacker.Tired[slot] || card.Has(KeywordRule.Guardian)
                || (attacker.CastThisTurn[slot] && !CanAttackWhenCast(card)))
            {
                continue;
            }

            // A creature with Ward cannot be blocked by a creature of that colour; a tired creature cannot block.
            CardDefinition? blocker = defender.Slots[slot];
            if (blocker is not null && ((Rules.AttackingTaps && defender.Tired[slot]) || IsProtectedFrom(card, blocker)))
                blocker = null;

            // A creature with Aerial can be blocked only by a creature with Aerial or Intercept, as Flying is blocked in Magic.
            if (blocker is not null && card.Has(KeywordRule.Aerial)
                && !blocker.Has(KeywordRule.Aerial) && !blocker.Has(KeywordRule.Intercept))
            {
                blocker = null;
            }

            bool destroyed = false, revived = false, attackerDestroyed = false, attackerRevived = false;
            int excess = 0, gained = 0, blockerGained = 0;
            if (blocker is null)
            {
                // Unblocked, a creature with Doublestrike hits the other side in both steps.
                int damage = card.Attack * (card.Has(KeywordRule.Doublestrike) ? 2 : 1);
                defender.Life -= damage;
                gained = card.Has(KeywordRule.Lifedrain) ? damage : 0;
                if (defender.Life <= 0)
                    End(winner: Current);
            }
            else
            {
                // Combat damage as in Magic: creatures with Quickstrike deal theirs first; the rest deal theirs after, if still in the fight.
                // Doublestrike deals damage in both steps, as Quickstrike and as regular damage.
                bool attackerDouble = card.Has(KeywordRule.Doublestrike), blockerDouble = blocker.Has(KeywordRule.Doublestrike);
                bool attackerFirst = card.Has(KeywordRule.Quickstrike) || attackerDouble;
                bool blockerFirst = blocker.Has(KeywordRule.Quickstrike) || blockerDouble;
                bool fights = Rules.BlockersFightBack;
                bool attackerOut = false, blockerOut = false;

                void AttackerStrikes()
                {
                    // A blocker that is out of the fight (destroyed or kept by Revive) takes no more damage; with Overrun all of it goes on.
                    if (blockerOut)
                    {
                        if (card.Has(KeywordRule.Overrun))
                        {
                            excess += card.Attack;
                            defender.Life -= card.Attack;
                            gained += card.Has(KeywordRule.Lifedrain) ? card.Attack : 0;
                            if (defender.Life <= 0)
                                End(winner: Current);
                        }

                        return;
                    }

                    if (IsProtectedFrom(blocker, card))
                        return;

                    gained += card.Has(KeywordRule.Lifedrain) ? card.Attack : 0;
                    int target = DamageTarget(defender, slot, card, attacking: false);
                    int beyond = card.Attack - defender.DefenseAt(target);
                    bool down = Hit(defender, target, card.Attack, card, out bool saved);
                    if (target != slot)
                        return;

                    destroyed = down;
                    revived = saved;
                    blockerOut = down || saved;
                    if (blockerOut && beyond > 0 && (Rules.ExcessDamageHitsPlayer || card.Has(KeywordRule.Overrun)))
                    {
                        excess = beyond;
                        defender.Life -= excess;
                        if (defender.Life <= 0)
                            End(winner: Current);
                    }
                }

                void BlockerStrikes()
                {
                    // An attacker that is out of the fight takes no more damage.
                    if (attackerOut || IsProtectedFrom(card, blocker))
                        return;

                    if (blocker.Has(KeywordRule.Lifedrain))
                    {
                        blockerGained += blocker.Attack;
                        defender.Life += blocker.Attack;
                    }

                    int target = DamageTarget(attacker, slot, blocker, attacking: true);
                    bool down = Hit(attacker, target, blocker.Attack, blocker, out bool saved);
                    if (target != slot)
                        return;

                    attackerDestroyed = down;
                    attackerRevived = saved;
                    attackerOut = down || saved;
                }

                bool attackerStrikesFirst = attackerFirst, blockerStrikesFirst = fights && blockerFirst;
                if (attackerStrikesFirst)
                    AttackerStrikes();
                if (blockerStrikesFirst)
                    BlockerStrikes();

                // The rest deal their damage together, if they are still in the fight when this step begins.
                bool attackerNext = (!attackerStrikesFirst || attackerDouble) && !attackerOut;
                bool blockerNext = fights && (!blockerStrikesFirst || blockerDouble) && !blockerOut;
                if (attackerNext)
                    AttackerStrikes();
                if (blockerNext)
                    BlockerStrikes();
            }

            attacker.Life += gained;

            // Attacking taps the creature, unless it has Alert.
            if (Rules.AttackingTaps && attacker.Slots[slot] == card && !card.Has(KeywordRule.Alert))
                attacker.Tired[slot] = true;

            return new AttackResult(Current, slot, card, blocker, destroyed, excess, revived, gained, attackerDestroyed,
                attackerRevived, blockerGained);
        }

        if (StepPlayerPhases)
        {
            _battleFinished = true;
            return null;
        }

        // The spent shards show until this side's next turn fills the Shardwell.
        // The End phase: a side with too many cards discards before the turn passes.
        if (attacker.Hand.Count > HandLimit)
        {
            Phase = TurnPhase.End;
            return null;
        }

        PassTurn();
        return null;
    }

    /// <summary>The most cards a side keeps in hand at the end of its turn.</summary>
    /// <returns>The rules' hand size.</returns>
    public int HandLimit => Rules.MaxHandSize;

    /// <summary>How many cards the current side still has to discard, in the End phase.</summary>
    public int MustDiscard => Phase is TurnPhase.Cleanup or TurnPhase.End
        ? Math.Max(0, this[Current].Hand.Count - HandLimit) : 0;

    /// <summary>Discards a card from the current side's hand in the End phase, passing the turn once the hand is small enough.</summary>
    /// <param name="handIndex">The card's position in the hand.</param>
    /// <returns>True if the card was discarded.</returns>
    public bool Discard(int handIndex)
    {
        PlayerState side = this[Current];
        if (MustDiscard == 0 || handIndex < 0 || handIndex >= side.Hand.Count)
            return false;

        side.AddToDiscard(side.TakeFromHand(handIndex));
        if (!StepPlayerPhases && side.Hand.Count <= HandLimit)
            PassTurn();
        return true;
    }

    /// <summary>Gives the turn to the other side.</summary>
    private void PassTurn()
    {
        Current = Other(Current);
        StartTurn();
    }

    /// <summary>Readies the current side and enters the opening phase when the board steps through it.</summary>
    private void StartTurn()
    {
        PlayerState side = this[Current];
        Array.Clear(side.CastThisTurn);
        Array.Clear(side.Tired);
        if (Rules.DefenseBonusLasts == BonusDuration.UntilNextTurn)
            EndBonuses(side);
        side.ShardCardsPutThisTurn = 0;
        // The Shardwell fills back up at the start of its side's turn.
        side.Shards = side.ShardWell;
        // A board that steps through the phases shows every turn's opening, the computer's too.
        if (_stepPlayerPhases)
        {
            Phase = TurnPhase.Start;
            return;
        }

        DrawForTurn();
        if (Phase == TurnPhase.Over)
            return;

        // Without a Shard phase to take, the turn goes straight to casting.
        Phase = Rules.ShardCardsPerPhase > 0 ? TurnPhase.Shard : TurnPhase.Play;
    }

    /// <summary>Checks whether the current side may put a card from its hand into its Shardwell now.</summary>
    /// <param name="handIndex">The card's position in the hand.</param>
    /// <returns><see langword="true"/> in the Shard phase, while this side has put fewer cards than the rules allow.</returns>
    public bool CanPutInShardwell(int handIndex) => Phase == TurnPhase.Shard && _stack.Count == 0
        && handIndex >= 0 && handIndex < this[Current].Hand.Count
        && this[Current].ShardCardsPutThisTurn < Rules.ShardCardsPerPhase;

    /// <summary>
    /// Puts a card from the current side's hand into its Shardwell: the Shardwell, and the shards to spend now,
    /// rise by <see cref="GameRules.ShardsPerCard"/>.
    /// </summary>
    /// <param name="handIndex">The card's position in the hand.</param>
    /// <returns><see langword="true"/> if the card went into the Shardwell.</returns>
    public bool PutInShardwell(int handIndex)
    {
        if (!CanPutInShardwell(handIndex))
            return false;

        PlayerState side = this[Current];
        side.TakeFromHand(handIndex);
        side.ShardCardsPutThisTurn++;
        side.ShardWell += Rules.ShardsPerCard;
        side.Shards += Rules.ShardsPerCard;
        return true;
    }

    /// <summary>Ends the Shard phase of a board that does not step through the phases, and goes on to casting.</summary>
    /// <returns><see langword="true"/> if the Shard phase was ended.</returns>
    public bool EndShardPhase()
    {
        if (Phase != TurnPhase.Shard || _stack.Count != 0)
            return false;

        Phase = TurnPhase.Play;
        return true;
    }

    /// <summary>Draws the current side's cards for its turn, unless the rules skip the very first turn's draw.</summary>
    private void DrawForTurn()
    {
        if (_turnsStarted++ == 0 && !Rules.FirstSideDrawsOnFirstTurn)
            return;

        DrawCards(Current, Rules.CardsDrawnPerTurn);
    }

    /// <summary>Draws cards for a side, ending the game in its loss if its deck runs out and the rules say so.</summary>
    /// <param name="drawer">The side drawing.</param>
    /// <param name="count">The number of cards to draw.</param>
    private void DrawCards(Side drawer, int count)
    {
        PlayerState side = this[drawer];
        for (int i = 0; i < count; i++)
        {
            if (!side.Draw() && Rules.EmptyDeckLoses)
            {
                LostByEmptyDeck = true;
                End(winner: Other(drawer));
                return;
            }
        }
    }

    /// <summary>
    /// Removes a side's defense bonuses, discarding any creature that then has less than 1 defense left.
    /// </summary>
    /// <param name="side">The side whose turn is starting.</param>
    private void EndBonuses(PlayerState side)
    {
        for (int slot = 0; slot < Rules.BoardSlots; slot++)
        {
            if (side.Bonus[slot] == 0)
                continue;

            side.Bonus[slot] = 0;
            if (side.DefenseAt(slot) < 1)
                side.DiscardFromSlot(slot);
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

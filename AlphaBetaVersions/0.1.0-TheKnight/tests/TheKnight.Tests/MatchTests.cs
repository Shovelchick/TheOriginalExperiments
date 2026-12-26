using TheKnight.Data;
using TheKnight.Rules;
using Xunit;

namespace TheKnight.Tests;

/// <summary>Tests the rules engine and the shipped card data.</summary>
public class MatchTests
{
    private static readonly CardDefinition Weak = new("weak", "Weak", Cost: 1, Attack: 1, Defense: 1);
    private static readonly CardDefinition Strong = new("strong", "Strong", Cost: 1, Attack: 3, Defense: 3);
    private static readonly CardDefinition Dear = new("dear", "Dear", Cost: 3, Attack: 5, Defense: 5);

    /// <summary>The rules most tests use.</summary>
    private static GameRules Rules => new(
        StartingLife: 20, BoardSlots: 5, OpeningHandSize: 7, DeckSize: 40, ManaWellStart: 1,
        ManaWellIncrease: 1, CardsDrawnPerTurn: 1, CastingSpendsMana: false, FirstSide: Side.Player,
        FirstSideDrawsOnFirstTurn: true, NewCardsCanAttack: true);

    /// <summary>Starts a game in which every card of a deck is the same.</summary>
    /// <param name="rules">The rules, or <see cref="Rules"/> if <see langword="null"/>.</param>
    /// <param name="player">The player's card, or the weak card if <see langword="null"/>.</param>
    /// <param name="opponent">The opponent's card, or the weak card if <see langword="null"/>.</param>
    /// <param name="deckSize">The number of cards in each deck.</param>
    /// <returns>The new game.</returns>
    private static Match NewMatch(GameRules? rules = null, CardDefinition? player = null,
        CardDefinition? opponent = null, int deckSize = 40) => new(
        rules ?? Rules,
        Enumerable.Repeat(player ?? Weak, deckSize),
        Enumerable.Repeat(opponent ?? Weak, deckSize),
        new Random(1));

    /// <summary>Battles until the turn passes or the game ends.</summary>
    /// <param name="match">The game.</param>
    /// <returns>The attacks made.</returns>
    private static List<AttackResult> FinishTurn(Match match)
    {
        match.BeginBattle();
        List<AttackResult> attacks = [];
        while (match.StepBattle() is { } attack)
        {
            attacks.Add(attack);
            if (match.Phase == TurnPhase.Over)
                break;
        }

        return attacks;
    }

    /// <summary>The opening hands are dealt and the first side draws.</summary>
    [Fact]
    public void StartDealsSevenThenTheFirstSideDraws()
    {
        Match match = NewMatch();

        Assert.Equal(8, match[Side.Player].Hand.Count);
        Assert.Equal(7, match[Side.Opponent].Hand.Count);
        Assert.Equal(32, match[Side.Player].Deck.Count);
        Assert.Equal(20, match[Side.Player].Life);
        Assert.Equal(1, match[Side.Player].ManaWell);
    }

    /// <summary>Each Mana Well rises only on its owner's turns.</summary>
    [Fact]
    public void EachSidesWellRisesOnItsOwnTurns()
    {
        Match match = NewMatch();
        FinishTurn(match);
        Assert.Equal(1, match[Side.Opponent].ManaWell);
        FinishTurn(match);

        Assert.Equal(Side.Player, match.Current);
        Assert.Equal(2, match[Side.Player].ManaWell);
        Assert.Equal(1, match[Side.Opponent].ManaWell);
    }

    /// <summary>A card waits until the well reaches its cost.</summary>
    [Fact]
    public void ACardCostingMoreThanTheWellCannotBeCast()
    {
        Match match = NewMatch(player: Dear);

        Assert.False(match.Cast(0, 0));
        FinishTurn(match);
        FinishTurn(match);
        FinishTurn(match);
        FinishTurn(match);
        Assert.True(match.Cast(0, 0));
    }

    /// <summary>A second cast depends on whether casting spends mana.</summary>
    /// <param name="spends">Whether casting spends mana.</param>
    /// <param name="secondCastAllowed">Whether a second card can then be cast.</param>
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void TheWellIsALimitUnlessCastingSpendsIt(bool spends, bool secondCastAllowed)
    {
        Match match = NewMatch(Rules with { CastingSpendsMana = spends });

        Assert.True(match.Cast(0, 0));
        Assert.Equal(secondCastAllowed, match.Cast(0, 1));
    }

    /// <summary>Casting into a full or missing slot is refused.</summary>
    [Fact]
    public void AnOccupiedSlotCannotBeUsed()
    {
        Match match = NewMatch();

        Assert.True(match.Cast(0, 2));
        Assert.False(match.Cast(0, 2));
        Assert.False(match.Cast(0, 5));
    }

    /// <summary>Unblocked cards attack in slot order and take life.</summary>
    [Fact]
    public void AnUnblockedCardReducesLife()
    {
        Match match = NewMatch(player: Strong);
        match.Cast(0, 0);
        match.Cast(0, 4);

        List<AttackResult> attacks = FinishTurn(match);

        Assert.Equal([0, 4], attacks.Select(a => a.Slot));
        Assert.Equal(14, match[Side.Opponent].Life);
    }

    /// <summary>A destroyed blocker is discarded and protects its side's life.</summary>
    [Fact]
    public void ABlockerTakesAllTheDamageAndIsDiscardedWhenItReachesItsDefense()
    {
        Match match = NewMatch(player: Strong, opponent: Weak);
        FinishTurn(match);
        match.Cast(0, 1);
        FinishTurn(match); // the weak card hits the player for 1
        match.Cast(0, 1);

        AttackResult attack = Assert.Single(FinishTurn(match));

        Assert.True(attack.BlockerDestroyed);
        Assert.Equal(20, match[Side.Opponent].Life);
        Assert.Null(match[Side.Opponent].CardAt(1));
        Assert.Equal([Weak], match[Side.Opponent].Discard);
        Assert.Equal(Strong, match[Side.Player].CardAt(1));
    }

    /// <summary>A weak attack leaves the blocker in place.</summary>
    [Fact]
    public void ABlockerSurvivesDamageBelowItsDefense()
    {
        Match match = NewMatch(player: Weak, opponent: Strong);
        FinishTurn(match);
        match.Cast(0, 0);
        FinishTurn(match);
        match.Cast(0, 0);

        AttackResult attack = Assert.Single(FinishTurn(match));

        Assert.False(attack.BlockerDestroyed);
        Assert.Equal(Strong, match[Side.Opponent].CardAt(0));
        Assert.Equal(20, match[Side.Opponent].Life);
    }

    /// <summary>A new card does not attack when the rules forbid it.</summary>
    [Fact]
    public void NewCardsWaitATurnWhenTheRulesSaySo()
    {
        Match match = NewMatch(Rules with { NewCardsCanAttack = false });
        match.Cast(0, 0);

        Assert.Empty(FinishTurn(match));
        FinishTurn(match);
        Assert.Single(FinishTurn(match));
    }

    /// <summary>The game ends when a side has no life left.</summary>
    [Fact]
    public void ReachingZeroLifeLoses()
    {
        Match match = NewMatch(Rules with { StartingLife = 3 }, player: Strong);
        match.Cast(0, 0);

        FinishTurn(match);

        Assert.Equal(TurnPhase.Over, match.Phase);
        Assert.Equal(Side.Player, match.Winner);
        Assert.False(match.LostByEmptyDeck);
    }

    /// <summary>The game ends when a side cannot draw.</summary>
    [Fact]
    public void FailingToDrawLoses()
    {
        // Eight cards: the player's opening hand and one draw. The opponent has the same.
        Match match = NewMatch(deckSize: 8);
        FinishTurn(match); // opponent draws its last card
        Assert.Equal(TurnPhase.Play, match.Phase);

        FinishTurn(match); // the player has none left

        Assert.Equal(Side.Opponent, match.Winner);
        Assert.True(match.LostByEmptyDeck);
        Assert.False(match.Cast(0, 0));
    }

    /// <summary>Bad deck lists are errors.</summary>
    [Fact]
    public void ADeckOfTheWrongSizeOrWithAnUnknownCardIsRejected()
    {
        var set = new CardSet([Weak]);

        Assert.Throws<InvalidDataException>(() => new DeckList([new("weak", 39)]).Build(set, 40, "d.json"));
        Assert.Throws<InvalidDataException>(() => new DeckList([new("nope", 40)]).Build(set, 40, "d.json"));
        Assert.Equal(40, new DeckList([new("weak", 40)]).Build(set, 40, "d.json").Count);
    }

    /// <summary>The opponent casts and places cards in the order its behaviour gives.</summary>
    /// <param name="priority">How cards are compared.</param>
    /// <param name="first">The kind of slot preferred.</param>
    /// <param name="cost">The cost of the card expected to be chosen.</param>
    /// <param name="slot">The slot expected to be chosen.</param>
    [Theory]
    [InlineData("HighestCost", "Open", 2, 1)]
    [InlineData("LowestCost", "Destroy", 1, 0)]
    public void TheOpponentFollowsItsBehavior(string priority, string first, int cost, int slot)
    {
        // The player has a card in slot 0 that either of the opponent's cards can destroy.
        var cheap = new CardDefinition("cheap", "Cheap", Cost: 1, Attack: 1, Defense: 1);
        var better = new CardDefinition("better", "Better", Cost: 2, Attack: 2, Defense: 2);
        CardDefinition[] mixed = [.. Enumerable.Range(0, 40).Select(i => i % 2 == 0 ? cheap : better)];
        var match = new Match(Rules with { ManaWellStart = 2 }, Enumerable.Repeat(Weak, 40), mixed, new Random(1));
        match.Cast(0, 0);
        FinishTurn(match);
        SlotChoice preferred = Enum.Parse<SlotChoice>(first);
        var behavior = new OpponentBehavior([Enum.Parse<CardPreference>(priority)],
            [preferred, .. Enum.GetValues<SlotChoice>().Where(choice => choice != preferred)]);

        var chosen = SimpleOpponent.ChooseCast(match, behavior);

        Assert.NotNull(chosen);
        Assert.Equal(cost, match[Side.Opponent].Hand[chosen.Value.HandIndex].Cost);
        Assert.Equal(slot, chosen.Value.Slot);
    }

    /// <summary>A behaviour that leaves out a kind of slot is an error.</summary>
    [Fact]
    public void ABehaviorMustRankEverySlotKind() => Assert.Throws<InvalidDataException>(
        () => new OpponentBehavior([], [SlotChoice.Open, SlotChoice.Open, SlotChoice.Destroy]).Validate("m.json"));

    /// <summary>The AppData files load and always produce a winner.</summary>
    [Fact]
    public void TheShippedDataPlaysComputerAgainstComputerToTheEnd()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        GameRules rules = data.Load<GameRules>("Rules.json");
        MatchSettings setup = data.Load<MatchSettings>("Match.json");
        OpponentBehavior behavior = data.LoadBehavior(setup.Opponent);

        for (int seed = 0; seed < 50; seed++)
        {
            var match = new Match(rules, data.LoadDeck(setup.Player, rules),
                data.LoadDeck(setup.Opponent, rules), new Random(seed));
            for (int turns = 0; match.Phase != TurnPhase.Over; turns++)
            {
                Assert.True(turns < 200, "The match did not end.");
                while (SimpleOpponent.ChooseCast(match, behavior) is var (card, slot))
                    Assert.True(match.Cast(card, slot));
                FinishTurn(match);
            }

            Assert.NotNull(match.Winner);
        }
    }
}

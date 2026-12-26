// 261206_code
// 261205_documentation

using TheVampireAndHisDog.Rules;
using Xunit;
using static TheVampireAndHisDog.Tests.MatchTests;

namespace TheVampireAndHisDog.Tests;

/// <summary>Tests that a side that cannot draw loses, however the draw came about.</summary>
public class EmptyDeckTests
{
    /// <summary>A spell that draws more cards than the deck holds ends the game in its caster's loss.</summary>
    [Fact]
    public void ASpellThatDrawsFromAnEmptyDeckLoses()
    {
        var draw = new CardDefinition("draw", "Draw", 0, Type: CardType.Ritual, Draw: 2);
        // Ten cards: seven in the opening hand and three in the deck.
        var match = new Match(MatchTests.Rules, Enumerable.Repeat(draw, 10), Enumerable.Repeat(Weak, 10), new Random(1));

        Assert.True(match.Cast(0, 0));
        Assert.False(match.LostByEmptyDeck);
        Assert.True(match.Cast(0, 0));

        Assert.True(match.LostByEmptyDeck);
        Assert.Equal(Side.Opponent, match.Winner);
        Assert.Equal(TurnPhase.Over, match.Phase);
    }

    /// <summary>The game stays over when the draw that loses it starts a turn, and nothing more can be cast.</summary>
    [Fact]
    public void AGameLostByTheDrawThatStartsATurnStaysOver()
    {
        Match match = NewMatch(deckSize: 8);
        FinishTurn(match);
        FinishTurn(match);

        Assert.Equal(TurnPhase.Over, match.Phase);
        Assert.False(match.Casting);
        Assert.False(match.CanCast(0));
    }

    /// <summary>Going through both sides gives each exactly once.</summary>
    [Fact]
    public void BothSidesListsEachSideOnce()
    {
        Assert.Equal(2, Match.BothSides.Count);
        Assert.Contains(Side.Player, Match.BothSides);
        Assert.Contains(Side.Opponent, Match.BothSides);
    }
}

using CardGame.Core;

namespace CardGame.Tests;

public class SimulationTests
{
    [Fact]
    public void Ai_vs_ai_full_games_complete_without_exceptions_or_infinite_loops()
    {
        var db = CardDatabase.Default;
        var decks = PremadeDecks.All;
        int games = 0, draws = 0;
        var wins = new int[decks.Count];
        for (ulong seed = 1; seed <= 150; seed++)
        {
            int a = (int)(seed % (ulong)decks.Count);
            int b = (int)((seed / (ulong)decks.Count + 1 + (ulong)a) % (ulong)decks.Count);
            var res = Simulator.Run(db, decks[a].ToIds(), decks[b].ToIds(), seed);
            Assert.True(res.Completed, $"Game with seed {seed} ({decks[a].Name} vs {decks[b].Name}) did not finish in {res.Actions} actions");
            Assert.InRange(res.Turns, 2, Game.MaxTurns + 1);
            games++;
            if (res.Draw) draws++;
            else wins[res.Winner == 0 ? a : b]++;
        }
        Assert.Equal(150, games);
        Assert.True(draws < games / 2, "Too many drawn games");
        // Sanity: more than one deck should be able to win games.
        Assert.True(wins.Count(w => w > 0) >= 3, "Expected at least three decks to win some games: " + string.Join(",", wins));
    }

    [Fact]
    public void Ai_handles_random_legal_decks_too()
    {
        var db = CardDatabase.Default;
        var rng = new Rng(2024);
        for (int i = 0; i < 40; i++)
        {
            var d1 = RandomDeck(db, rng); var d2 = RandomDeck(db, rng);
            var res = Simulator.Run(db, d1, d2, (ulong)(1000 + i));
            Assert.True(res.Completed, $"random game {i} did not complete");
        }
    }

    private static List<string> RandomDeck(CardDatabase db, Rng rng)
    {
        var deck = new DeckList();
        int guard = 0;
        while (deck.Count < DeckList.Size && guard++ < 10000) deck.Add(db.Cards[rng.Next(db.Cards.Count)].Id);
        Assert.Empty(deck.Validate(db));
        return deck.ToIds();
    }
}

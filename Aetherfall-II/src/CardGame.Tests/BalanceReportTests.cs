using CardGame.Core;
using Xunit.Abstractions;

namespace CardGame.Tests;

/// <summary>Prints a deck-vs-deck win matrix (view with --logger "console;verbosity=detailed") and guards against degenerate balance.</summary>
public class BalanceReportTests(ITestOutputHelper output)
{
    [Fact]
    public void Premade_decks_are_within_a_sane_win_rate_band()
    {
        var db = CardDatabase.Default;
        var decks = PremadeDecks.All;
        int n = decks.Count, perPair = 24;
        var wins = new int[n]; var games = new int[n];
        long turns = 0; int total = 0, draws = 0;
        output.WriteLine("Win rate of row deck vs column deck (first-seat alternates):");
        for (int i = 0; i < n; i++)
        {
            var line = decks[i].Name.PadRight(22);
            for (int j = 0; j < n; j++)
            {
                if (i == j) { line += "   -  "; continue; }
                int w = 0;
                for (int k = 0; k < perPair; k++)
                {
                    bool swap = k % 2 == 1;
                    var res = Simulator.Run(db, (swap ? decks[j] : decks[i]).ToIds(), (swap ? decks[i] : decks[j]).ToIds(), (ulong)(5000 + i * 1000 + j * 100 + k));
                    Assert.True(res.Completed);
                    turns += res.Turns; total++;
                    if (res.Draw) { draws++; continue; }
                    bool iWon = swap ? res.Winner == 1 : res.Winner == 0;
                    if (iWon) w++;
                }
                wins[i] += w; games[i] += perPair;
                line += $"{100.0 * w / perPair,5:0}% ";
            }
            output.WriteLine(line);
        }
        output.WriteLine($"Games: {total}, avg turns: {(double)turns / total:0.0}, draws: {draws}");
        for (int i = 0; i < n; i++) output.WriteLine($"{decks[i].Name}: {100.0 * wins[i] / games[i]:0.0}% overall");
        for (int i = 0; i < n; i++)
            Assert.InRange(100.0 * wins[i] / games[i], 12, 88);
    }
}

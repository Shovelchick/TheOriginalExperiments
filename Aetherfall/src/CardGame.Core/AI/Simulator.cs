namespace CardGame.Core;

public sealed record SimResult(int Winner, bool Draw, int Turns, int Actions, string Reason, bool Completed);

/// <summary>Plays complete AI-vs-AI games headlessly. Used by tests and the balance tooling.</summary>
public static class Simulator
{
    public static SimResult Run(CardDatabase db, IReadOnlyList<string> deck0, IReadOnlyList<string> deck1, ulong seed, int maxActions = 20000)
    {
        var g = new Game(db, deck0, deck1, seed, "A", "B");
        var ai = new HeuristicAi();
        int actions = 0;
        while (!g.IsOver && actions < maxActions)
        {
            var act = ai.Decide(g);
            var r = g.Apply(act);
            actions++;
            if (!r.Ok)
            {
                // The AI must never make an illegal move; fall back to a safe action so a bug cannot hang the run.
                var safe = g.Phase switch
                {
                    Phase.Mulligan => new MulliganAction(false),
                    Phase.Reaction => (GameAction)new PassReactionAction(),
                    Phase.Block => new DeclareBlocksAction([]),
                    _ => new EndTurnAction(),
                };
                var r2 = g.Apply(safe);
                if (!r2.Ok) throw new InvalidOperationException($"AI made illegal move {act} ({r.Error}) and fallback failed: {r2.Error}");
                throw new InvalidOperationException($"AI made illegal move {act}: {r.Error} (phase {g.Phase}, seed {seed})");
            }
        }
        return new SimResult(g.WinnerIndex, g.IsDraw, g.TurnNumber, actions, g.EndReason, g.IsOver);
    }
}

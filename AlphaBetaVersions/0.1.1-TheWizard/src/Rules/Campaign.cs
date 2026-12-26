// 261130_code
// 261130_documentation

namespace TheWizard.Rules;

/// <summary>The order of battles: each win moves on to the next opponent.</summary>
/// <param name="opponents">The number of opponents.</param>
internal sealed class Campaign(int opponents)
{
    /// <summary>The opponent now being fought, counted from zero.</summary>
    public int Opponent { get; private set; }

    /// <summary>Checks whether a match's result leads to another opponent.</summary>
    /// <param name="winner">The side that won the match.</param>
    /// <returns>True if the player won and an opponent is still waiting.</returns>
    public bool HasNextBattle(Side winner) => winner == Side.Player && Opponent + 1 < opponents;

    /// <summary>Moves on after a match. A loss, or beating the last opponent, starts over.</summary>
    /// <param name="winner">The side that won the match.</param>
    public void Finish(Side winner) => Opponent = HasNextBattle(winner) ? Opponent + 1 : 0;
}

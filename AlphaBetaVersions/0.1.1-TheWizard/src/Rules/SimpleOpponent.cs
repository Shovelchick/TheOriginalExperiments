// 261130_code
// 261130_documentation

namespace TheWizard.Rules;

/// <summary>What an opponent weighs when choosing which card to cast.</summary>
internal enum CardPreference
{
    /// <summary>The most expensive card first.</summary>
    HighestCost,
    /// <summary>The cheapest card first.</summary>
    LowestCost,
    /// <summary>The hardest hitting card first.</summary>
    HighestAttack,
    /// <summary>The weakest hitting card first.</summary>
    LowestAttack,
    /// <summary>The toughest card first.</summary>
    HighestDefense,
    /// <summary>The frailest card first.</summary>
    LowestDefense
}

/// <summary>A kind of empty slot, judged by what is opposite it.</summary>
internal enum SlotChoice
{
    /// <summary>The card opposite would be destroyed by one attack of the card being cast.</summary>
    Destroy,
    /// <summary>Nothing is opposite.</summary>
    Open,
    /// <summary>The card opposite would survive.</summary>
    Other
}

/// <summary>How a computer opponent plays, from its data file in an Actor or Mob folder.</summary>
/// <param name="CastPriority">How cards are compared; each entry breaks ties left by the ones before.</param>
/// <param name="SlotPreference">The kinds of slot, best first. All three must be listed once.</param>
internal sealed record OpponentBehavior(CardPreference[] CastPriority, SlotChoice[] SlotPreference)
{
    /// <summary>Checks that every kind of slot is ranked exactly once.</summary>
    /// <param name="file">The data file's name, used in the error message.</param>
    /// <returns>This behaviour.</returns>
    /// <exception cref="InvalidDataException">
    /// A kind of slot is missing or listed twice.
    /// </exception>
    public OpponentBehavior Validate(string file) =>
        SlotPreference.Order().SequenceEqual(Enum.GetValues<SlotChoice>())
            ? this
            : throw new InvalidDataException($"{file} must list Destroy, Open and Other once each.");
}

/// <summary>A plain computer opponent: casts cards one at a time in the order its behaviour prefers.</summary>
internal static class SimpleOpponent
{
    /// <summary>Chooses the next cast for the current side.</summary>
    /// <param name="match">The game being played.</param>
    /// <param name="behavior">How this opponent plays.</param>
    /// <returns>The hand position and slot, or <see langword="null"/> when there is nothing to cast.</returns>
    public static (int HandIndex, int Slot)? ChooseCast(Match match, OpponentBehavior behavior)
    {
        PlayerState self = match[match.Current];
        PlayerState foe = match[Match.Other(match.Current)];

        int best = -1;
        for (int i = 0; i < self.Hand.Count; i++)
        {
            if (match.CanCast(i) && (best < 0 || Compare(self.Hand[i], self.Hand[best]) > 0))
                best = i;
        }

        if (best < 0)
            return null;

        CardDefinition card = self.Hand[best];
        // A damaging spell goes at a creature it destroys if there is one, otherwise at the first creature.
        // A defensive spell goes on its own first creature.
        if (card.Type == CardType.Spell)
        {
            if (card.Damage == 0)
            {
                return (best, Enumerable.Range(0, match.Rules.BoardSlots)
                    .First(s => self.CardAt(s) is not null));
            }

            return (best, Enumerable.Range(0, match.Rules.BoardSlots)
                .Where(s => foe.CardAt(s) is not null)
                .OrderBy(s => card.Damage >= foe.DefenseAt(s) ? 0 : 1)
                .First());
        }

        int slot = Enumerable.Range(0, match.Rules.BoardSlots)
            .Where(s => self.CardAt(s) is null)
            .OrderBy(s => Array.IndexOf(behavior.SlotPreference, Kind(s)))
            .First();
        return (best, slot);

        // Positive when the first card is preferred.
        int Compare(CardDefinition first, CardDefinition second)
        {
            foreach (CardPreference preference in behavior.CastPriority)
            {
                int difference = Score(first, preference).CompareTo(Score(second, preference));
                if (difference != 0)
                    return difference;
            }

            return 0;
        }

        static int Score(CardDefinition c, CardPreference preference) => preference switch
        {
            CardPreference.HighestCost => c.Cost,
            CardPreference.LowestCost => -c.Cost,
            CardPreference.HighestAttack => c.Attack,
            CardPreference.LowestAttack => -c.Attack,
            CardPreference.HighestDefense => c.Defense,
            CardPreference.LowestDefense => -c.Defense,
            _ => throw new ArgumentOutOfRangeException(nameof(preference)),
        };

        SlotChoice Kind(int opposite) => foe.CardAt(opposite) is null ? SlotChoice.Open
            : card.Attack >= foe.DefenseAt(opposite) ? SlotChoice.Destroy
            : SlotChoice.Other;
    }
}

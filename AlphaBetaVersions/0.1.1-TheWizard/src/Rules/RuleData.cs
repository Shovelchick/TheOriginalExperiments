// 261130_code
// 261130_documentation

namespace TheWizard.Rules;

// The data the rules engine runs on. Nothing here depends on MonoGame.

/// <summary>Which player.</summary>
internal enum Side
{
    /// <summary>The person playing.</summary>
    Player,
    /// <summary>The computer.</summary>
    Opponent
}

/// <summary>What a card is.</summary>
internal enum CardType
{
    /// <summary>Stays in a slot, attacking and blocking.</summary>
    Creature,
    /// <summary>Acts once when cast, then goes to the discard pile.</summary>
    Spell
}

/// <summary>Which side takes the first turn.</summary>
internal enum FirstSide
{
    /// <summary>The person playing.</summary>
    Player,
    /// <summary>The computer.</summary>
    Opponent,
    /// <summary>Either, chosen by chance at the start of each match.</summary>
    Random
}

/// <summary>AppData/Rules/Rules.json</summary>
/// <param name="StartingLife">Each side's life at the start.</param>
/// <param name="BoardSlots">The number of card slots on each side.</param>
/// <param name="OpeningHandSize">The cards each side draws before the first turn.</param>
/// <param name="DeckSize">The number of cards a deck must hold.</param>
/// <param name="MaxCopies">The most copies of one card a deck may hold.</param>
/// <param name="ManaWellStart">The Mana Well on a side's first turn.</param>
/// <param name="ManaWellIncrease">How much the well rises on each later turn.</param>
/// <param name="CardsDrawnPerTurn">The cards drawn at the start of a turn.</param>
/// <param name="CastingSpendsMana">
/// True if each cast uses up mana; false if the well only limits each card's cost.
/// </param>
/// <param name="FirstSide">The side that takes the first turn.</param>
/// <param name="FirstSideDrawsOnFirstTurn">True if the first side draws on the first turn.</param>
/// <param name="NewCardsCanAttack">True if a card can attack on the turn it is cast.</param>
/// <param name="DamageCarriesOver">
/// True if damage stays on a card until it is destroyed; false if only a single hit can destroy it.
/// </param>
internal sealed record GameRules(
    int StartingLife,
    int BoardSlots,
    int OpeningHandSize,
    int DeckSize,
    int MaxCopies,
    int ManaWellStart,
    int ManaWellIncrease,
    int CardsDrawnPerTurn,
    bool CastingSpendsMana,
    FirstSide FirstSide,
    bool FirstSideDrawsOnFirstTurn,
    bool NewCardsCanAttack,
    bool DamageCarriesOver);

/// <summary>One kind of card.</summary>
/// <param name="Id">The name deck files use for the card.</param>
/// <param name="Name">The name shown on the card.</param>
/// <param name="Cost">The casting cost.</param>
/// <param name="Attack">The damage a creature deals when it attacks.</param>
/// <param name="Defense">The damage that destroys a creature.</param>
/// <param name="Type">Creature, unless the file says otherwise.</param>
/// <param name="Damage">The damage a spell does to one of the opponent's creatures.</param>
/// <param name="DefenseBonus">
/// The defense a spell adds to one of the caster's creatures until the caster's next turn.
/// </param>
/// <param name="Effect">The file describing a spell's animation, if it has one.</param>
internal sealed record CardDefinition(
    string Id, string Name, int Cost, int Attack = 0, int Defense = 0,
    CardType Type = CardType.Creature, int Damage = 0, int DefenseBonus = 0,
    string? Effect = null)
{
    /// <summary>Checks that the card has the numbers its type uses, and no others.</summary>
    /// <param name="file">The file naming the card, used in the error message.</param>
    /// <returns>This card.</returns>
    /// <exception cref="InvalidDataException">A number is missing or does not belong.</exception>
    public CardDefinition Validate(string file)
    {
        bool valid = Type == CardType.Creature
            ? Defense > 0 && Attack >= 0 && Damage == 0 && DefenseBonus == 0
            : Attack == 0 && Defense == 0 && Damage >= 0 && DefenseBonus >= 0 && (Damage > 0) != (DefenseBonus > 0);
        return valid && Cost >= 0
            ? this
            : throw new InvalidDataException(
                $"{file}: card \"{Id}\" needs a defense if it is a creature, or one of damage and defenseBonus if it is a spell.");
    }
}
/// <summary>A set of cards, such as AppData/Set/TheWizard.json.</summary>
/// <param name="Cards">The cards the file defines.</param>
internal sealed record CardSet(CardDefinition[] Cards);

/// <summary>One line of a deck list.</summary>
/// <param name="Card">The <see cref="CardDefinition.Id"/> of the card.</param>
/// <param name="Copies">How many of the card the deck holds.</param>
internal sealed record DeckEntry(string Card, int Copies);

/// <summary>A deck file, named by Match.json for a side.</summary>
/// <param name="Entries">The cards in the deck.</param>
internal sealed record DeckList(DeckEntry[] Entries)
{
    /// <summary>Turns the entries into cards.</summary>
    /// <param name="set">The cards the entries may name.</param>
    /// <param name="deckSize">The number of cards the deck must hold.</param>
    /// <param name="file">The deck file's name, used in error messages.</param>
    /// <param name="maxCopies">The most copies of one card allowed.</param>
    /// <returns>One item for every copy, in the order of the entries.</returns>
    /// <exception cref="InvalidDataException">
    /// An entry names an unknown or badly formed card, has no copies or too many, or the deck is the wrong size.
    /// </exception>
    public List<CardDefinition> Build(CardSet set, int deckSize, string file, int maxCopies = int.MaxValue)
    {
        var tooMany = Entries.GroupBy(entry => entry.Card)
            .FirstOrDefault(card => card.Sum(entry => entry.Copies) > maxCopies);
        if (tooMany is not null)
            throw new InvalidDataException($"{file} has more than {maxCopies} copies of \"{tooMany.Key}\".");

        List<CardDefinition> deck = [];
        foreach (DeckEntry entry in Entries)
        {
            CardDefinition card = Array.Find(set.Cards, c => c.Id == entry.Card)
                ?? throw new InvalidDataException($"{file} names an unknown card \"{entry.Card}\".");
            if (entry.Copies < 1)
                throw new InvalidDataException($"{file} needs at least one copy of \"{entry.Card}\".");
            deck.AddRange(Enumerable.Repeat(card.Validate(file), entry.Copies));
        }

        return deck.Count == deckSize
            ? deck
            : throw new InvalidDataException($"{file} has {deck.Count} cards; the rules ask for {deckSize}.");
    }
}

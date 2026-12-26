// 261130_code
// 261130_documentation

namespace TheKnight.Rules;

// The data the rules engine runs on. Nothing here depends on MonoGame.

/// <summary>Which player.</summary>
internal enum Side
{
    /// <summary>The person playing.</summary>
    Player,
    /// <summary>The computer.</summary>
    Opponent
}

/// <summary>AppData/Rules.json</summary>
/// <param name="StartingLife">Each side's life at the start.</param>
/// <param name="BoardSlots">The number of card slots on each side.</param>
/// <param name="OpeningHandSize">The cards each side draws before the first turn.</param>
/// <param name="DeckSize">The number of cards a deck must hold.</param>
/// <param name="ManaWellStart">The Mana Well on a side's first turn.</param>
/// <param name="ManaWellIncrease">How much the well rises on each later turn.</param>
/// <param name="CardsDrawnPerTurn">The cards drawn at the start of a turn.</param>
/// <param name="CastingSpendsMana">
/// True if each cast uses up mana; false if the well only limits each card's cost.
/// </param>
/// <param name="FirstSide">The side that takes the first turn.</param>
/// <param name="FirstSideDrawsOnFirstTurn">True if the first side draws on the first turn.</param>
/// <param name="NewCardsCanAttack">True if a card can attack on the turn it is cast.</param>
internal sealed record GameRules(
    int StartingLife,
    int BoardSlots,
    int OpeningHandSize,
    int DeckSize,
    int ManaWellStart,
    int ManaWellIncrease,
    int CardsDrawnPerTurn,
    bool CastingSpendsMana,
    Side FirstSide,
    bool FirstSideDrawsOnFirstTurn,
    bool NewCardsCanAttack);

/// <summary>One kind of card.</summary>
/// <param name="Id">The name deck files use for the card.</param>
/// <param name="Name">The name shown on the card.</param>
/// <param name="Cost">The casting cost.</param>
/// <param name="Attack">The damage the card deals.</param>
/// <param name="Defense">The damage in one hit that destroys the card.</param>
internal sealed record CardDefinition(string Id, string Name, int Cost, int Attack, int Defense);

/// <summary>A card list file, such as AppData/Cards/PlaceholderCards.json.</summary>
/// <param name="Cards">The cards the file defines.</param>
internal sealed record CardSet(CardDefinition[] Cards);

/// <summary>One line of a deck list.</summary>
/// <param name="Card">The <see cref="CardDefinition.Id"/> of the card.</param>
/// <param name="Copies">How many of the card the deck holds.</param>
internal sealed record DeckEntry(string Card, int Copies);

/// <summary>A deck file, such as AppData/Cards/PlaceholderDeck.json.</summary>
/// <param name="Entries">The cards in the deck.</param>
internal sealed record DeckList(DeckEntry[] Entries)
{
    /// <summary>Turns the entries into cards.</summary>
    /// <param name="set">The cards the entries may name.</param>
    /// <param name="deckSize">The number of cards the deck must hold.</param>
    /// <param name="file">The deck file's name, used in error messages.</param>
    /// <returns>One item for every copy, in the order of the entries.</returns>
    /// <exception cref="InvalidDataException">
    /// An entry names an unknown card or has no copies, or the deck is the wrong size.
    /// </exception>
    public List<CardDefinition> Build(CardSet set, int deckSize, string file)
    {
        List<CardDefinition> deck = [];
        foreach (DeckEntry entry in Entries)
        {
            CardDefinition card = Array.Find(set.Cards, c => c.Id == entry.Card)
                ?? throw new InvalidDataException($"{file} names an unknown card \"{entry.Card}\".");
            if (entry.Copies < 1)
                throw new InvalidDataException($"{file} needs at least one copy of \"{entry.Card}\".");
            deck.AddRange(Enumerable.Repeat(card, entry.Copies));
        }

        return deck.Count == deckSize
            ? deck
            : throw new InvalidDataException($"{file} has {deck.Count} cards; the rules ask for {deckSize}.");
    }
}

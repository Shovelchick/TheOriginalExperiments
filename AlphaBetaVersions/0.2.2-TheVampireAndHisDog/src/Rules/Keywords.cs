// 261206_code
// 261203_documentation

using System.Text.Json;
using System.Text.Json.Serialization;

namespace TheVampireAndHisDog.Rules;

/// <summary>
/// The behaviours the engine knows. A keyword in <c>Card/Keywords.json</c> whose name is one of these has that
/// behaviour; the names are the same, so a new keyword with a new behaviour is one entry here, one in the data, and the
/// code that does it. Each is described by the Magic: the Gathering keyword it follows.
/// </summary>
internal enum KeywordRule
{
    /// <summary>Banding.</summary>
    Formation,
    /// <summary>First strike.</summary>
    Quickstrike,
    /// <summary>Double strike.</summary>
    Doublestrike,
    /// <summary>Flying.</summary>
    Aerial,
    /// <summary>Protection from a colour.</summary>
    Ward,
    /// <summary>Trample.</summary>
    Overrun,
    /// <summary>Regenerate.</summary>
    Revive,
    /// <summary>Vigilance.</summary>
    Alert,
    /// <summary>Defender.</summary>
    Guardian,
    /// <summary>Reach.</summary>
    Intercept,
    /// <summary>Haste.</summary>
    Swift,
    /// <summary>Lifelink.</summary>
    Lifedrain
}

/// <summary>What a keyword is given on a card, beyond its name.</summary>
internal enum KeywordParameter
{
    /// <summary>Nothing.</summary>
    None,
    /// <summary>A colour, as for Ward.</summary>
    Color,
    /// <summary>A Shards cost, as for Revive.</summary>
    Cost
}

/// <summary>One keyword, as Card/Keywords.json defines it.</summary>
/// <param name="Name">The keyword's name, as a card lists it.</param>
/// <param name="Parameter">What a card gives it besides its name.</param>
/// <param name="Label">How it is written on a card; <c>{color}</c> and <c>{cost}</c> are replaced by the card's.</param>
/// <param name="Reminder">What it means, in a sentence, with the same two words to replace.</param>
internal sealed record KeywordDefinition(string Name, KeywordParameter Parameter, string Label, string Reminder);

/// <summary>AppData/Card/Keywords.json</summary>
/// <param name="Keywords">The keywords cards may have.</param>
internal sealed record KeywordSettings(KeywordDefinition[] Keywords)
{
    /// <summary>Checks that each keyword has a name, a label and a reminder, and that no name is repeated.</summary>
    /// <param name="file">The file named in the error.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="InvalidDataException">A keyword is incomplete or repeated.</exception>
    public KeywordSettings Validate(string file)
    {
        HashSet<string> seen = [];
        foreach (KeywordDefinition keyword in Keywords)
        {
            if (string.IsNullOrWhiteSpace(keyword.Name) || string.IsNullOrWhiteSpace(keyword.Label)
                || string.IsNullOrWhiteSpace(keyword.Reminder))
            {
                throw new InvalidDataException($"{file}: every keyword needs a name, a label and a reminder.");
            }

            if (!seen.Add(keyword.Name))
                throw new InvalidDataException($"{file} defines the keyword \"{keyword.Name}\" twice.");
        }

        return this;
    }

    /// <summary>Finds a keyword by name.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The keyword, or <see langword="null"/> if the file does not define it.</returns>
    public KeywordDefinition? Find(string name) =>
        Array.Find(Keywords, keyword => keyword.Name == name);

    /// <summary>Checks one card's keywords against the definitions and what the engine does.</summary>
    /// <param name="card">The card.</param>
    /// <param name="validColors">The colours a keyword may name.</param>
    /// <param name="file">The file named in the error.</param>
    /// <exception cref="InvalidDataException">A keyword is not defined, is given the wrong extras, is not yet done by the engine, or is on a spell.</exception>
    public void CheckCard(CardDefinition card, IEnumerable<string> validColors, string file)
    {
        if (card.Keywords is not { Length: > 0 } listed)
            return;

        string where = $"{file}: the card \"{card.Id}\"";
        if (card.Type != CardType.Creature)
            throw new InvalidDataException($"{where} is not a creature, so it cannot have keywords.");

        HashSet<string> seen = [];
        foreach (CardKeyword keyword in listed)
        {
            KeywordDefinition definition = Find(keyword.Name)
                ?? throw new InvalidDataException(
                    $"{where} has the keyword \"{keyword.Name}\"; Card/Keywords.json defines {string.Join(", ", Keywords.Select(k => k.Name))}.");
            if (!seen.Add(keyword.Name))
                throw new InvalidDataException($"{where} lists the keyword \"{keyword.Name}\" twice.");
            if (!KeywordRules.IsDone(keyword.Name))
                throw new InvalidDataException($"{where} has the keyword \"{keyword.Name}\", which the game does not do yet.");

            bool hasColor = keyword.Color is not null;
            bool hasCost = keyword.Cost is not null;
            if (definition.Parameter == KeywordParameter.Color
                ? !hasColor || hasCost || !validColors.Contains(keyword.Color!)
                : definition.Parameter == KeywordParameter.Cost
                    ? !hasCost || hasColor || keyword.Cost < 0
                    : hasColor || hasCost)
            {
                string need = definition.Parameter switch
                {
                    KeywordParameter.Color => $"a \"color\", one of {string.Join(", ", validColors)}",
                    KeywordParameter.Cost => "a \"cost\" of 0 or more",
                    _ => "nothing but its name",
                };
                throw new InvalidDataException($"{where}: the keyword \"{keyword.Name}\" takes {need}.");
            }
        }
    }

    /// <summary>The words of a card's keywords: each one's label and, in brackets, what it means.</summary>
    /// <param name="card">The card.</param>
    /// <returns>The text, or an empty string if the card has no keywords.</returns>
    public string TextFor(CardDefinition card) => card.Keywords is not { Length: > 0 } listed
        ? ""
        : string.Join(" ", listed.Select(keyword =>
        {
            KeywordDefinition? definition = Find(keyword.Name);
            return definition is null
                ? keyword.Name
                : $"{Fill(definition.Label, keyword)} ({Fill(definition.Reminder, keyword)})";
        }));

    /// <summary>Only the keywords' labels, with nothing about what they mean, as a card in hand shows them.</summary>
    /// <param name="card">The card.</param>
    /// <returns>The labels, such as "Revive 2, Guardian", or an empty string if the card has no keywords.</returns>
    public string LabelsFor(CardDefinition card) => card.Keywords is not { Length: > 0 } listed
        ? ""
        : string.Join(", ", listed.Select(keyword =>
            Find(keyword.Name) is { } definition ? Fill(definition.Label, keyword) : keyword.Name));

    private static string Fill(string text, CardKeyword keyword) =>
        text.Replace("{color}", keyword.Color ?? "").Replace("{cost}", $"{keyword.Cost}");
}

/// <summary>What the engine does for each keyword.</summary>
internal static class KeywordRules
{
    // All of them are done; a keyword added to the data without one here is refused on a card until the engine does it.
    private static readonly HashSet<KeywordRule> Done = [KeywordRule.Swift, KeywordRule.Lifedrain, KeywordRule.Overrun,
        KeywordRule.Ward, KeywordRule.Revive, KeywordRule.Aerial, KeywordRule.Intercept, KeywordRule.Guardian, KeywordRule.Quickstrike, KeywordRule.Alert,
        KeywordRule.Formation, KeywordRule.Doublestrike];

    /// <summary>Tells whether the engine does what a keyword says.</summary>
    /// <param name="name">The keyword's name.</param>
    /// <returns><see langword="true"/> if it has a behaviour and the game does it.</returns>
    public static bool IsDone(string name) => Enum.TryParse(name, out KeywordRule rule) && Done.Contains(rule);
}

/// <summary>A keyword on a card: its name, and a colour or a cost where its definition asks for one.</summary>
/// <param name="Name">The name.</param>
/// <param name="Color">The colour, for a keyword that names one.</param>
/// <param name="Cost">The Shards cost, for a keyword that has one.</param>
[JsonConverter(typeof(CardKeywordConverter))]
internal sealed record CardKeyword(string Name, string? Color = null, int? Cost = null)
{
    /// <summary>The behaviour this keyword has, if the engine knows one by its name.</summary>
    public KeywordRule? Rule => Enum.TryParse(Name, out KeywordRule rule) ? rule : null;
}

/// <summary>Reads a card's keyword from a name alone, or from an object with a name and a colour or cost.</summary>
internal sealed class CardKeywordConverter : JsonConverter<CardKeyword>
{
    /// <inheritdoc/>
    public override CardKeyword Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
            return new CardKeyword(reader.GetString()!);

        using JsonDocument document = JsonDocument.ParseValue(ref reader);
        JsonElement element = document.RootElement;
        if (element.ValueKind != JsonValueKind.Object)
            throw new JsonException("A keyword is a name, or an object with a \"name\".");

        string? name = null, color = null;
        int? cost = null;
        foreach (JsonProperty property in element.EnumerateObject())
        {
            switch (property.Name)
            {
                case "name": name = property.Value.GetString(); break;
                case "color": color = property.Value.GetString(); break;
                case "cost": cost = property.Value.GetInt32(); break;
                default: throw new JsonException($"A keyword has no \"{property.Name}\"; it has a name, a color or a cost.");
            }
        }

        return new CardKeyword(name ?? throw new JsonException("A keyword needs a \"name\"."), color, cost);
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, CardKeyword value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.Name);
}

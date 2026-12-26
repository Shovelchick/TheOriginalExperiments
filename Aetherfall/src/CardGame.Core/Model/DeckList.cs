using System.Text.Json;
using System.Text.Json.Serialization;

namespace CardGame.Core;

/// <summary>A constructed deck: exactly 40 cards, at most 3 copies of any card.</summary>
public sealed class DeckList
{
    public const int Size = 40;
    public const int MaxCopies = 3;

    [JsonPropertyName("name")] public string Name { get; set; } = "New Deck";
    [JsonPropertyName("blurb")] public string Blurb { get; set; } = "";
    [JsonPropertyName("faction")] public string? Faction { get; set; }
    [JsonPropertyName("cards")] public Dictionary<string, int> Cards { get; set; } = new();

    [JsonIgnore] public int Count => Cards.Values.Sum();

    public int CountOf(string id) => Cards.TryGetValue(id, out var n) ? n : 0;

    public bool Add(string id)
    {
        if (CountOf(id) >= MaxCopies || Count >= Size) return false;
        Cards[id] = CountOf(id) + 1;
        return true;
    }

    public bool Remove(string id)
    {
        int n = CountOf(id);
        if (n == 0) return false;
        if (n == 1) Cards.Remove(id); else Cards[id] = n - 1;
        return true;
    }

    /// <summary>Expands to a flat list of card ids (stable order).</summary>
    public List<string> ToIds() => Cards.OrderBy(k => k.Key, StringComparer.Ordinal).SelectMany(k => Enumerable.Repeat(k.Key, k.Value)).ToList();

    public List<string> Validate(CardDatabase db)
    {
        var errs = new List<string>();
        if (Count != Size) errs.Add($"Deck has {Count} cards; it must have exactly {Size}.");
        foreach (var (id, n) in Cards)
        {
            if (!db.TryGet(id, out var def) || def.IsToken) { errs.Add($"Unknown card '{id}'."); continue; }
            if (n < 1 || n > MaxCopies) errs.Add($"{def.Name}: {n} copies (max {MaxCopies}).");
        }
        return errs;
    }

    public DeckList Clone() => new() { Name = Name, Blurb = Blurb, Faction = Faction, Cards = new Dictionary<string, int>(Cards) };

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    public static DeckList FromJson(string json) =>
        JsonSerializer.Deserialize<DeckList>(json, Json) ?? throw new JsonException("Empty deck file");

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path, ToJson());
    }

    public static DeckList Load(string path) => FromJson(File.ReadAllText(path));
}

public static class PremadeDecks
{
    private static readonly Lazy<IReadOnlyList<DeckList>> _all = new(Load);
    public static IReadOnlyList<DeckList> All => _all.Value;

    private static IReadOnlyList<DeckList> Load()
    {
        var asm = typeof(PremadeDecks).Assembly;
        var name = asm.GetManifestResourceNames().First(n => n.EndsWith("decks.json", StringComparison.Ordinal));
        using var s = asm.GetManifestResourceStream(name)!;
        using var r = new StreamReader(s);
        return JsonSerializer.Deserialize<List<DeckList>>(r.ReadToEnd(), new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? [];
    }
}

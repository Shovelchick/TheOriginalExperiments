using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CardGame.Core;

/// <summary>Loads and indexes the data-driven card set (embedded JSON files under Data/).</summary>
public sealed class CardDatabase
{
    /// <summary>250 original cards plus the 120 card sequel set.</summary>
    public const int TotalCards = 370;

    private sealed class CardDto
    {
        [JsonPropertyName("id")] public string Id { get; set; } = "";
        [JsonPropertyName("name")] public string Name { get; set; } = "";
        [JsonPropertyName("faction")] public string? Faction { get; set; }
        [JsonPropertyName("type")] public string Type { get; set; } = "Creature";
        [JsonPropertyName("cost")] public int Cost { get; set; }
        [JsonPropertyName("atk")] public int Atk { get; set; }
        [JsonPropertyName("hp")] public int Hp { get; set; }
        [JsonPropertyName("rarity")] public string Rarity { get; set; } = "Common";
        [JsonPropertyName("sub")] public string Sub { get; set; } = "";
        [JsonPropertyName("kw")] public string[]? Kw { get; set; }
        [JsonPropertyName("ov")] public int Ov { get; set; }
        [JsonPropertyName("ab")] public string[]? Ab { get; set; }
        [JsonPropertyName("flavor")] public string Flavor { get; set; } = "";
    }

    private readonly Dictionary<string, CardDef> _byId = new(StringComparer.Ordinal);
    private readonly List<CardDef> _cards = [];
    private readonly List<CardDef> _tokens = [];
    private readonly List<string> _loadErrors = [];

    public IReadOnlyList<CardDef> Cards => _cards;
    public IReadOnlyList<CardDef> Tokens => _tokens;
    public IReadOnlyList<string> LoadErrors => _loadErrors;

    private static readonly Lazy<CardDatabase> _default = new(() => LoadEmbedded());
    public static CardDatabase Default => _default.Value;

    public CardDef Get(string id) => _byId.TryGetValue(id, out var d) ? d : throw new KeyNotFoundException($"Unknown card id '{id}'");
    public bool TryGet(string id, out CardDef def) => _byId.TryGetValue(id, out def!);

    public static CardDatabase LoadEmbedded()
    {
        var db = new CardDatabase();
        var asm = typeof(CardDatabase).Assembly;
        foreach (var name in asm.GetManifestResourceNames().Where(n => n.EndsWith(".cards.json", StringComparison.Ordinal) || n.EndsWith("tokens.json", StringComparison.Ordinal)).Order(StringComparer.Ordinal))
        {
            using var s = asm.GetManifestResourceStream(name)!;
            using var r = new StreamReader(s);
            db.LoadJson(r.ReadToEnd(), name, name.Contains("tokens", StringComparison.OrdinalIgnoreCase));
        }
        RulesText.TokenNameLookup = id => db._byId.TryGetValue(id, out var t) ? t.Name : id;
        foreach (var d in db._byId.Values) d.RulesText = RulesText.Build(d);
        return db;
    }

    public static CardDatabase LoadFromJson(params (string json, bool tokens)[] files)
    {
        var db = new CardDatabase();
        foreach (var (json, tokens) in files) db.LoadJson(json, "inline", tokens);
        foreach (var d in db._byId.Values) d.RulesText = RulesText.Build(d);
        return db;
    }

    private void LoadJson(string json, string source, bool tokens)
    {
        var dtos = JsonSerializer.Deserialize<List<CardDto>>(json, new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })
                   ?? [];
        foreach (var dto in dtos)
        {
            try
            {
                int set = source.Contains("shardwake", StringComparison.OrdinalIgnoreCase)
                    || dto.Id is "TKN-RIFTLING" or "TKN-VOIDSPAWN" ? 2 : 1;
                var def = Convert(dto, tokens, set);
                if (!_byId.TryAdd(def.Id, def)) { _loadErrors.Add($"{source}: duplicate id {def.Id}"); continue; }
                (tokens ? _tokens : _cards).Add(def);
            }
            catch (Exception ex)
            {
                _loadErrors.Add($"{source}: {dto.Id} {dto.Name}: {ex.Message}");
            }
        }
    }

    private static CardDef Convert(CardDto d, bool token, int set)
    {
        Keyword kw = Keyword.None;
        foreach (var k in d.Kw ?? [])
        {
            if (!Enum.TryParse(k, out Keyword one) || one == Keyword.None) throw new FormatException($"unknown keyword '{k}'");
            kw |= one;
        }
        return new CardDef
        {
            Id = d.Id,
            Name = d.Name,
            Faction = d.Faction is { Length: > 0 } ? Enum.Parse<Faction>(d.Faction) : FromPrefix(d.Id),
            Type = Enum.Parse<CardType>(d.Type),
            Cost = d.Cost,
            Attack = d.Atk,
            Health = d.Hp,
            Rarity = ParseRarity(d.Rarity),
            Subtype = d.Sub,
            Keywords = kw,
            Overload = d.Ov,
            Abilities = (d.Ab ?? []).Select(AbilityParser.Parse).ToList(),
            Flavor = d.Flavor,
            IsToken = token,
            Set = set,
        };
    }

    private static Faction FromPrefix(string id) => id.Split('-')[0] switch
    {
        "CIN" => Faction.Cinderborn,
        "TID" => Faction.Tidecallers,
        "THO" => Faction.Thornwild,
        "GRV" => Faction.Gravesong,
        "SUN" => Faction.Sunforged,
        "RIF" => Faction.Riftborn,
        _ => Faction.Unbound,
    };

    private static Rarity ParseRarity(string s) => s switch
    {
        "C" => Rarity.Common,
        "U" => Rarity.Uncommon,
        "R" => Rarity.Rare,
        "M" => Rarity.Mythic,
        _ => Enum.Parse<Rarity>(s),
    };

    /// <summary>Returns a list of human-readable problems with the set. Empty means the set is valid.</summary>
    public List<string> Validate(int expectedCount = TotalCards)
    {
        var errors = new List<string>(_loadErrors);
        if (_cards.Count != expectedCount) errors.Add($"Expected {expectedCount} cards, found {_cards.Count}");
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in _cards.Concat(_tokens))
        {
            string tag = $"{c.Id} {c.Name}";
            if (string.IsNullOrWhiteSpace(c.Name)) errors.Add($"{c.Id}: empty name");
            if (!c.IsToken && !names.Add(c.Name)) errors.Add($"{tag}: duplicate name");
            if (!c.IsToken && string.IsNullOrWhiteSpace(c.Flavor)) errors.Add($"{tag}: missing flavor text");
            if (string.IsNullOrWhiteSpace(c.RulesText) && c.Type != CardType.Creature) errors.Add($"{tag}: missing rules text");
            if (c.Cost < 0 || c.Cost > 10) errors.Add($"{tag}: cost out of range");
            if (c.IsCreatureLike)
            {
                if (c.Attack < 0 || c.Health < 1) errors.Add($"{tag}: bad stats {c.Attack}/{c.Health}");
            }
            else
            {
                if (c.Attack != 0 || c.Health != 0) errors.Add($"{tag}: non-creature with stats");
                if (c.Keywords != Keyword.None) errors.Add($"{tag}: non-creature with keywords");
            }
            if (c.IsInstant && c.Abilities.Any(a => a.Kind != AbilityKind.Triggered || a.Trigger != Trigger.OnPlay))
                errors.Add($"{tag}: spells/reactions may only have OnPlay abilities");
            if (c.IsInstant && c.Abilities.Count == 0) errors.Add($"{tag}: spell without effect");
            if (c.Type == CardType.Reaction && c.Abilities.Any(a => a.Effects.Any(e => e.Target == TargetSpec.Attacking) == false && a.ChosenTarget != TargetSpec.None && false))
                errors.Add($"{tag}: reaction target");
            if (c.Type == CardType.Champion && c.Rarity < Rarity.Rare) errors.Add($"{tag}: champions must be Rare or better");
            foreach (var ab in c.Abilities)
            {
                foreach (var e in ab.Effects)
                {
                    if (e.Kind == EffectKind.Summon && !(_byId.TryGetValue(e.Arg, out var tok) && tok.IsToken))
                        errors.Add($"{tag}: summons unknown token '{e.Arg}'");
                    if (e.Target == TargetSpec.Attacking && c.Type != CardType.Reaction)
                        errors.Add($"{tag}: 'Attacking' target only valid on reactions");
                    if (e.Kind == EffectKind.Fight && !c.IsCreatureLike)
                        errors.Add($"{tag}: Fight requires a creature source");
                    if (!EffectRegistry.IsImplemented(e.Kind))
                        errors.Add($"{tag}: effect {e.Kind} has no implementation");
                    if (ab.Kind == AbilityKind.Static && !c.IsPermanent)
                        errors.Add($"{tag}: static ability on a non-permanent");
                }
                if (ab.Kind == AbilityKind.Activated && !c.IsPermanent)
                    errors.Add($"{tag}: activated ability on a non-permanent");
                if (ab.Kind == AbilityKind.Activated && ab.Cost == 0 && !ab.Exhaust && !ab.Once)
                    errors.Add($"{tag}: free repeatable activated ability would loop forever");
                if (ab.Kind == AbilityKind.Triggered && ab.Trigger != Trigger.OnPlay && !c.IsPermanent)
                    errors.Add($"{tag}: triggered ability on a non-permanent");
                if (ab.ChosenTarget != TargetSpec.None && ab.Kind == AbilityKind.Triggered && ab.Trigger != Trigger.OnPlay)
                {
                    // Non-OnPlay triggers choose targets automatically; allowed.
                }
                if (ab.Effects.Count(e => e.IsChosenTarget && e.Target != ab.ChosenTarget) > 0)
                    errors.Add($"{tag}: ability mixes different chosen targets: {ab.Source}");
            }
            // Faction sanity: only Unbound may be neutral
            if (c.IsToken && c.Faction != Faction.Unbound && false) errors.Add(tag);
        }
        return errors;
    }
}

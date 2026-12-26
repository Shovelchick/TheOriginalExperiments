namespace CardGame.Core;

/// <summary>A condition gating an ability (e.g. "Hand>=3").</summary>
public sealed record Condition(CondKind Kind, CompareOp Op, int N, Faction Faction = Faction.Unbound)
{
    public static readonly Condition None = new(CondKind.None, CompareOp.Ge, 0);
}

/// <summary>One step of an ability, e.g. Damage(3)@Enemy.</summary>
public sealed class EffectDef
{
    public EffectKind Kind { get; init; }
    public int A { get; init; }
    public int B { get; init; }
    public Scale Scale { get; init; }
    public string Arg { get; init; } = "";
    public Keyword Kw { get; init; }
    public TargetSpec Target { get; init; }

    public bool IsChosenTarget => Target is >= TargetSpec.Any;
}

public sealed class AbilityDef
{
    public AbilityKind Kind { get; init; }
    public Trigger Trigger { get; init; }
    public Condition Condition { get; init; } = Condition.None;
    /// <summary>Shard cost of an activated ability.</summary>
    public int Cost { get; init; }
    /// <summary>Activated ability requires exhausting the permanent.</summary>
    public bool Exhaust { get; init; }
    /// <summary>Activated at most once per turn.</summary>
    public bool Once { get; init; }
    public IReadOnlyList<EffectDef> Effects { get; init; } = [];
    public string Source { get; init; } = "";

    /// <summary>The target spec the controller must choose, or None.</summary>
    public TargetSpec ChosenTarget => Effects.FirstOrDefault(e => e.IsChosenTarget)?.Target ?? TargetSpec.None;
}

/// <summary>Immutable card definition loaded from JSON.</summary>
public sealed class CardDef
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public Faction Faction { get; init; }
    public CardType Type { get; init; }
    public int Cost { get; init; }
    public int Attack { get; init; }
    public int Health { get; init; }
    public Rarity Rarity { get; init; }
    public string Subtype { get; init; } = "";
    public Keyword Keywords { get; init; }
    public int Overload { get; init; }
    public IReadOnlyList<AbilityDef> Abilities { get; init; } = [];
    public string Flavor { get; init; } = "";
    public string RulesText { get; set; } = "";
    public bool IsToken { get; init; }
    /// <summary>1 for the original Aetherfall set, 2 for the sequel set.</summary>
    public int Set { get; init; } = 1;

    public bool IsCreatureLike => Type is CardType.Creature or CardType.Champion;
    public bool IsPermanent => Type is CardType.Creature or CardType.Champion or CardType.Relic or CardType.Location;
    public bool IsInstant => Type is CardType.Spell or CardType.Reaction;

    /// <summary>Target spec the player must choose when casting (from the on-play ability).</summary>
    public TargetSpec PlayTarget =>
        Abilities.FirstOrDefault(a => a.Kind == AbilityKind.Triggered && a.Trigger == Trigger.OnPlay)?.ChosenTarget ?? TargetSpec.None;

    public override string ToString() => $"{Name} ({Id})";
}

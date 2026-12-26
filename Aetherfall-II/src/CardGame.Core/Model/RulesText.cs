using System.Text;

namespace CardGame.Core;

/// <summary>Generates readable rules text from parsed ability definitions, so card text can never drift from behaviour.</summary>
public static class RulesText
{
    public static string KeywordHelp(Keyword k) => k switch
    {
        Keyword.Swift => "Swift: can attack the turn it arrives.",
        Keyword.Soar => "Soar: can only be blocked by Soar or Skyguard creatures.",
        Keyword.Skyguard => "Skyguard: can block Soar creatures.",
        Keyword.Pierce => "Pierce: excess combat damage hits the enemy hero.",
        Keyword.Lifebond => "Lifebond: damage dealt also heals you.",
        Keyword.Veil => "Veil: can't be targeted by enemy effects.",
        Keyword.Venom => "Venom: any damage it deals destroys a creature.",
        Keyword.Regrow => "Regrow: the first time it would be destroyed each turn, it survives healed and exhausted.",
        Keyword.Plated => "Plated: takes 1 less damage from every source.",
        Keyword.Quick => "Quick: deals combat damage first.",
        Keyword.Fury => "Fury: deals combat damage in both damage steps.",
        Keyword.Shade => "Shade: can't be blocked.",
        Keyword.Barrier => "Barrier: the first damage it takes each turn is prevented.",
        _ => k.ToString(),
    };

    public static IEnumerable<Keyword> Flags(Keyword k)
    {
        foreach (Keyword v in Enum.GetValues<Keyword>())
            if (v != Keyword.None && (k & v) == v) yield return v;
    }

    public static string Build(CardDef def)
    {
        var sb = new StringBuilder();
        var kws = Flags(def.Keywords).Select(k => k.ToString()).ToList();
        if (def.Overload > 0) kws.Add($"Overload {def.Overload}");
        if (kws.Count > 0) sb.Append(string.Join(", ", kws));
        foreach (var ab in def.Abilities)
        {
            if (sb.Length > 0) sb.Append('\n');
            sb.Append(Describe(ab, def));
        }
        return sb.ToString();
    }

    public static string Describe(AbilityDef ab, CardDef def)
    {
        var sb = new StringBuilder();
        switch (ab.Kind)
        {
            case AbilityKind.Activated:
                var costs = new List<string>();
                if (ab.Cost > 0) costs.Add($"Pay {ab.Cost}");
                if (ab.Exhaust) costs.Add("Exhaust");
                if (costs.Count == 0) costs.Add("Free");
                sb.Append(string.Join(", ", costs)).Append(": ");
                if (ab.Once) sb.Append("(once per turn) ");
                break;
            case AbilityKind.Static:
                break;
            default:
                string pre = Prefix(ab.Trigger, def);
                if (pre.Length > 0) sb.Append(pre);
                break;
        }
        string cond = CondText(ab.Condition);
        string body = string.Join(". ", ab.Effects.Select(e => Effect(e, def)));
        if (cond.Length > 0)
        {
            if (ab.Kind == AbilityKind.Static) sb.Append(cond).Append(", ").Append(Lower(body));
            else if (sb.Length > 0) sb.Append(cond).Append(", ").Append(Lower(body));
            else sb.Append(cond).Append(", ").Append(Lower(body));
        }
        else sb.Append(sb.Length > 0 && ab.Kind != AbilityKind.Activated && ab.Trigger != Trigger.Resonate ? Lower(body) : body);
        sb.Append('.');
        return sb.ToString();
    }

    private static string Lower(string s) => s.Length > 0 ? char.ToLowerInvariant(s[0]) + s[1..] : s;

    private static string Prefix(Trigger t, CardDef def) => t switch
    {
        Trigger.OnPlay => def.IsInstant ? "" : "When played, ",
        Trigger.OnDeath => "When this dies, ",
        Trigger.StartTurn => "At the start of your turn, ",
        Trigger.EndTurn => "At the end of your turn, ",
        Trigger.OnAttack => "Whenever this attacks, ",
        Trigger.OnDamaged => "Whenever this is dealt damage, ",
        Trigger.OnBlock => "Whenever this blocks, ",
        Trigger.OnHit => "Whenever this hits a hero, ",
        Trigger.AllyEnters => "Whenever another ally arrives, ",
        Trigger.AllyDies => "Whenever another ally dies, ",
        Trigger.EnemyDies => "Whenever an enemy creature dies, ",
        Trigger.OnCast => "Whenever you cast a spell, ",
        Trigger.Resonate => "Resonate: ",
        _ => "",
    };

    private static string CondText(Condition c) => c.Kind switch
    {
        CondKind.None => "",
        CondKind.Allies => $"If you control {c.N}{(c.Op == CompareOp.Ge ? "+" : " or fewer")} creatures",
        CondKind.Foes => $"If the enemy controls {c.N}{(c.Op == CompareOp.Ge ? "+" : " or fewer")} creatures",
        CondKind.Hand => $"If you have {c.N}{(c.Op == CompareOp.Ge ? "+" : " or fewer")} cards in hand",
        CondKind.Shards => $"If you have {c.N}{(c.Op == CompareOp.Ge ? "+" : " or fewer")} shards",
        CondKind.Life => $"If your life is {c.N}{(c.Op == CompareOp.Ge ? " or more" : " or less")}",
        CondKind.FoeLife => $"If the enemy's life is {c.N}{(c.Op == CompareOp.Ge ? " or more" : " or less")}",
        CondKind.Grave => $"If you have {c.N}{(c.Op == CompareOp.Ge ? "+" : " or fewer")} creatures in your graveyard",
        CondKind.FactionAllies => $"If you control {c.N}{(c.Op == CompareOp.Ge ? "+" : " or fewer")} {c.Faction.Title()} creatures",
        CondKind.MyTurn => "During your turn",
        CondKind.TheirTurn => "During the enemy's turn",
        CondKind.Damaged => "If that creature is damaged",
        _ => "",
    };

    public static string TargetText(TargetSpec t) => t switch
    {
        TargetSpec.Self => "this card",
        TargetSpec.Owner => "you",
        TargetSpec.Opponent => "the enemy",
        TargetSpec.Trigger => "that creature",
        TargetSpec.AllAlly => "your creatures",
        TargetSpec.AllyOthers => "your other creatures",
        TargetSpec.AllEnemy => "enemy creatures",
        TargetSpec.AllOther => "all other creatures",
        TargetSpec.All => "all creatures",
        TargetSpec.RandomEnemy => "a random enemy creature",
        TargetSpec.RandomAlly => "a random ally",
        TargetSpec.Any => "any target",
        TargetSpec.EnemyAny => "an enemy target",
        TargetSpec.Enemy => "an enemy creature",
        TargetSpec.Ally => "an ally",
        TargetSpec.AnyCreature => "a creature",
        TargetSpec.Relic => "an enemy relic",
        TargetSpec.Attacking => "an attacking creature",
        _ => "",
    };

    private static string Amt(EffectDef e, int v) => e.Scale switch
    {
        Scale.None => v.ToString(),
        _ => (v == 1 ? "" : v + " × ") + "the number of " + e.Scale switch
        {
            Scale.Allies => "creatures you control",
            Scale.Foes => "enemy creatures",
            Scale.Hand => "cards in your hand",
            Scale.Grave => "creatures in your graveyard",
            Scale.Shards => "shards you control",
            _ => "this creature's attack",
        },
    };

    private static string Signed(int v) => v >= 0 ? $"+{v}" : v.ToString();

    private static string Effect(EffectDef e, CardDef def)
    {
        string t = TargetText(e.Target);
        bool self = e.Target == TargetSpec.Owner;
        bool plural = e.Target is TargetSpec.AllAlly or TargetSpec.AllyOthers or TargetSpec.AllEnemy or TargetSpec.AllOther or TargetSpec.All;
        string amt = Amt(e, e.A);
        return e.Kind switch
        {
            EffectKind.Damage => $"Deal {amt} damage to {t}",
            EffectKind.Heal => $"Restore {amt} health to {t}",
            EffectKind.Drain => $"Deal {amt} damage to {t} and restore that much to you",
            EffectKind.Draw => self ? $"Draw {amt} card{(e.A == 1 && e.Scale == Scale.None ? "" : "s")}" : $"{Cap(t)} draws {amt}",
            EffectKind.Discard => $"{Cap(t)} discards {amt} at random",
            EffectKind.Mill => $"{Cap(t)} mills {amt}",
            EffectKind.Summon => $"Summon {(e.A > 1 ? e.A + " " : "a ")}{TokenName(e.Arg)}{(e.A > 1 ? "s" : "")}",
            EffectKind.Buff => $"Give {t} {Signed(Scaled(e, e.A))}/{Signed(Scaled(e, e.B))}{ScaleSuffix(e)} permanently",
            EffectKind.Boost => $"{Cap(t)} {(plural ? "get" : "gets")} {Signed(Scaled(e, e.A))}/{Signed(Scaled(e, e.B))}{ScaleSuffix(e)} this turn",
            EffectKind.Destroy => $"Destroy {t}",
            EffectKind.Bounce => $"Return {t} to its owner's hand",
            EffectKind.Search => $"Search your deck for {SearchText(e)} and add it to your hand",
            EffectKind.GainShard => $"Gain {amt} temporary shard{(e.A == 1 ? "" : "s")} this turn",
            EffectKind.Ramp => $"Attach the top {(e.A == 1 ? "card" : e.A + " cards")} of your deck as shard{(e.A == 1 ? "" : "s")}",
            EffectKind.Copy => $"Create a token copy of {t}",
            EffectKind.Grant => $"{Cap(t)} {(plural ? "gain" : "gains")} {e.Kw}",
            EffectKind.GrantTurn => $"{Cap(t)} {(plural ? "gain" : "gains")} {e.Kw} this turn",
            EffectKind.Exhaust => $"Exhaust {t}",
            EffectKind.Freeze => $"Freeze {t}",
            EffectKind.Reanimate => $"Return a creature costing {e.A} or less from your graveyard to play",
            EffectKind.Recall => $"Return a creature costing {e.A} or less from your graveyard to your hand",
            EffectKind.Sacrifice => $"Sacrifice {t}",
            EffectKind.Fight => $"This creature fights {t}",
            EffectKind.Steal => $"Take control of {t}",
            EffectKind.Fog => $"Remove {t} from combat",
            EffectKind.Aura => $"{Cap(t)} {(plural ? "get" : "gets")} {Signed(e.A)}/{Signed(e.B)}",
            EffectKind.AuraKw => $"{Cap(t)} {(plural ? "have" : "has")} {e.Kw}",
            EffectKind.CostMod => $"{(e.Target == TargetSpec.Opponent ? "Enemy" : "Your")} {(e.Arg == "Any" ? "cards" : e.Arg.ToLowerInvariant() + "s")} cost {Math.Abs(e.A)} {(e.A < 0 ? "less" : "more")}",
            _ => e.Kind.ToString(),
        };
    }

    private static int Scaled(EffectDef e, int v) => v;
    private static string ScaleSuffix(EffectDef e) => e.Scale == Scale.None ? "" : " for each " + (e.Scale switch
    {
        Scale.Allies => "creature you control",
        Scale.Foes => "enemy creature",
        Scale.Hand => "card in your hand",
        Scale.Grave => "creature in your graveyard",
        Scale.Shards => "shard you control",
        _ => "point of attack",
    });

    private static string Cap(string s) => s.Length > 0 ? char.ToUpperInvariant(s[0]) + s[1..] : s;

    private static string SearchText(EffectDef e)
    {
        string kind = e.Arg switch { "Any" => "a card", "Faction" => "a card of this faction", _ => "a " + e.Arg.ToLowerInvariant() + " card" };
        return e.A < 99 ? $"{kind} costing {e.A} or less" : kind;
    }

    /// <summary>Set by <see cref="CardDatabase"/> so text can show token names.</summary>
    public static Func<string, string> TokenNameLookup { get; set; } = id => id;
    private static string TokenName(string id) => TokenNameLookup(id);
}

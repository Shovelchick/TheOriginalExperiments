using System.Globalization;
using System.Text.RegularExpressions;

namespace CardGame.Core;

/// <summary>
/// Parses the compact ability DSL used by the card data files.
/// <code>
/// Trigger[ if Cond]: Effect; Effect@Target; ...
/// Act [cost] [T] [Once]: Effect; ...
/// Static[ if Cond]: Aura(1,1)@AllyOthers
/// </code>
/// </summary>
public static partial class AbilityParser
{
    public sealed class ParseException(string message) : Exception(message);

    [GeneratedRegex(@"^(\w+)(?:\((.*)\))?(?:@(\w+))?$")]
    private static partial Regex EffectRegex();

    [GeneratedRegex(@"^(\w+)(?:\((\w+)\))?(>=|<=)(\d+)$")]
    private static partial Regex CondRegex();

    public static AbilityDef Parse(string text)
    {
        int colon = text.IndexOf(':');
        if (colon < 0) throw new ParseException($"Missing ':' in ability '{text}'");
        string head = text[..colon].Trim();
        string body = text[(colon + 1)..].Trim();

        Condition cond = Condition.None;
        int ifIdx = head.IndexOf(" if ", StringComparison.Ordinal);
        if (ifIdx >= 0)
        {
            cond = ParseCondition(head[(ifIdx + 4)..].Trim());
            head = head[..ifIdx].Trim();
        }

        var effects = body.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(ParseEffect).ToList();
        if (effects.Count == 0) throw new ParseException($"No effects in '{text}'");

        var parts = head.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts[0] == "Static")
        {
            foreach (var e in effects)
                if (e.Kind is not (EffectKind.Aura or EffectKind.AuraKw or EffectKind.CostMod))
                    throw new ParseException($"Static ability may only contain Aura/AuraKw/CostMod: '{text}'");
            return new AbilityDef { Kind = AbilityKind.Static, Condition = cond, Effects = effects, Source = text };
        }
        if (parts[0] == "Act")
        {
            int cost = 0; bool exhaust = false, once = false;
            foreach (var p in parts.Skip(1))
            {
                if (p == "T") exhaust = true;
                else if (p == "Once") once = true;
                else if (int.TryParse(p, out int c)) cost = c;
                else throw new ParseException($"Bad activation token '{p}' in '{text}'");
            }
            return new AbilityDef { Kind = AbilityKind.Activated, Cost = cost, Exhaust = exhaust, Once = once, Condition = cond, Effects = effects, Source = text };
        }
        if (!Enum.TryParse(parts[0], out Trigger trig) || trig == Trigger.None)
            throw new ParseException($"Unknown trigger '{parts[0]}' in '{text}'");
        foreach (var e in effects)
            if (e.Kind is EffectKind.Aura or EffectKind.AuraKw or EffectKind.CostMod)
                throw new ParseException($"Aura effects must be Static: '{text}'");
        return new AbilityDef { Kind = AbilityKind.Triggered, Trigger = trig, Condition = cond, Effects = effects, Source = text };
    }

    private static Condition ParseCondition(string s)
    {
        if (s == "MyTurn") return new Condition(CondKind.MyTurn, CompareOp.Ge, 0);
        if (s == "TheirTurn") return new Condition(CondKind.TheirTurn, CompareOp.Ge, 0);
        if (s == "Damaged") return new Condition(CondKind.Damaged, CompareOp.Ge, 0);
        var m = CondRegex().Match(s);
        if (!m.Success) throw new ParseException($"Bad condition '{s}'");
        string name = m.Groups[1].Value;
        var op = m.Groups[3].Value == ">=" ? CompareOp.Ge : CompareOp.Le;
        int n = int.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture);
        if (name == "Faction")
        {
            if (!Enum.TryParse(m.Groups[2].Value, out Faction f)) throw new ParseException($"Bad faction in '{s}'");
            return new Condition(CondKind.FactionAllies, op, n, f);
        }
        if (!Enum.TryParse(name, out CondKind kind) || kind == CondKind.None) throw new ParseException($"Unknown condition '{s}'");
        return new Condition(kind, op, n);
    }

    private static (int value, Scale scale) ParseAmount(string s)
    {
        s = s.Trim();
        int star = s.IndexOf('*');
        if (star < 0) return (int.Parse(s, CultureInfo.InvariantCulture), Scale.None);
        int mult = int.Parse(s[..star], CultureInfo.InvariantCulture);
        if (!Enum.TryParse(s[(star + 1)..], out Scale sc)) throw new ParseException($"Bad scale '{s}'");
        return (mult, sc);
    }

    private static EffectDef ParseEffect(string s)
    {
        var m = EffectRegex().Match(s);
        if (!m.Success) throw new ParseException($"Bad effect '{s}'");
        if (!Enum.TryParse(m.Groups[1].Value, out EffectKind kind)) throw new ParseException($"Unknown effect '{m.Groups[1].Value}'");
        var args = m.Groups[2].Success
            ? m.Groups[2].Value.Split(',', StringSplitOptions.TrimEntries)
            : [];
        TargetSpec target = TargetSpec.None;
        if (m.Groups[3].Success && !Enum.TryParse(m.Groups[3].Value, out target))
            throw new ParseException($"Unknown target '{m.Groups[3].Value}' in '{s}'");
        if (target == TargetSpec.None) target = DefaultTarget(kind);
        if (target == TargetSpec.None && NeedsTarget(kind)) throw new ParseException($"Effect '{s}' needs a target");

        int a = 0, b = 0; Scale sc = Scale.None; string arg = ""; Keyword kw = Keyword.None;
        switch (kind)
        {
            case EffectKind.Damage: case EffectKind.Heal: case EffectKind.Draw: case EffectKind.Discard:
            case EffectKind.GainShard: case EffectKind.Ramp: case EffectKind.Mill: case EffectKind.Drain:
            case EffectKind.Reanimate: case EffectKind.Recall:
                Need(s, args, 1);
                (a, sc) = ParseAmount(args[0]);
                break;
            case EffectKind.Summon:
                Need(s, args, 1, 2);
                arg = args[0]; a = args.Length > 1 ? int.Parse(args[1], CultureInfo.InvariantCulture) : 1;
                break;
            case EffectKind.Buff: case EffectKind.Boost: case EffectKind.Aura:
                Need(s, args, 2);
                (a, sc) = ParseAmount(args[0]);
                b = ParseAmount(args[1]).value;
                break;
            case EffectKind.Search:
                Need(s, args, 1, 2);
                arg = args[0]; a = args.Length > 1 ? int.Parse(args[1], CultureInfo.InvariantCulture) : 99;
                if (arg is not ("Creature" or "Spell" or "Relic" or "Location" or "Champion" or "Reaction" or "Any" or "Faction"))
                    throw new ParseException($"Bad search filter '{arg}'");
                break;
            case EffectKind.Grant: case EffectKind.GrantTurn: case EffectKind.AuraKw:
                Need(s, args, 1);
                if (!Enum.TryParse(args[0], out kw) || kw == Keyword.None) throw new ParseException($"Unknown keyword '{args[0]}'");
                break;
            case EffectKind.CostMod:
                Need(s, args, 2);
                a = int.Parse(args[0], CultureInfo.InvariantCulture); arg = args[1];
                if (arg is not ("Spell" or "Creature" or "Any")) throw new ParseException($"Bad cost-mod type '{arg}'");
                break;
            default:
                Need(s, args, 0);
                break;
        }
        return new EffectDef { Kind = kind, A = a, B = b, Scale = sc, Arg = arg, Kw = kw, Target = target };
    }

    private static void Need(string s, string[] args, int min, int max = -1)
    {
        if (max < 0) max = min;
        if (args.Length < min || args.Length > max) throw new ParseException($"Wrong argument count in '{s}'");
    }

    private static TargetSpec DefaultTarget(EffectKind k) => k switch
    {
        EffectKind.Draw or EffectKind.Summon or EffectKind.Search or EffectKind.GainShard or EffectKind.Ramp
            or EffectKind.Reanimate or EffectKind.Recall => TargetSpec.Owner,
        EffectKind.Discard or EffectKind.Mill => TargetSpec.Opponent,
        EffectKind.Copy => TargetSpec.None,
        _ => TargetSpec.None,
    };

    private static bool NeedsTarget(EffectKind k) => k is not EffectKind.CostMod;
}

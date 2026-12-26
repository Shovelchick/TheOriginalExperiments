namespace CardGame.Core;

/// <summary>Heuristics for choosing targets automatically (triggered abilities and the AI share this).</summary>
public static class TargetPicker
{
    public static double CreatureValue(Game g, Card c)
    {
        double v = g.EffAttack(c) * 1.6 + Math.Max(0, g.EffHealth(c)) * 1.2;
        foreach (var k in RulesText.Flags(g.KeywordsOf(c)))
            v += k switch
            {
                Keyword.Soar => 2, Keyword.Pierce => 1, Keyword.Lifebond => 2, Keyword.Veil => 2, Keyword.Venom => 3,
                Keyword.Regrow => 2, Keyword.Plated => 1.5, Keyword.Quick => 1.5, Keyword.Fury => 3, Keyword.Shade => 2.5,
                Keyword.Skyguard => 1, Keyword.Swift => 0.5, _ => 0,
            };
        v += c.Def.Abilities.Count * 1.5;
        if (c.Def.Type == CardType.Champion) v += 3;
        return v;
    }

    public static TargetRef Choose(Game g, Player me, Card source, AbilityDef ab, List<TargetRef> legal)
    {
        var eff = ab.Effects.First(e => e.IsChosenTarget);
        return legal.OrderByDescending(t => Score(g, me, source, eff, t)).ThenBy(t => t.Id).First();
    }

    public static double Score(Game g, Player me, Card source, EffectDef e, TargetRef t)
    {
        int amount = e.A * g.ScaleCount(e.Scale, source);
        bool mineCard = t.Card is not null && t.Card.Controller == me;
        bool mineHero = t.Hero == me;
        bool enemy = t.Card is not null ? !mineCard : !mineHero;
        double val = t.Card is not null ? CreatureValue(g, t.Card) : 0;
        bool isRelic = t.Card is not null && t.Card.Zone != Zone.Battlefield;
        if (isRelic) val = 4 + t.Card!.Def.Cost;

        switch (e.Kind)
        {
            case EffectKind.Damage:
            case EffectKind.Drain:
                if (!enemy) return -1000;
                if (t.Hero is not null) return amount >= t.Hero.Life ? 1000 : 2 + amount * 1.2 + (t.Hero.Life <= 8 ? 4 : 0);
                {
                    int dmg = g.HasKw(t.Card!, Keyword.Plated) ? Math.Max(0, amount - 1) : amount;
                    bool kills = dmg >= g.RemainingHealth(t.Card!) || (dmg > 0 && g.HasKw(source, Keyword.Venom));
                    return kills ? val + 3 : val * 0.25;
                }
            case EffectKind.Destroy:
            case EffectKind.Sacrifice:
                return enemy ? val + 1 : -1000;
            case EffectKind.Steal:
                return enemy && !isRelic ? val * 1.3 : -1000;
            case EffectKind.Bounce:
                if (!enemy || isRelic) return -1000;
                return (t.Card!.IsToken ? val * 1.4 : val * 0.55) + t.Card.BonusAtk + t.Card.BonusHp;
            case EffectKind.Exhaust:
            case EffectKind.Freeze:
                return enemy && !isRelic ? (t.Card!.Exhausted ? 0 : val * 0.5) : -1000;
            case EffectKind.Fog:
                return enemy && t.Card is not null ? g.EffAttack(t.Card) * 1.5 + 1 : -1000;
            case EffectKind.Fight:
                if (!enemy || t.Card is null) return -1000;
                return g.EffAttack(source) >= g.RemainingHealth(t.Card) ? (g.EffAttack(t.Card) < g.RemainingHealth(source) ? val + 4 : val) : -2;
            case EffectKind.Heal:
                if (enemy) return -1000;
                if (t.Hero is not null) return Math.Min(amount, Math.Max(0, 30 - t.Hero.Life)) * (t.Hero.Life <= 10 ? 1.4 : 0.8);
                return Math.Min(amount, t.Card!.Damage) * 1.5;
            case EffectKind.Buff:
            case EffectKind.Boost:
            case EffectKind.Grant:
            case EffectKind.GrantTurn:
            {
                int a = e.A * g.ScaleCount(e.Scale, source), b = e.B * g.ScaleCount(e.Scale, source);
                bool debuff = a < 0 || b < 0;
                if (t.Card is null) return -1000;
                if (debuff)
                {
                    if (!enemy) return -1000;
                    return g.EffHealth(t.Card) + b <= 0 || g.RemainingHealth(t.Card) + b <= 0 ? val + 3 : val * 0.4;
                }
                if (enemy) return -1000;
                if (t.Card.Zone != Zone.Battlefield) return -1000;
                double s = val * 0.3 + (t.Card.Exhausted ? 0 : 1);
                if (a > 0 && g.EffAttack(t.Card) > 0) s += 1;
                return s;
            }
            case EffectKind.Copy:
                return enemy ? -1000 : val;
            default:
                return enemy ? val : -val;
        }
    }
}

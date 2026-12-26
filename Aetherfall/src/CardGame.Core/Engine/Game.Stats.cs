namespace CardGame.Core;

public sealed partial class Game
{
    public IEnumerable<Card> AllPermanents => Players[ActiveIndex].Permanents.Concat(Players[1 - ActiveIndex].Permanents);

    public IEnumerable<Card> AllCreatures => Players[ActiveIndex].Creatures.Concat(Players[1 - ActiveIndex].Creatures);

    private bool AuraApplies(Card source, TargetSpec spec, Card target)
    {
        if (!target.Def.IsCreatureLike || target.Zone != Zone.Battlefield) return false;
        return spec switch
        {
            TargetSpec.Self => target == source,
            TargetSpec.AllAlly => target.Controller == source.Controller,
            TargetSpec.AllyOthers => target.Controller == source.Controller && target != source,
            TargetSpec.AllEnemy => target.Controller != source.Controller,
            TargetSpec.AllOther => target != source,
            TargetSpec.All => true,
            _ => false,
        };
    }

    private IEnumerable<(Card source, EffectDef effect)> StaticEffects()
    {
        foreach (var perm in AllPermanents)
            foreach (var ab in perm.Def.Abilities)
            {
                if (ab.Kind != AbilityKind.Static) continue;
                if (!CheckCondition(ab.Condition, perm, null)) continue;
                foreach (var e in ab.Effects) yield return (perm, e);
            }
    }

    public int EffAttack(Card c)
    {
        int v = c.Def.Attack + c.BonusAtk + c.TurnAtk;
        foreach (var (src, e) in StaticEffects())
            if (e.Kind == EffectKind.Aura && AuraApplies(src, e.Target, c)) v += e.A;
        return Math.Max(0, v);
    }

    public int EffHealth(Card c)
    {
        int v = c.Def.Health + c.BonusHp + c.TurnHp;
        foreach (var (src, e) in StaticEffects())
            if (e.Kind == EffectKind.Aura && AuraApplies(src, e.Target, c)) v += e.B;
        return v;
    }

    public Keyword KeywordsOf(Card c)
    {
        var k = c.Def.Keywords | c.GrantedKw | c.TurnKw;
        foreach (var (src, e) in StaticEffects())
            if (e.Kind == EffectKind.AuraKw && AuraApplies(src, e.Target, c)) k |= e.Kw;
        return k;
    }

    public bool HasKw(Card c, Keyword k) => (KeywordsOf(c) & k) == k;

    public int CostOf(Player p, Card c)
    {
        int cost = c.Def.Cost;
        foreach (var (src, e) in StaticEffects())
        {
            if (e.Kind != EffectKind.CostMod) continue;
            bool mine = src.Controller == p;
            bool applies = e.Target == TargetSpec.Opponent ? !mine : mine;
            if (!applies) continue;
            bool typeOk = e.Arg switch
            {
                "Spell" => c.Def.IsInstant,
                "Creature" => c.Def.IsCreatureLike,
                _ => true,
            };
            if (typeOk) cost += e.A;
        }
        return Math.Max(c.Def.Cost > 0 ? 1 : 0, cost);
    }

    public int RemainingHealth(Card c) => EffHealth(c) - c.Damage;

    public bool CanAttack(Card c) =>
        c.Zone == Zone.Battlefield && c.Controller == Active && !c.Exhausted && !c.Frozen
        && (c.EnteredTurn != TurnNumber || HasKw(c, Keyword.Swift)) && EffAttack(c) > 0;

    // ---------------------------------------------------------------- conditions & scaling

    internal bool CheckCondition(Condition c, Card source, Card? subject)
    {
        if (c.Kind == CondKind.None) return true;
        var me = source.Controller;
        var foe = OpponentOf(me);
        bool Cmp(int v) => c.Op == CompareOp.Ge ? v >= c.N : v <= c.N;
        return c.Kind switch
        {
            CondKind.Allies => Cmp(me.Creatures.Count),
            CondKind.Foes => Cmp(foe.Creatures.Count),
            CondKind.Hand => Cmp(me.Hand.Count),
            CondKind.Shards => Cmp(me.Shards.Count),
            CondKind.Life => Cmp(me.Life),
            CondKind.FoeLife => Cmp(foe.Life),
            CondKind.Grave => Cmp(me.Graveyard.Count(x => x.Def.IsCreatureLike)),
            CondKind.FactionAllies => Cmp(me.Creatures.Count(x => x.Def.Faction == c.Faction)),
            CondKind.MyTurn => Active == me,
            CondKind.TheirTurn => Active != me,
            CondKind.Damaged => subject is { Damage: > 0 },
            _ => true,
        };
    }

    public bool CheckConditionPublic(Condition c, Card source) => CheckCondition(c, source, null);

    public int ScaleCount(Scale s, Card source)
    {
        var me = source.Controller;
        return s switch
        {
            Scale.None => 1,
            Scale.Allies => me.Creatures.Count,
            Scale.Foes => OpponentOf(me).Creatures.Count,
            Scale.Hand => me.Hand.Count,
            Scale.Grave => me.Graveyard.Count(x => x.Def.IsCreatureLike),
            Scale.Shards => me.Shards.Count,
            Scale.Atk => EffAttack(source),
            _ => 1,
        };
    }
}

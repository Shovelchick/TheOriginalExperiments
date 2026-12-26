namespace CardGame.Core;

/// <summary>
/// A simple, deterministic heuristic opponent. It never looks ahead; it scores every legal play,
/// attack and block with hand-written rules of thumb. <see cref="Decide"/> returns one action at a time.
/// </summary>
public sealed class HeuristicAi
{
    private const double PlayThreshold = 3.0;

    public GameAction Decide(Game g)
    {
        var me = g.Current;
        return g.Phase switch
        {
            Phase.Mulligan => DecideMulligan(g, me),
            Phase.Main => DecideMain(g, me),
            Phase.Reaction => DecideReaction(g, me),
            Phase.Block => DecideBlocks(g, me),
            _ => new EndTurnAction(),
        };
    }

    // ------------------------------------------------------------------ mulligan

    private static GameAction DecideMulligan(Game g, Player me)
    {
        if (me.MulliganUsed) return new MulliganAction(false);
        int cheap = me.Hand.Count(c => c.Def.Cost <= 3 && c.Def.Type != CardType.Reaction);
        int expensive = me.Hand.Count(c => c.Def.Cost >= 5);
        bool keep = cheap >= 2 && expensive <= 2;
        return new MulliganAction(!keep);
    }

    // ------------------------------------------------------------------ main phase

    private GameAction DecideMain(Game g, Player me)
    {
        // 1. Attach a shard.
        if (!me.AttachedThisTurn && me.Shards.Count < Player.MaxShards && me.Hand.Count > 0 && WantsShard(g, me))
        {
            var pick = me.Hand.OrderBy(c => KeepValue(g, me, c)).ThenBy(c => c.Id).First();
            return new AttachShardAction(pick.Id);
        }

        // 2. Attack (before post-combat plays, but after pre-combat development).
        var best = BestPlay(g, me);
        if (best.action is not null && best.score > PlayThreshold) return best.action;

        if (!me.CombatDone)
        {
            var atk = ChooseAttackers(g, me);
            if (atk.Count > 0) return new DeclareAttackersAction(atk.Select(a => a.Id).ToList());
            return new DeclareAttackersAction([]);
        }
        return new EndTurnAction();
    }

    private static bool WantsShard(Game g, Player me)
    {
        if (me.Shards.Count < 5) return true;
        if (me.Shards.Count < 7) return me.Hand.Count >= 3;
        return me.Hand.Count >= 7 || me.Hand.All(c => g.CostOf(me, c) > me.Shards.Count);
    }

    private double KeepValue(Game g, Player me, Card c)
    {
        var d = c.Def;
        double v = (int)d.Rarity * 1.5 + Math.Min(d.Cost, 6) * 0.5;
        if (d.Type == CardType.Champion) v += 3;
        if (d.Faction == Faction.Unbound) v += 1.5; // neutral cards make poor shards (no attunement)
        else
        {
            int shardsOfFaction = me.Shards.Count(s => s.Def.Faction == d.Faction);
            int need = g.Attunement(c);
            if (shardsOfFaction < need) v -= 2.5; // we need more of this faction's shards
        }
        int afterAttach = me.Shards.Count + 1;
        if (d.Cost <= afterAttach && d.Cost >= afterAttach - 2 && d.Cost > 0) v += 2.5; // castable soon
        if (d.Cost > afterAttach + 4) v -= 3;
        if (d.Type == CardType.Reaction) v -= 0.5;
        return v;
    }

    private (GameAction? action, double score) BestPlay(Game g, Player me)
    {
        GameAction? best = null; double bestScore = double.MinValue;
        foreach (var a in g.LegalActions())
        {
            double s;
            switch (a)
            {
                case PlayCardAction p:
                    var card = g.FindCard(p.CardId)!;
                    s = EvalPlay(g, me, card, p.Target);
                    break;
                case ActivateAction act:
                    var perm = g.FindCard(act.CardId)!;
                    s = EvalActivate(g, me, perm, act);
                    break;
                default: continue;
            }
            if (s > bestScore || (s == bestScore && best is not null && Id(a) < Id(best))) { bestScore = s; best = a; }
        }
        return (best, bestScore);
    }

    private static int Id(GameAction a) => a switch { PlayCardAction p => p.CardId, ActivateAction x => x.CardId, _ => 0 };

    private double EvalPlay(Game g, Player me, Card c, int target)
    {
        var d = c.Def;
        int cost = g.CostOf(me, c);
        double s;
        switch (d.Type)
        {
            case CardType.Creature or CardType.Champion:
                s = 5 + 0.5 * (d.Attack * 1.6 + d.Health * 1.2 + RulesText.Flags(d.Keywords).Count() * 1.5 + d.Abilities.Count * 1.5) + 0.15 * cost;
                if (d.Type == CardType.Champion && me.Creatures.Any(x => x.Def.Type == CardType.Champion)) s -= 4;
                foreach (var ab in d.Abilities.Where(a => a is { Kind: AbilityKind.Triggered, Trigger: Trigger.OnPlay }))
                    s += AbilityValue(g, me, c, ab, target) * 0.6;
                break;
            case CardType.Relic:
                s = 4.2 + 0.4 * cost + d.Abilities.Sum(ab => ab.Kind == AbilityKind.Triggered && ab.Trigger == Trigger.OnPlay ? AbilityValue(g, me, c, ab, target) : 0.8);
                if (me.Relics.Count >= Player.MaxRelics) s -= 5;
                break;
            case CardType.Location:
                s = 4.0 + 0.4 * cost + d.Abilities.Count * 0.8;
                if (me.Location is not null) s -= me.Location.Def.Cost >= d.Cost ? 6 : 1.5;
                break;
            default:
                var ab0 = d.Abilities.FirstOrDefault(a => a is { Kind: AbilityKind.Triggered, Trigger: Trigger.OnPlay });
                s = ab0 is null ? 0 : AbilityValue(g, me, c, ab0, target) + 0.25 * cost;
                break;
        }
        return s;
    }

    private double EvalActivate(Game g, Player me, Card perm, ActivateAction a)
    {
        var ab = perm.Def.Abilities[a.AbilityIndex];
        double v = AbilityValue(g, me, perm, ab, a.Target);
        return v - ab.Cost * 0.8 - (ab.Exhaust && perm.Zone == Zone.Battlefield ? 0.5 : 0);
    }

    /// <summary>Rough value (in "points of card advantage") of resolving an ability now.</summary>
    private double AbilityValue(Game g, Player me, Card source, AbilityDef ab, int target)
    {
        if (!g.CheckConditionPublic(ab.Condition, source)) return 0;
        var foe = g.OpponentOf(me);
        double total = 0;
        TargetRef? chosen = null;
        if (ab.ChosenTarget != TargetSpec.None)
        {
            var legal = g.LegalTargets(ab.ChosenTarget, me, source);
            if (target != GameAction.NoTarget) { var t = legal.FirstOrDefault(x => x.Id == target); if (t.Card is not null || t.Hero is not null) chosen = t; }
            if (chosen is null && legal.Count > 0) chosen = TargetPicker.Choose(g, me, source, ab, legal);
        }
        foreach (var e in ab.Effects)
        {
            int n = e.A * g.ScaleCount(e.Scale, source);
            switch (e.Kind)
            {
                case EffectKind.Damage or EffectKind.Drain:
                    if (e.Target == TargetSpec.AllEnemy || e.Target == TargetSpec.All || e.Target == TargetSpec.AllOther)
                    {
                        foreach (var c in foe.Creatures)
                            total += n >= g.RemainingHealth(c) ? TargetPicker.CreatureValue(g, c) + 1 : 0.3 * n;
                        if (e.Target != TargetSpec.AllEnemy)
                            foreach (var c in me.Creatures.Where(x => x != source))
                                total -= n >= g.RemainingHealth(c) ? TargetPicker.CreatureValue(g, c) + 1 : 0.3 * n;
                    }
                    else if (e.Target == TargetSpec.Opponent) total += n >= foe.Life ? 100 : 0.9 * n;
                    else if (e.Target == TargetSpec.Owner) total -= 0.9 * n;
                    else if (chosen is { } t) total += Math.Max(-3, TargetPicker.Score(g, me, source, e, t) * 0.9) + (e.Kind == EffectKind.Drain ? 0.5 * n : 0);
                    else if (e.Target is TargetSpec.RandomEnemy) total += foe.Creatures.Count > 0 ? 0.8 * n : 0;
                    break;
                case EffectKind.Heal:
                    if (e.Target == TargetSpec.Owner || (chosen is { Hero: not null } hh && hh.Hero == me))
                        total += me.Life <= 14 ? Math.Min(n, 25 - me.Life) * 0.6 : 0.1 * n;
                    else if (e.Target is TargetSpec.AllAlly) total += me.Creatures.Sum(c => Math.Min(n, c.Damage)) * 0.8;
                    else if (chosen is { Card: not null } hc) total += Math.Min(n, hc.Card.Damage) * 1.2;
                    break;
                case EffectKind.Draw:
                    total += e.Target == TargetSpec.Owner ? (me.Hand.Count + n <= 9 ? 3.4 * n : 1) : 0;
                    break;
                case EffectKind.Discard:
                    total += Math.Min(n, foe.Hand.Count) * 2.4;
                    if (e.Target == TargetSpec.Owner) total = -Math.Min(n, me.Hand.Count) * 1.5;
                    break;
                case EffectKind.Mill: total += e.Target == TargetSpec.Owner ? (me.Graveyard.Count < 3 ? 0.5 : 0) : 0.4 * n; break;
                case EffectKind.Summon:
                    total += me.Creatures.Count < Player.MaxCreatures ? 2.4 * Math.Min(e.A, Player.MaxCreatures - me.Creatures.Count) : 0;
                    break;
                case EffectKind.Buff or EffectKind.Boost:
                {
                    int a = e.A * g.ScaleCount(e.Scale, source), b = e.B * g.ScaleCount(e.Scale, source);
                    double k = e.Kind == EffectKind.Buff ? 1.0 : (g.Active == me && !me.CombatDone ? 0.55 : 0.4);
                    if (a < 0 || b < 0)
                    {
                        if (e.Target == TargetSpec.AllEnemy) total += foe.Creatures.Sum(c => g.RemainingHealth(c) + b <= 0 ? TargetPicker.CreatureValue(g, c) : 0.7 * -(a + b)) ;
                        else if (chosen is { } t) total += TargetPicker.Score(g, me, source, e, t);
                    }
                    else if (e.Target is TargetSpec.AllAlly or TargetSpec.AllyOthers) total += k * (a + b) * me.Creatures.Count(c => c != source || e.Target == TargetSpec.AllAlly) * 0.8;
                    else if (chosen is { Card: not null }) total += k * (a + b) * 1.1 + 0.5;
                    else if (e.Target == TargetSpec.Self) total += k * (a + b);
                    else if (e.Target == TargetSpec.Trigger) total += k * (a + b);
                    break;
                }
                case EffectKind.Destroy or EffectKind.Steal or EffectKind.Bounce or EffectKind.Exhaust or EffectKind.Freeze:
                    if (e.Target is TargetSpec.AllEnemy)
                        total += foe.Creatures.Sum(c => e.Kind == EffectKind.Destroy ? TargetPicker.CreatureValue(g, c) : TargetPicker.CreatureValue(g, c) * 0.35);
                    else if (chosen is { } t2) total += Math.Max(-2, TargetPicker.Score(g, me, source, e, t2));
                    break;
                case EffectKind.Sacrifice:
                    total -= me.Creatures.Where(c => c != source).Select(c => TargetPicker.CreatureValue(g, c)).DefaultIfEmpty(0).Min();
                    break;
                case EffectKind.Search: total += 4; break;
                case EffectKind.Ramp: total += me.Shards.Count < 8 ? 3.5 : 1; break;
                case EffectKind.GainShard:
                    total += me.Hand.Any(c => g.CostOf(me, c) > me.ReadyShards && g.CostOf(me, c) <= me.ReadyShards + n && g.IsAttuned(me, c)) ? 5 : 0;
                    break;
                case EffectKind.Copy:
                    total += chosen is { Card: not null } cc ? TargetPicker.CreatureValue(g, cc.Card) : 0;
                    break;
                case EffectKind.Grant or EffectKind.GrantTurn: total += 1.2; break;
                case EffectKind.Reanimate:
                {
                    var r = me.Graveyard.Where(c => c.Def.IsCreatureLike && c.Def.Cost <= e.A).OrderByDescending(c => c.Def.Cost).FirstOrDefault();
                    total += r is not null && me.Creatures.Count < Player.MaxCreatures ? 3 + r.Def.Cost * 0.9 : 0;
                    break;
                }
                case EffectKind.Recall:
                    total += me.Graveyard.Any(c => c.Def.IsCreatureLike && c.Def.Cost <= e.A) ? 3 : 0;
                    break;
                case EffectKind.Fight:
                    total += chosen is { } tf ? TargetPicker.Score(g, me, source, e, tf) : 0;
                    break;
                case EffectKind.Fog: break;
            }
        }
        return total;
    }

    // ------------------------------------------------------------------ attacking

    private static (bool kills, bool dies) Duel(Game g, Card att, Card blk)
    {
        int aAtk = g.EffAttack(att), bAtk = g.EffAttack(blk);
        int aHp = g.RemainingHealth(att), bHp = g.RemainingHealth(blk);
        bool aVenom = g.HasKw(att, Keyword.Venom), bVenom = g.HasKw(blk, Keyword.Venom);
        int toB = g.HasKw(blk, Keyword.Plated) ? Math.Max(0, aAtk - 1) : aAtk;
        int toA = g.HasKw(att, Keyword.Plated) ? Math.Max(0, bAtk - 1) : bAtk;
        bool aKills = toB >= bHp || (aVenom && toB > 0);
        bool bKills = toA >= aHp || (bVenom && toA > 0);
        bool aFirst = g.HasKw(att, Keyword.Quick) || g.HasKw(att, Keyword.Fury);
        bool bFirst = g.HasKw(blk, Keyword.Quick) || g.HasKw(blk, Keyword.Fury);
        if (aFirst && !bFirst && aKills) bKills = false;
        else if (bFirst && !aFirst && bKills) aKills = false;
        return (aKills, bKills);
    }

    private List<Card> ChooseAttackers(Game g, Player me)
    {
        var foe = g.OpponentOf(me);
        var cands = g.PossibleAttackers();
        if (cands.Count == 0) return [];
        var blockers = foe.Creatures.Where(c => !c.Exhausted).ToList();

        // Lethal check: enemy blocks the strongest blockable attackers.
        var ordered = cands.OrderByDescending(c => g.EffAttack(c)).ToList();
        int blocksLeft = blockers.Count;
        int dmg = 0;
        foreach (var a in ordered)
        {
            bool blockable = !g.HasKw(a, Keyword.Shade) && blockers.Any(b => CanBlockNow(g, b, a));
            if (blockable && blocksLeft > 0) { blocksLeft--; if (g.HasKw(a, Keyword.Pierce)) dmg += Math.Max(0, g.EffAttack(a) - 2); }
            else dmg += g.EffAttack(a) * (g.HasKw(a, Keyword.Fury) ? 2 : 1);
        }
        if (dmg >= foe.Life) return cands;

        double threat = foe.Creatures.Sum(c => g.EffAttack(c));
        bool defensive = me.Life <= threat * 0.8 + 2;
        var chosen = new List<Card>();
        foreach (var a in ordered)
        {
            var could = blockers.Where(b => CanBlockNow(g, b, a)).ToList();
            if (could.Count == 0 || g.HasKw(a, Keyword.Shade)) { chosen.Add(a); continue; }
            bool unsafeFree = false, tradeOk = true;
            foreach (var b in could)
            {
                var (kills, dies) = Duel(g, a, b);
                if (dies && !kills) unsafeFree = true;
                if (dies && kills && TargetPicker.CreatureValue(g, a) > TargetPicker.CreatureValue(g, b) * 1.15) tradeOk = false;
            }
            if (unsafeFree) continue;
            if (!tradeOk && (defensive || foe.Life > 10)) continue;
            // If every blocker could kill it and we are defending, keep it home.
            if (defensive && could.Any(b => Duel(g, a, b).dies)) continue;
            chosen.Add(a);
        }
        return chosen;
    }

    private static bool CanBlockNow(Game g, Card blocker, Card attacker)
    {
        if (g.HasKw(attacker, Keyword.Shade)) return false;
        if (g.HasKw(attacker, Keyword.Soar) && !(g.HasKw(blocker, Keyword.Soar) || g.HasKw(blocker, Keyword.Skyguard))) return false;
        return true;
    }

    // ------------------------------------------------------------------ blocking

    private GameAction DecideBlocks(Game g, Player me)
    {
        var attackers = g.Attackers.OrderByDescending(a => g.EffAttack(a)).ToList();
        var used = new HashSet<int>();
        var blocks = new List<BlockAssignment>();
        int incoming = attackers.Sum(a => g.EffAttack(a) * (g.HasKw(a, Keyword.Fury) ? 2 : 1));
        int life = me.Life;

        // Pass 1: good blocks (kill without dying, or favourable trades).
        foreach (var att in attackers)
        {
            Card? bestB = null; double bestScore = 0;
            foreach (var b in g.PossibleBlockers(att))
            {
                if (used.Contains(b.Id)) continue;
                var (kills, dies) = Duel(g, att, b);
                double aV = TargetPicker.CreatureValue(g, att), bV = TargetPicker.CreatureValue(g, b);
                double s = 0;
                if (kills && !dies) s = 10 + aV;
                else if (kills && dies && aV >= bV * 0.9) s = 4 + aV - bV;
                else if (!kills && !dies) s = 1.5 + g.EffAttack(att) * 0.3; // wall: absorbs damage
                if (s > bestScore) { bestScore = s; bestB = b; }
            }
            if (bestB is not null) { used.Add(bestB.Id); blocks.Add(new BlockAssignment(bestB.Id, att.Id)); incoming -= g.EffAttack(att); }
        }

        // Pass 2: chump block if we would be in lethal danger.
        foreach (var att in attackers)
        {
            if (life - incoming > 4) break;
            if (blocks.Any(b => b.AttackerId == att.Id)) continue;
            var chump = g.PossibleBlockers(att).Where(b => !used.Contains(b.Id))
                .OrderBy(b => TargetPicker.CreatureValue(g, b)).FirstOrDefault();
            if (chump is null) continue;
            used.Add(chump.Id); blocks.Add(new BlockAssignment(chump.Id, att.Id));
            incoming -= g.EffAttack(att);
        }
        return new DeclareBlocksAction(blocks);
    }

    // ------------------------------------------------------------------ reactions

    private GameAction DecideReaction(Game g, Player me)
    {
        double bestScore = 3.5; GameAction? best = null;
        double incoming = g.Attackers.Sum(a => g.EffAttack(a));
        foreach (var a in g.LegalActions())
        {
            if (a is not CastReactionAction r) continue;
            var card = g.FindCard(r.CardId)!;
            var ab = card.Def.Abilities.FirstOrDefault(x => x.Kind == AbilityKind.Triggered);
            if (ab is null) continue;
            double s = AbilityValue(g, me, card, ab, r.Target);
            // Fog-like effects are worth the damage they prevent.
            foreach (var e in ab.Effects.Where(e => e.Kind == EffectKind.Fog))
            {
                var t = g.FindCard(r.Target);
                if (t is not null) s += Math.Min(g.EffAttack(t), me.Life) * 0.8 + TargetPicker.CreatureValue(g, t) * 0.3;
            }
            foreach (var e in ab.Effects.Where(e => e.Kind is EffectKind.Summon or EffectKind.Boost))
                s += incoming >= 4 && me.Creatures.Any(c => !c.Exhausted) ? 1.5 : -2;
            if (me.Life <= incoming) s += 8;
            s += 0.2 * g.CostOf(me, card);
            if (s > bestScore) { bestScore = s; best = a; }
        }
        return best ?? new PassReactionAction();
    }
}

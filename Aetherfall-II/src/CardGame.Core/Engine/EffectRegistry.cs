namespace CardGame.Core;

/// <summary>Everything an effect needs while resolving.</summary>
public sealed class EffectContext(Game game, Card source, Player controller, Card? subject, AbilityDef ability)
{
    public Game Game { get; } = game;
    public Card Source { get; } = source;
    public Player Controller { get; } = controller;
    public Player Opponent => Game.OpponentOf(Controller);
    public Card? Subject { get; } = subject;
    public AbilityDef Ability { get; } = ability;
    public TargetRef? Chosen { get; set; }
}

/// <summary>Maps every <see cref="EffectKind"/> to its implementation. A test asserts the map is complete.</summary>
public static class EffectRegistry
{
    private delegate void Handler(EffectContext c, EffectDef e);

    private static readonly Dictionary<EffectKind, Handler> _handlers = new()
    {
        [EffectKind.Damage] = Damage,
        [EffectKind.Heal] = Heal,
        [EffectKind.Drain] = Drain,
        [EffectKind.Draw] = Draw,
        [EffectKind.Discard] = Discard,
        [EffectKind.Mill] = Mill,
        [EffectKind.Summon] = Summon,
        [EffectKind.Buff] = (c, e) => ForEachCard(c, e, t => { var (a, b) = Pair(c, e); t.BonusAtk += a; t.BonusHp += b; }),
        [EffectKind.Boost] = (c, e) => ForEachCard(c, e, t => { var (a, b) = Pair(c, e); t.TurnAtk += a; t.TurnHp += b; }),
        [EffectKind.Destroy] = (c, e) => ForEachCard(c, e, t => c.Game.Destroy(t)),
        [EffectKind.Bounce] = (c, e) => ForEachCard(c, e, t => c.Game.Bounce(t)),
        [EffectKind.Search] = Search,
        [EffectKind.GainShard] = (c, e) => c.Controller.TempShards += Amount(c, e),
        [EffectKind.Ramp] = Ramp,
        [EffectKind.Copy] = (c, e) => ForEachCard(c, e, t => { if (t.Zone == Zone.Battlefield) c.Game.CopyCreature(t, c.Controller); }),
        [EffectKind.Grant] = (c, e) => ForEachCard(c, e, t => t.GrantedKw |= e.Kw),
        [EffectKind.GrantTurn] = (c, e) => ForEachCard(c, e, t => t.TurnKw |= e.Kw),
        [EffectKind.Exhaust] = (c, e) => ForEachCard(c, e, t => t.Exhausted = true),
        [EffectKind.Freeze] = (c, e) => ForEachCard(c, e, t => { t.Exhausted = true; t.Frozen = true; }),
        [EffectKind.Reanimate] = Reanimate,
        [EffectKind.Recall] = Recall,
        [EffectKind.Sacrifice] = (c, e) => ForEachCard(c, e, t => c.Game.Destroy(t, sacrifice: true)),
        [EffectKind.Fight] = Fight,
        [EffectKind.Steal] = (c, e) => ForEachCard(c, e, t => c.Game.StealCreature(t, c.Controller)),
        [EffectKind.Fog] = (c, e) => ForEachCard(c, e, t => c.Game.RemoveFromCombat(t)),
        // Static kinds are evaluated continuously by the engine (Game.Stats); they never "execute".
        [EffectKind.Aura] = (_, _) => { },
        [EffectKind.AuraKw] = (_, _) => { },
        [EffectKind.CostMod] = (_, _) => { },
    };

    public static bool IsImplemented(EffectKind kind) => _handlers.ContainsKey(kind);

    public static void Execute(EffectContext ctx, EffectDef e)
    {
        if (ctx.Game.IsOver) return;
        _handlers[e.Kind](ctx, e);
    }

    // ------------------------------------------------------------------ helpers

    private static int Amount(EffectContext c, EffectDef e) => e.A * c.Game.ScaleCount(e.Scale, c.Source);

    private static (int, int) Pair(EffectContext c, EffectDef e)
    {
        int k = c.Game.ScaleCount(e.Scale, c.Source);
        return (e.A * k, e.B * k);
    }

    /// <summary>Resolves the target spec of an effect into concrete targets.</summary>
    public static List<TargetRef> Targets(EffectContext c, EffectDef e)
    {
        var g = c.Game;
        var res = new List<TargetRef>();
        var me = c.Controller; var foe = c.Opponent;
        switch (e.Target)
        {
            case TargetSpec.Self: res.Add(TargetRef.Of(c.Source)); break;
            case TargetSpec.Owner: res.Add(TargetRef.Of(me)); break;
            case TargetSpec.Opponent: res.Add(TargetRef.Of(foe)); break;
            case TargetSpec.Trigger: if (c.Subject is not null) res.Add(TargetRef.Of(c.Subject)); break;
            case TargetSpec.AllAlly: res.AddRange(me.Creatures.Select(TargetRef.Of)); break;
            case TargetSpec.AllyOthers: res.AddRange(me.Creatures.Where(x => x != c.Source).Select(TargetRef.Of)); break;
            case TargetSpec.AllEnemy: res.AddRange(foe.Creatures.Select(TargetRef.Of)); break;
            case TargetSpec.AllOther: res.AddRange(g.AllCreatures.Where(x => x != c.Source).Select(TargetRef.Of)); break;
            case TargetSpec.All: res.AddRange(g.AllCreatures.Select(TargetRef.Of)); break;
            case TargetSpec.RandomEnemy: if (foe.Creatures.Count > 0) res.Add(TargetRef.Of(g.Rng.Pick(foe.Creatures))); break;
            case TargetSpec.RandomAlly:
                var allies = me.Creatures.Where(x => x != c.Source).ToList();
                if (allies.Count > 0) res.Add(TargetRef.Of(g.Rng.Pick(allies)));
                break;
            default:
                if (c.Chosen is { } ch) res.Add(ch);
                break;
        }
        return res;
    }

    private static void ForEachCard(EffectContext c, EffectDef e, Action<Card> act)
    {
        foreach (var t in Targets(c, e))
        {
            if (c.Game.IsOver) return;
            if (t.Card is { } card) act(card);
        }
    }

    // ------------------------------------------------------------------ handlers

    private static void Damage(EffectContext c, EffectDef e)
    {
        int n = Amount(c, e);
        foreach (var t in Targets(c, e))
        {
            if (c.Game.IsOver) return;
            if (t.Card is { } card) c.Game.DealDamage(c.Source, card, n);
            else c.Game.DamageHero(c.Source, t.Hero!, n);
        }
    }

    private static void Heal(EffectContext c, EffectDef e)
    {
        int n = Amount(c, e);
        foreach (var t in Targets(c, e))
        {
            if (t.Card is { } card) c.Game.HealCard(card, n);
            else c.Game.HealPlayer(t.Hero!, n);
        }
    }

    private static void Drain(EffectContext c, EffectDef e)
    {
        int n = Amount(c, e);
        foreach (var t in Targets(c, e))
        {
            int dealt = t.Card is { } card ? c.Game.DealDamage(c.Source, card, n) : c.Game.DamageHero(c.Source, t.Hero!, n);
            c.Game.HealPlayer(c.Controller, dealt);
        }
    }

    private static void Draw(EffectContext c, EffectDef e)
    {
        int n = Amount(c, e);
        foreach (var t in Targets(c, e)) if (t.Hero is { } h) c.Game.DrawCards(h, n);
    }

    private static void Discard(EffectContext c, EffectDef e)
    {
        int n = Amount(c, e);
        var g = c.Game;
        foreach (var t in Targets(c, e))
        {
            if (t.Hero is not { } h) continue;
            for (int i = 0; i < n && h.Hand.Count > 0; i++)
            {
                var card = g.Rng.Pick(h.Hand);
                h.Hand.Remove(card);
                card.Zone = Zone.Graveyard; h.Graveyard.Add(card);
                g.AddLog(h.Index, $"{h.Name} discards {card.Name}.");
            }
        }
    }

    private static void Mill(EffectContext c, EffectDef e)
    {
        int n = Amount(c, e);
        foreach (var t in Targets(c, e))
        {
            if (t.Hero is not { } h) continue;
            for (int i = 0; i < n && h.Deck.Count > 0; i++)
            {
                var card = h.Deck[^1];
                h.Deck.RemoveAt(h.Deck.Count - 1);
                card.Zone = Zone.Graveyard; h.Graveyard.Add(card);
            }
            c.Game.AddLog(h.Index, $"{h.Name} {c.Game.Verb(h, "mill")} {n}.");
        }
    }

    private static void Summon(EffectContext c, EffectDef e)
    {
        foreach (var t in Targets(c, e))
        {
            if (t.Hero is not { } h) continue;
            for (int i = 0; i < e.A; i++) c.Game.SummonToken(e.Arg, h);
        }
    }

    private static void Search(EffectContext c, EffectDef e)
    {
        var p = c.Controller;
        var g = c.Game;
        var matches = p.Deck.Where(x => x.Def.Cost <= e.A && e.Arg switch
        {
            "Any" => true,
            "Faction" => x.Def.Faction == c.Source.Def.Faction,
            var s => x.Def.Type.ToString() == s,
        }).ToList();
        if (matches.Count == 0) { g.Rng.Shuffle(p.Deck); return; }
        var pick = g.Rng.Pick(matches);
        p.Deck.Remove(pick);
        g.Rng.Shuffle(p.Deck);
        if (p.Hand.Count >= Player.MaxHand) { pick.Zone = Zone.Graveyard; p.Graveyard.Add(pick); }
        else { pick.Zone = Zone.Hand; p.Hand.Add(pick); }
        g.AddLog(p.Index, $"{p.Name} searches their deck.");
    }

    private static void Ramp(EffectContext c, EffectDef e)
    {
        var p = c.Controller;
        int n = Amount(c, e);
        for (int i = 0; i < n && p.Deck.Count > 0 && p.Shards.Count < Player.MaxShards; i++)
        {
            var card = p.Deck[^1];
            p.Deck.RemoveAt(p.Deck.Count - 1);
            card.Zone = Zone.Shard; card.ShardSpent = false;
            p.Shards.Add(card);
        }
        c.Game.AddLog(p.Index, $"{p.Name} {c.Game.Verb(p, "attach")} shards from the deck.");
    }

    private static Card? BestInGrave(EffectContext c, int maxCost) =>
        c.Controller.Graveyard.Where(x => x.Def.IsCreatureLike && x.Def.Cost <= maxCost)
            .OrderByDescending(x => x.Def.Cost).ThenBy(x => x.Id).FirstOrDefault();

    private static void Reanimate(EffectContext c, EffectDef e)
    {
        var p = c.Controller;
        if (p.Creatures.Count >= Player.MaxCreatures) return;
        var card = BestInGrave(c, e.A);
        if (card is null) return;
        p.Graveyard.Remove(card);
        c.Game.AddLog(p.Index, $"{card.Name} returns from the graveyard.");
        c.Game.EnterPlay(card, p);
    }

    private static void Recall(EffectContext c, EffectDef e)
    {
        var p = c.Controller;
        var card = BestInGrave(c, e.A);
        if (card is null || p.Hand.Count >= Player.MaxHand) return;
        p.Graveyard.Remove(card);
        card.Zone = Zone.Hand; p.Hand.Add(card);
        c.Game.AddLog(p.Index, $"{p.Name} {c.Game.Verb(p, "return")} {card.Name} to hand.");
    }

    private static void Fight(EffectContext c, EffectDef e)
    {
        var g = c.Game;
        if (c.Source.Zone != Zone.Battlefield) return;
        foreach (var t in Targets(c, e))
        {
            if (t.Card is not { } foe || foe.Zone != Zone.Battlefield) continue;
            int a = g.EffAttack(c.Source), b = g.EffAttack(foe);
            g.DealDamage(c.Source, foe, a);
            g.DealDamage(foe, c.Source, b);
        }
    }
}

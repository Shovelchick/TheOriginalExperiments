namespace CardGame.Core;

public sealed partial class Game
{
    /// <summary>Creatures currently attacking (the active player's).</summary>
    public List<Card> Attackers { get; } = [];
    /// <summary>Attacker id → ordered list of blockers.</summary>
    public Dictionary<int, List<Card>> Blocks { get; } = [];
    private readonly HashSet<int> _blockedAttackers = [];

    public bool WasBlocked(Card attacker) => _blockedAttackers.Contains(attacker.Id);

    // ---------------------------------------------------------------- attackers

    public List<Card> PossibleAttackers() => Phase == Phase.Main && !Active.CombatDone
        ? Active.Creatures.Where(CanAttack).ToList()
        : [];

    private ActionResult DoDeclareAttackers(DeclareAttackersAction a)
    {
        if (Phase != Phase.Main) return ActionResult.Fail("Not in main phase");
        var p = Active;
        if (p.CombatDone) return ActionResult.Fail("Already attacked this turn");
        var chosen = new List<Card>();
        foreach (var id in a.AttackerIds.Distinct())
        {
            var c = p.Creatures.FirstOrDefault(x => x.Id == id);
            if (c is null || !CanAttack(c)) return ActionResult.Fail("Illegal attacker");
            chosen.Add(c);
        }
        p.CombatDone = true;
        if (chosen.Count == 0) return ActionResult.Success;

        Attackers.Clear(); Blocks.Clear(); _blockedAttackers.Clear();
        foreach (var c in chosen) { c.Exhausted = true; c.IsAttacking = true; Attackers.Add(c); }
        AddLog(p.Index, $"{p.Name} {Verb(p, "attack")} with {string.Join(", ", chosen.Select(c => c.Name))}.");
        foreach (var c in chosen) Emit(Trigger.OnAttack, c, p);
        ResolveAll();
        if (IsOver) return ActionResult.Success;
        Attackers.RemoveAll(c => c.Zone != Zone.Battlefield);
        if (Attackers.Count == 0) { EndCombat(); return ActionResult.Success; }

        if (DefenderCanReact()) Phase = Phase.Reaction;
        else EnterBlockPhase();
        return ActionResult.Success;
    }

    private bool DefenderCanReact() =>
        Defender.Hand.Any(c => c.Def.Type == CardType.Reaction && ReactionBlock(Defender, c) is null);

    // ---------------------------------------------------------------- reactions

    private ActionResult DoReaction(CastReactionAction a)
    {
        if (Phase != Phase.Reaction) return ActionResult.Fail("No reaction window");
        var p = Defender;
        var c = p.Hand.FirstOrDefault(x => x.Id == a.CardId && x.Def.Type == CardType.Reaction);
        if (c is null) return ActionResult.Fail("Not a reaction in hand");
        var why = ReactionBlock(p, c);
        if (why is not null) return ActionResult.Fail(why);
        var r = Cast(p, c, a.Target);
        if (!r.Ok || IsOver) return r;
        Attackers.RemoveAll(x => x.Zone != Zone.Battlefield);
        if (Attackers.Count == 0) { EndCombat(); return r; }
        if (!DefenderCanReact()) EnterBlockPhase();
        return r;
    }

    private ActionResult DoPassReaction()
    {
        if (Phase != Phase.Reaction) return ActionResult.Fail("No reaction window");
        EnterBlockPhase();
        return ActionResult.Success;
    }

    // ---------------------------------------------------------------- blockers

    public bool CanBlock(Card blocker, Card attacker)
    {
        if (blocker.Zone != Zone.Battlefield || blocker.Controller != Defender || blocker.Exhausted) return false;
        if (attacker.Zone != Zone.Battlefield || !Attackers.Contains(attacker)) return false;
        if (HasKw(attacker, Keyword.Shade)) return false;
        if (HasKw(attacker, Keyword.Soar) && !(HasKw(blocker, Keyword.Soar) || HasKw(blocker, Keyword.Skyguard))) return false;
        return true;
    }

    public List<Card> PossibleBlockers(Card attacker) => Defender.Creatures.Where(b => CanBlock(b, attacker)).ToList();

    private void EnterBlockPhase()
    {
        Attackers.RemoveAll(c => c.Zone != Zone.Battlefield);
        if (Attackers.Count == 0) { EndCombat(); return; }
        if (Attackers.Any(a => PossibleBlockers(a).Count > 0)) Phase = Phase.Block;
        else ResolveCombatDamage();
    }

    private ActionResult DoDeclareBlocks(DeclareBlocksAction a)
    {
        if (Phase != Phase.Block) return ActionResult.Fail("Not in block phase");
        var used = new HashSet<int>();
        var map = new Dictionary<int, List<Card>>();
        foreach (var b in a.Blocks)
        {
            var blocker = Defender.Creatures.FirstOrDefault(x => x.Id == b.BlockerId);
            var attacker = Attackers.FirstOrDefault(x => x.Id == b.AttackerId);
            if (blocker is null || attacker is null || !CanBlock(blocker, attacker)) return ActionResult.Fail("Illegal block");
            if (!used.Add(blocker.Id)) return ActionResult.Fail("Creature blocks twice");
            if (!map.TryGetValue(attacker.Id, out var list)) map[attacker.Id] = list = [];
            list.Add(blocker);
        }
        foreach (var (aid, list) in map)
        {
            Blocks[aid] = list;
            _blockedAttackers.Add(aid);
            var att = Attackers.First(x => x.Id == aid);
            AddLog(Defender.Index, $"{string.Join(" & ", list.Select(x => x.Name))} block{(list.Count == 1 ? "s" : "")} {att.Name}.");
        }
        foreach (var (_, list) in map) foreach (var b in list) Emit(Trigger.OnBlock, b, Defender);
        ResolveAll();
        if (IsOver) return ActionResult.Success;
        ResolveCombatDamage();
        return ActionResult.Success;
    }

    // ---------------------------------------------------------------- damage

    private bool Participates(Card c, bool firstStep)
    {
        if (HasKw(c, Keyword.Fury)) return true;
        return HasKw(c, Keyword.Quick) ? firstStep : !firstStep;
    }

    private void ResolveCombatDamage()
    {
        Phase = Phase.Main;
        DamageStep(true);
        if (!IsOver) DamageStep(false);
        if (!IsOver) EndCombat();
    }

    private void DamageStep(bool first)
    {
        var jobs = new List<(Card src, Card? card, Player? hero, int amount)>();
        foreach (var att in Attackers.ToList())
        {
            if (att.Zone != Zone.Battlefield) continue;
            var blockers = Blocks.TryGetValue(att.Id, out var bl) ? bl.Where(x => x.Zone == Zone.Battlefield).ToList() : [];
            bool pierce = HasKw(att, Keyword.Pierce);

            if (Participates(att, first))
            {
                int atk = EffAttack(att);
                if (!WasBlocked(att)) jobs.Add((att, null, Defender, atk));
                else if (blockers.Count == 0) { if (pierce) jobs.Add((att, null, Defender, atk)); }
                else
                {
                    int remaining = atk;
                    for (int i = 0; i < blockers.Count && remaining > 0; i++)
                    {
                        var b = blockers[i];
                        int need = HasKw(att, Keyword.Venom) ? 1 : Math.Max(1, RemainingHealth(b) + (HasKw(b, Keyword.Plated) ? 1 : 0));
                        bool last = i == blockers.Count - 1;
                        int give = last && !pierce ? remaining : Math.Min(remaining, need);
                        jobs.Add((att, b, null, give));
                        remaining -= give;
                    }
                    if (pierce && remaining > 0) jobs.Add((att, null, Defender, remaining));
                }
            }
            if (att.Zone != Zone.Battlefield) continue;
            foreach (var b in blockers)
                if (Participates(b, first)) jobs.Add((b, att, null, EffAttack(b)));
        }
        // Apply simultaneously.
        foreach (var (src, card, hero, amount) in jobs)
        {
            if (IsOver) return;
            if (card is not null) DealDamage(src, card, amount);
            else DamageHero(src, hero!, amount, combat: true);
        }
        ResolveAll();
    }

    private void EndCombat()
    {
        foreach (var a in Attackers) a.IsAttacking = false;
        Attackers.Clear();
        Blocks.Clear();
        _blockedAttackers.Clear();
        if (!IsOver) Phase = Phase.Main;
    }
}

namespace CardGame.Core;

public sealed partial class Game
{
    /// <summary>Why a hand card cannot be played right now (null if it can).</summary>
    public string? WhyNotPlayable(Player p, Card c)
    {
        if (c.Zone != Zone.Hand || c.Controller != p) return "Not in hand";
        if (c.Def.Type == CardType.Reaction)
            return Phase == Phase.Reaction && p == Defender ? ReactionBlock(p, c) : "Reactions are cast when you are attacked";
        if (Phase != Phase.Main || p != Active) return "Not your main phase";
        if (!IsAttuned(p, c)) return $"Needs {Attunement(c)} {c.Def.Faction.Title()} shard(s)";
        if (p.ReadyShards < CostOf(p, c)) return "Not enough shards";
        if (c.Def.IsCreatureLike && p.Creatures.Count >= Player.MaxCreatures) return "Battlefield is full";
        return null;
    }

    private string? ReactionBlock(Player p, Card c)
    {
        if (!IsAttuned(p, c)) return $"Needs {Attunement(c)} {c.Def.Faction.Title()} shard(s)";
        if (p.ReadyShards < CostOf(p, c)) return "Not enough shards";
        var spec = c.Def.PlayTarget;
        if (spec == TargetSpec.Attacking && LegalTargets(spec, p, c).Count == 0) return "No attacking target";
        return null;
    }

    public List<TargetRef> PlayTargets(Player p, Card c)
    {
        var spec = c.Def.PlayTarget;
        return spec == TargetSpec.None ? [] : LegalTargets(spec, p, c);
    }

    private ActionResult DoPlay(PlayCardAction a)
    {
        var p = Active;
        if (Phase != Phase.Main) return ActionResult.Fail("Not in main phase");
        var c = p.Hand.FirstOrDefault(x => x.Id == a.CardId);
        if (c is null) return ActionResult.Fail("Card not in hand");
        var why = WhyNotPlayable(p, c);
        if (why is not null) return ActionResult.Fail(why);
        return Cast(p, c, a.Target);
    }

    private ActionResult Cast(Player p, Card c, int target)
    {
        var spec = c.Def.PlayTarget;
        int chosen = GameAction.NoTarget;
        if (spec != TargetSpec.None)
        {
            var legal = LegalTargets(spec, p, c);
            if (legal.Count > 0)
            {
                if (!legal.Any(t => t.Id == target)) return ActionResult.Fail("Invalid or missing target");
                chosen = target;
            }
        }
        Pay(p, CostOf(p, c));
        p.Hand.Remove(c);
        if (c.Def.Overload > 0) p.OverloadNext += c.Def.Overload;
        AddLog(p.Index, $"{p.Name} {Verb(p, "play")} {c.Name}.");

        if (c.Def.IsInstant)
        {
            c.Zone = Zone.Graveyard;
            p.Graveyard.Add(c);
            if (c.Def.Type == CardType.Spell) Emit(Trigger.OnCast, c, p);
            Emit(Trigger.OnPlay, c, p, chosen);
        }
        else
        {
            EnterPlay(c, p, chosen);
        }
        ResolveAll();
        return ActionResult.Success;
    }

    // ---------------------------------------------------------------- activated abilities

    public string? WhyNotActivatable(Player p, Card perm, int abilityIndex)
    {
        if (Phase != Phase.Main || p != Active) return "Not your main phase";
        if (!InPlay(perm) || perm.Controller != p) return "Not in play";
        if (abilityIndex < 0 || abilityIndex >= perm.Def.Abilities.Count) return "No such ability";
        var ab = perm.Def.Abilities[abilityIndex];
        if (ab.Kind != AbilityKind.Activated) return "Not an activated ability";
        if (!CheckCondition(ab.Condition, perm, null)) return "Condition not met";
        if (ab.Exhaust)
        {
            if (perm.Exhausted) return "Already exhausted";
            if (perm.Zone == Zone.Battlefield && perm.EnteredTurn == TurnNumber && !HasKw(perm, Keyword.Swift)) return "Summoning sickness";
        }
        if (ab.Once && perm.ActivatedThisTurn) return "Already used this turn";
        if (p.ReadyShards < ab.Cost) return "Not enough shards";
        return null;
    }

    private ActionResult DoActivate(ActivateAction a)
    {
        var p = Active;
        if (Phase != Phase.Main) return ActionResult.Fail("Not in main phase");
        var perm = p.Permanents.FirstOrDefault(x => x.Id == a.CardId);
        if (perm is null) return ActionResult.Fail("No such permanent");
        var why = WhyNotActivatable(p, perm, a.AbilityIndex);
        if (why is not null) return ActionResult.Fail(why);
        var ab = perm.Def.Abilities[a.AbilityIndex];
        int chosen = GameAction.NoTarget;
        var spec = ab.ChosenTarget;
        if (spec != TargetSpec.None)
        {
            var legal = LegalTargets(spec, p, perm);
            if (legal.Count == 0) return ActionResult.Fail("No legal target");
            if (!legal.Any(t => t.Id == a.Target)) return ActionResult.Fail("Invalid or missing target");
            chosen = a.Target;
        }
        Pay(p, ab.Cost);
        if (ab.Exhaust) perm.Exhausted = true;
        if (ab.Once) perm.ActivatedThisTurn = true;
        AddLog(p.Index, $"{p.Name} activates {perm.Name}.");
        Enqueue(perm, ab, null, chosen);
        ResolveAll();
        return ActionResult.Success;
    }

    // ---------------------------------------------------------------- misc effects

    internal void StealCreature(Card c, Player newController)
    {
        if (c.Zone != Zone.Battlefield || c.Controller == newController) return;
        if (newController.Creatures.Count >= Player.MaxCreatures) return;
        c.Controller.Creatures.Remove(c);
        Attackers.Remove(c);
        c.Controller = newController;
        c.EnteredTurn = TurnNumber;
        c.IsAttacking = false;
        newController.Creatures.Add(c);
        AddLog(newController.Index, $"{newController.Name} takes control of {c.Name}.");
    }

    internal void RemoveFromCombat(Card c)
    {
        if (Attackers.Remove(c)) { c.IsAttacking = false; Blocks.Remove(c.Id); }
    }
}

namespace CardGame.Core;

public sealed partial class Game
{
    // ---------------------------------------------------------------- targeting

    private bool Protected(Card c, Player byPlayer) => c.Controller != byPlayer && HasKw(c, Keyword.Veil);

    /// <summary>All legal chosen targets for a spec, from the point of view of <paramref name="me"/>.</summary>
    public List<TargetRef> LegalTargets(TargetSpec spec, Player me, Card? source)
    {
        var foe = OpponentOf(me);
        var res = new List<TargetRef>();
        void AddCreatures(IEnumerable<Card> cs) { foreach (var c in cs) if (!Protected(c, me)) res.Add(TargetRef.Of(c)); }
        switch (spec)
        {
            case TargetSpec.Any:
                AddCreatures(me.Creatures); AddCreatures(foe.Creatures);
                res.Add(TargetRef.Of(me)); res.Add(TargetRef.Of(foe));
                break;
            case TargetSpec.EnemyAny:
                AddCreatures(foe.Creatures); res.Add(TargetRef.Of(foe));
                break;
            case TargetSpec.Enemy: AddCreatures(foe.Creatures); break;
            case TargetSpec.Ally: AddCreatures(me.Creatures); break;
            case TargetSpec.AnyCreature: AddCreatures(me.Creatures); AddCreatures(foe.Creatures); break;
            case TargetSpec.Relic:
                foreach (var r in foe.Relics) res.Add(TargetRef.Of(r));
                break;
            case TargetSpec.Attacking:
                AddCreatures(Attackers.Where(a => a.Controller == foe && a.Zone == Zone.Battlefield));
                break;
        }
        return res;
    }

    // ---------------------------------------------------------------- damage & healing

    /// <summary>Deals damage to a creature. Returns the damage actually dealt after Plated.</summary>
    internal int DealDamage(Card? source, Card target, int amount)
    {
        if (amount <= 0 || target.Zone != Zone.Battlefield) return 0;
        if (HasKw(target, Keyword.Plated)) amount = Math.Max(0, amount - 1);
        if (amount == 0) return 0;
        if (HasKw(target, Keyword.Barrier) && !target.BarrierUsed)
        {
            target.BarrierUsed = true;
            AddLog(target.Controller.Index, $"{target.Name}'s barrier absorbs the damage.");
            return 0;
        }
        target.Damage += amount;
        if (source is not null)
        {
            if (HasKw(source, Keyword.Venom)) target.DeathTouched = true;
            if (HasKw(source, Keyword.Lifebond)) HealPlayer(source.Controller, amount);
        }
        Emit(Trigger.OnDamaged, target, null);
        return amount;
    }

    internal int DamageHero(Card? source, Player hero, int amount, bool combat = false)
    {
        if (amount <= 0 || IsOver) return 0;
        hero.Life -= amount;
        AddLog(hero.Index, $"{hero.Name} takes {amount} damage ({hero.Life} left).");
        if (source is not null)
        {
            if (HasKw(source, Keyword.Lifebond)) HealPlayer(source.Controller, amount);
            if (combat) Emit(Trigger.OnHit, source, null);
        }
        CheckHeroes();
        return amount;
    }

    internal void HealPlayer(Player p, int amount)
    {
        if (amount <= 0) return;
        p.Life += amount;
    }

    internal void HealCard(Card c, int amount)
    {
        if (amount <= 0) return;
        c.Damage = Math.Max(0, c.Damage - amount);
    }

    // ---------------------------------------------------------------- zone changes

    private void RemoveFromPlay(Card c)
    {
        var owner = c.Controller;
        owner.Creatures.Remove(c);
        owner.Relics.Remove(c);
        if (owner.Location == c) owner.Location = null;
        Attackers.Remove(c);
        foreach (var kv in Blocks) kv.Value.Remove(c);
        Blocks.Remove(c.Id);
    }

    /// <summary>Destroy a permanent. Sacrifice bypasses Regrow.</summary>
    internal void Destroy(Card c, bool sacrifice = false)
    {
        if (!InPlay(c)) return;
        if (!sacrifice && c.Zone == Zone.Battlefield && HasKw(c, Keyword.Regrow) && !c.RegrowUsed && EffHealth(c) > 0)
        {
            c.RegrowUsed = true; c.Damage = 0; c.DeathTouched = false; c.Exhausted = true;
            AddLog(c.Controller.Index, $"{c.Name} regrows.");
            return;
        }
        var controller = c.Controller;
        bool wasCreature = c.Zone == Zone.Battlefield;
        RemoveFromPlay(c);
        AddLog(controller.Index, $"{c.Name} {(sacrifice ? "is sacrificed" : "is destroyed")}.");
        // Queue triggers while Controller is still correct.
        Emit(Trigger.OnDeath, c, null);
        if (wasCreature)
        {
            Emit(Trigger.AllyDies, c, null);
            Emit(Trigger.EnemyDies, c, null);
        }
        if (c.IsToken) c.Zone = Zone.Gone;
        else { c.Zone = Zone.Graveyard; c.Owner.Graveyard.Add(c); }
        c.IsAttacking = false;
        // Reset after triggers are queued (triggers capture controller at queue time).
        c.BonusAtk = c.BonusHp = c.TurnAtk = c.TurnHp = c.Damage = 0;
        c.GrantedKw = c.TurnKw = Keyword.None;
        c.Exhausted = c.Frozen = c.RegrowUsed = c.DeathTouched = c.BarrierUsed = false;
        c.Controller = c.Owner;
    }

    internal void Bounce(Card c)
    {
        if (!InPlay(c)) return;
        RemoveFromPlay(c);
        AddLog(c.Controller.Index, $"{c.Name} returns to hand.");
        var owner = c.Owner;
        c.ResetRuntime();
        if (c.IsToken) { c.Zone = Zone.Gone; return; }
        if (owner.Hand.Count >= Player.MaxHand) { c.Zone = Zone.Graveyard; owner.Graveyard.Add(c); }
        else { c.Zone = Zone.Hand; owner.Hand.Add(c); }
    }

    /// <summary>Puts a creature, relic or location into play under <paramref name="p"/>'s control and fires arrival triggers.</summary>
    internal void EnterPlay(Card c, Player p, int target = GameAction.NoTarget)
    {
        c.ResetRuntime();
        c.Controller = p;
        c.EnteredTurn = TurnNumber;
        switch (c.Def.Type)
        {
            case CardType.Creature or CardType.Champion:
                if (c.Def.Type == CardType.Champion)
                    foreach (var old in p.Creatures.Where(x => x.Def.Type == CardType.Champion).ToList())
                        Destroy(old, sacrifice: true);
                c.Zone = Zone.Battlefield;
                p.Creatures.Add(c);
                break;
            case CardType.Relic:
                if (p.Relics.Count >= Player.MaxRelics) Destroy(p.Relics[0], sacrifice: true);
                c.Zone = Zone.Relics;
                p.Relics.Add(c);
                break;
            case CardType.Location:
                if (p.Location is not null) Destroy(p.Location, sacrifice: true);
                c.Zone = Zone.Location;
                p.Location = c;
                break;
        }
        Emit(Trigger.OnPlay, c, p, target);
        if (c.Def.IsCreatureLike) Emit(Trigger.AllyEnters, c, p);
    }

    /// <summary>Summons a fresh token under <paramref name="p"/>'s control (if there is room).</summary>
    internal Card? SummonToken(string tokenId, Player p)
    {
        if (p.Creatures.Count >= Player.MaxCreatures) return null;
        var c = NewCard(Db.Get(tokenId), p);
        EnterPlay(c, p);
        AddLog(p.Index, $"{p.Name} summons {c.Name}.");
        return c;
    }

    internal Card? CopyCreature(Card original, Player p)
    {
        if (p.Creatures.Count >= Player.MaxCreatures) return null;
        var c = NewCard(original.Def, p);
        c.IsCopy = true;
        EnterPlay(c, p);
        AddLog(p.Index, $"{p.Name} creates a copy of {c.Name}.");
        return c;
    }
}

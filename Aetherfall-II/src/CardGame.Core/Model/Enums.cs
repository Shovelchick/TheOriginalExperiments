namespace CardGame.Core;

/// <summary>The six factions of Aetherfall II plus unaligned cards.</summary>
public enum Faction { Unbound, Cinderborn, Tidecallers, Thornwild, Gravesong, Sunforged, Riftborn }

public enum CardType { Creature, Champion, Spell, Reaction, Relic, Location }

public enum Rarity { Common, Uncommon, Rare, Mythic }

/// <summary>Combat and targeting keywords. Every keyword is implemented by the engine.</summary>
[Flags]
public enum Keyword
{
    None = 0,
    /// <summary>Can attack the turn it arrives.</summary>
    Swift = 1 << 0,
    /// <summary>Can only be blocked by Soar or Skyguard creatures.</summary>
    Soar = 1 << 1,
    /// <summary>Can block Soar creatures.</summary>
    Skyguard = 1 << 2,
    /// <summary>Excess combat damage tramples over to the defending hero.</summary>
    Pierce = 1 << 3,
    /// <summary>Damage dealt heals its controller by the same amount.</summary>
    Lifebond = 1 << 4,
    /// <summary>Cannot be targeted by enemy spells or abilities.</summary>
    Veil = 1 << 5,
    /// <summary>Any damage dealt to a creature destroys it.</summary>
    Venom = 1 << 6,
    /// <summary>The first time it would be destroyed each turn, it survives fully healed and exhausted.</summary>
    Regrow = 1 << 7,
    /// <summary>Takes 1 less damage from every source.</summary>
    Plated = 1 << 8,
    /// <summary>Deals combat damage before creatures without Quick or Fury.</summary>
    Quick = 1 << 9,
    /// <summary>Deals combat damage in both damage steps.</summary>
    Fury = 1 << 10,
    /// <summary>Cannot be blocked.</summary>
    Shade = 1 << 11,
    /// <summary>The first damage it would take each turn is prevented.</summary>
    Barrier = 1 << 12,
}

public enum Trigger
{
    /// <summary>Not a triggered ability (static / activated / spell effect on play).</summary>
    None,
    OnPlay, OnDeath, StartTurn, EndTurn, OnAttack, OnDamaged, OnBlock, OnHit,
    AllyEnters, AllyDies, EnemyDies, OnCast,
    /// <summary>Whenever its controller attaches a shard.</summary>
    Resonate,
}

public enum AbilityKind { Triggered, Activated, Static }

public enum EffectKind
{
    Damage, Heal, Draw, Discard, Summon, Buff, Boost, Destroy, Bounce, Search, GainShard, Ramp,
    Copy, Grant, GrantTurn, Exhaust, Freeze, Reanimate, Recall, Mill, Sacrifice, Fight, Steal, Drain,
    Fog,
    // Static-only effects
    Aura, AuraKw, CostMod,
}

public enum TargetSpec
{
    None,
    // Non-targeted
    Self, Owner, Opponent, Trigger,
    AllAlly, AllyOthers, AllEnemy, AllOther, All, RandomEnemy, RandomAlly,
    // Chosen by the controller
    Any,          // any creature or hero
    EnemyAny,     // enemy creature or enemy hero
    Enemy,        // enemy creature
    Ally,         // friendly creature
    AnyCreature,  // any creature
    Relic,        // enemy relic
    Attacking,    // attacking enemy creature (reactions)
}

public enum CondKind { None, Allies, Foes, Hand, Shards, Life, FoeLife, Grave, FactionAllies, MyTurn, TheirTurn, Damaged }

public enum CompareOp { Ge, Le }

public enum Scale { None, Allies, Foes, Hand, Grave, Shards, Atk }

public enum Phase { Mulligan, Main, Reaction, Block, GameOver }

public static class FactionInfo
{
    public static string Title(this Faction f) => f switch
    {
        Faction.Cinderborn => "Cinderborn",
        Faction.Tidecallers => "Tidecallers",
        Faction.Thornwild => "Thornwild",
        Faction.Gravesong => "Gravesong",
        Faction.Sunforged => "Sunforged",
        Faction.Riftborn => "Riftborn",
        _ => "Unbound",
    };

    public static string Motto(this Faction f) => f switch
    {
        Faction.Cinderborn => "Burn bright, burn fast.",
        Faction.Tidecallers => "Patience drowns the hasty.",
        Faction.Thornwild => "The forest always grows back.",
        Faction.Gravesong => "Death is only a verse.",
        Faction.Sunforged => "Stand together, shine together.",
        Faction.Riftborn => "We were inside all along.",
        _ => "Owe nothing. Answer to no one.",
    };
}

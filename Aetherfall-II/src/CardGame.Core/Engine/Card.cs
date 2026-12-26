namespace CardGame.Core;

public enum Zone { Deck, Hand, Battlefield, Relics, Location, Shard, Graveyard, Gone }

/// <summary>A runtime card instance. Mutable state lives here; the immutable rules live in <see cref="CardDef"/>.</summary>
public sealed class Card
{
    public int Id { get; }
    public CardDef Def { get; }
    public Player Owner { get; }
    public Player Controller { get; set; }
    public Zone Zone { get; set; } = Zone.Deck;

    // Permanent state
    public int BonusAtk, BonusHp;      // permanent counters
    public int TurnAtk, TurnHp;        // until end of turn
    public int Damage;
    public int EnteredTurn = -1;
    public Keyword GrantedKw, TurnKw;
    public bool Exhausted, Frozen, RegrowUsed, ActivatedThisTurn, DeathTouched, IsAttacking, BarrierUsed;
    /// <summary>Shard card that is currently spent.</summary>
    public bool ShardSpent;
    /// <summary>A token copy of a non-token card.</summary>
    public bool IsCopy;

    public bool IsToken => Def.IsToken || IsCopy;
    public string Name => Def.Name;

    public Card(int id, CardDef def, Player owner)
    {
        Id = id; Def = def; Owner = owner; Controller = owner;
    }

    public void ResetRuntime()
    {
        BonusAtk = BonusHp = TurnAtk = TurnHp = Damage = 0;
        GrantedKw = TurnKw = Keyword.None;
        Exhausted = Frozen = RegrowUsed = ActivatedThisTurn = DeathTouched = IsAttacking = ShardSpent = BarrierUsed = false;
        EnteredTurn = -1;
        Controller = Owner;
    }

    public override string ToString() => $"{Def.Name}#{Id}";
}

public sealed class Player
{
    public const int StartingLife = 20;
    public const int MaxHand = 10;
    public const int MaxShards = 10;
    public const int MaxCreatures = 7;
    public const int MaxRelics = 4;

    public int Index { get; }
    public string Name { get; }
    public int Life = StartingLife;
    public List<Card> Deck { get; } = [];
    public List<Card> Hand { get; } = [];
    public List<Card> Creatures { get; } = [];
    public List<Card> Relics { get; } = [];
    public List<Card> Shards { get; } = [];
    public List<Card> Graveyard { get; } = [];
    public Card? Location { get; set; }

    public int TempShards;
    public int OverloadNext;
    public bool AttachedThisTurn;
    public bool CombatDone;
    public bool MulliganUsed;

    public Player(int index, string name) { Index = index; Name = name; }

    public int ReadyShards => Shards.Count(s => !s.ShardSpent) + TempShards;

    public IEnumerable<Card> Permanents => Creatures.Concat(Relics).Concat(Location is null ? [] : [Location]);

    public int TargetId => -1 - Index;
    public override string ToString() => Name;
}

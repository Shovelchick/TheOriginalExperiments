using CardGame.Core;

namespace CardGame.Tests;

/// <summary>Helpers for building small, precise rules scenarios on top of the real engine.</summary>
public static class TestKit
{
    /// <summary>A tiny purpose-built card set so rules tests don't depend on balance changes to the real set.</summary>
    public const string CardsJson = """
    [
      {"id":"T-VAN","name":"Vanilla","cost":2,"atk":2,"hp":2,"flavor":"x"},
      {"id":"T-BIG","name":"Big","cost":4,"atk":5,"hp":5,"flavor":"x"},
      {"id":"T-SWIFT","name":"Swifty","cost":1,"atk":2,"hp":1,"kw":["Swift"],"flavor":"x"},
      {"id":"T-SOAR","name":"Flyer","cost":2,"atk":2,"hp":2,"kw":["Soar"],"flavor":"x"},
      {"id":"T-SKY","name":"Skywatch","cost":2,"atk":1,"hp":4,"kw":["Skyguard"],"flavor":"x"},
      {"id":"T-PIERCE","name":"Piercer","cost":3,"atk":5,"hp":3,"kw":["Pierce"],"flavor":"x"},
      {"id":"T-LIFE","name":"Leech","cost":2,"atk":3,"hp":3,"kw":["Lifebond"],"flavor":"x"},
      {"id":"T-VENOM","name":"Viper","cost":1,"atk":1,"hp":1,"kw":["Venom"],"flavor":"x"},
      {"id":"T-QUICK","name":"Duelist","cost":2,"atk":3,"hp":2,"kw":["Quick"],"flavor":"x"},
      {"id":"T-FURY","name":"Twinblade","cost":3,"atk":2,"hp":3,"kw":["Fury"],"flavor":"x"},
      {"id":"T-PLATE","name":"Plated Wall","cost":2,"atk":1,"hp":4,"kw":["Plated"],"flavor":"x"},
      {"id":"T-REGROW","name":"Regrower","cost":2,"atk":2,"hp":2,"kw":["Regrow"],"flavor":"x"},
      {"id":"T-VEIL","name":"Veiled","cost":2,"atk":2,"hp":2,"kw":["Veil"],"flavor":"x"},
      {"id":"T-SHADE","name":"Shadow","cost":2,"atk":2,"hp":2,"kw":["Shade"],"flavor":"x"},
      {"id":"T-DRAW","name":"Scholar","cost":2,"atk":1,"hp":1,"ab":["OnPlay: Draw(2)"],"flavor":"x"},
      {"id":"T-DEATH","name":"Martyr","cost":1,"atk":1,"hp":1,"ab":["OnDeath: Damage(3)@Opponent"],"flavor":"x"},
      {"id":"T-TOKMAKER","name":"Breeder","cost":2,"atk":1,"hp":1,"ab":["OnPlay: Summon(TKN-X,2)"],"flavor":"x"},
      {"id":"T-LEADER","name":"Banner","cost":3,"atk":1,"hp":3,"ab":["Static: Aura(1,1)@AllyOthers"],"flavor":"x"},
      {"id":"T-DISCOUNT","name":"Discounter","cost":2,"atk":1,"hp":1,"ab":["Static: CostMod(-1,Creature)"],"flavor":"x"},
      {"id":"T-PINGER","name":"Pinger","cost":2,"atk":1,"hp":2,"ab":["Act 1 T: Damage(1)@EnemyAny"],"flavor":"x"},
      {"id":"T-ONCE","name":"Oncer","cost":1,"atk":1,"hp":1,"ab":["Act 0 Once: Draw(1)"],"flavor":"x"},
      {"id":"T-BOLT","name":"Bolt","type":"Spell","cost":2,"ab":["OnPlay: Damage(3)@Any"],"flavor":"x"},
      {"id":"T-HEAL","name":"Mend","type":"Spell","cost":1,"ab":["OnPlay: Heal(5)@Owner"],"flavor":"x"},
      {"id":"T-OVER","name":"Overcharge","type":"Spell","cost":1,"ov":2,"ab":["OnPlay: Draw(1)"],"flavor":"x"},
      {"id":"T-FOG","name":"Fogbank","type":"Reaction","cost":1,"ab":["OnPlay: Fog@Attacking"],"flavor":"x"},
      {"id":"T-BLOCKER","name":"Ambusher","type":"Reaction","cost":1,"ab":["OnPlay: Summon(TKN-X,1)"],"flavor":"x"},
      {"id":"CIN-T1","name":"Fireborn","cost":4,"atk":2,"hp":2,"flavor":"x"},
      {"id":"T-RELIC","name":"Idol","type":"Relic","cost":1,"ab":["EndTurn: Damage(1)@Opponent"],"flavor":"x"}
    ]
    """;

    public const string TokensJson = """
    [ {"id":"TKN-X","name":"Token","faction":"Unbound","cost":0,"atk":1,"hp":1,"flavor":"x"} ]
    """;

    public static CardDatabase TestDb { get; } = CardDatabase.LoadFromJson((CardsJson, false), (TokensJson, true));

    /// <summary>Creates a game with large filler decks and both mulligans declined so play starts in the first main phase.</summary>
    public static Game NewGame(ulong seed = 1, CardDatabase? db = null)
    {
        db ??= TestDb;
        var filler = Enumerable.Repeat("T-VAN", 40).ToList();
        var g = new Game(db, filler, filler, seed);
        g.Apply(new MulliganAction(false));
        g.Apply(new MulliganAction(false));
        return g;
    }

    public static Card Make(Game g, Player p, string id)
    {
        var c = g.NewCard(g.Db.Get(id), p);
        return c;
    }

    /// <summary>Puts a creature straight onto the battlefield, ready to attack (no summoning sickness).</summary>
    public static Card Put(Game g, Player p, string id)
    {
        var c = Make(g, p, id);
        g.EnterPlay(c, p);
        c.EnteredTurn = -10;
        g.ResolveAll();
        return c;
    }

    public static Card ToHand(Game g, Player p, string id)
    {
        var c = Make(g, p, id);
        c.Zone = Zone.Hand;
        p.Hand.Add(c);
        return c;
    }

    public static void AddShards(Game g, Player p, int n, Faction f = Faction.Unbound)
    {
        var def = f == Faction.Unbound ? g.Db.Get("T-VAN") : g.Db.Get("CIN-T1");
        for (int i = 0; i < n; i++)
        {
            var c = g.NewCard(def, p);
            c.Zone = Zone.Shard;
            p.Shards.Add(c);
        }
    }

    public static ActionResult Do(Game g, GameAction a) => g.Apply(a);

    public static void Attack(Game g, params Card[] attackers) =>
        Assert.True(g.Apply(new DeclareAttackersAction(attackers.Select(a => a.Id).ToList())).Ok);

    public static void EndTurn(Game g) => Assert.True(g.Apply(new EndTurnAction()).Ok);
}

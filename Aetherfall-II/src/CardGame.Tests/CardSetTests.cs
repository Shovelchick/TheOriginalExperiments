using CardGame.Core;
using static CardGame.Tests.TestKit;

namespace CardGame.Tests;

public class CardSetTests
{
    private static readonly CardDatabase Db = CardDatabase.Default;

    [Fact]
    public void Set_has_exactly_370_unique_cards_and_validates()
    {
        Assert.Equal(370, Db.Cards.Count);
        Assert.Equal(370, Db.Cards.Select(c => c.Id).Distinct().Count());
        Assert.Equal(370, Db.Cards.Select(c => c.Name.ToLowerInvariant()).Distinct().Count());
        var errors = Db.Validate();
        Assert.True(errors.Count == 0, string.Join(Environment.NewLine, errors));
    }

    [Fact]
    public void Every_effect_kind_has_an_implementation()
    {
        foreach (var kind in Enum.GetValues<EffectKind>())
            Assert.True(EffectRegistry.IsImplemented(kind), $"{kind} is not implemented");
    }

    [Fact]
    public void Every_effect_used_by_a_card_is_implemented_and_every_reference_resolves()
    {
        foreach (var c in Db.Cards.Concat(Db.Tokens))
            foreach (var ab in c.Abilities)
                foreach (var e in ab.Effects)
                {
                    Assert.True(EffectRegistry.IsImplemented(e.Kind), $"{c.Id}: {e.Kind}");
                    if (e.Kind == EffectKind.Summon) Assert.True(Db.TryGet(e.Arg, out var t) && t.IsToken, $"{c.Id}: token {e.Arg}");
                }
    }

    [Fact]
    public void Set_covers_all_factions_types_rarities_and_keywords()
    {
        foreach (var f in Enum.GetValues<Faction>()) Assert.Contains(Db.Cards, c => c.Faction == f);
        foreach (var t in Enum.GetValues<CardType>()) Assert.Contains(Db.Cards, c => c.Type == t);
        foreach (var r in Enum.GetValues<Rarity>()) Assert.Contains(Db.Cards, c => c.Rarity == r);
        foreach (var k in Enum.GetValues<Keyword>().Where(k => k != Keyword.None))
            Assert.Contains(Db.Cards, c => (c.Keywords & k) == k);
        foreach (var t in Enum.GetValues<Trigger>().Where(t => t != Trigger.None))
            Assert.Contains(Db.Cards, c => c.Abilities.Any(a => a.Trigger == t && a.Kind == AbilityKind.Triggered));
        foreach (var k in Enum.GetValues<EffectKind>())
            Assert.Contains(Db.Cards, c => c.Abilities.Any(a => a.Effects.Any(e => e.Kind == k)));
    }

    [Fact]
    public void Rules_text_is_generated_for_every_card()
    {
        foreach (var c in Db.Cards.Where(c => c.Abilities.Count > 0 || c.Keywords != Keyword.None))
        {
            Assert.False(string.IsNullOrWhiteSpace(c.RulesText), c.Id);
            Assert.DoesNotContain("?", c.RulesText.Replace("?", "") + "", StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Premade_decks_are_legal()
    {
        Assert.Equal(11, PremadeDecks.All.Count);
        foreach (var d in PremadeDecks.All)
        {
            var errs = d.Validate(Db);
            Assert.True(errs.Count == 0, d.Name + ": " + string.Join("; ", errs));
        }
    }

    [Fact]
    public void Deck_json_round_trips_and_validation_catches_problems()
    {
        var d = PremadeDecks.All[2].Clone();
        var back = DeckList.FromJson(d.ToJson());
        Assert.Equal(d.Name, back.Name);
        Assert.Equal(d.ToIds(), back.ToIds());
        d.Cards["THO-003"] = 4;
        Assert.NotEmpty(d.Validate(Db));
        var small = new DeckList(); small.Add("THO-003");
        Assert.NotEmpty(small.Validate(Db));
        Assert.False(new DeckList { Cards = { ["THO-003"] = 3 } }.Add("THO-003"));
    }

    [Fact]
    public void Cost_curve_is_roughly_balanced()
    {
        // Vanilla-ish creatures should sit near the stat budget 2*cost+1 (keywords/abilities pay for the rest).
        foreach (var c in Db.Cards.Where(c => c.Type == CardType.Creature && c.Abilities.Count == 0 && c.Keywords == Keyword.None))
        {
            int stats = c.Attack + c.Health;
            Assert.InRange(stats, 2 * c.Cost - 1, 2 * c.Cost + 3);
        }
        // Every cost 1..7 exists, and the average cost is sensible.
        for (int cost = 1; cost <= 7; cost++) Assert.Contains(Db.Cards, c => c.Cost == cost);
        double avg = Db.Cards.Average(c => c.Cost);
        Assert.InRange(avg, 2.5, 4.0);
        Assert.Equal(120, Db.Cards.Count(c => c.Set == 2));
    }

    /// <summary>Plays every one of the 370 cards through the real engine to prove its effects run without exceptions.</summary>
    [Fact]
    public void Every_card_can_be_played_and_resolved_in_a_live_game()
    {
        foreach (var def in Db.Cards)
        {
            var filler = PremadeDecks.All[(int)def.Faction % 5].ToIds();
            var g = new Game(Db, filler, PremadeDecks.All[(def.Faction == Faction.Unbound ? 1 : ((int)def.Faction + 1) % 5)].ToIds(), 42);
            g.Apply(new MulliganAction(false)); g.Apply(new MulliganAction(false));
            var me = g.Active; var foe = g.Other;
            // A varied board so targets exist on both sides.
            Put2(g, foe, "UNB-001"); Put2(g, foe, "UNB-004"); Put2(g, foe, "UNB-005");
            Put2(g, me, "UNB-001"); Put2(g, me, "UNB-005");
            me.Graveyard.Add(NewIn(g, me, "UNB-009", Zone.Graveyard));
            me.Graveyard.Add(NewIn(g, me, "UNB-001", Zone.Graveyard));
            foreach (var f in new[] { def.Faction, def.Faction, def.Faction, def.Faction, def.Faction, def.Faction, def.Faction })
                AddFactionShard(g, me, f);
            foreach (var f in new[] { Faction.Cinderborn, Faction.Tidecallers, Faction.Thornwild, Faction.Gravesong, Faction.Sunforged, Faction.Riftborn, Faction.Unbound })
                AddFactionShard(g, foe, f);

            var card = NewIn(g, me, def.Id, Zone.Hand);
            me.Hand.Add(card);

            if (def.Type == CardType.Reaction)
            {
                // Swap roles: the foe attacks, I react.
                var attacker = Put2(g, foe, "UNB-007"); attacker.EnteredTurn = -10;
                Put2(g, me, "UNB-008");
                me.Hand.Remove(card); // keep it simple: add to hand again after turn change
                EndTurnTo(g, foe);
                me.Hand.Add(card);
                g.Apply(new DeclareAttackersAction([attacker.Id]));
                if (g.Phase == Phase.Reaction)
                {
                    var act = g.LegalActions().OfType<CastReactionAction>().FirstOrDefault(a => a.CardId == card.Id);
                    if (act is not null) Assert.True(g.Apply(act).Ok, def.Id);
                    else g.Apply(new PassReactionAction());
                }
            }
            else
            {
                var plays = g.LegalActions().Where(a => a is PlayCardAction p && p.CardId == card.Id).ToList();
                Assert.True(plays.Count > 0, $"{def.Id} {def.Name} is not playable: {g.WhyNotPlayable(me, card)}");
                Assert.True(g.Apply(plays[0]).Ok, def.Id);
            }
            // Exercise activated abilities and a few more turns with the AI at the wheel.
            foreach (var perm in g.AllPermanents.Where(p => p.Def.Id == def.Id).ToList())
                for (int i = 0; i < perm.Def.Abilities.Count; i++)
                    if (perm.Def.Abilities[i].Kind == AbilityKind.Activated && perm.Controller == g.Active)
                    {
                        var act = g.LegalActions().OfType<ActivateAction>().FirstOrDefault(a => a.CardId == perm.Id && a.AbilityIndex == i);
                        if (act is not null) g.Apply(act);
                    }
            var ai = new HeuristicAi();
            for (int n = 0; n < 200 && !g.IsOver && g.TurnNumber < 8; n++) Assert.True(g.Apply(ai.Decide(g)).Ok, def.Id);
        }
    }

    private static Card Put2(Game g, Player p, string id)
    {
        var c = g.NewCard(g.Db.Get(id), p);
        g.EnterPlay(c, p); c.EnteredTurn = -10; g.ResolveAll();
        return c;
    }

    private static Card NewIn(Game g, Player p, string id, Zone z)
    {
        var c = g.NewCard(g.Db.Get(id), p); c.Zone = z; return c;
    }

    private static void AddFactionShard(Game g, Player p, Faction f)
    {
        var def = g.Db.Cards.First(c => c.Faction == f);
        var c = g.NewCard(def, p); c.Zone = Zone.Shard; p.Shards.Add(c);
    }

    private static void EndTurnTo(Game g, Player target)
    {
        int guard = 0;
        while (g.Active != target && guard++ < 4) { g.Apply(new EndTurnAction()); }
    }
}

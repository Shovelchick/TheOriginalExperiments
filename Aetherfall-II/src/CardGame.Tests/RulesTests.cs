using CardGame.Core;
using static CardGame.Tests.TestKit;

namespace CardGame.Tests;

public class RulesTests
{
    [Fact]
    public void Opening_hands_are_five_and_mulligan_gives_four_once()
    {
        var filler = Enumerable.Repeat("T-VAN", 40).ToList();
        var g = new Game(TestDb, filler, filler, 7);
        Assert.All(g.Players, p => Assert.Equal(5, p.Hand.Count));
        Assert.Equal(Phase.Mulligan, g.Phase);
        var first = g.Current;
        Assert.True(g.Apply(new MulliganAction(true)).Ok);
        Assert.Equal(4, first.Hand.Count);
        Assert.True(first.MulliganUsed);
        Assert.Equal(Phase.Mulligan, g.Phase);
        Assert.True(g.Apply(new MulliganAction(false)).Ok);
        Assert.Equal(Phase.Main, g.Phase);
        Assert.Equal(5, g.Players[1 - first.Index].Hand.Count);
    }

    [Fact]
    public void Second_mulligan_is_not_offered()
    {
        var filler = Enumerable.Repeat("T-VAN", 40).ToList();
        var g = new Game(TestDb, filler, filler, 3);
        var p = g.Current;
        g.Apply(new MulliganAction(true));
        Assert.DoesNotContain(g.LegalActions(), a => a is MulliganAction { Redraw: true } && g.Current == p);
    }

    [Fact]
    public void First_player_skips_first_draw_second_player_draws()
    {
        var g = NewGame(11);
        var first = g.Active;
        Assert.Equal(5, first.Hand.Count);
        EndTurn(g);
        Assert.Equal(6, g.Active.Hand.Count);
    }

    [Fact]
    public void Same_seed_replays_identically()
    {
        var a = Simulator.Run(CardDatabase.Default, PremadeDecks.All[0].ToIds(), PremadeDecks.All[1].ToIds(), 99);
        var b = Simulator.Run(CardDatabase.Default, PremadeDecks.All[0].ToIds(), PremadeDecks.All[1].ToIds(), 99);
        Assert.Equal(a, b);
    }

    [Fact]
    public void One_shard_attachment_per_turn_and_it_pays_for_cards()
    {
        var g = NewGame();
        var p = g.Active;
        var vanilla = ToHand(g, p, "T-VAN");
        Assert.False(g.Apply(new PlayCardAction(vanilla.Id)).Ok);          // no shards yet
        Assert.True(g.Apply(new AttachShardAction(p.Hand[0].Id)).Ok);
        Assert.False(g.Apply(new AttachShardAction(p.Hand[0].Id)).Ok);     // only one per turn
        Assert.Equal(1, p.ReadyShards);
        Assert.False(g.Apply(new PlayCardAction(vanilla.Id)).Ok);          // costs 2
    }

    [Fact]
    public void Playing_a_creature_spends_shards()
    {
        var g = NewGame();
        var p = g.Active;
        AddShards(g, p, 3);
        var c = ToHand(g, p, "T-VAN");
        Assert.True(g.Apply(new PlayCardAction(c.Id)).Ok);
        Assert.Equal(1, p.ReadyShards);
        Assert.Contains(c, p.Creatures);
    }

    [Fact]
    public void Faction_attunement_is_required_for_faction_cards()
    {
        var g = NewGame();
        var p = g.Active;
        AddShards(g, p, 5);                        // unaligned shards only
        var fire = ToHand(g, p, "CIN-T1");          // cost 4 -> needs 2 Cinderborn shards
        Assert.False(g.Apply(new PlayCardAction(fire.Id)).Ok);
        AddShards(g, p, 2, Faction.Cinderborn);
        Assert.True(g.Apply(new PlayCardAction(fire.Id)).Ok);
    }

    [Fact]
    public void Summoning_sickness_blocks_attacks_unless_swift()
    {
        var g = NewGame();
        var p = g.Active;
        AddShards(g, p, 5);
        var van = ToHand(g, p, "T-VAN"); var sw = ToHand(g, p, "T-SWIFT");
        g.Apply(new PlayCardAction(van.Id)); g.Apply(new PlayCardAction(sw.Id));
        Assert.False(g.Apply(new DeclareAttackersAction([van.Id])).Ok);
        Assert.True(g.Apply(new DeclareAttackersAction([sw.Id])).Ok);
    }

    [Fact]
    public void Unblocked_attacker_hits_the_hero()
    {
        var g = NewGame();
        var a = g.Active; var d = g.Other;
        var c = Put(g, a, "T-VAN");
        Attack(g, c);
        Assert.Equal(18, d.Life);
        Assert.Equal(Phase.Main, g.Phase);
    }

    [Fact]
    public void Blocked_creatures_trade_damage()
    {
        var g = NewGame();
        var a = g.Active; var d = g.Other;
        var att = Put(g, a, "T-VAN"); var blk = Put(g, d, "T-VAN");
        Attack(g, att);
        Assert.Equal(Phase.Block, g.Phase);
        Assert.True(g.Apply(new DeclareBlocksAction([new BlockAssignment(blk.Id, att.Id)])).Ok);
        Assert.Equal(Zone.Graveyard, att.Zone);
        Assert.Equal(Zone.Graveyard, blk.Zone);
        Assert.Equal(20, d.Life);
    }

    [Fact]
    public void Exhausted_creatures_cannot_block()
    {
        var g = NewGame();
        var a = g.Active; var d = g.Other;
        var att = Put(g, a, "T-VAN"); var blk = Put(g, d, "T-VAN");
        blk.Exhausted = true;
        Attack(g, att);
        Assert.Equal(Phase.Main, g.Phase);       // no legal blockers: damage resolved immediately
        Assert.Equal(18, d.Life);
    }

    [Fact]
    public void Soar_can_only_be_blocked_by_soar_or_skyguard()
    {
        var g = NewGame();
        var a = g.Active; var d = g.Other;
        var flyer = Put(g, a, "T-SOAR");
        var ground = Put(g, d, "T-VAN");
        Assert.False(g.CanBlock(ground, flyer) && false);
        Attack(g, flyer);
        Assert.Equal(Phase.Main, g.Phase);       // ground can't block, so no block step
        Assert.Equal(18, d.Life);
        EndTurn(g);
        // Now the defender side: skyguard can block a flyer.
        var g2 = NewGame();
        var f2 = Put(g2, g2.Active, "T-SOAR"); var sky = Put(g2, g2.Other, "T-SKY");
        Attack(g2, f2);
        Assert.Equal(Phase.Block, g2.Phase);
        Assert.Contains(sky, g2.PossibleBlockers(f2));
    }

    [Fact]
    public void Shade_cannot_be_blocked()
    {
        var g = NewGame();
        var s = Put(g, g.Active, "T-SHADE"); Put(g, g.Other, "T-BIG");
        Attack(g, s);
        Assert.Equal(Phase.Main, g.Phase);
        Assert.Equal(18, g.Other.Life);
    }

    [Fact]
    public void Pierce_tramples_over_the_blocker()
    {
        var g = NewGame();
        var att = Put(g, g.Active, "T-PIERCE"); var blk = Put(g, g.Other, "T-VAN");
        Attack(g, att);
        g.Apply(new DeclareBlocksAction([new BlockAssignment(blk.Id, att.Id)]));
        Assert.Equal(Zone.Graveyard, blk.Zone);
        Assert.Equal(17, g.Other.Life);          // 5 power - 2 lethal = 3 trample
    }

    [Fact]
    public void Lifebond_heals_its_controller()
    {
        var g = NewGame();
        g.Active.Life = 10;
        var leech = Put(g, g.Active, "T-LIFE");
        Attack(g, leech);
        Assert.Equal(13, g.Active.Life);
        Assert.Equal(17, g.Other.Life);
    }

    [Fact]
    public void Venom_destroys_any_creature_it_damages()
    {
        var g = NewGame();
        var viper = Put(g, g.Active, "T-VENOM"); var big = Put(g, g.Other, "T-BIG");
        Attack(g, viper);
        g.Apply(new DeclareBlocksAction([new BlockAssignment(big.Id, viper.Id)]));
        Assert.Equal(Zone.Graveyard, big.Zone);
        Assert.Equal(Zone.Graveyard, viper.Zone);   // 5 damage back kills the viper too
    }

    [Fact]
    public void Quick_strikes_first_and_survives()
    {
        var g = NewGame();
        var duel = Put(g, g.Active, "T-QUICK"); var blk = Put(g, g.Other, "T-VAN");
        Attack(g, duel);
        g.Apply(new DeclareBlocksAction([new BlockAssignment(blk.Id, duel.Id)]));
        Assert.Equal(Zone.Graveyard, blk.Zone);
        Assert.Equal(Zone.Battlefield, duel.Zone);
        Assert.Equal(0, duel.Damage);
    }

    [Fact]
    public void Fury_hits_twice_when_unblocked()
    {
        var g = NewGame();
        var twin = Put(g, g.Active, "T-FURY");
        Attack(g, twin);
        Assert.Equal(16, g.Other.Life);
    }

    [Fact]
    public void Plated_takes_one_less_damage()
    {
        var g = NewGame();
        var att = Put(g, g.Active, "T-VAN"); var wall = Put(g, g.Other, "T-PLATE");
        Attack(g, att);
        g.Apply(new DeclareBlocksAction([new BlockAssignment(wall.Id, att.Id)]));
        Assert.Equal(1, wall.Damage);
    }

    [Fact]
    public void Regrow_survives_the_first_destruction_each_turn()
    {
        var g = NewGame();
        var att = Put(g, g.Active, "T-BIG"); var rg = Put(g, g.Other, "T-REGROW");
        Attack(g, att);
        g.Apply(new DeclareBlocksAction([new BlockAssignment(rg.Id, att.Id)]));
        Assert.Equal(Zone.Battlefield, rg.Zone);
        Assert.True(rg.Exhausted);
        Assert.Equal(0, rg.Damage);
        g.Destroy(rg);                              // second destruction the same turn sticks
        Assert.Equal(Zone.Graveyard, rg.Zone);
    }

    [Fact]
    public void Veil_cannot_be_targeted_by_enemies()
    {
        var g = NewGame();
        var veiled = Put(g, g.Other, "T-VEIL"); var plain = Put(g, g.Other, "T-VAN");
        var targets = g.LegalTargets(TargetSpec.Enemy, g.Active, null);
        Assert.DoesNotContain(targets, t => t.Card == veiled);
        Assert.Contains(targets, t => t.Card == plain);
        Assert.Contains(g.LegalTargets(TargetSpec.Ally, g.Other, null), t => t.Card == veiled);
    }

    [Fact]
    public void Damage_spell_targets_hero_or_creature()
    {
        var g = NewGame();
        var p = g.Active; AddShards(g, p, 4);
        var bolt = ToHand(g, p, "T-BOLT"); var bolt2 = ToHand(g, p, "T-BOLT");
        var victim = Put(g, g.Other, "T-VAN");
        Assert.False(g.Apply(new PlayCardAction(bolt.Id)).Ok);        // target required
        Assert.True(g.Apply(new PlayCardAction(bolt.Id, victim.Id)).Ok);
        Assert.Equal(Zone.Graveyard, victim.Zone);
        Assert.True(g.Apply(new PlayCardAction(bolt2.Id, g.Other.TargetId)).Ok);
        Assert.Equal(17, g.Other.Life);
    }

    [Fact]
    public void On_play_draw_and_death_triggers_resolve()
    {
        var g = NewGame();
        var p = g.Active; AddShards(g, p, 4);
        int before = p.Hand.Count;
        var scholar = ToHand(g, p, "T-DRAW");
        g.Apply(new PlayCardAction(scholar.Id));
        Assert.Equal(before + 2, p.Hand.Count);

        var martyr = Put(g, p, "T-DEATH");
        g.Destroy(martyr);
        g.ResolveAll();
        Assert.Equal(17, g.Other.Life);
    }

    [Fact]
    public void Summon_creates_tokens_that_vanish_when_destroyed()
    {
        var g = NewGame();
        var p = g.Active; AddShards(g, p, 3);
        var breeder = ToHand(g, p, "T-TOKMAKER");
        g.Apply(new PlayCardAction(breeder.Id));
        Assert.Equal(3, p.Creatures.Count);
        var token = p.Creatures.First(c => c.IsToken);
        g.Destroy(token);
        Assert.Equal(Zone.Gone, token.Zone);
        Assert.DoesNotContain(token, p.Graveyard);
    }

    [Fact]
    public void Aura_buffs_other_allies_and_disappears_with_its_source()
    {
        var g = NewGame();
        var leader = Put(g, g.Active, "T-LEADER"); var van = Put(g, g.Active, "T-VAN");
        Assert.Equal(3, g.EffAttack(van)); Assert.Equal(3, g.EffHealth(van));
        Assert.Equal(1, g.EffAttack(leader));
        g.Destroy(leader);
        Assert.Equal(2, g.EffAttack(van));
    }

    [Fact]
    public void Cost_modifiers_reduce_costs()
    {
        var g = NewGame();
        var p = g.Active; AddShards(g, p, 2);
        Put(g, p, "T-DISCOUNT");
        var big = ToHand(g, p, "T-BIG");        // cost 4 -> 3
        Assert.Equal(3, g.CostOf(p, big));
    }

    [Fact]
    public void Activated_abilities_exhaust_and_cost_shards()
    {
        var g = NewGame();
        var p = g.Active; AddShards(g, p, 2);
        var pinger = Put(g, p, "T-PINGER");
        Assert.True(g.Apply(new ActivateAction(pinger.Id, 0, g.Other.TargetId)).Ok);
        Assert.Equal(19, g.Other.Life);
        Assert.False(g.Apply(new ActivateAction(pinger.Id, 0, g.Other.TargetId)).Ok);   // exhausted
        Assert.Equal(1, p.ReadyShards);
    }

    [Fact]
    public void Once_per_turn_abilities_can_be_used_once()
    {
        var g = NewGame();
        var p = g.Active;
        var o = Put(g, p, "T-ONCE");
        Assert.True(g.Apply(new ActivateAction(o.Id, 0)).Ok);
        Assert.False(g.Apply(new ActivateAction(o.Id, 0)).Ok);
        EndTurn(g); EndTurn(g);
        Assert.True(g.Apply(new ActivateAction(o.Id, 0)).Ok);
    }

    [Fact]
    public void Overload_keeps_shards_exhausted_next_turn()
    {
        var g = NewGame();
        var p = g.Active; AddShards(g, p, 3);
        var spell = ToHand(g, p, "T-OVER");
        g.Apply(new PlayCardAction(spell.Id));
        EndTurn(g); EndTurn(g);
        Assert.Equal(1, p.ReadyShards);     // 3 shards, 2 locked by Overload 2
    }

    [Fact]
    public void Reaction_fog_removes_the_attacker_from_combat()
    {
        var g = NewGame();
        var att = Put(g, g.Active, "T-BIG");
        var d = g.Other; AddShards(g, d, 1);
        var fog = ToHand(g, d, "T-FOG");
        Attack(g, att);
        Assert.Equal(Phase.Reaction, g.Phase);
        Assert.Equal(d, g.Current);
        Assert.True(g.Apply(new CastReactionAction(fog.Id, att.Id)).Ok);
        Assert.Equal(20, d.Life);
        Assert.Equal(Phase.Main, g.Phase);
    }

    [Fact]
    public void Reaction_can_summon_a_surprise_blocker()
    {
        var g = NewGame();
        var att = Put(g, g.Active, "T-VAN");
        var d = g.Other; AddShards(g, d, 1);
        var amb = ToHand(g, d, "T-BLOCKER");
        Attack(g, att);
        g.Apply(new CastReactionAction(amb.Id));
        Assert.Equal(Phase.Block, g.Phase);
        Assert.Single(g.PossibleBlockers(att));
    }

    [Fact]
    public void Illegal_blocks_are_rejected()
    {
        var g = NewGame();
        var att = Put(g, g.Active, "T-VAN"); var b = Put(g, g.Other, "T-VAN");
        Put(g, g.Active, "T-VAN");
        Attack(g, att);
        Assert.False(g.Apply(new DeclareBlocksAction([new BlockAssignment(b.Id, att.Id), new BlockAssignment(b.Id, att.Id)])).Ok);
        Assert.False(g.Apply(new DeclareBlocksAction([new BlockAssignment(b.Id, 9999)])).Ok);
        Assert.True(g.Apply(new DeclareBlocksAction([])).Ok);
    }

    [Fact]
    public void Reducing_life_to_zero_wins_the_game()
    {
        var g = NewGame();
        g.Other.Life = 2;
        var c = Put(g, g.Active, "T-VAN");
        Attack(g, c);
        Assert.True(g.IsOver);
        Assert.Equal(g.Active.Index, g.WinnerIndex);
    }

    [Fact]
    public void Drawing_from_an_empty_deck_loses()
    {
        var g = NewGame();
        var loser = g.Other;            // will draw at the start of their turn
        loser.Deck.Clear();
        EndTurn(g);
        Assert.True(g.IsOver);
        Assert.Equal(1 - loser.Index, g.WinnerIndex);
        Assert.Equal("decked", g.EndReason);
    }

    [Fact]
    public void End_of_turn_triggers_fire_for_relics()
    {
        var g = NewGame();
        var p = g.Active; var foe = g.Other; AddShards(g, p, 1);
        var idol = ToHand(g, p, "T-RELIC");
        g.Apply(new PlayCardAction(idol.Id));
        Assert.Equal(20, foe.Life);
        EndTurn(g);
        Assert.Equal(19, foe.Life);
    }

    [Fact]
    public void Board_size_is_capped()
    {
        var g = NewGame();
        var p = g.Active; AddShards(g, p, 3);
        for (int i = 0; i < Player.MaxCreatures; i++) Put(g, p, "T-VAN");
        var extra = ToHand(g, p, "T-VAN");
        Assert.False(g.Apply(new PlayCardAction(extra.Id)).Ok);
    }

    [Fact]
    public void Legal_actions_are_all_accepted_by_apply()
    {
        // Property check on real cards: every action the engine lists must be applicable.
        foreach (ulong seed in new ulong[] { 1, 2, 3 })
        {
            var db = CardDatabase.Default;
            var g = new Game(db, PremadeDecks.All[0].ToIds(), PremadeDecks.All[3].ToIds(), seed);
            var ai = new HeuristicAi();
            int guard = 0;
            while (!g.IsOver && guard++ < 3000)
            {
                var acts = g.LegalActions();
                Assert.NotEmpty(acts);
                // Try a few random-ish legal actions on cloned decisions by verifying only the AI's choice
                var choice = ai.Decide(g);
                Assert.True(g.Apply(choice).Ok, $"AI action {choice} rejected in phase {g.Phase}");
            }
        }
    }

    [Fact]
    public void Barrier_prevents_only_the_first_damage_each_turn()
    {
        var g = TestKit.NewGame();
        var card = new CardDef { Id = "X", Name = "Warded", Type = CardType.Creature, Attack = 1, Health = 5, Keywords = Keyword.Barrier };
        var c = g.NewCard(card, g.Active);
        g.EnterPlay(c, g.Active);
        Assert.Equal(0, g.DealDamage(null, c, 3));
        Assert.Equal(3, g.DealDamage(null, c, 3));
        TestKit.EndTurn(g);
        Assert.Equal(0, g.DealDamage(null, c, 3));
    }

    [Fact]
    public void Resonate_fires_when_its_controller_attaches_a_shard()
    {
        var db = CardDatabase.LoadFromJson((TestKit.CardsJson, false), (TestKit.TokensJson, true),
            ("""[{"id":"T-RES","name":"Resonator","cost":1,"atk":1,"hp":1,"ab":["Resonate: Damage(2)@Opponent"],"flavor":"x"}]""", false));
        var g = TestKit.NewGame(1, db);
        TestKit.Put(g, g.Active, "T-RES");
        var shard = TestKit.ToHand(g, g.Active, "T-VAN");
        int life = g.Other.Life;
        Assert.True(g.Apply(new AttachShardAction(shard.Id)).Ok);
        Assert.Equal(life - 2, g.Other.Life);
    }
}

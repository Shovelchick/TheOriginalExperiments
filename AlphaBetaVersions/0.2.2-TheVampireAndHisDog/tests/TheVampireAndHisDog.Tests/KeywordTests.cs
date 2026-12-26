using System.Text.Json;
using TheVampireAndHisDog.Data;
using TheVampireAndHisDog.Rules;
using Xunit;
using static TheVampireAndHisDog.Tests.MatchTests;

namespace TheVampireAndHisDog.Tests;

/// <summary>Tests the keywords: their data, how a card lists them, and what the engine does for each one it does.</summary>
public class KeywordTests
{
    private static readonly string AppData = Path.Combine(AppContext.BaseDirectory, "AppData");
    private static readonly string[] Colors = ["Red", "Blue"];

    private static CardDefinition Creature(string name, int attack, int defense, string? color = null, params CardKeyword[] keywords) =>
        new(name.ToLowerInvariant(), name, Cost: 1, Attack: attack, Defense: defense, Color: color, Keywords: keywords);

    /// <summary>Puts a creature on the board without casting it.</summary>
    private static void Place(Match match, Side side, int slot, CardDefinition card, bool cast = false)
    {
        match[side].Slots[slot] = card;
        match[side].Occupants[slot] = 100 + (int)side * 10 + slot;
        match[side].CastThisTurn[slot] = cast;
    }

    /// <summary>The player's creatures attack once each, from a board set up by the test.</summary>
    private static List<AttackResult> Battle(Match match) => FinishTurn(match);

    /// <summary>The shipped keywords are valid, one for each behaviour the engine names, and the engine does all of them.</summary>
    [Fact]
    public void TheShippedKeywordsAreDefinedForEveryBehaviour()
    {
        using var data = new GameData(AppData);
        KeywordSettings keywords = data.LoadKeywords();
        Assert.Equal(Enum.GetNames<KeywordRule>().Order(), keywords.Keywords.Select(k => k.Name).Order());
        Assert.Equal(KeywordParameter.Color, keywords.Find("Ward")!.Parameter);
        Assert.Equal(KeywordParameter.Cost, keywords.Find("Revive")!.Parameter);
        Assert.Equal(Enum.GetNames<KeywordRule>().Order(),
            Enum.GetNames<KeywordRule>().Where(KeywordRules.IsDone).Order());
    }

    /// <summary>A keyword is a name alone, or an object with a name and a colour or cost.</summary>
    [Fact]
    public void ACardListsKeywordsAsNamesOrObjects()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        CardKeyword[] keywords = JsonSerializer.Deserialize<CardKeyword[]>(
            """["Swift", {"name": "Ward", "color": "Red"}, {"name": "Revive", "cost": 2}]""", options)!;
        Assert.Equal([new CardKeyword("Swift"), new CardKeyword("Ward", "Red"), new CardKeyword("Revive", null, 2)], keywords);
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<CardKeyword>("""{"name": "Ward", "colour": "Red"}""", options));
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<CardKeyword>("""{"color": "Red"}""", options));
    }

    /// <summary>A card's keywords are checked against the definitions, with the file and card named in the error.</summary>
    [Fact]
    public void ACardsKeywordsAreChecked()
    {
        using var data = new GameData(AppData);
        KeywordSettings keywords = data.LoadKeywords();
        void Check(CardDefinition card) => keywords.CheckCard(card, Colors, "Set/X/X.json");

        Check(Creature("Fine", 1, 1, "Red", new CardKeyword("Swift"), new CardKeyword("Ward", "Blue"), new CardKeyword("Revive", null, 1)));
        InvalidDataException error = Assert.Throws<InvalidDataException>(() => Check(Creature("A", 1, 1, null, new CardKeyword("Flying"))));
        Assert.Contains("Set/X/X.json", error.Message);
        Assert.Contains("\"Flying\"", error.Message);
        Assert.Contains("takes a \"color\"", Assert.Throws<InvalidDataException>(() => Check(Creature("B", 1, 1, null, new CardKeyword("Ward")))).Message);
        Assert.Contains("one of Red, Blue", Assert.Throws<InvalidDataException>(() => Check(Creature("B", 1, 1, null, new CardKeyword("Ward", "Green")))).Message);
        Assert.Contains("takes a \"cost\"", Assert.Throws<InvalidDataException>(() => Check(Creature("C", 1, 1, null, new CardKeyword("Revive")))).Message);
        Assert.Contains("nothing but its name", Assert.Throws<InvalidDataException>(() => Check(Creature("D", 1, 1, null, new CardKeyword("Swift", "Red")))).Message);
        Assert.Contains("twice", Assert.Throws<InvalidDataException>(() => Check(Creature("E", 1, 1, null, new CardKeyword("Swift"), new CardKeyword("Swift")))).Message);
        Assert.False(KeywordRules.IsDone("Nonsense"));
        var spell = new CardDefinition("s", "S", Cost: 1, Type: CardType.Ritual, Damage: 1, Keywords: [new CardKeyword("Swift")]);
        Assert.Contains("not a creature", Assert.Throws<InvalidDataException>(() => Check(spell)).Message);
    }

    /// <summary>A card with the same name in two sets must have the same keywords, whatever order they are listed in.</summary>
    [Fact]
    public void ReprintsHaveTheSameKeywords()
    {
        CardDefinition first = Creature("Same", 1, 1, "Red", new CardKeyword("Swift"), new CardKeyword("Lifedrain"));
        CardDefinition second = first with { Id = "other", Keywords = [new CardKeyword("Lifedrain"), new CardKeyword("Swift")] };
        Assert.Null(first.DifferenceFrom(second));
        Assert.Equal("its keywords", first.DifferenceFrom(first with { Keywords = null }));
    }

    /// <summary>The words of a card's keywords come from the data, with the colour or cost filled in.</summary>
    [Fact]
    public void KeywordTextComesFromTheData()
    {
        using var data = new GameData(AppData);
        string text = data.LoadKeywords().TextFor(Creature("T", 1, 1, "Red", new CardKeyword("Ward", "Blue"), new CardKeyword("Revive", null, 2)));
        Assert.StartsWith("Ward Blue (", text);
        Assert.Contains("Revive 2 (", text);
        Assert.Contains("remove it from combat", text);
        Assert.Equal("", data.LoadKeywords().TextFor(Weak));

        // A card in hand shows only the labels.
        Assert.Equal("Ward Blue, Revive 2", data.LoadKeywords().LabelsFor(Creature("T", 1, 1, "Red", new CardKeyword("Ward", "Blue"), new CardKeyword("Revive", null, 2))));
        Assert.Equal("", data.LoadKeywords().LabelsFor(Weak));
    }

    /// <summary>A creature with Swift attacks the turn it is cast; one without does not, when the rules say new cards wait.</summary>
    [Fact]
    public void SwiftAttacksTheTurnItIsCast()
    {
        GameRules waits = MatchTests.Rules with { NewCardsCanAttack = false };
        foreach ((bool swift, int attacks) in new[] { (true, 1), (false, 0) })
        {
            CardDefinition card = swift ? Creature("Fast", 2, 2, null, new CardKeyword("Swift")) : Creature("Slow", 2, 2);
            Match match = NewMatch(waits);
            Place(match, Side.Player, 0, card, cast: true);
            Assert.Equal(!swift, match.IsAsleep(Side.Player, 0));
            Assert.Equal(attacks, Battle(match).Count);
        }
    }

    /// <summary>Aerial is Magic's flying: only a creature with Aerial or Intercept can block it.</summary>
    [Fact]
    public void AerialCanBeBlockedOnlyByAerialOrIntercept()
    {
        CardDefinition flier = Creature("Flier", 2, 2, null, new CardKeyword("Aerial"));
        foreach ((CardDefinition blocker, bool blocks) in new[]
        {
            (Creature("Ground", 0, 9), false),
            (Creature("Other Flier", 0, 9, null, new CardKeyword("Aerial")), true),
            (Creature("Reacher", 0, 9, null, new CardKeyword("Intercept")), true),
        })
        {
            Match match = NewMatch();
            Place(match, Side.Player, 0, flier);
            Place(match, Side.Opponent, 0, blocker);
            AttackResult only = Assert.Single(Battle(match));
            Assert.Equal(blocks, only.Blocker is not null);
            Assert.Equal(blocks ? 20 : 18, match[Side.Opponent].Life);
        }

        // A creature without Aerial is blocked by anything, and Intercept blocks it as well.
        Match plain = NewMatch();
        Place(plain, Side.Player, 0, Creature("Walker", 2, 2));
        Place(plain, Side.Opponent, 0, Creature("Reacher", 0, 9, null, new CardKeyword("Intercept")));
        Assert.NotNull(Assert.Single(Battle(plain)).Blocker);
    }

    /// <summary>Guardian is Magic's defender: the creature cannot attack, but it blocks.</summary>
    [Fact]
    public void GuardianCannotAttackButBlocks()
    {
        Match match = NewMatch();
        Place(match, Side.Player, 0, Creature("Wall", 0, 9, null, new CardKeyword("Guardian")));
        Place(match, Side.Player, 1, Creature("Wall", 3, 9, null, new CardKeyword("Guardian")));
        Place(match, Side.Opponent, 0, Creature("Hitter", 1, 1));
        Assert.Empty(Battle(match));
        Assert.Equal(20, match[Side.Opponent].Life);

        Match block = NewMatch();
        Place(block, Side.Player, 0, Creature("Hitter", 2, 2));
        Place(block, Side.Opponent, 0, Creature("Wall", 0, 9, null, new CardKeyword("Guardian")));
        Assert.NotNull(Assert.Single(Battle(block)).Blocker);
    }

    private static GameRules Magic => MatchTests.Rules with { BlockersFightBack = true, AttackingTaps = true };

    /// <summary>With blockers fighting back, as in Magic, both creatures deal damage and either may be destroyed.</summary>
    [Fact]
    public void BlockersDealDamageBack()
    {
        Match even = NewMatch(Magic);
        Place(even, Side.Player, 0, Creature("A", 2, 2));
        Place(even, Side.Opponent, 0, Creature("B", 2, 2));
        AttackResult trade = Assert.Single(Battle(even));
        Assert.True(trade.BlockerDestroyed);
        Assert.True(trade.AttackerDestroyed);
        Assert.Null(even[Side.Player].CardAt(0));

        Match big = NewMatch(Magic);
        Place(big, Side.Player, 0, Creature("A", 3, 3));
        Place(big, Side.Opponent, 0, Creature("B", 1, 1));
        AttackResult win = Assert.Single(Battle(big));
        Assert.True(win.BlockerDestroyed);
        Assert.False(win.AttackerDestroyed);
        Assert.NotNull(big[Side.Player].CardAt(0));

        // With the rule off only the attacker deals damage.
        Match oneSided = NewMatch(MatchTests.Rules);
        Place(oneSided, Side.Player, 0, Creature("A", 2, 2));
        Place(oneSided, Side.Opponent, 0, Creature("B", 2, 2));
        Assert.False(Assert.Single(Battle(oneSided)).AttackerDestroyed);
    }

    /// <summary>Quickstrike is Magic's first strike: the creature deals damage first, and a creature destroyed by it deals none.</summary>
    [Fact]
    public void QuickstrikeDealsDamageFirst()
    {
        CardDefinition quick = Creature("Quick", 2, 2, null, new CardKeyword("Quickstrike"));
        CardDefinition plain = Creature("Plain", 2, 2);

        Match attacks = NewMatch(Magic);
        Place(attacks, Side.Player, 0, quick);
        Place(attacks, Side.Opponent, 0, plain);
        AttackResult first = Assert.Single(Battle(attacks));
        Assert.True(first.BlockerDestroyed);
        Assert.False(first.AttackerDestroyed);

        Match blocks = NewMatch(Magic);
        Place(blocks, Side.Player, 0, plain);
        Place(blocks, Side.Opponent, 0, quick);
        AttackResult second = Assert.Single(Battle(blocks));
        Assert.True(second.AttackerDestroyed);
        Assert.False(second.BlockerDestroyed);

        Match both = NewMatch(Magic);
        Place(both, Side.Player, 0, quick);
        Place(both, Side.Opponent, 0, quick);
        AttackResult together = Assert.Single(Battle(both));
        Assert.True(together.AttackerDestroyed);
        Assert.True(together.BlockerDestroyed);
    }

    /// <summary>Doublestrike deals damage first and again with the regular damage, as Magic's double strike does.</summary>
    [Fact]
    public void DoublestrikeDealsDamageTwice()
    {
        CardDefinition twice = Creature("Twice", 2, 2, null, new CardKeyword("Doublestrike"));

        // Two strikes of 2 destroy a 3-defense blocker that one would not; it hits back once, with the regular damage.
        Match match = NewMatch(Magic with { DamageCarriesOver = true });
        Place(match, Side.Player, 0, twice);
        Place(match, Side.Opponent, 0, Creature("Blocker", 1, 3));
        AttackResult result = Assert.Single(Battle(match));
        Assert.True(result.BlockerDestroyed);
        Assert.False(result.AttackerDestroyed);

        // Against a blocker with Quickstrike the two strike together first, then it is done.
        Match quick = NewMatch(Magic);
        Place(quick, Side.Player, 0, twice);
        Place(quick, Side.Opponent, 0, Creature("Quick", 2, 2, null, new CardKeyword("Quickstrike")));
        AttackResult together = Assert.Single(Battle(quick));
        Assert.True(together.AttackerDestroyed);
        Assert.True(together.BlockerDestroyed);

        // With Overrun the second strike goes on to the other side once the blocker is gone.
        CardDefinition trampler = Creature("Trampler", 3, 3, null, new CardKeyword("Doublestrike"), new CardKeyword("Overrun"));
        Match over = NewMatch(Magic);
        Place(over, Side.Player, 0, trampler);
        Place(over, Side.Opponent, 0, Creature("Small", 1, 1));
        AttackResult passed = Assert.Single(Battle(over));
        Assert.True(passed.BlockerDestroyed);
        Assert.Equal(2 + 3, passed.ExcessDamage);
        Assert.Equal(15, over[Side.Opponent].Life);

        // With no blocker it hits the other side in both steps.
        Match open = NewMatch(Magic);
        Place(open, Side.Player, 0, twice);
        Battle(open);
        Assert.Equal(16, open[Side.Opponent].Life);
    }

    /// <summary>Attacking taps a creature, so it cannot block; Alert is Magic's vigilance and keeps it untapped.</summary>
    [Fact]
    public void AttackingTapsUnlessAlert()
    {
        Match match = NewMatch(Magic);
        Place(match, Side.Player, 0, Creature("Plain", 1, 9));
        Place(match, Side.Player, 1, Creature("Alert", 1, 9, null, new CardKeyword("Alert")));
        Place(match, Side.Opponent, 0, Creature("W", 0, 9));
        Place(match, Side.Opponent, 1, Creature("W", 0, 9));
        Battle(match);
        Assert.True(match[Side.Player].Tired[0]);
        Assert.False(match[Side.Player].Tired[1]);

        // On the other side's turn a tired creature cannot block, so the attacker is not blocked.
        Match turn = NewMatch(Magic);
        Place(turn, Side.Player, 0, Creature("Hitter", 2, 2));
        Place(turn, Side.Opponent, 0, Creature("Tired", 0, 9));
        turn[Side.Opponent].Tired[0] = true;
        AttackResult only = Assert.Single(Battle(turn));
        Assert.Null(only.Blocker);
        Assert.Equal(18, turn[Side.Opponent].Life);
    }

    /// <summary>Formation is Magic's banding: the band's side assigns the damage dealt to any of its members.</summary>
    [Fact]
    public void FormationLetsABandAssignDamage()
    {
        CardDefinition weak = Creature("Weak", 1, 1, null, new CardKeyword("Formation"));
        CardDefinition tough = Creature("Tough", 0, 5, null, new CardKeyword("Formation"));
        Match band = NewMatch(MatchTests.Rules);
        Place(band, Side.Player, 0, Creature("Hitter", 3, 3));
        Place(band, Side.Opponent, 0, weak);
        Place(band, Side.Opponent, 1, tough);
        AttackResult banded = Assert.Single(Battle(band));
        Assert.False(banded.BlockerDestroyed);
        Assert.NotNull(band[Side.Opponent].CardAt(0));

        Match alone = NewMatch(MatchTests.Rules);
        Place(alone, Side.Player, 0, Creature("Hitter", 3, 3));
        Place(alone, Side.Opponent, 0, weak);
        Assert.True(Assert.Single(Battle(alone)).BlockerDestroyed);

        // One creature without Formation may join a band that has it; creatures with a gap between them are not a band.
        Match plain = NewMatch(MatchTests.Rules);
        Place(plain, Side.Player, 0, Creature("Hitter", 3, 3));
        Place(plain, Side.Opponent, 0, weak);
        Place(plain, Side.Opponent, 1, Creature("Wall", 0, 5));
        Assert.False(Assert.Single(Battle(plain)).BlockerDestroyed);

        Match apart = NewMatch(MatchTests.Rules);
        Place(apart, Side.Player, 0, Creature("Hitter", 3, 3));
        Place(apart, Side.Opponent, 0, Creature("Soft", 1, 1));
        Place(apart, Side.Opponent, 2, tough);
        Assert.True(Assert.Single(Battle(apart)).BlockerDestroyed);
    }

    /// <summary>Lifedrain gains the creature's side the damage it deals, to a creature or to a side.</summary>
    [Fact]
    public void LifedrainGainsLife()
    {
        CardDefinition drainer = Creature("Drainer", 3, 3, null, new CardKeyword("Lifedrain"));
        Match match = NewMatch();
        Place(match, Side.Player, 0, drainer);
        Place(match, Side.Player, 1, drainer);
        Place(match, Side.Opponent, 1, Creature("Wall", 0, 9));
        List<AttackResult> attacks = Battle(match);
        Assert.Equal([3, 3], attacks.Select(a => a.LifeGained));
        Assert.Equal(26, match[Side.Player].Life);
        Assert.Equal(17, match[Side.Opponent].Life);
    }

    /// <summary>Overrun sends the damage a blocker cannot take on to its side, with the rule that does this switched off.</summary>
    [Fact]
    public void OverrunTramplesOver()
    {
        Match match = NewMatch();
        Place(match, Side.Player, 0, Creature("Trampler", 5, 5, null, new CardKeyword("Overrun")));
        Place(match, Side.Player, 1, Creature("Plain", 5, 5));
        Place(match, Side.Opponent, 0, Creature("Small", 1, 2));
        Place(match, Side.Opponent, 1, Creature("Small", 1, 2));
        List<AttackResult> attacks = Battle(match);
        Assert.Equal([3, 0], attacks.Select(a => a.ExcessDamage));
        Assert.Equal(17, match[Side.Opponent].Life);
    }

    /// <summary>Ward is Magic's protection: it stops a colour's spells targeting, damaging and blocking.</summary>
    [Fact]
    public void WardIsProtectionFromAColour()
    {
        CardDefinition warded = Creature("Warded", 2, 2, "Blue", new CardKeyword("Ward", "Red"));
        CardDefinition redBolt = new("rb", "Red Bolt", Cost: 0, Type: CardType.Ritual, Damage: 5, Color: "Red");
        CardDefinition blueBolt = redBolt with { Id = "bb", Name = "Blue Bolt", Color = "Blue" };
        Assert.True(Match.IsProtectedFrom(warded, redBolt));
        Assert.False(Match.IsProtectedFrom(warded, blueBolt));
        Assert.False(Match.IsProtectedFrom(warded, Weak));
        Assert.False(Match.CanTarget(redBolt, warded));
        Assert.True(Match.CanTarget(blueBolt, warded));

        // A spell of that colour cannot be cast when the warded creature is the only target, and the other colour can.
        foreach ((CardDefinition bolt, bool allowed) in new[] { (redBolt, false), (blueBolt, true) })
        {
            Match match = NewMatch(player: bolt);
            Place(match, Side.Opponent, 2, warded);
            Assert.Equal(allowed, match.CanCastAt(0, 2));
            Assert.Equal(allowed, match.CanCast(0));
        }

        // Red damage does nothing to it, and it is not blocked by red; others do hurt it.
        Match fight = NewMatch();
        Place(fight, Side.Player, 0, Creature("Red Attacker", 9, 9, "Red"));
        Place(fight, Side.Player, 1, Creature("Blue Attacker", 9, 9, "Blue"));
        Place(fight, Side.Opponent, 0, warded);
        Place(fight, Side.Opponent, 1, warded);
        List<AttackResult> attacks = Battle(fight);
        Assert.False(attacks[0].BlockerDestroyed);
        Assert.NotNull(fight[Side.Opponent].CardAt(0));
        Assert.True(attacks[1].BlockerDestroyed);

        Match unblocked = NewMatch();
        Place(unblocked, Side.Player, 0, warded);
        Place(unblocked, Side.Opponent, 0, Creature("Red Wall", 0, 9, "Red"));
        AttackResult only = Assert.Single(Battle(unblocked));
        Assert.Null(only.Blocker);
        Assert.Equal(18, unblocked[Side.Opponent].Life);
    }

    /// <summary>Revive is Magic's regenerate: pay to keep a creature that would be destroyed; it is tired and its damage goes.</summary>
    [Fact]
    public void ReviveKeepsACreatureForShards()
    {
        GameRules spends = MatchTests.Rules with { CastingSpendsShards = true, DamageCarriesOver = true };
        CardDefinition tough = Creature("Reviver", 1, 4, null, new CardKeyword("Revive", null, 1));
        Match match = NewMatch(spends);
        Place(match, Side.Opponent, 0, tough);
        match[Side.Opponent].Shards = 2;
        match[Side.Opponent].Damage[0] = 2;
        Place(match, Side.Player, 0, Creature("Hitter", 9, 9));
        Place(match, Side.Player, 1, Creature("Hitter", 9, 9));
        Place(match, Side.Opponent, 1, tough);
        match.BeginBattle();
        AttackResult first = match.StepBattle()!;
        Assert.True(first.BlockerRevived);
        Assert.False(first.BlockerDestroyed);
        Assert.Equal(0, match[Side.Opponent].Damage[0]);
        Assert.True(match[Side.Opponent].Tired[0]);
        Assert.True(match.IsAsleep(Side.Opponent, 0));
        Assert.Equal(1, match[Side.Opponent].Shards);

        // Paid again, once there is Shards for it.
        AttackResult second = match.StepBattle()!;
        Assert.True(second.BlockerRevived);
        Assert.Equal(0, match[Side.Opponent].Shards);
    }

    /// <summary>A creature with no Shards to pay for its Revive is destroyed, and a tired one cannot attack until its turn begins.</summary>
    [Fact]
    public void ReviveNeedsShardAndTiredCreaturesWait()
    {
        GameRules spends = MatchTests.Rules with { CastingSpendsShards = true };
        CardDefinition tough = Creature("Reviver", 1, 4, null, new CardKeyword("Revive", null, 3));
        Match match = NewMatch(spends);
        Place(match, Side.Opponent, 0, tough);
        match[Side.Opponent].Shards = 2;
        Place(match, Side.Player, 0, Creature("Hitter", 9, 9));
        AttackResult hit = Assert.Single(Battle(match));
        Assert.True(hit.BlockerDestroyed);
        Assert.Null(match[Side.Opponent].CardAt(0));

        Match tired = NewMatch();
        Place(tired, Side.Player, 0, Weak);
        tired[Side.Player].Tired[0] = true;
        Assert.Empty(Battle(tired));
        // The opponent's turn passes, and the player's begins: the creature is rested.
        Assert.Equal(Side.Opponent, tired.Current);
        Battle(tired);
        Assert.Equal(Side.Player, tired.Current);
        Assert.False(tired[Side.Player].Tired[0]);
    }
}

using SuperFightingFight.Core;
using Xunit;

namespace SuperFightingFight.Tests;

public class MatchTests
{
    private static Character Find(string id) => Roster.All.Single(c => c.Id == id);

    private static Match Start(string left = "kaito", string right = "kaito", MatchRules? rules = null)
    {
        var match = new Match(Find(left), Find(right), rules);
        Run(match, 121);
        Assert.Equal(MatchPhase.Fighting, match.Phase);
        return match;
    }

    private static void Run(Match match, int frames, Buttons left = Buttons.None, Buttons right = Buttons.None)
    {
        for (var i = 0; i < frames; i++)
        {
            match.Step(left, right);
        }
    }

    private static void Approach(Match match)
    {
        match.Fighters[0].Position.X = -50;
        match.Fighters[1].Position.X = 50;
    }

    [Fact]
    public void Roster_has_ten_characters_and_five_stages()
    {
        Assert.Equal(10, Roster.All.Select(c => c.Id).Distinct().Count());
        Assert.Equal(5, Stage.All.Select(s => s.Theme).Distinct().Count());
        Assert.All(Roster.All, c => Assert.Equal(3, c.Specials.Count));
    }

    [Fact]
    public void Jab_damages_an_opponent_in_range()
    {
        var match = Start();
        Approach(match);
        Run(match, 1, Buttons.LightPunch);
        Run(match, 20);
        Assert.True(match.Fighters[1].Health < match.Fighters[1].Character.Health);
    }

    [Fact]
    public void Simultaneous_hits_trade()
    {
        var match = Start();
        Approach(match);
        Run(match, 1, Buttons.LightPunch, Buttons.LightPunch);
        Run(match, 20);
        Assert.All(match.Fighters, f => Assert.True(f.Health < f.Character.Health));
    }

    [Theory]
    [InlineData(Buttons.Right, true)]
    [InlineData(Buttons.None, false)]
    public void Holding_back_blocks(Buttons guard, bool blocked)
    {
        var match = Start();
        Approach(match);
        Run(match, 1, Buttons.LightPunch, guard);
        Run(match, 20, right: guard);
        Assert.Equal(blocked, match.Fighters[1].Health == match.Fighters[1].Character.Health);
    }

    [Fact]
    public void Sweep_beats_a_standing_guard()
    {
        var match = Start();
        Approach(match);
        Run(match, 1, Buttons.Down | Buttons.HeavyKick, Buttons.Right);
        Run(match, 25, Buttons.Down, Buttons.Right);
        Assert.True(match.Fighters[1].Health < match.Fighters[1].Character.Health);
    }

    [Fact]
    public void Quarter_circle_punch_throws_a_projectile_and_spends_spirit()
    {
        var match = Start();
        Run(match, 2, Buttons.Down);
        Run(match, 2, Buttons.Down | Buttons.Right);
        Run(match, 2, Buttons.Right | Buttons.HeavyPunch);
        Run(match, 16);
        Assert.Single(match.Shots);
        Assert.True(match.Fighters[0].Spirit < Fighter.MaxSpirit);
    }

    [Fact]
    public void Taunt_drains_the_opponents_spirit()
    {
        var match = Start();
        Run(match, 40, Buttons.MediumPunch | Buttons.MediumKick);
        Assert.True(match.Fighters[1].Spirit < 80);
    }

    [Fact]
    public void Time_over_awards_the_round_to_the_healthier_fighter()
    {
        var match = Start(rules: new MatchRules(1, 2));
        Approach(match);
        Run(match, 1, Buttons.LightPunch);
        Run(match, 600);
        Assert.Equal(MatchPhase.Finished, match.Phase);
        Assert.Same(match.Fighters[0], match.Winner);
    }

    [Theory]
    [MemberData(nameof(Characters))]
    public void Every_special_and_super_can_be_performed_with_its_command(string id)
    {
        var character = Find(id);
        foreach (var special in character.Specials.Append(character.Super))
        {
            var match = Start(id);
            var me = match.Fighters[0];
            if (special == character.Super)
            {
                me.Position.X = -100;
                Run(match, 1);
                GiveMeter(match);
            }

            var button = special.Button == Buttons.Punches ? Buttons.HeavyPunch : Buttons.HeavyKick;
            Buttons[] steps = special.Motion switch
            {
                Motion.QuarterForward => [Buttons.Down, Buttons.Down | Buttons.Right, Buttons.Right],
                Motion.QuarterBack => [Buttons.Down, Buttons.Down | Buttons.Left, Buttons.Left],
                Motion.DragonPunch => [Buttons.Right, Buttons.Down, Buttons.Down | Buttons.Right],
                Motion.HalfForward => [Buttons.Left, Buttons.Down, Buttons.Right],
                Motion.DoubleQuarter => [Buttons.Down, Buttons.Right, Buttons.Down, Buttons.Right],
                Motion.ChargeBackForward => [.. Enumerable.Repeat(Buttons.Left, 40), Buttons.Right],
                _ => [.. Enumerable.Repeat(Buttons.Down, 40), Buttons.Up],
            };
            foreach (var step in steps[..^1])
            {
                Run(match, 1, step);
            }

            Run(match, 1, steps[^1] | button);
            Assert.True(me.Special == special, $"{character.Name} did not perform {special.Move.Name}");
        }
    }

    private static void GiveMeter(Match match) => match.Fighters[0].Meter = Fighter.MaxMeter;

    [Theory]
    [MemberData(nameof(Characters))]
    public void Computer_matches_finish_for_every_character(string id)
    {
        var index = Roster.All.ToList().FindIndex(c => c.Id == id);
        var match = new Match(Find(id), Roster.All[(index + 3) % Roster.All.Count]);
        CpuPlayer[] players = [new(Difficulty.Hard, index), new(Difficulty.Normal, index + 100)];
        for (var frame = 0; frame < 60 * 60 * 8 && match.Phase != MatchPhase.Finished; frame++)
        {
            match.Step(players[0].Next(match, 0), players[1].Next(match, 1));
            Assert.All(match.Fighters, f =>
            {
                Assert.InRange(f.Position.X, -Match.HalfWidth, Match.HalfWidth);
                Assert.True(float.IsFinite(f.Position.Y));
                Assert.InRange(f.Health, 0, f.Character.Health);
            });
        }

        Assert.Equal(MatchPhase.Finished, match.Phase);
    }

    [Fact]
    public void Every_pairing_survives_a_long_computer_fight()
    {
        for (var a = 0; a < Roster.All.Count; a++)
        {
            for (var b = 0; b < Roster.All.Count; b++)
            {
                var match = new Match(Roster.All[a], Roster.All[b]);
                CpuPlayer[] players = [new(Difficulty.Hard, (a * 31) + b), new(Difficulty.Hard, (b * 37) + a + 1)];
                for (var frame = 0; frame < 60 * 60 * 8 && match.Phase != MatchPhase.Finished; frame++)
                {
                    match.Step(players[0].Next(match, 0), players[1].Next(match, 1));
                }

                Assert.Equal(MatchPhase.Finished, match.Phase);
            }
        }
    }

    public static TheoryData<string> Characters => [.. Roster.All.Select(c => c.Id)];
}

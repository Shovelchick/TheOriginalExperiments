using Footballs.Config;
using Footballs.Sim;
using Xunit.Abstractions;

namespace Footballs.Tests;

public class MatchTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;

    [Fact]
    public void CpuMatchesRunToFullTimeWithBothSidesPlaying()
    {
        var totals = new Dictionary<string, int>();
        int american = 0, soccer = 0;
        const int matches = 40;
        for (int seed = 0; seed < matches; seed++)
        {
            var match = new Match(null, seed);
            int frames = 0, quiet = 0;
            var last = match.Phase;
            while (match.Phase != Phase.FullTime)
            {
                match.Update(Step, default);
                while (match.TryDequeue(out var e))
                {
                    if (e is Announcement a)
                    {
                        totals[a.Title] = totals.GetValueOrDefault(a.Title) + 1;
                    }
                }

                // Open play may go on, but the game must never wedge in one phase.
                quiet = match.Phase == last ? quiet + 1 : 0;
                last = match.Phase;
                Assert.True(quiet < 60 * 90, $"seed {seed}: stuck in {match.Phase}");
                Assert.True(++frames < 60 * 60 * 40, $"seed {seed}: never finished");
                Assert.True(float.IsFinite(match.Ball.Position.LengthSquared()));
                Assert.All(match.Players, p => Assert.True(float.IsFinite(p.Position.LengthSquared())));
            }

            american += match.AmericanScore;
            soccer += match.SoccerScore;
        }

        foreach (var (title, count) in totals.OrderByDescending(t => t.Value))
        {
            output.WriteLine($"{title}: {(float)count / matches:0.0} per match");
        }

        output.WriteLine($"average score {(float)american / matches:0.0} - {(float)soccer / matches:0.0}");
        Assert.True(american > 0 && soccer > 0);
    }

    [Theory]
    [InlineData((int)Side.American)]
    [InlineData((int)Side.Soccer)]
    public void EachSideOpensWithItsOwnSport(int sideValue)
    {
        var side = (Side)sideValue;
        var match = new Match(side, 1);
        Assert.Equal(side == Side.American ? Phase.PreSnap : Phase.Restart, match.Phase);
        Assert.Equal(side, match.Possession);
        Assert.Equal(11, match.Team(Side.American).Count());
        Assert.Equal(11, match.Team(Side.Soccer).Count());
    }

    [Fact]
    public void FirstSeriesIsFirstAndTenFromOwnTwentyFive()
    {
        var match = new Match(Side.American, 1);
        Assert.Equal(1, match.Down);
        Assert.Equal(-25f, match.LineOfScrimmage);
        Assert.Equal(-25f + GameRules.FirstDownYards, match.FirstDownX);
    }

    [Theory]
    [InlineData((int)PlayCall.Pass)]
    [InlineData((int)PlayCall.Run)]
    [InlineData((int)PlayCall.FieldGoal)]
    [InlineData((int)PlayCall.Punt)]
    public void EveryPlayCallLeavesThePreSnap(int callValue)
    {
        var call = (PlayCall)callValue;
        var match = new Match(Side.American, 1);
        for (int i = 0; i < 60 * 20 && match.Phase == Phase.PreSnap; i++)
        {
            match.Update(Step, new Command { Call = call });
        }

        Assert.NotEqual(Phase.PreSnap, match.Phase);
        Assert.Equal(call, match.Call);
    }

    [Fact]
    public void ThePersonCanSnapAndThrow()
    {
        var match = new Match(Side.American, 4);
        RunUntil(match, new Command { Action = true }, () => match.Phase == Phase.FootballLive);
        RunUntil(match, default, () => match.PhaseTime > 0.4f);
        match.Update(Step, new Command { Action = true });
        Assert.Equal(BallFlight.Pass, match.Ball.Flight);
    }

    [Fact]
    public void ThePersonCanKickOffAndShoot()
    {
        var match = new Match(Side.Soccer, 4);
        RunUntil(match, new Command { Action = true }, () => match.Phase == Phase.SoccerLive);
        RunUntil(match, default, () => match.Ball.Holder?.Side == Side.Soccer);
        match.Update(Step, new Command { Shoot = true });
        match.Update(Step, new Command { ShootReleased = true });
        Assert.Equal(BallFlight.Shot, match.Ball.Flight);
    }

    /// <summary>Mash the controls at random for a long time with each team.</summary>
    [Theory]
    [InlineData((int)Side.American)]
    [InlineData((int)Side.Soccer)]
    public void RandomInputNeverBreaksAMatch(int sideValue)
    {
        for (int seed = 0; seed < 6; seed++)
        {
            var random = new Random(seed);
            var match = new Match((Side)sideValue, seed);
            var input = default(Command);
            for (int frame = 0; frame < 60 * 60 * 12 && match.Phase != Phase.FullTime; frame++)
            {
                if (frame % 20 == 0)
                {
                    input = new Command(
                        new(random.Next(-1, 2), random.Next(-1, 2)), random.Next(2) == 0, false,
                        random.Next(4) == 0, false, false, null);
                }

                var now = input with
                {
                    Action = random.Next(40) == 0,
                    ShootReleased = random.Next(60) == 0,
                    Switch = random.Next(90) == 0,
                    Call = random.Next(120) == 0 ? (PlayCall)random.Next(4) : null,
                };
                match.Update(Step, now);
                while (match.TryDequeue(out _))
                {
                }

                Assert.True(float.IsFinite(match.Ball.Position.LengthSquared()));
            }
        }
    }

    private static void RunUntil(Match match, Command input, Func<bool> done)
    {
        for (int i = 0; i < 60 * 20; i++)
        {
            if (done())
            {
                return;
            }

            match.Update(Step, input);
        }

        Assert.Fail($"Condition not reached; phase {match.Phase}");
    }
}

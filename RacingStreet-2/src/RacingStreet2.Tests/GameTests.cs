using Microsoft.Xna.Framework;
using RacingStreet2.Core;
using RacingStreet2.Sim;
using RacingStreet2.World;

namespace RacingStreet2.Tests;

public sealed class CityFixture
{
    public CityData City { get; } = CityData.Load();
    public Route[] Routes { get; }

    public CityFixture()
    {
        var terrain = new Terrain(City);
        Routes = [.. City.Stages.Select(s => new Route(s, City.Streets, terrain))];
    }
}

public sealed class GameTests(CityFixture fixture) : IClassFixture<CityFixture>
{
    private const float Dt = 1f / 60;

    [Fact]
    public void CityDataHoldsFiveStagesAndThousandsOfBuildings()
    {
        Assert.Equal(5, fixture.City.Stages.Count);
        Assert.True(fixture.City.Buildings.Count > 5000);
        Assert.NotEmpty(fixture.City.Water);
        Assert.NotEmpty(fixture.City.Parks);
    }

    [Fact]
    public void RoutesAreEvenlySampledAndFinite()
    {
        foreach (var route in fixture.Routes)
        {
            Assert.True(route.Length > 2000, route.Name);
            for (int i = 1; i < route.Samples.Length; i++)
            {
                var a = route.Samples[i - 1];
                var b = route.Samples[i];
                var step = new Vector2(b.Position.X - a.Position.X, b.Position.Z - a.Position.Z).Length();
                Assert.InRange(step, 0.5f, Route.Step + 0.01f);
                Assert.True(float.IsFinite(b.Curvature) && float.IsFinite(b.Forward.X), route.Name);
            }
        }
    }

    [Fact]
    public void CarWaitsForTheCountdown()
    {
        var session = new Session(fixture.Routes[0]);
        float start = session.Distance;
        session.Update(1f, new DriveInput { Throttle = 1 });
        Assert.Equal(start, session.Distance);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void AutopilotCanFinishEveryStage(int stage)
    {
        var session = new Session(fixture.Routes[stage], seed: 4);
        for (int i = 0; i < 60 * 600 && !session.Ended; i++)
        {
            // Armour and clock are topped up: this checks the course, not the autopilot's skill.
            session.Armor = 100;
            session.TimeLeft = 60;
            session.Update(Dt, session.AutoDrive());
        }
        Assert.True(session.Complete, $"Stopped at {session.Distance:0} of {session.Finish:0} m.");
    }

    [Fact]
    public void RunningOutOfTimeFailsTheStage()
    {
        var session = new Session(fixture.Routes[0]);
        for (int i = 0; i < 60 * 120 && !session.Ended; i++) session.Update(Dt, default);
        Assert.True(session.Failed);
        Assert.Equal("TIME UP", session.FailReason);
    }

    [Theory]
    [InlineData(0f, 9f)]
    [InlineData(9f, 0f)]
    [InlineData(-9f, -3f)]
    public void CameraKeepsTheCarInViewThroughSharpBends(float x, float z)
    {
        var eye = new Vector3(0, 2, 0);
        var car = new Vector3(0, 0, 7);
        var target = Maths.KeepInView(eye, car, new Vector3(x, 1, z), 0.3f);
        var view = new Vector2(target.X - eye.X, target.Z - eye.Z);
        var toCar = new Vector2(car.X - eye.X, car.Z - eye.Z);
        float off = MathF.Acos(Math.Clamp(Vector2.Dot(Vector2.Normalize(view), Vector2.Normalize(toCar)), -1, 1));
        Assert.True(off <= 0.301f, $"{off} radians off axis");
    }

    [Fact]
    public void TriangulationCoversAConcaveFootprint()
    {
        Vector2[] shape = [new(0, 0), new(4, 0), new(4, 2), new(2, 2), new(2, 4), new(0, 4)];
        var index = Maths.Triangulate(shape);
        float area = 0;
        for (int i = 0; i < index.Count; i += 3)
            area += MathF.Abs(Maths.Cross(shape[index[i + 1]] - shape[index[i]], shape[index[i + 2]] - shape[index[i]])) / 2;
        Assert.Equal(12f, area, 3);
    }
}

using GloomAndGlitter.World;
using Microsoft.Xna.Framework;

namespace GloomAndGlitter.Tests;

public class LevelTests
{
    [Fact]
    public void AllMapsAreRectangularAndLinked()
    {
        foreach (var def in WorldData.Levels)
        {
            Assert.All(def.Map, r => Assert.Equal(def.Map[0].Length, r.Length));
            var lvl = new Level(def);
            if (def.West != null)
            {
                Assert.NotNull(lvl.FindMarker('W'));
                Assert.NotNull(new Level(WorldData.Level(def.West)).FindMarker('E'));
            }
            if (def.East != null)
            {
                Assert.NotNull(lvl.FindMarker('E'));
                Assert.NotNull(new Level(WorldData.Level(def.East)).FindMarker('W'));
            }
            foreach (var (door, link) in def.Doors ?? new Dictionary<char, DoorLink>())
            {
                Assert.NotNull(lvl.FindMarker(door));
                var other = WorldData.Level(link.Level);
                Assert.NotNull(new Level(other).FindMarker(link.Door));
                Assert.Equal(new DoorLink(def.Id, door), other.Doors![link.Door]);
            }
            Assert.Equal(def.Chests?.Length ?? 0, lvl.MarkersOf('K').Count());
            foreach (var c in def.Chests ?? []) Assert.True(Items.ItemDatabase.TryGet(c, out _), c);
            if (def.Boss != null)
            {
                Assert.NotNull(lvl.FindMarker('B'));
                Assert.NotNull(lvl.ArenaCols);
            }
        }
    }

    private static Vector2 Feet(Level l, char c) => l.FindMarker(c)!.Value.Feet;

    private static bool ReachesMarker(Reachability.Result r, Level l, char c, int index = 0)
    {
        var m = l.MarkersOf(c).ElementAt(index);
        return r.Ground.Contains(new Point(m.X, m.Y));
    }

    [Theory]
    // level, from, doubleJump, dash, bomb, target, index, expected
    [InlineData("cath1", 'P', false, false, false, 'E', 0, true)]
    [InlineData("cath1", 'P', false, false, false, 'K', 0, true)]
    [InlineData("cath1", 'P', false, false, false, 'S', 0, true)]
    [InlineData("cath1", 'P', false, false, false, 'V', 0, true)]
    [InlineData("cath1", 'P', false, false, false, '1', 0, false)]
    [InlineData("cath1", 'P', true, false, false, '1', 0, true)]
    [InlineData("cath1", 'P', true, false, false, 'W', 0, false)]
    [InlineData("cath1", 'P', true, true, false, 'W', 0, true)]
    [InlineData("cath1", 'P', true, true, false, '2', 0, false)]
    [InlineData("cath1", 'P', true, true, true, '2', 0, true)]
    [InlineData("cath1", 'E', false, false, false, 'P', 0, true)]
    [InlineData("cath1", 'W', true, true, false, 'P', 0, true)]
    [InlineData("cath2", 'W', false, false, false, 'E', 0, true)]
    [InlineData("cath2", 'W', false, false, false, 'B', 0, true)]
    [InlineData("cath2", 'W', false, false, false, 'K', 1, true)]
    [InlineData("cath2", 'W', true, true, false, 'K', 0, false)]
    [InlineData("cath2", 'W', true, true, true, 'K', 0, true)]
    [InlineData("cath2", 'E', false, false, false, 'W', 0, true)]
    [InlineData("cath3", 'W', false, false, false, 'B', 0, true)]
    [InlineData("cath3", 'W', false, false, false, 'S', 0, true)]
    [InlineData("cath3", 'W', false, false, false, 'K', 0, true)]
    [InlineData("cath3", 'W', false, false, false, 'K', 1, false)]
    [InlineData("cath3", 'W', true, false, false, 'K', 1, true)]
    [InlineData("cath3", 'B', true, false, false, 'W', 0, true)]
    [InlineData("cata1", '1', true, false, false, 'E', 0, true)]
    [InlineData("cata1", '1', true, false, false, 'K', 0, true)]
    [InlineData("cata1", '1', true, false, false, 'K', 1, true)]
    [InlineData("cata1", '1', false, false, false, 'K', 0, false)]
    [InlineData("cata1", 'E', true, false, false, '1', 0, true)]
    [InlineData("cata2", 'W', true, false, false, 'B', 0, true)]
    [InlineData("cata2", 'W', true, false, false, 'E', 0, true)]
    [InlineData("cata2", 'W', true, false, false, 'K', 0, true)]
    [InlineData("cata2", 'W', true, false, false, 'K', 1, false)]
    [InlineData("cata2", 'W', true, true, false, 'K', 1, true)]
    [InlineData("cata2", 'E', true, false, false, 'W', 0, true)]
    [InlineData("cata3", 'W', true, false, false, 'B', 0, true)]
    [InlineData("cata3", 'W', true, false, false, 'K', 0, true)]
    [InlineData("cem1", 'E', true, true, false, 'W', 0, true)]
    [InlineData("cem1", 'E', true, true, false, 'S', 0, true)]
    [InlineData("cem1", 'E', true, true, false, 'K', 0, true)]
    [InlineData("cem1", 'E', true, true, false, 'K', 1, true)]
    [InlineData("cem1", 'E', true, true, false, 'K', 2, false)]
    [InlineData("cem1", 'E', true, true, true, 'K', 2, true)]
    [InlineData("cem1", 'W', true, true, false, 'E', 0, true)]
    [InlineData("cem2", 'E', true, true, false, 'W', 0, true)]
    [InlineData("cem2", 'E', true, true, false, 'B', 0, true)]
    [InlineData("cem2", 'E', true, true, false, 'K', 0, true)]
    [InlineData("cem2", 'E', true, true, false, 'K', 1, false)]
    [InlineData("cem2", 'E', true, true, true, 'K', 1, true)]
    [InlineData("cem2", 'W', true, true, false, 'E', 0, true)]
    [InlineData("cem3", 'E', true, true, false, 'B', 0, true)]
    [InlineData("cem3", 'E', true, true, false, 'K', 0, true)]
    [InlineData("spire1", '1', true, true, true, 'E', 0, true)]
    [InlineData("spire1", '1', true, true, true, 'K', 0, true)]
    [InlineData("spire1", '1', true, true, false, 'E', 0, false)]
    [InlineData("spire1", 'E', true, true, true, '1', 0, true)]
    [InlineData("spire2", 'W', true, true, true, 'E', 0, true)]
    [InlineData("spire2", 'W', true, true, true, 'B', 0, true)]
    [InlineData("spire2", 'W', true, true, true, 'K', 0, true)]
    [InlineData("spire2", 'E', true, true, true, 'W', 0, true)]
    [InlineData("spire3", 'W', true, true, true, 'B', 0, true)]
    public void ProgressionGatesWork(string levelId, char from, bool dj, bool dash, bool bomb, char target, int index, bool expected)
    {
        var level = new Level(WorldData.Level(levelId));
        var r = Reachability.Explore(level, Feet(level, from), dj, dash, bomb);
        bool reached = target switch
        {
            'W' when WorldData.Level(levelId).West != null && !"W".Equals(from.ToString()) && level.FindMarker('W') is { } wm
                => r.ExitWest || r.Ground.Contains(new Point(wm.X, wm.Y)),
            'E' when WorldData.Level(levelId).East != null && level.FindMarker('E') is { } em
                => r.ExitEast || r.Ground.Contains(new Point(em.X, em.Y)),
            'B' => r.Ground.Any(p => p.X >= level.ArenaCols!.Value.Min && p.X <= level.ArenaCols!.Value.Max),
            _ => ReachesMarker(r, level, target, index),
        };
        Assert.True(expected == reached, $"{levelId}: from {from} to {target}[{index}] with dj={dj} dash={dash} bomb={bomb}: expected {expected}, got {reached}");
    }
}

using GloomAndGlitter2.Entities;
using GloomAndGlitter2.World;
using Microsoft.Xna.Framework;

namespace GloomAndGlitter2.Tests;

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

    private sealed record Abilities(bool Dash, bool Bomb, bool Drop);

    /// <summary>
    /// Plays the whole world with the real movement code: start in the foyer with no abilities, walk every
    /// exit that can be reached, take each boss's reward, and repeat until nothing new opens up.
    /// </summary>
    private static (HashSet<string> Rooms, HashSet<string> Bosses, HashSet<(string, Point)> Chests, List<Abilities> Order) Playthrough()
    {
        var rooms = new HashSet<string>();
        var bosses = new HashSet<string>();
        var chests = new HashSet<(string, Point)>();
        var order = new List<Abilities>();
        var entries = new HashSet<(string Level, char Marker)> { (WorldData.StartLevel, 'P') };
        var explored = new HashSet<(string, char, Abilities)>();
        bool grew = true;
        while (grew)
        {
            grew = false;
            bool Has(string item) => bosses.Any(b => BossDefs.All[b].Rewards.Contains(item));
            var abilities = new Abilities(Has("strut"), Has("bomb"), Has("deathdrop"));
            foreach (var entry in entries.ToList())
            {
                if (!explored.Add((entry.Level, entry.Marker, abilities))) continue;
                grew = true;
                if (order.Count == 0 || order[^1] != abilities) order.Add(abilities);
                var def = WorldData.Level(entry.Level);
                var level = new Level(def);
                var reach = Reachability.Explore(level, level.FindMarker(entry.Marker)!.Value.Feet,
                    true, abilities.Dash, abilities.Bomb, abilities.Drop);
                bool At(Marker m) => reach.Ground.Contains(new Point(m.X, m.Y));
                rooms.Add(def.Id);
                foreach (var chest in level.MarkersOf('K').Where(At)) chests.Add((def.Id, new Point(chest.X, chest.Y)));
                if (def.Boss != null && reach.Ground.Any(p => p.X >= level.ArenaCols!.Value.Min && p.X <= level.ArenaCols!.Value.Max))
                    bosses.Add(def.Boss);
                if (def.West != null && reach.ExitWest) entries.Add((def.West, 'E'));
                if (def.East != null && reach.ExitEast) entries.Add((def.East, 'W'));
                foreach (var (door, link) in def.Doors ?? new Dictionary<char, DoorLink>())
                    if (At(level.FindMarker(door)!.Value)) entries.Add((link.Level, link.Door));
            }
        }
        return (rooms, bosses, chests, order);
    }

    [Fact]
    public void EveryRoomBossAndChestCanBeReachedInOrder()
    {
        var (rooms, bosses, chests, order) = Playthrough();

        var missingRooms = WorldData.Levels.Select(l => l.Id).Except(rooms).ToList();
        var missingBosses = BossDefs.All.Keys.Except(bosses).ToList();
        var missingChests = WorldData.Levels
            .SelectMany(l => new Level(l).MarkersOf('K').Select(m => (l.Id, new Point(m.X, m.Y))))
            .Except(chests).ToList();
        Assert.True(missingRooms.Count + missingBosses.Count + missingChests.Count == 0,
            $"rooms [{string.Join(", ", missingRooms)}] bosses [{string.Join(", ", missingBosses)}] chests [{string.Join(", ", missingChests)}]");
        // Strut, then bombs, then the Death Drop.
        Assert.Equal([new(false, false, false), new(true, false, false), new(true, true, false), new(true, true, true)], order);
    }

    [Theory]
    [InlineData('1', false, false, false, false)] // veil
    [InlineData('1', true, false, false, true)]
    [InlineData('2', true, false, false, false)]  // cracked wall
    [InlineData('2', true, true, false, true)]
    [InlineData('3', true, true, false, false)]   // cracked dance floor
    [InlineData('3', true, true, true, true)]
    public void FoyerDoorsStayShutUntilTheRightAbility(char door, bool dash, bool bomb, bool drop, bool expected)
    {
        var level = new Level(WorldData.Level("manor1"));
        var reach = Reachability.Explore(level, level.FindMarker('P')!.Value.Feet, true, dash, bomb, drop);
        var marker = level.FindMarker(door)!.Value;
        Assert.Equal(expected, reach.Ground.Contains(new Point(marker.X, marker.Y)));
    }

    [Theory]
    [InlineData("ball1", '3')]
    [InlineData("cit1", 'W')]
    public void NobodyGetsStuckUnderABrokenDanceFloor(string levelId, char entry)
    {
        var level = new Level(WorldData.Level(levelId));
        var pocket = level.MarkersOf('K').OrderByDescending(m => m.Y).First();
        var reach = Reachability.Explore(level, pocket.Feet, true, true, true, true);
        var back = level.FindMarker(entry)!.Value;
        Assert.True(reach.ExitWest || reach.Ground.Contains(new Point(back.X, back.Y)));
    }
}

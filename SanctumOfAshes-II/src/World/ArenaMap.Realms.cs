using Microsoft.Xna.Framework;
using SanctumOfAshesII.Core;
using SanctumOfAshesII.Gameplay;

namespace SanctumOfAshesII.World;

public enum SceneryKind
{
    IceCrystal,
    SnowPine,
    BasaltSpire,
    Obsidian,
    Mushroom,
    Reeds,
    Rock,
    BoneArch
}

public enum LiquidKind
{
    Ice,
    Lava,
    Swamp
}

public readonly record struct SceneryProp(Vector3 Position, float Scale, float Yaw, SceneryKind Kind);
public readonly record struct LiquidPool(Vector3 Center, float Radius, LiquidKind Kind);

/// <summary>The four outlying realms added by the sequel, with their scenery, camps and waypoints.</summary>
public sealed partial class ArenaMap
{
    private readonly List<SceneryProp> _scenery = [];
    private readonly List<LiquidPool> _pools = [];

    public IReadOnlyList<SceneryProp> Scenery => _scenery;
    public IReadOnlyList<LiquidPool> Pools => _pools;

    /// <summary>The ward around the Cinder Throne holds until every Crown Shard is claimed.</summary>
    public bool ThroneSealed { get; set; } = true;

    /// <summary>True for anything still protected inside the sealed throne ward.</summary>
    public bool IsWarded(Vector3 position) =>
        ThroneSealed && FlatDistanceSquared(position, GameConfig.ThroneCenter) < GameConfig.ThroneRadius * GameConfig.ThroneRadius;

    public Vector3? GetWaypoint(WorldRegion region) => region switch
    {
        WorldRegion.Ashehaven => new Vector3(0f, 0f, 2.5f),
        WorldRegion.AshenMoors => new Vector3(0f, 0f, -34f),
        WorldRegion.WhisperingWoods => new Vector3(33f, 0f, 0f),
        WorldRegion.SunkenGraveyard => new Vector3(-33f, 0f, 0f),
        WorldRegion.RuinedCathedral => new Vector3(0f, 0f, -66f),
        WorldRegion.FrostfellReach => new Vector3(-78f, 0f, -78f),
        WorldRegion.CinderWastes => new Vector3(78f, 0f, -78f),
        WorldRegion.DrownedFen => new Vector3(0f, 0f, 60f),
        _ => null
    };

    private static float FlatDistanceSquared(Vector3 a, Vector3 b)
    {
        float dx = a.X - b.X;
        float dz = a.Z - b.Z;
        return dx * dx + dz * dz;
    }

    private Vector3 ResolveRealmCollision(Vector3 pos, float radius)
    {
        foreach (var pool in _pools)
        {
            if (pool.Kind == LiquidKind.Lava) pos = PushOutCircle(pos, radius, pool.Center, pool.Radius * 0.86f);
        }
        foreach (var s in _scenery)
        {
            float solid = s.Kind switch
            {
                SceneryKind.IceCrystal => 0.7f,
                SceneryKind.SnowPine => 0.6f,
                SceneryKind.BasaltSpire => 1.1f,
                SceneryKind.Obsidian => 0.8f,
                SceneryKind.Rock => 0.9f,
                _ => 0f
            };
            if (solid > 0f) pos = PushOutCircle(pos, radius, s.Position, solid * s.Scale);
        }
        if (ThroneSealed && FlatDistanceSquared(pos, GameConfig.ThroneCenter) > 15f * 15f)
        {
            pos = PushOutCircle(pos, radius, GameConfig.ThroneCenter, GameConfig.ThroneRadius + 1.5f);
        }
        return pos;
    }

    private void BuildOuterRealms()
    {
        BuildCauseways();
        BuildRealm(
            GameConfig.FrostfellCenter, WorldRegion.FrostfellReach, seed: 1301,
            [(SceneryKind.SnowPine, 70), (SceneryKind.IceCrystal, 42), (SceneryKind.Rock, 16)],
            LiquidKind.Ice, poolCount: 9,
            primary: EnemyKind.FrostRevenant, secondary: EnemyKind.BoneArcher, third: EnemyKind.Wraith,
            boss: EnemyKind.RimeboundBoss);
        BuildRealm(
            GameConfig.CinderWastesCenter, WorldRegion.CinderWastes, seed: 2207,
            [(SceneryKind.BasaltSpire, 40), (SceneryKind.Obsidian, 46), (SceneryKind.BoneArch, 9), (SceneryKind.Rock, 14)],
            LiquidKind.Lava, poolCount: 14,
            primary: EnemyKind.EmberHound, secondary: EnemyKind.AbyssalBrute, third: EnemyKind.CultistWarlock,
            boss: EnemyKind.PyreColossus);
        BuildRealm(
            GameConfig.DrownedFenCenter, WorldRegion.DrownedFen, seed: 3109,
            [(SceneryKind.Mushroom, 56), (SceneryKind.Reeds, 110), (SceneryKind.Rock, 10), (SceneryKind.BoneArch, 6)],
            LiquidKind.Swamp, poolCount: 22,
            primary: EnemyKind.BogSpitter, secondary: EnemyKind.SkeletonWarrior, third: EnemyKind.Wraith,
            boss: EnemyKind.DrownedMother);
        BuildThrone();
        BuildBorderCamps();
    }

    private void BuildCauseways()
    {
        Color stone = new(150, 146, 156);
        Color dirt = new(134, 120, 104);
        _roads.Add(new RoadSegment(new Vector3(0f, 0.02f, 39f), new Vector3(5.6f, 1f, 33f), dirt, IsDirt: true));
        _roads.Add(new RoadSegment(new Vector3(0f, 0.02f, -117f), new Vector3(6.2f, 1f, 28f), stone));
        // Northern highway forks toward the frost and the fire.
        _roads.Add(new RoadSegment(new Vector3(-48f, 0.02f, -66f), new Vector3(62f, 1f, 5.2f), stone));
        _roads.Add(new RoadSegment(new Vector3(48f, 0.02f, -66f), new Vector3(62f, 1f, 5.2f), stone));
        _roads.Add(new RoadSegment(new Vector3(-78f, 0.02f, -85f), new Vector3(5.2f, 1f, 33f), stone));
        _roads.Add(new RoadSegment(new Vector3(78f, 0.02f, -85f), new Vector3(5.2f, 1f, 33f), stone));
        for (int i = 0; i < 4; i++)
        {
            float x = 24f + i * 16f;
            _braziers.Add(new BrazierProp(new Vector3(x, 0f, -61.5f), 0.72f));
            _braziers.Add(new BrazierProp(new Vector3(-x, 0f, -61.5f), 0.72f));
        }
        _braziers.Add(new BrazierProp(new Vector3(-4.6f, 0f, 27f), 0.72f));
        _braziers.Add(new BrazierProp(new Vector3(4.6f, 0f, 44f), 0.72f));
    }

    private void BuildRealm(
        Vector3 center,
        WorldRegion region,
        int seed,
        (SceneryKind Kind, int Count)[] scenery,
        LiquidKind liquid,
        int poolCount,
        EnemyKind primary,
        EnemyKind secondary,
        EnemyKind third,
        EnemyKind boss)
    {
        var rng = new Random(seed);
        bool south = center.Z > 0f;
        float halfX = south ? 82f : 56f;
        float halfZ = 54f;
        Vector3 waypoint = GetWaypoint(region)!.Value;
        float outward = MathF.Sign(center.X);
        // The boss lair sits beyond the realm's heart, away from town.
        Vector3 lair = south ? center + new Vector3(0f, 0f, 24f) : center + new Vector3(outward * 20f, 0f, -22f);
        Vector3[] camps = south
            ? [new(-34f, 0f, 76f), new(32f, 0f, 80f), new(-58f, 0f, 108f), new(56f, 0f, 112f), new(-22f, 0f, 112f), new(26f, 0f, 134f), new(-52f, 0f, 146f)]
            : [new(outward * 76f, 0f, -108f), new(outward * 104f, 0f, -82f), new(outward * 134f, 0f, -96f), new(outward * 100f, 0f, -112f), new(outward * 78f, 0f, -140f), new(outward * 146f, 0f, -68f), new(outward * 104f, 0f, -150f)];

        bool Clear(Vector3 pos, float margin)
        {
            if (MathF.Abs(pos.X) > HalfSize - 3f || MathF.Abs(pos.Z) > HalfSize - 3f) return false;
            if (FlatDistanceSquared(pos, lair) < (16f + margin) * (16f + margin)) return false;
            if (FlatDistanceSquared(pos, waypoint) < (10f + margin) * (10f + margin)) return false;
            foreach (var camp in camps)
            {
                if (FlatDistanceSquared(pos, camp) < (6.5f + margin) * (6.5f + margin)) return false;
            }
            foreach (var road in _roads)
            {
                if (MathF.Abs(pos.X - road.Center.X) < road.Size.X * 0.5f + 2.5f + margin
                    && MathF.Abs(pos.Z - road.Center.Z) < road.Size.Z * 0.5f + 2.5f + margin) return false;
            }
            return true;
        }

        Vector3 RandomPoint() => center + new Vector3((float)(rng.NextDouble() * 2 - 1) * halfX, 0f, (float)(rng.NextDouble() * 2 - 1) * halfZ);

        int placedPools = 0;
        for (int attempt = 0; attempt < 600 && placedPools < poolCount; attempt++)
        {
            Vector3 pos = RandomPoint();
            float radius = 3f + (float)rng.NextDouble() * (liquid == LiquidKind.Lava ? 3.4f : 5f);
            if (!Clear(pos, radius) || _pools.Any(p => FlatDistanceSquared(p.Center, pos) < MathF.Pow(p.Radius + radius, 2f))) continue;
            _pools.Add(new LiquidPool(pos, radius, liquid));
            placedPools++;
        }

        foreach (var (kind, count) in scenery)
        {
            int placed = 0;
            for (int attempt = 0; attempt < count * 8 && placed < count; attempt++)
            {
                Vector3 pos = RandomPoint();
                if (!Clear(pos, 1f) || (kind != SceneryKind.Reeds && _pools.Any(p => FlatDistanceSquared(p.Center, pos) < MathF.Pow(p.Radius + 1f, 2f)))) continue;
                _scenery.Add(new SceneryProp(pos, 0.8f + (float)rng.NextDouble() * 0.75f, (float)rng.NextDouble() * MathHelper.TwoPi, kind));
                placed++;
            }
        }

        for (int i = 0; i < camps.Length; i++)
        {
            EnemyKind a = i % 3 == 2 ? third : primary;
            EnemyKind b = i % 3 == 0 ? third : secondary;
            _camps.Add(new EncounterCamp(camps[i], region, 3 + i / 3, a, b, 5 + i % 2, HasElite: i % 2 == 1));
        }

        _camps.Add(new EncounterCamp(lair, region, 5, boss, primary, 3, HasElite: true, IsBossCamp: true));
        for (int i = 0; i < 6; i++)
        {
            float a = i * MathHelper.TwoPi / 6f;
            var pos = lair + new Vector3(MathF.Cos(a) * 14f, 0f, MathF.Sin(a) * 14f);
            _pillars.Add(new PillarProp(pos, 1.1f, i % 2 == 0 ? 6.4f : 3.4f, i % 2 == 1));
            if (i % 2 == 0) _braziers.Add(new BrazierProp(lair + new Vector3(MathF.Cos(a + 0.5f) * 12f, 0f, MathF.Sin(a + 0.5f) * 12f), 0.76f));
        }

        _braziers.Add(new BrazierProp(waypoint + new Vector3(-4.6f, 0f, -3f), 0.72f));
        _braziers.Add(new BrazierProp(waypoint + new Vector3(4.6f, 0f, -3f), 0.72f));
    }

    private void BuildThrone()
    {
        Vector3 c = GameConfig.ThroneCenter;
        for (int i = 0; i < 12; i++)
        {
            float a = i * MathHelper.TwoPi / 12f + MathHelper.Pi / 12f;
            var pos = c + new Vector3(MathF.Cos(a) * 19f, 0f, MathF.Sin(a) * 19f);
            _pillars.Add(new PillarProp(pos, 1.2f, 9.5f, Broken: false));
            _braziers.Add(new BrazierProp(c + new Vector3(MathF.Cos(a + 0.26f) * 16f, 0f, MathF.Sin(a + 0.26f) * 16f), 0.76f));
        }
        for (int i = 0; i < 10; i++)
        {
            float a = i * MathHelper.TwoPi / 10f;
            _pools.Add(new LiquidPool(c + new Vector3(MathF.Cos(a) * 27f, 0f, MathF.Sin(a) * 27f), 3.6f, LiquidKind.Lava));
        }
        _camps.Add(new EncounterCamp(c + new Vector3(0f, 0f, -4f), WorldRegion.CinderThrone, 6, EnemyKind.CinderTyrant, EnemyKind.Wraith, 0, HasElite: false, IsBossCamp: true));
    }

    private void BuildBorderCamps()
    {
        // The widened world's eastern and western marches.
        _camps.Add(new EncounterCamp(new Vector3(120f, 0f, -14f), WorldRegion.WhisperingWoods, 3, EnemyKind.EmberHound, EnemyKind.BoneArcher, 6, HasElite: true));
        _camps.Add(new EncounterCamp(new Vector3(138f, 0f, 26f), WorldRegion.WhisperingWoods, 4, EnemyKind.Wraith, EnemyKind.AbyssalBrute, 6, HasElite: true));
        _camps.Add(new EncounterCamp(new Vector3(-118f, 0f, 14f), WorldRegion.SunkenGraveyard, 3, EnemyKind.Wraith, EnemyKind.SkeletonWarrior, 7, HasElite: true));
        _camps.Add(new EncounterCamp(new Vector3(-140f, 0f, -22f), WorldRegion.SunkenGraveyard, 4, EnemyKind.FrostRevenant, EnemyKind.BoneArcher, 6, HasElite: true));
        _camps.Add(new EncounterCamp(new Vector3(-22f, 0f, -52f), WorldRegion.AshenMoors, 2, EnemyKind.BoneArcher, EnemyKind.EmberHound, 5, HasElite: false));
        var rng = new Random(881);
        for (int i = 0; i < 90; i++)
        {
            float side = i % 2 == 0 ? 1f : -1f;
            float x = side * (104f + (float)rng.NextDouble() * 62f);
            float z = -46f + (float)rng.NextDouble() * 200f;
            var pos = new Vector3(x, 0f, z);
            if (MathF.Abs(x - 120f) < 9f && MathF.Abs(z + 14f) < 9f) continue;
            if (MathF.Abs(x - 138f) < 9f && MathF.Abs(z - 26f) < 9f) continue;
            if (MathF.Abs(x + 118f) < 9f && MathF.Abs(z - 14f) < 9f) continue;
            if (MathF.Abs(x + 140f) < 9f && MathF.Abs(z + 22f) < 9f) continue;
            _trees.Add(new TreeProp(pos, 1.0f + (float)rng.NextDouble() * 0.6f, (float)rng.NextDouble() * MathHelper.TwoPi, Dead: side < 0f || rng.NextDouble() < 0.2));
        }
    }
}

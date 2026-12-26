using Microsoft.Xna.Framework;
using SanctumOfAshesII.Core;
using SanctumOfAshesII.Gameplay;

namespace SanctumOfAshesII.World;

public enum WorldRegion
{
    Ashehaven,
    AshenMoors,
    WhisperingWoods,
    SunkenGraveyard,
    RuinedCathedral,
    FrostfellReach,
    CinderWastes,
    DrownedFen,
    CinderThrone
}

public enum TownNpcKind
{
    Healer,
    Blacksmith,
    Elder
}

public readonly record struct PillarProp(Vector3 Position, float Radius, float Height, bool Broken);
public readonly record struct BrazierProp(Vector3 Position, float Radius);
public readonly record struct WallSegment(Vector3 Center, Vector3 Size, bool IsTownWall = false);
public readonly record struct CratesProp(Vector3 Position, float Yaw, float Scale);
public readonly record struct BuildingProp(Vector3 Position, Vector3 Size, float Yaw, Color WallTint, Color RoofTint, Color WindowGlow, string Label);
public readonly record struct TreeProp(Vector3 Position, float Scale, float Yaw, bool Dead);
public readonly record struct RoadSegment(Vector3 Center, Vector3 Size, Color Tint, bool IsDirt = false);
public readonly record struct TownNpc(string Name, string Role, TownNpcKind Kind, Vector3 Position, float FacingYaw, Color CloakColor, Color AccentColor);
public readonly record struct EncounterCamp(
    Vector3 Center,
    WorldRegion Region,
    int ThreatLevel,
    EnemyKind PrimaryKind,
    EnemyKind SecondaryKind,
    int Count,
    bool HasElite,
    bool IsBossCamp = false);

/// <summary>
/// Defines the interconnected 3D ARPG overworld centered on the safe town hub of Ashehaven,
/// branching outward into the Ashen Moors, Whispering Woods, Sunken Graveyard, and the
/// northern Ruined Cathedral boss sanctum.
/// </summary>
public sealed partial class ArenaMap
{
    public float HalfSize => GameConfig.WorldHalfSize;
    public Vector3 CathedralCenter => new(0f, 0f, GameConfig.CathedralCenterZ);

    public IReadOnlyList<PillarProp> Pillars => _pillars;
    public IReadOnlyList<BrazierProp> Braziers => _braziers;
    public IReadOnlyList<WallSegment> Walls => _walls;
    public IReadOnlyList<CratesProp> Props => _props;
    public IReadOnlyList<BuildingProp> Buildings => _buildings;
    public IReadOnlyList<TreeProp> Trees => _trees;
    public IReadOnlyList<RoadSegment> Roads => _roads;
    public IReadOnlyList<TownNpc> Npcs => _npcs;
    public IReadOnlyList<EncounterCamp> Camps => _camps;
    public IReadOnlyList<Vector3> SpawnPoints => _spawnPoints;

    private readonly List<PillarProp> _pillars = [];
    private readonly List<BrazierProp> _braziers = [];
    private readonly List<WallSegment> _walls = [];
    private readonly List<CratesProp> _props = [];
    private readonly List<BuildingProp> _buildings = [];
    private readonly List<TreeProp> _trees = [];
    private readonly List<RoadSegment> _roads = [];
    private readonly List<TownNpc> _npcs = [];
    private readonly List<EncounterCamp> _camps = [];
    private readonly List<Vector3> _spawnPoints = [];

    public ArenaMap()
    {
        BuildWorld();
    }

    private void BuildWorld()
    {
        BuildTownOfAshehaven();
        BuildRoads();
        BuildAshenMoors();
        BuildWhisperingWoods();
        BuildSunkenGraveyard();
        BuildRuinedCathedral();
        BuildOuterRealms();
        BuildOuterWorldPerimeter();
    }

    private void BuildTownOfAshehaven()
    {
        // Fortified town perimeter walls at +/-23 with wide 8.4-unit open gates on North, East, and West
        const float townWall = 23f;
        const float wallH = 4.0f;
        const float wallT = 1.6f;
        const float gateHalf = 4.4f;
        float sideSpan = townWall - gateHalf; // 18.6f
        float sideMid = gateHalf + sideSpan * 0.5f; // 13.7f

        // North wall (with North Gate at x = 0)
        _walls.Add(new WallSegment(new Vector3(-sideMid, wallH * 0.5f, -townWall), new Vector3(sideSpan, wallH, wallT), IsTownWall: true));
        _walls.Add(new WallSegment(new Vector3(sideMid, wallH * 0.5f, -townWall), new Vector3(sideSpan, wallH, wallT), IsTownWall: true));

        // East wall (with East Gate at z = 0)
        _walls.Add(new WallSegment(new Vector3(townWall, wallH * 0.5f, -sideMid), new Vector3(wallT, wallH, sideSpan), IsTownWall: true));
        _walls.Add(new WallSegment(new Vector3(townWall, wallH * 0.5f, sideMid), new Vector3(wallT, wallH, sideSpan), IsTownWall: true));

        // West wall (with West Gate at z = 0)
        _walls.Add(new WallSegment(new Vector3(-townWall, wallH * 0.5f, -sideMid), new Vector3(wallT, wallH, sideSpan), IsTownWall: true));
        _walls.Add(new WallSegment(new Vector3(-townWall, wallH * 0.5f, sideMid), new Vector3(wallT, wallH, sideSpan), IsTownWall: true));

        // South wall (with the gate to the Drowned Fen)
        _walls.Add(new WallSegment(new Vector3(-sideMid, wallH * 0.5f, townWall), new Vector3(sideSpan, wallH, wallT), IsTownWall: true));
        _walls.Add(new WallSegment(new Vector3(sideMid, wallH * 0.5f, townWall), new Vector3(sideSpan, wallH, wallT), IsTownWall: true));

        // Stone gatehouse pillars flanking the 3 town gates + corner watchtowers
        Vector3[] gatePillars =
        [
            new(-gateHalf, 0f, -townWall), new(gateHalf, 0f, -townWall),
            new(-gateHalf, 0f, townWall), new(gateHalf, 0f, townWall),
            new(townWall, 0f, -gateHalf), new(townWall, 0f, gateHalf),
            new(-townWall, 0f, -gateHalf), new(-townWall, 0f, gateHalf),
            new(-townWall, 0f, -townWall), new(townWall, 0f, -townWall),
            new(-townWall, 0f, townWall), new(townWall, 0f, townWall)
        ];
        foreach (var gp in gatePillars)
        {
            _pillars.Add(new PillarProp(gp, 1.35f, 6.2f, Broken: false));
        }

        // Warm flaming braziers at town square & flanking the 3 gates
        _braziers.Add(new BrazierProp(new Vector3(-6.2f, 0f, -6.2f), 0.72f));
        _braziers.Add(new BrazierProp(new Vector3(6.2f, 0f, -6.2f), 0.72f));
        _braziers.Add(new BrazierProp(new Vector3(-6.2f, 0f, 6.2f), 0.72f));
        _braziers.Add(new BrazierProp(new Vector3(6.2f, 0f, 6.2f), 0.72f));

        _braziers.Add(new BrazierProp(new Vector3(-5.2f, 0f, -20.5f), 0.72f));
        _braziers.Add(new BrazierProp(new Vector3(5.2f, 0f, -20.5f), 0.72f));
        _braziers.Add(new BrazierProp(new Vector3(20.5f, 0f, -5.2f), 0.72f));
        _braziers.Add(new BrazierProp(new Vector3(20.5f, 0f, 5.2f), 0.72f));
        _braziers.Add(new BrazierProp(new Vector3(-20.5f, 0f, -5.2f), 0.72f));
        _braziers.Add(new BrazierProp(new Vector3(-20.5f, 0f, 5.2f), 0.72f));

        // Medieval town buildings inside Ashehaven
        // Blacksmith Forge (West-North quadrant)
        _buildings.Add(new BuildingProp(
            new Vector3(-13.8f, 0f, -10.5f),
            new Vector3(7.4f, 4.2f, 5.6f),
            0f,
            new Color(166, 154, 142),
            new Color(98, 56, 48),
            new Color(255, 146, 56),
            "FORGE"));

        // Apothecary / Healer Cottage (East-North quadrant)
        _buildings.Add(new BuildingProp(
            new Vector3(13.8f, 0f, -10.5f),
            new Vector3(7.2f, 4.0f, 5.6f),
            0f,
            new Color(164, 168, 174),
            new Color(62, 82, 92),
            new Color(110, 238, 198),
            "APOTHECARY"));

        // Ashehaven Tavern / Longhouse (South center)
        _buildings.Add(new BuildingProp(
            new Vector3(-9.4f, 0f, 17.4f),
            new Vector3(8.4f, 4.8f, 5.6f),
            0f,
            new Color(162, 148, 134),
            new Color(112, 62, 46),
            new Color(255, 198, 102),
            "TAVERN"));

        // Watch Barracks (South-West) & Provisioner (South-East)
        _buildings.Add(new BuildingProp(
            new Vector3(-15.4f, 0f, 8.6f),
            new Vector3(6.8f, 4.0f, 5.4f),
            0f,
            new Color(156, 154, 162),
            new Color(78, 72, 86),
            new Color(255, 186, 98),
            "BARRACKS"));

        _buildings.Add(new BuildingProp(
            new Vector3(13.2f, 0f, 14.4f),
            new Vector3(6.8f, 3.8f, 5.4f),
            0f,
            new Color(168, 158, 144),
            new Color(94, 68, 52),
            new Color(255, 188, 96),
            "SUPPLIES"));

        // Interactive Town NPCs
        _npcs.Add(new TownNpc(
            "HEALER LYRA",
            "RESTORE HP & FLASKS",
            TownNpcKind.Healer,
            new Vector3(9.6f, 0f, -6.2f),
            -MathHelper.PiOver4 * 3f,
            new Color(44, 132, 118),
            new Color(115, 245, 205)));

        _npcs.Add(new TownNpc(
            "BLACKSMITH GOREN",
            $"FORGE GEAR ({GameConfig.BlacksmithForgeCost}G)",
            TownNpcKind.Blacksmith,
            new Vector3(-9.6f, 0f, -6.2f),
            MathHelper.PiOver4 * 3f,
            new Color(138, 62, 42),
            new Color(255, 162, 68)));

        _npcs.Add(new TownNpc(
            "ELDER VEYN",
            "WORLD GUIDE",
            TownNpcKind.Elder,
            new Vector3(3.4f, 0f, -15.5f),
            -0.35f,
            new Color(74, 68, 108),
            new Color(242, 198, 108)));
    }

    private void BuildRoads()
    {
        Color stoneRoad = new(142, 138, 146);
        Color dirtRoad = new(134, 120, 104);

        // Main town crossroads
        _roads.Add(new RoadSegment(new Vector3(0f, 0.02f, -11.5f), new Vector3(6.4f, 1f, 23f), stoneRoad));
        _roads.Add(new RoadSegment(new Vector3(0f, 0.02f, 0f), new Vector3(46f, 1f, 6.0f), stoneRoad));

        // North highway from Ashehaven North Gate -> Ashen Moors -> Ruined Cathedral
        _roads.Add(new RoadSegment(new Vector3(0f, 0.02f, -49f), new Vector3(6.2f, 1f, 52f), stoneRoad));

        // East trail into Whispering Woods
        _roads.Add(new RoadSegment(new Vector3(52f, 0.02f, 0f), new Vector3(58f, 1f, 5.4f), dirtRoad, IsDirt: true));
        _roads.Add(new RoadSegment(new Vector3(68f, 0.02f, 14f), new Vector3(5.0f, 1f, 28f), dirtRoad, IsDirt: true));

        // West causeway into Sunken Graveyard
        _roads.Add(new RoadSegment(new Vector3(-52f, 0.02f, 0f), new Vector3(58f, 1f, 5.4f), stoneRoad));
        _roads.Add(new RoadSegment(new Vector3(-68f, 0.02f, -12f), new Vector3(5.0f, 1f, 26f), stoneRoad));
    }

    private void BuildAshenMoors()
    {
        // Roadside ruined pillars & flickering watch braziers leading north
        float[] zMarks = [-34f, -46f, -58f];
        foreach (float z in zMarks)
        {
            _pillars.Add(new PillarProp(new Vector3(-6.2f, 0f, z), 0.95f, z < -45f ? 3.8f : 5.4f, Broken: z < -45f));
            _pillars.Add(new PillarProp(new Vector3(6.2f, 0f, z), 0.95f, z > -40f ? 3.5f : 5.6f, Broken: z > -40f));
        }

        _braziers.Add(new BrazierProp(new Vector3(-5.2f, 0f, -38f), 0.72f));
        _braziers.Add(new BrazierProp(new Vector3(5.2f, 0f, -52f), 0.72f));

        // Weathered dead trees & stone ruins across the moors
        Vector3[] moorTrees =
        [
            new(-18f, 0f, -34f), new(-26f, 0f, -44f), new(-16f, 0f, -54f), new(-28f, 0f, -60f),
            new(18f, 0f, -34f), new(25f, 0f, -46f), new(16f, 0f, -56f), new(29f, 0f, -58f)
        ];
        for (int i = 0; i < moorTrees.Length; i++)
        {
            _trees.Add(new TreeProp(moorTrees[i], 0.95f + (i % 3) * 0.18f, i * 0.9f, Dead: i % 2 == 0));
        }

        // Moor Monster Camps (Threat Level 1-2)
        _camps.Add(new EncounterCamp(new Vector3(-14f, 0f, -38f), WorldRegion.AshenMoors, 1, EnemyKind.SkeletonWarrior, EnemyKind.CultistWarlock, 5, HasElite: false));
        _camps.Add(new EncounterCamp(new Vector3(16f, 0f, -44f), WorldRegion.AshenMoors, 1, EnemyKind.SkeletonWarrior, EnemyKind.CultistWarlock, 5, HasElite: false));
        _camps.Add(new EncounterCamp(new Vector3(-6f, 0f, -58f), WorldRegion.AshenMoors, 2, EnemyKind.SkeletonWarrior, EnemyKind.AbyssalBrute, 6, HasElite: true));
    }

    private void BuildWhisperingWoods()
    {
        // Deterministic pine forest around East trails & clearings
        var rng = new Random(4042);
        for (int i = 0; i < 62; i++)
        {
            float x = 30f + (float)rng.NextDouble() * 72f;
            float z = -56f + (float)rng.NextDouble() * 112f;
            var pos = new Vector3(x, 0f, z);

            // Keep main east trail & shrine clearings open
            if (MathF.Abs(z) < 6.8f && x < 84f) continue;
            if (MathF.Abs(x - 68f) < 6.2f && z > -2f && z < 32f) continue;
            if (Vector2.Distance(new Vector2(x, z), new Vector2(46f, -18f)) < 10f) continue;
            if (Vector2.Distance(new Vector2(x, z), new Vector2(72f, 26f)) < 12f) continue;
            if (Vector2.Distance(new Vector2(x, z), new Vector2(56f, 22f)) < 9f) continue;

            _trees.Add(new TreeProp(pos, 0.95f + (float)rng.NextDouble() * 0.55f, (float)rng.NextDouble() * MathHelper.TwoPi, Dead: rng.NextDouble() < 0.16));
        }

        // Cultist forest shrine clearing at (72, 26)
        for (int i = 0; i < 6; i++)
        {
            float a = MathHelper.ToRadians(i * 60f);
            _pillars.Add(new PillarProp(new Vector3(72f + MathF.Cos(a) * 10.5f, 0f, 26f + MathF.Sin(a) * 10.5f), 0.95f, i % 2 == 0 ? 5.2f : 3.1f, i % 2 == 1));
        }
        _braziers.Add(new BrazierProp(new Vector3(67f, 0f, 21f), 0.74f));
        _braziers.Add(new BrazierProp(new Vector3(77f, 0f, 21f), 0.74f));
        _braziers.Add(new BrazierProp(new Vector3(72f, 0f, 32f), 0.74f));

        // Woods Monster Camps (Threat Level 2-3)
        _camps.Add(new EncounterCamp(new Vector3(46f, 0f, -18f), WorldRegion.WhisperingWoods, 2, EnemyKind.CultistWarlock, EnemyKind.SkeletonWarrior, 5, HasElite: false));
        _camps.Add(new EncounterCamp(new Vector3(54f, 0f, 20f), WorldRegion.WhisperingWoods, 2, EnemyKind.SkeletonWarrior, EnemyKind.CultistWarlock, 6, HasElite: false));
        _camps.Add(new EncounterCamp(new Vector3(72f, 0f, 26f), WorldRegion.WhisperingWoods, 3, EnemyKind.CultistWarlock, EnemyKind.AbyssalBrute, 6, HasElite: true));
    }

    private void BuildSunkenGraveyard()
    {
        // Rows of stone sarcophagi & crypt pillars on the western expanse
        Vector3[] cryptPlots =
        [
            new(-38f, 0f, -14f), new(-48f, 0f, -16f), new(-42f, 0f, 16f), new(-54f, 0f, 14f),
            new(-62f, 0f, -26f), new(-74f, 0f, -24f), new(-60f, 0f, 22f), new(-76f, 0f, 16f),
            new(-84f, 0f, -6f), new(-84f, 0f, 8f)
        ];
        for (int i = 0; i < cryptPlots.Length; i++)
        {
            _props.Add(new CratesProp(cryptPlots[i], (i % 3 - 1) * 0.25f, 1.05f + (i % 2) * 0.12f));
        }

        // Dead gnarled trees & ruined cemetery columns
        var rng = new Random(7711);
        for (int i = 0; i < 34; i++)
        {
            float x = -30f - (float)rng.NextDouble() * 72f;
            float z = -54f + (float)rng.NextDouble() * 108f;
            if (MathF.Abs(z) < 6.8f && x > -84f) continue;
            if (Vector2.Distance(new Vector2(x, z), new Vector2(-48f, 18f)) < 10f) continue;
            if (Vector2.Distance(new Vector2(x, z), new Vector2(-70f, -18f)) < 12f) continue;

            if (i % 3 == 0)
            {
                _pillars.Add(new PillarProp(new Vector3(x, 0f, z), 1.0f, 2.8f + (float)rng.NextDouble() * 3.4f, Broken: true));
            }
            else
            {
                _trees.Add(new TreeProp(new Vector3(x, 0f, z), 0.9f + (float)rng.NextDouble() * 0.45f, (float)rng.NextDouble() * MathHelper.TwoPi, Dead: true));
            }
        }

        // Mausoleum braziers around (-70, -18)
        _braziers.Add(new BrazierProp(new Vector3(-64f, 0f, -13f), 0.74f));
        _braziers.Add(new BrazierProp(new Vector3(-76f, 0f, -13f), 0.74f));
        _braziers.Add(new BrazierProp(new Vector3(-70f, 0f, -25f), 0.74f));

        // Graveyard Monster Camps (Threat Level 2-3)
        _camps.Add(new EncounterCamp(new Vector3(-48f, 0f, 18f), WorldRegion.SunkenGraveyard, 2, EnemyKind.SkeletonWarrior, EnemyKind.AbyssalBrute, 5, HasElite: false));
        _camps.Add(new EncounterCamp(new Vector3(-52f, 0f, -20f), WorldRegion.SunkenGraveyard, 2, EnemyKind.SkeletonWarrior, EnemyKind.CultistWarlock, 6, HasElite: false));
        _camps.Add(new EncounterCamp(new Vector3(-70f, 0f, -18f), WorldRegion.SunkenGraveyard, 3, EnemyKind.AbyssalBrute, EnemyKind.SkeletonWarrior, 6, HasElite: true));
    }

    private void BuildRuinedCathedral()
    {
        Vector3 c = CathedralCenter;

        // Grand gothic colonnade surrounding Malakor's raised dais
        for (int i = 0; i < 8; i++)
        {
            float angle = MathHelper.ToRadians(i * 45f + 22.5f);
            bool broken = i % 3 == 1;
            var pos = new Vector3(c.X + MathF.Cos(angle) * 14.5f, 0f, c.Z + MathF.Sin(angle) * 14.5f);
            _pillars.Add(new PillarProp(pos, 1.25f, broken ? 3.8f : 7.8f, broken));
        }

        // Four flaming sanctum braziers on the raised dais
        for (int i = 0; i < 4; i++)
        {
            float angle = MathHelper.ToRadians(i * 90f + 45f);
            _braziers.Add(new BrazierProp(
                new Vector3(c.X + MathF.Cos(angle) * 7.2f, GameConfig.SanctuaryHeight, c.Z + MathF.Sin(angle) * 7.2f),
                0.76f));
        }

        // Boss Sanctum Encounter
        _camps.Add(new EncounterCamp(c, WorldRegion.RuinedCathedral, 4, EnemyKind.CryptWardenBoss, EnemyKind.SkeletonWarrior, 4, HasElite: true, IsBossCamp: true));
    }

    private void BuildOuterWorldPerimeter()
    {
        // Subtle outer boundary walls + border pine ridge framing the 220x220 world
        float d = HalfSize + 1.2f;
        float len = HalfSize * 2f + 3.2f;
        _walls.Add(new WallSegment(new Vector3(0f, 3.0f, -d), new Vector3(len, 6.0f, 2.2f)));
        _walls.Add(new WallSegment(new Vector3(0f, 3.0f, d), new Vector3(len, 6.0f, 2.2f)));
        _walls.Add(new WallSegment(new Vector3(-d, 3.0f, 0f), new Vector3(2.2f, 6.0f, len)));
        _walls.Add(new WallSegment(new Vector3(d, 3.0f, 0f), new Vector3(2.2f, 6.0f, len)));

        // Populate general spawn points from camp centers for compatibility
        foreach (var camp in _camps)
        {
            _spawnPoints.Add(camp.Center);
        }
    }

    public bool IsInSafeTown(Vector3 pos)
    {
        return MathF.Abs(pos.X) < GameConfig.TownRadius - 0.6f
            && MathF.Abs(pos.Z) < GameConfig.TownRadius - 0.6f;
    }

    public WorldRegion GetRegionAt(Vector3 pos)
    {
        if (IsInSafeTown(pos))
        {
            return WorldRegion.Ashehaven;
        }

        if (FlatDistanceSquared(pos, GameConfig.ThroneCenter) <= (GameConfig.ThroneRadius + 4f) * (GameConfig.ThroneRadius + 4f))
        {
            return WorldRegion.CinderThrone;
        }

        if (pos.Z < -62f && pos.X < -48f) return WorldRegion.FrostfellReach;
        if (pos.Z < -62f && pos.X > 48f) return WorldRegion.CinderWastes;
        if (pos.Z > 52f && MathF.Abs(pos.X) < 92f) return WorldRegion.DrownedFen;

        float dxCathedral = pos.X - CathedralCenter.X;
        float dzCathedral = pos.Z - CathedralCenter.Z;
        if (dxCathedral * dxCathedral + dzCathedral * dzCathedral <= GameConfig.CathedralRadius * GameConfig.CathedralRadius)
        {
            return WorldRegion.RuinedCathedral;
        }

        if (pos.Z < -GameConfig.TownRadius && MathF.Abs(pos.X) < 38f)
        {
            return WorldRegion.AshenMoors;
        }

        if (pos.Z > 30f && MathF.Abs(pos.X) < 30f) return WorldRegion.DrownedFen;

        if (pos.X >= 22f)
        {
            return WorldRegion.WhisperingWoods;
        }

        if (pos.X <= -22f)
        {
            return WorldRegion.SunkenGraveyard;
        }

        return WorldRegion.AshenMoors;
    }

    public static string GetRegionDisplayName(WorldRegion region) => region switch
    {
        WorldRegion.Ashehaven => "ASHEHAVEN",
        WorldRegion.AshenMoors => "THE ASHEN MOORS",
        WorldRegion.WhisperingWoods => "WHISPERING WOODS",
        WorldRegion.SunkenGraveyard => "SUNKEN GRAVEYARD",
        WorldRegion.RuinedCathedral => "RUINED CATHEDRAL",
        WorldRegion.FrostfellReach => "FROSTFELL REACH",
        WorldRegion.CinderWastes => "THE CINDER WASTES",
        WorldRegion.DrownedFen => "THE DROWNED FEN",
        WorldRegion.CinderThrone => "THE CINDER THRONE",
        _ => "OUTER WILDS"
    };

    public float GetGroundHeight(float x, float z)
    {
        // Raised stone dais in the northern Ruined Cathedral
        float dx = x - CathedralCenter.X;
        float dz = z - CathedralCenter.Z;
        float distSq = dx * dx + dz * dz;
        float outerR = GameConfig.SanctuaryRadius + 1.2f;
        float innerR = GameConfig.SanctuaryRadius - 0.3f;
        if (distSq <= innerR * innerR)
        {
            return GameConfig.SanctuaryHeight;
        }
        if (distSq >= outerR * outerR)
        {
            return 0f;
        }
        float dist = MathF.Sqrt(distSq);
        float t = 1f - Math.Clamp((dist - innerR) / (outerR - innerR), 0f, 1f);
        return t * GameConfig.SanctuaryHeight;
    }

    public Vector3 ResolveWorldCollision(Vector3 pos, float entityRadius)
    {
        float limit = HalfSize - entityRadius - 0.4f;
        pos.X = Math.Clamp(pos.X, -limit, limit);
        pos.Z = Math.Clamp(pos.Z, -limit, limit);

        pos = ResolveRealmCollision(pos, entityRadius);

        foreach (var wall in _walls)
        {
            pos = PushOutBox(pos, entityRadius, wall.Center, wall.Size.X * 0.5f, wall.Size.Z * 0.5f);
        }

        foreach (var b in _buildings)
        {
            pos = PushOutBox(pos, entityRadius, b.Position, b.Size.X * 0.5f + 0.15f, b.Size.Z * 0.5f + 0.15f);
        }

        foreach (var pillar in _pillars)
        {
            pos = PushOutCircle(pos, entityRadius, pillar.Position, pillar.Radius);
        }

        foreach (var tree in _trees)
        {
            pos = PushOutCircle(pos, entityRadius, tree.Position, 0.62f * tree.Scale);
        }

        foreach (var brazier in _braziers)
        {
            pos = PushOutCircle(pos, entityRadius, brazier.Position, brazier.Radius);
        }

        foreach (var prop in _props)
        {
            pos = PushOutCircle(pos, entityRadius, prop.Position, 1.05f * prop.Scale);
        }

        pos.Y = GetGroundHeight(pos.X, pos.Z);
        return pos;
    }

    public bool IsBlocked(Vector3 pos, float radius)
    {
        float limit = HalfSize - radius - 0.4f;
        if (MathF.Abs(pos.X) > limit || MathF.Abs(pos.Z) > limit)
        {
            return true;
        }

        foreach (var wall in _walls)
        {
            if (CircleIntersectsBox(pos, radius, wall.Center, wall.Size.X * 0.5f, wall.Size.Z * 0.5f))
            {
                return true;
            }
        }

        foreach (var b in _buildings)
        {
            if (CircleIntersectsBox(pos, radius, b.Position, b.Size.X * 0.5f, b.Size.Z * 0.5f))
            {
                return true;
            }
        }

        foreach (var pillar in _pillars)
        {
            float minDist = radius + pillar.Radius;
            float dx = pos.X - pillar.Position.X;
            float dz = pos.Z - pillar.Position.Z;
            if (dx * dx + dz * dz < minDist * minDist)
            {
                return true;
            }
        }

        foreach (var tree in _trees)
        {
            float minDist = radius + 0.55f * tree.Scale;
            float dx = pos.X - tree.Position.X;
            float dz = pos.Z - tree.Position.Z;
            if (dx * dx + dz * dz < minDist * minDist)
            {
                return true;
            }
        }

        return false;
    }

    private static bool CircleIntersectsBox(Vector3 pos, float radius, Vector3 center, float halfX, float halfZ)
    {
        float closestX = Math.Clamp(pos.X, center.X - halfX, center.X + halfX);
        float closestZ = Math.Clamp(pos.Z, center.Z - halfZ, center.Z + halfZ);
        float dx = pos.X - closestX;
        float dz = pos.Z - closestZ;
        return dx * dx + dz * dz < radius * radius;
    }

    private static Vector3 PushOutBox(Vector3 pos, float radius, Vector3 center, float halfX, float halfZ)
    {
        float closestX = Math.Clamp(pos.X, center.X - halfX, center.X + halfX);
        float closestZ = Math.Clamp(pos.Z, center.Z - halfZ, center.Z + halfZ);
        float dx = pos.X - closestX;
        float dz = pos.Z - closestZ;
        float distSq = dx * dx + dz * dz;

        if (distSq >= radius * radius)
        {
            return pos;
        }

        if (distSq > 0.00001f)
        {
            float dist = MathF.Sqrt(distSq);
            float push = radius - dist;
            pos.X += (dx / dist) * push;
            pos.Z += (dz / dist) * push;
            return pos;
        }

        // Center is inside the box; push out along the shallowest axis
        float penX = (halfX + radius) - MathF.Abs(pos.X - center.X);
        float penZ = (halfZ + radius) - MathF.Abs(pos.Z - center.Z);
        if (penX < penZ)
        {
            pos.X += pos.X >= center.X ? penX : -penX;
        }
        else
        {
            pos.Z += pos.Z >= center.Z ? penZ : -penZ;
        }
        return pos;
    }

    private static Vector3 PushOutCircle(Vector3 pos, float radius, Vector3 obstaclePos, float obstacleRadius)
    {
        float dx = pos.X - obstaclePos.X;
        float dz = pos.Z - obstaclePos.Z;
        float minDist = radius + obstacleRadius;
        float distSq = dx * dx + dz * dz;

        if (distSq < minDist * minDist)
        {
            float dist = MathF.Sqrt(distSq);
            if (dist < 0.0001f)
            {
                pos.X += minDist;
            }
            else
            {
                float push = minDist - dist;
                pos.X += (dx / dist) * push;
                pos.Z += (dz / dist) * push;
            }
        }
        return pos;
    }
}

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RacingStreet2.Core;
using RacingStreet2.Render;

namespace RacingStreet2.World;

/// <summary>Turns the OpenStreetMap extract into the streets, buildings and scenery around a route.</summary>
public sealed class CityBuilder
{
    private const float BuildingRange = 270f;
    private static readonly float[] RoadHalfWidths = [4.2f, 5f, 6f, 6.8f, 7.5f];

    private static readonly Color[] Brickwork = [new(170, 82, 62), new(150, 72, 56), new(188, 112, 82), new(128, 66, 54), new(196, 150, 118)];
    private static readonly Color[] Stonework = [new(222, 210, 184), new(204, 198, 186), new(232, 224, 206), new(176, 168, 154)];
    private static readonly Color[] Clapboards =
    [
        new(232, 228, 216), new(150, 170, 186), new(214, 190, 130), new(168, 184, 150), new(178, 84, 70),
        new(120, 134, 150), new(236, 214, 182), new(92, 104, 98), new(196, 160, 170), new(244, 240, 232),
    ];
    private static readonly Color[] Roofs = [new(96, 98, 106), new(122, 86, 70), new(70, 72, 78), new(110, 116, 100)];

    private readonly CityData _city;
    private readonly Terrain _terrain;
    private readonly Kit _kit;
    private readonly Route _route;
    private readonly MeshBuilder _mesh = new();
    private readonly Architecture _arch;
    private readonly Level _level;
    private readonly Random _rng;

    private CityBuilder(CityData city, Terrain terrain, Kit kit, Route route)
    {
        _city = city;
        _terrain = terrain;
        _kit = kit;
        _route = route;
        _arch = new Architecture(_mesh, kit);
        _level = new Level { Route = route };
        _rng = new Random(Maths.StableHash(route.Name));
    }

    public static Level Build(GraphicsDevice device, CityData city, Terrain terrain, Kit kit, Route route)
    {
        var b = new CityBuilder(city, terrain, kit, route);
        b.Horizon();
        b.Ground();
        b.Water();
        b.SideStreets();
        b.MainStreet();
        b.Buildings();
        b.BuildLandmarks();
        b.Furniture();
        b.Parks();
        if (route.Theme == 4) b.WaterFire();
        b._level.Meshes = b._mesh.Build(device);
        return b._level;
    }

    private float Range(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

    private T Pick<T>(T[] items) => items[_rng.Next(items.Length)];

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);

    // ------------------------------------------------------------------ ground and water
    private bool NearRoute(Vector2 p, float range, int stride = 25)
    {
        float r2 = range * range;
        for (int i = 0; i < _route.Samples.Length; i += stride)
            if (Vector2.DistanceSquared(p, Flat(_route.Samples[i].Position)) < r2) return true;
        return false;
    }

    /// <summary>A plain beneath everything, so gaps at the edge of the map never show as void.</summary>
    private void Horizon()
    {
        const float r = 4000;
        Vertex V(float x, float z) => new() { Position = new Vector3(x, -3f, z), Normal = Vector3.Up, Uv = new Vector2(x, z) / 3f, Color = new Color(70, 70, 66) };
        _mesh.Quad(_kit.Sidewalk, V(-r, -r), V(r, -r), V(r, r), V(-r, r));
    }

    private void Ground()
    {
        const float cell = 7f;
        var min = new Vector2(float.MaxValue);
        var max = new Vector2(float.MinValue);
        foreach (var s in _route.Samples)
        {
            min = Vector2.Min(min, Flat(s.Position));
            max = Vector2.Max(max, Flat(s.Position));
        }
        min -= new Vector2(520);
        max += new Vector2(520);
        int nx = (int)((max.X - min.X) / cell) + 1, nz = (int)((max.Y - min.Y) / cell) + 1;

        var wet = new bool[nx + 1, nz + 1];
        Parallel.For(0, nx + 1, x =>
        {
            for (int z = 0; z <= nz; z++) wet[x, z] = _terrain.IsWater(min + new Vector2(x, z) * cell);
        });

        for (int x = 0; x < nx; x++)
            for (int z = 0; z < nz; z++)
            {
                var p = min + new Vector2(x, z) * cell;
                if (!NearRoute(p, 520)) continue;
                if (wet[x, z] && wet[x + 1, z] && wet[x, z + 1] && wet[x + 1, z + 1]) continue;
                Vertex V(int dx, int dz)
                {
                    var q = min + new Vector2(x + dx, z + dz) * cell;
                    bool sunk = wet[x + dx, z + dz];
                    float y = sunk ? -2.5f : Terrain.Height(q.X, q.Y) - 0.06f;
                    var n = Vector3.Normalize(new Vector3(Terrain.Height(q.X - 3, q.Y) - Terrain.Height(q.X + 3, q.Y), 6, Terrain.Height(q.X, q.Y - 3) - Terrain.Height(q.X, q.Y + 3)));
                    return new Vertex { Position = Maths.Flat(q, y), Normal = n, Uv = q / 3f, Color = sunk ? new Color(140, 130, 118) : new Color(146, 146, 146) };
                }
                _mesh.Quad(_kit.Sidewalk, V(0, 0), V(1, 0), V(1, 1), V(0, 1));
            }
    }

    private void Water()
    {
        foreach (var poly in _terrain.WaterPolygons)
        {
            if (!poly.Any(p => NearRoute(p, 800, 60))) continue;
            var tris = Maths.Triangulate(poly);
            foreach (int i in tris) _level.Water.Add(Maths.Flat(poly[i], 0));

            // Granite river walls with an iron railing.
            for (int i = 0; i < poly.Length; i++)
            {
                var a = poly[i];
                var b = poly[(i + 1) % poly.Length];
                float length = Vector2.Distance(a, b);
                if (length < 0.5f || length > 400 || !NearRoute((a + b) / 2, 450)) continue;
                var dir = (b - a) / length;
                var n = new Vector3(-dir.Y, 0, dir.X);
                float ya = Terrain.Height(a.X, a.Y), yb = Terrain.Height(b.X, b.Y);
                if (_route.Clearance(a) < 1 || _route.Clearance(b) < 1) continue;
                _mesh.Face(_kit.Marble, Maths.Flat(a, -1.5f), Maths.Flat(b, -1.5f), Maths.Flat(b, yb + 0.1f), Maths.Flat(a, ya + 0.1f), new Color(150, 144, 134), n);
                for (float d = 0; d < length; d += 2.4f)
                {
                    var p = a + dir * d;
                    float y = MathHelper.Lerp(ya, yb, d / length);
                    _mesh.Box(_kit.Metal, Maths.Flat(p, y + 0.55f), new Vector3(0.08f, 1.1f, 0.08f), 0, new Color(40, 42, 46));
                }
                _mesh.Cylinder(_kit.Metal, Maths.Flat(a, ya + 1.1f), Maths.Flat(b, yb + 1.1f), 0.06f, 0.06f, 5, new Color(40, 42, 46));
            }
        }
    }

    // ------------------------------------------------------------------ streets
    private void Ribbon(Material material, Vector2[] line, float half, float lift, Color color, Vector2 data, bool clipToRoute)
    {
        float along = 0;
        for (int i = 1; i < line.Length; i++)
        {
            float length = Vector2.Distance(line[i - 1], line[i]);
            if (length < 0.05f) continue;
            var dir = (line[i] - line[i - 1]) / length;
            var side = new Vector2(-dir.Y, dir.X);
            int steps = Math.Max(1, (int)(length / 8));
            for (int k = 0; k < steps; k++)
            {
                var a = Vector2.Lerp(line[i - 1], line[i], (float)k / steps);
                var b = Vector2.Lerp(line[i - 1], line[i], (float)(k + 1) / steps);
                float va = along + length * k / steps, vb = along + length * (k + 1) / steps;
                var mid = (a + b) / 2;
                if (clipToRoute && _route.Clearance(mid) < -1.5f) continue;
                if (clipToRoute && !NearRoute(mid, 420)) continue;
                Vertex V(Vector2 p, float u, float v) => new()
                {
                    Position = Maths.Flat(p, Terrain.Height(p.X, p.Y) + lift), Normal = Vector3.Up, Uv = new Vector2(u, v), Data = data, Color = color,
                };
                _mesh.Quad(material, V(a - side * half, -half, va), V(a + side * half, half, va), V(b + side * half, half, vb), V(b - side * half, -half, vb));
            }
            // Fill the notch on the outside of bends.
            if (i < line.Length - 1) Disc(material, line[i], half, lift - 0.004f, color, data);
            along += length;
        }
    }

    private void Disc(Material material, Vector2 centre, float radius, float lift, Color color, Vector2 data)
    {
        float y = Terrain.Height(centre.X, centre.Y) + lift;
        for (int i = 0; i < 10; i++)
        {
            Vertex V(Vector2 p, Vector2 uv) => new() { Position = Maths.Flat(p, y), Normal = Vector3.Up, Uv = uv, Data = data, Color = color };
            float a0 = MathHelper.TwoPi * i / 10, a1 = MathHelper.TwoPi * (i + 1) / 10;
            // UVs sit between the painted lines, so the joint stays plain asphalt.
            var uv = new Vector2(0.9f, 5f);
            _mesh.Triangle(material, V(centre, uv), V(centre + new Vector2(MathF.Cos(a0), MathF.Sin(a0)) * radius, uv), V(centre + new Vector2(MathF.Cos(a1), MathF.Sin(a1)) * radius, uv));
        }
    }

    private void SideStreets()
    {
        foreach (var road in _city.Roads)
        {
            var line = CityData.Points(road.P);
            int cls = Math.Clamp(road.C, 0, 4);
            Ribbon(_kit.Asphalt, line, RoadHalfWidths[cls], 0.012f + cls * 0.004f, new Color(215, 215, 215), new Vector2(RoadHalfWidths[cls], 2), true);
        }
    }

    private void MainStreet()
    {
        var samples = _route.Samples;
        for (int i = 1; i < samples.Length; i++)
        {
            var a = samples[i - 1];
            var b = samples[i];
            var kind = new Vector2(a.HalfWidth, a.Highway ? 1 : 0);
            Vertex V(RouteSample s, float u, float along, float lift) => new()
            {
                Position = s.Position + s.Right * u + Vector3.Up * lift, Normal = Vector3.Up, Uv = new Vector2(u, along), Data = kind, Color = Color.White,
            };
            float va = (i - 1) * Route.Step, vb = i * Route.Step;
            // A slight fall with distance keeps overlapping passes of the route from flickering.
            float lift = 0.06f + (i % 997) * 0.00001f;
            _mesh.Quad(_kit.Asphalt, V(a, -a.HalfWidth, va, lift), V(a, a.HalfWidth, va, lift), V(b, b.HalfWidth, vb, lift), V(b, -b.HalfWidth, vb, lift));

            if (a.Highway || a.Bridge)
            {
                foreach (float side in stackalloc[] { -1f, 1f })
                {
                    var p = a.Position + a.Right * side * (a.HalfWidth + 0.5f);
                    var q = b.Position + b.Right * side * (b.HalfWidth + 0.5f);
                    // Where the course folds back on itself, a wall must not cut across the road.
                    if (InRoad(p) || InRoad(q) || InRoad((p + q) / 2)) continue;
                    var inward = -a.Right * side;
                    var up = Vector3.Up * 0.95f;
                    _mesh.Face(_kit.Kerb, p, q, q + up, p + up, new Color(196, 192, 184), inward);
                    _mesh.Face(_kit.Kerb, p + up, q + up, q + up - inward * 0.35f, p + up - inward * 0.35f, new Color(214, 210, 200), Vector3.Up);
                }
            }
        }
    }

    private bool InRoad(Vector3 p) => _route.Clearance(Flat(p)) < 0.15f;

    // ------------------------------------------------------------------ buildings
    private void Buildings()
    {
        var replaced = Landmarks.All.Where(l => l.OsmName.Length > 0).Select(l => l.OsmName).ToHashSet();
        foreach (var building in _city.Buildings)
        {
            var poly = CityData.Points(building.P);
            if (poly.Length < 3 || replaced.Contains(building.N)) continue;
            var centre = poly.Aggregate(Vector2.Zero, (s, p) => s + p) / poly.Length;
            if (!NearRoute(centre, BuildingRange)) continue;
            if (Landmarks.All.Any(l => Vector2.Distance(centre, l.Position) < l.ClearRadius)) continue;
            if (Blocks(poly, 2.4f)) continue;
            Architecture.Oriented(poly);
            OneBuilding(building, poly, centre);
            _level.BuildingCount++;
        }
    }

    /// <summary>True when a footprint would stand on or too close to the course.</summary>
    private bool Blocks(Vector2[] poly, float margin)
    {
        for (int i = 0; i < poly.Length; i++)
        {
            var a = poly[i];
            var b = poly[(i + 1) % poly.Length];
            int steps = Math.Max(1, (int)(Vector2.Distance(a, b) / 3));
            for (int k = 0; k < steps; k++)
                if (_route.Clearance(Vector2.Lerp(a, b, (float)k / steps)) < margin) return true;
        }
        return false;
    }

    private void OneBuilding(BuildingData data, Vector2[] poly, Vector2 centre)
    {
        float area = MathF.Abs(Maths.SignedArea(poly));
        int hash = Maths.StableHash($"{centre.X:F0},{centre.Y:F0}") & 0x7fffffff;
        var rng = new Random(hash);
        bool downtown = centre.X is > -420 and < 420 && centre.Y is > -330 and < 420;
        bool industrial = data.K is "industrial" or "warehouse";
        bool parking = data.K is "parking" or "garage" or "garages" or "carport";
        bool house = data.K is "house" or "detached" or "residential" or "semidetached_house" or "terrace"
                     || (!downtown && data.K is "yes" or "apartments" && area < 320);

        float height = data.H > 0 ? data.H
            : data.L > 0 ? data.L * 3.3f + 1.2f
            : house ? 7f + (float)rng.NextDouble() * 2.6f
            : parking ? (area < 80 ? 3f : 13f)
            : downtown ? 13f + (float)rng.NextDouble() * 15f
            : area > 1500 ? 9f + (float)rng.NextDouble() * 6f
            : 8f + (float)rng.NextDouble() * 6f;

        float ground = float.MaxValue, high = float.MinValue;
        foreach (var p in poly)
        {
            float y = Terrain.Height(p.X, p.Y);
            ground = MathF.Min(ground, y);
            high = MathF.Max(high, y);
        }
        float roof = (ground + high) / 2 + height;
        float seed = (hash % 997) / 997f;

        Style style;
        Color color;
        if (data.M is "glass") { style = Style.Glass; color = new Color(70, 100, 120); }
        else if (parking) { style = Style.Concrete; color = new Color(180, 174, 162); }
        else if (data.N == "Providence Place Mall") { style = Style.Brick; color = new Color(204, 140, 104); height = 27; roof = ground + 27; }
        else if (data.K is "church" or "cathedral" or "chapel") { style = Style.Granite; color = Stonework[hash % Stonework.Length]; }
        else if (house) { style = data.M == "brick" ? Style.Brick : Style.Clapboard; color = style == Style.Brick ? Brickwork[hash % Brickwork.Length] : Clapboards[hash % Clapboards.Length]; }
        else if (height > 48) { style = hash % 3 == 0 ? Style.Glass : Style.Limestone; color = style == Style.Glass ? new Color(66, 92, 112) : Stonework[hash % Stonework.Length]; }
        else if (industrial || data.M == "brick") { style = Style.Brick; color = Brickwork[hash % Brickwork.Length]; }
        else if (data.K is "university" or "college" or "dormitory") { style = hash % 4 == 0 ? Style.Limestone : Style.Brick; color = style == Style.Brick ? Brickwork[hash % Brickwork.Length] : Stonework[hash % Stonework.Length]; }
        else
        {
            style = (hash % 10) switch { < 5 => Style.Brick, < 7 => Style.Limestone, < 8 => Style.Granite, _ => Style.Concrete };
            color = style == Style.Brick ? Brickwork[hash % Brickwork.Length] : Stonework[hash % Stonework.Length];
        }

        _arch.Walls(poly, ground - 0.3f, roof, style, color, seed, (ground + high) / 2);

        if (house && TryRectangle(poly, out var mid, out float w, out float d, out float yaw))
        {
            var roofColor = Roofs[hash % Roofs.Length];
            float rise = MathF.Min(d * 0.34f, 3.6f);
            _arch.Cap(_kit.RoofShingle, poly, roof, roofColor);
            _arch.Gable(mid, w, d, yaw, roof, rise, roofColor, style, color);
            if (hash % 3 != 0)
                _mesh.Box(_kit.Masonry, Maths.Flat(mid + new Vector2(MathF.Cos(yaw), MathF.Sin(yaw)) * w * 0.22f, roof + rise), new Vector3(0.7f, 1.8f, 0.7f), yaw, Brickwork[1]);
            return;
        }

        _arch.Cap(_kit.RoofFlat, poly, roof, Color.White);
        var trim = style == Style.Brick ? new Color(194, 182, 160) : color;
        _arch.Band(style == Style.Glass ? _kit.Metal : _kit.Marble, poly, roof - 0.45f, roof + 0.6f, style is Style.Glass or Style.Concrete ? 0.14f : 0.38f, trim);

        // Rooftop plant, and the odd wooden water tank.
        for (int i = 0; i < Math.Min(5, (int)(area / 180)); i++)
        {
            var p = centre + new Vector2((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f) * MathF.Sqrt(area) * 0.6f;
            if (!Maths.Inside(p, poly)) continue;
            _mesh.Box(_kit.Metal, Maths.Flat(p, roof + 0.7f), new Vector3(1.4f + (float)rng.NextDouble() * 2, 1.4f, 1.2f + (float)rng.NextDouble() * 1.6f), (float)rng.NextDouble(), new Color(150, 152, 156));
        }
        if (style == Style.Brick && height > 14 && height < 45 && hash % 7 == 0 && Maths.Inside(centre, poly))
        {
            for (int i = 0; i < 4; i++)
                _mesh.Box(_kit.Metal, Maths.Flat(centre + new Vector2(i % 2 * 2.6f - 1.3f, i / 2 * 2.6f - 1.3f), roof + 1.6f), new Vector3(0.16f, 3.2f, 0.16f), 0, new Color(60, 56, 52));
            _mesh.Cylinder(_kit.Timber, Maths.Flat(centre, roof + 3.2f), Maths.Flat(centre, roof + 6.6f), 2f, 2f, 14, new Color(132, 96, 68));
            _mesh.Cylinder(_kit.RoofShingle, Maths.Flat(centre, roof + 6.6f), Maths.Flat(centre, roof + 8f), 2.2f, 0.1f, 14, new Color(90, 80, 72));
        }
        if (height > 55) _level.Glows.Add(new Glow(Maths.Flat(centre, roof + 2), 5, new Vector3(3, 0.1f, 0.1f), 1f));
    }

    /// <summary>Fits a rectangle along the longest wall, if the footprint is close enough to one.</summary>
    private static bool TryRectangle(Vector2[] poly, out Vector2 centre, out float width, out float depth, out float yaw)
    {
        var axis = Vector2.UnitX;
        float longest = 0;
        for (int i = 0; i < poly.Length; i++)
        {
            var e = poly[(i + 1) % poly.Length] - poly[i];
            if (e.LengthSquared() > longest) { longest = e.LengthSquared(); axis = Vector2.Normalize(e); }
        }
        var other = new Vector2(-axis.Y, axis.X);
        float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
        foreach (var p in poly)
        {
            float x = Vector2.Dot(p, axis), y = Vector2.Dot(p, other);
            minX = MathF.Min(minX, x); maxX = MathF.Max(maxX, x);
            minY = MathF.Min(minY, y); maxY = MathF.Max(maxY, y);
        }
        width = maxX - minX;
        depth = maxY - minY;
        centre = axis * (minX + maxX) / 2 + other * (minY + maxY) / 2;
        yaw = MathF.Atan2(axis.Y, axis.X);
        if (depth > width)
        {
            (width, depth) = (depth, width);
            yaw += MathHelper.PiOver2;
        }
        return width * depth > 1 && MathF.Abs(Maths.SignedArea(poly)) / (width * depth) > 0.72f && depth < 16;
    }

    private void BuildLandmarks()
    {
        foreach (var landmark in Landmarks.All)
        {
            var at = landmark.Position;
            if (!NearRoute(at, 1100)) continue;
            // Nudge a landmark clear if the arcade-width course cuts into it.
            for (int step = 0; step < 40 && _route.Clearance(at) < landmark.ClearRadius * 0.85f; step++)
            {
                var nearest = _route.Samples.MinBy(s => Vector2.DistanceSquared(at, Flat(s.Position)));
                var away = at - Flat(nearest.Position);
                at += away.LengthSquared() < 0.1f ? new Vector2(nearest.Right.X, nearest.Right.Z) * 2 : Vector2.Normalize(away) * 2;
            }
            float ground = Terrain.Height(at.X, at.Y);
            landmark.Build(new Landmarks.Context(_arch, _mesh, _kit, _level, at, ground));
        }
    }

    // ------------------------------------------------------------------ street furniture
    private void Furniture()
    {
        var samples = _route.Samples;
        var sodium = _route.Theme == 2 ? new Vector3(1f, 0.62f, 0.3f) : new Vector3(1f, 0.78f, 0.52f);
        int lastStreet = -1;
        float sinceSign = 1000;
        for (int i = 6; i < samples.Length - 6; i++)
        {
            var s = samples[i];
            sinceSign += Route.Step;

            if (i % 14 == 0)
            {
                float side = i / 14 % 2 == 0 ? 1 : -1;
                var foot = s.Position + s.Right * side * (s.HalfWidth + 1.2f);
                if (InRoad(foot)) continue;
                float tall = s.Highway ? 10.5f : 7.2f;
                _mesh.Cylinder(_kit.Metal, foot, foot + Vector3.Up * tall, 0.14f, 0.09f, 7, new Color(52, 56, 58));
                var arm = foot + Vector3.Up * tall - s.Right * side * 2.2f;
                _mesh.Cylinder(_kit.Metal, foot + Vector3.Up * tall, arm, 0.07f, 0.06f, 5, new Color(52, 56, 58));
                _mesh.Box(_kit.Metal, arm, new Vector3(0.7f, 0.22f, 0.42f), MathF.Atan2(s.Right.Z, s.Right.X), new Color(52, 56, 58));
                _mesh.Box(_kit.Lamp, arm - Vector3.Up * 0.14f, new Vector3(0.52f, 0.07f, 0.3f), MathF.Atan2(s.Right.Z, s.Right.X), new Color(sodium * 0.95f));
                _level.Lights.Add(new WorldLight(arm - Vector3.Up * 0.3f, s.Highway ? 32 : 24, sodium * 46, Vector3.Down, 0.05f));
                _level.Glows.Add(new Glow(arm - Vector3.Up * 0.2f, 2.2f, sodium * 0.8f, 0));
            }

            if (i % 45 == 20 && !s.Highway) _level.Steam.Add(s.Position + s.Right * (i % 90 == 20 ? 2.2f : -2.6f));

            if (s.Highway)
            {
                if (i % 240 == 60) OverheadSign(s, _route.StreetName(s.Street).ToUpperInvariant(), "PROVIDENCE");
                continue;
            }

            if (s.Street != lastStreet && sinceSign > 60 && _route.StreetName(s.Street).Length > 0)
            {
                StreetSign(s, _route.StreetName(s.Street).ToUpperInvariant());
                lastStreet = s.Street;
                sinceSign = 0;
            }

            // Parked cars and pavement trees.
            if (i % 4 == 0 && !s.Bridge)
            {
                foreach (float side in stackalloc[] { -1f, 1f })
                {
                    var p = s.Position + s.Right * side * (s.HalfWidth + 3.4f);
                    if (_route.Clearance(Flat(p)) < 2.4f || _terrain.IsWater(Flat(p))) continue;
                    if (i % 16 == 8 && _rng.NextDouble() < 0.6) Tree(p, Range(0.7f, 1f));
                    else if (i % 8 == 0 && _rng.NextDouble() < 0.14) Hydrant(p);
                }
            }
        }

        foreach (var road in Crossings()) Signal(road);
    }

    private void Hydrant(Vector3 p)
    {
        _mesh.Cylinder(_kit.Paint, p, p + Vector3.Up * 0.65f, 0.17f, 0.15f, 8, new Color(180, 30, 20));
        _mesh.Dome(_kit.Paint, p + Vector3.Up * 0.65f, 0.19f, 0.18f, 8, new Color(190, 190, 185), 3);
    }

    /// <summary>Route samples where a tertiary or larger road crosses.</summary>
    private IEnumerable<int> Crossings()
    {
        var found = new List<int>();
        var samples = _route.Samples;
        for (int i = 30; i < samples.Length - 30; i += 3)
        {
            var s = samples[i];
            if (s.Highway || found.Any(f => Math.Abs(f - i) < 55)) continue;
            var p = Flat(s.Position);
            var heading = Vector2.Normalize(Flat(s.Forward));
            bool crosses = _city.Roads.Any(r =>
            {
                for (int k = 2; k < r.P.Length; k += 2)
                {
                    var a = new Vector2(r.P[k - 2], r.P[k - 1]);
                    var b = new Vector2(r.P[k], r.P[k + 1]);
                    if (Math.Abs(a.X - p.X) > 90 || Math.Abs(a.Y - p.Y) > 90) continue;
                    if (Maths.SegmentDistance(p, a, b) < 3.5f && Math.Abs(Vector2.Dot(Vector2.Normalize(b - a), heading)) < 0.5f) return true;
                }
                return false;
            });
            if (crosses) found.Add(i);
        }
        return found;
    }

    private void Signal(int i)
    {
        var s = _route.Samples[i];
        var across = MathF.Atan2(s.Right.Z, s.Right.X);
        // Zebra crossing just before the junction.
        var before = _route.Samples[i - 6];
        for (float u = -before.HalfWidth + 0.8f; u < before.HalfWidth - 0.5f; u += 1.3f)
        {
            var p = before.Position + before.Right * u + Vector3.Up * 0.09f;
            var f = before.Forward * 1.4f;
            var r = before.Right * 0.32f;
            _mesh.Face(_kit.Paint, p - f - r, p - f + r, p + f + r, p + f - r, new Color(186, 184, 176), Vector3.Up);
        }
        var far = _route.Samples[i + 4];
        var pole = far.Position + far.Right * (far.HalfWidth + 1f);
        var top = pole + Vector3.Up * 6.6f;
        var end = top - far.Right * (far.HalfWidth + 1f);
        _mesh.Cylinder(_kit.Metal, pole, top + Vector3.Up * 0.4f, 0.18f, 0.14f, 8, new Color(46, 50, 50));
        _mesh.Cylinder(_kit.Metal, top, end, 0.1f, 0.08f, 6, new Color(46, 50, 50));
        foreach (float t in stackalloc[] { 0.45f, 0.95f })
        {
            var head = Vector3.Lerp(top, end, t) - Vector3.Up * 0.65f;
            _mesh.Box(_kit.Paint, head, new Vector3(0.46f, 1.25f, 0.3f), across, new Color(28, 30, 28));
            var face = head - far.Forward * 0.18f;
            _mesh.Box(_kit.SignalGreen, face - Vector3.Up * 0.38f, new Vector3(0.22f, 0.22f, 0.05f), across, Color.White);
            _mesh.Box(_kit.SignalAmber, face, new Vector3(0.22f, 0.22f, 0.05f), across, Color.White);
            _mesh.Box(_kit.Paint, face + Vector3.Up * 0.38f, new Vector3(0.22f, 0.22f, 0.05f), across, new Color(60, 16, 12));
            _level.Glows.Add(new Glow(face - Vector3.Up * 0.38f - far.Forward * 0.1f, 0.9f, new Vector3(0.05f, 0.7f, 0.3f), 0));
        }
    }

    private void StreetSign(RouteSample s, string name)
    {
        var foot = s.Position + s.Right * (s.HalfWidth + 1.6f);
        float width = name.Length * 0.27f + 0.5f;
        var centre = foot + Vector3.Up * 3.5f;
        var facing = -s.Forward;
        var right = Vector3.Normalize(Vector3.Cross(Vector3.Up, facing));
        _mesh.Cylinder(_kit.Metal, foot, centre, 0.07f, 0.07f, 6, new Color(120, 124, 126));
        Vector3 C(float x, float y) => centre + right * x + Vector3.Up * y;
        _mesh.Face(_kit.Paint, C(-width / 2, -0.32f), C(width / 2, -0.32f), C(width / 2, 0.32f), C(-width / 2, 0.32f), new Color(16, 92, 58), facing);
        _arch.Lettering(_kit.SignText, name, centre, facing, 0.34f, new Color(150, 150, 146));
    }

    private void OverheadSign(RouteSample s, string top, string bottom)
    {
        var facing = -s.Forward;
        var right = s.Right;
        float half = s.HalfWidth + 1.4f;
        foreach (float side in stackalloc[] { -1f, 1f })
            _mesh.Cylinder(_kit.Metal, s.Position + right * side * half, s.Position + right * side * half + Vector3.Up * 8.6f, 0.22f, 0.2f, 8, new Color(130, 134, 138));
        _mesh.Cylinder(_kit.Metal, s.Position - right * half + Vector3.Up * 8.4f, s.Position + right * half + Vector3.Up * 8.4f, 0.16f, 0.16f, 6, new Color(130, 134, 138));
        var centre = s.Position + right * (s.HalfWidth * 0.3f) + Vector3.Up * 7.3f + facing * 0.3f;
        var x = Vector3.Normalize(Vector3.Cross(Vector3.Up, facing)) * 4.6f;
        var y = Vector3.Up * 1.5f;
        _mesh.Face(_kit.Paint, centre - x - y, centre + x - y, centre + x + y, centre - x + y, new Color(14, 88, 52), facing);
        _arch.Lettering(_kit.SignText, top.Length > 14 ? top[..14] : top, centre + Vector3.Up * 0.55f, facing, 0.85f, new Color(130, 130, 126));
        _arch.Lettering(_kit.SignText, bottom, centre - Vector3.Up * 0.7f, facing, 0.7f, new Color(130, 130, 126));
    }

    // ------------------------------------------------------------------ greenery
    private void Tree(Vector3 foot, float scale)
    {
        float trunk = 3.2f * scale;
        var top = foot + Vector3.Up * trunk;
        _mesh.Cylinder(_kit.Bark, foot, top + Vector3.Up * scale, 0.22f * scale, 0.12f * scale, 7, Color.White);
        var crown = top + Vector3.Up * 1.9f * scale;
        float radius = 2.3f * scale;
        var tint = _route.Theme == 1
            ? Pick(new[] { new Color(255, 250, 220), new Color(225, 240, 220), Color.White })
            : Pick(new[] { new Color(255, 255, 255), new Color(220, 235, 225), new Color(255, 236, 205) });
        for (int i = 0; i < 26; i++)
        {
            var dir = Vector3.Normalize(new Vector3(Range(-1, 1), Range(-0.7f, 1), Range(-1, 1)));
            var at = crown + dir * radius * Range(0.45f, 1f);
            var u = Vector3.Normalize(Vector3.Cross(dir, new Vector3(Range(-1, 1), Range(-1, 1), Range(-1, 1)))) * radius * 0.52f;
            var v = Vector3.Normalize(Vector3.Cross(dir, u)) * radius * 0.52f;
            var normal = Vector3.Normalize(dir + Vector3.Up * 0.5f);
            byte ao = (byte)(150 + 105 * Math.Clamp((dir.Y + 0.7f) / 1.7f, 0, 1));
            var color = new Color(tint.R, tint.G, tint.B, ao);
            Vertex V(Vector3 p, float uu, float vv) => new() { Position = p, Normal = normal, Uv = new Vector2(uu, vv), Data = new Vector2(0.6f * scale, 0), Color = color };
            _mesh.Quad(_kit.Leaves, V(at - u - v, 0, 0), V(at + u - v, 1, 0), V(at + u + v, 1, 1), V(at - u + v, 0, 1));
        }
    }

    private void Parks()
    {
        foreach (var flat in _city.Parks)
        {
            var poly = CityData.Points(flat);
            var centre = poly.Aggregate(Vector2.Zero, (s, p) => s + p) / poly.Length;
            if (!NearRoute(centre, 380)) continue;
            var tris = Maths.Triangulate(poly);
            for (int i = 0; i + 2 < tris.Count; i += 3)
                GrassTriangle(poly[tris[i]], poly[tris[i + 1]], poly[tris[i + 2]], 0);
            float area = MathF.Abs(Maths.SignedArea(poly));
            var min = poly.Aggregate(Vector2.Min);
            var max = poly.Aggregate(Vector2.Max);
            int count = Math.Min(70, (int)(area / 130));
            for (int i = 0; i < count; i++)
            {
                var p = new Vector2(Range(min.X, max.X), Range(min.Y, max.Y));
                if (!Maths.Inside(p, poly) || _route.Clearance(p) < 3.5f || _terrain.IsWater(p)) continue;
                Tree(Maths.Flat(p, Terrain.Height(p.X, p.Y)), Range(0.85f, 1.45f));
            }
        }
    }

    private void GrassTriangle(Vector2 a, Vector2 b, Vector2 c, int depth)
    {
        // Subdivide so lawns follow the hills.
        if (depth < 4 && MathF.Max(Vector2.Distance(a, b), MathF.Max(Vector2.Distance(b, c), Vector2.Distance(c, a))) > 14)
        {
            Vector2 ab = (a + b) / 2, bc = (b + c) / 2, ca = (c + a) / 2;
            GrassTriangle(a, ab, ca, depth + 1);
            GrassTriangle(ab, b, bc, depth + 1);
            GrassTriangle(ca, bc, c, depth + 1);
            GrassTriangle(ab, bc, ca, depth + 1);
            return;
        }
        Vertex V(Vector2 p) => new() { Position = Maths.Flat(p, Terrain.Height(p.X, p.Y) - 0.01f), Normal = Vector3.Up, Uv = p / 4f, Color = Color.White };
        _mesh.Triangle(_kit.Grass, V(a), V(b), V(c));
    }

    // ------------------------------------------------------------------ WaterFire
    /// <summary>Braziers down the middle of the Providence River, as on a WaterFire night.</summary>
    private void WaterFire()
    {
        for (float z = -720; z < 720; z += 17)
        {
            // Walk across the map at this latitude and light the middle of each channel.
            float start = float.NaN;
            for (float x = -250; x < 900; x += 3)
            {
                bool wet = _terrain.IsWater(new Vector2(x, z));
                if (wet && float.IsNaN(start)) start = x;
                if (!wet && !float.IsNaN(start))
                {
                    float width = x - start;
                    var p = new Vector3((start + x) / 2, 0, z);
                    start = float.NaN;
                    if (width < 12 || width > 130 || _route.Clearance(new Vector2(p.X, p.Z)) < 1) continue;
                    _level.Braziers.Add(p + Vector3.Up * 1.1f);
                    _mesh.Cylinder(_kit.Metal, p - Vector3.Up, p + Vector3.Up * 0.7f, 0.15f, 0.15f, 6, new Color(40, 40, 44));
                    _mesh.Cylinder(_kit.Metal, p + Vector3.Up * 0.7f, p + Vector3.Up * 1.1f, 0.3f, 0.95f, 10, new Color(40, 40, 44));
                    _level.Lights.Add(new WorldLight(p + Vector3.Up * 2.2f, 20, new Vector3(1f, 0.46f, 0.12f) * 60, Vector3.Down, -1));
                }
            }
        }
    }
}

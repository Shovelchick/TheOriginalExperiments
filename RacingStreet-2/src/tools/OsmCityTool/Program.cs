// Builds src/RacingStreet2/Data/providence-city.json from OpenStreetMap data.
//
//   dotnet run --project src/tools/OsmCityTool -- [--out path] [--cache dir]
//
// Downloads roads, buildings, water and parks for central Providence from the Overpass API
// (cached after the first run), routes each stage with Dijkstra and writes everything in
// local metres (x east, z south, origin at Kennedy Plaza).
//
// Map data (C) OpenStreetMap contributors, ODbL 1.0: https://www.openstreetmap.org/copyright

using System.Globalization;
using System.Text.Json;

const double South = 41.806, West = -71.458, North = 41.850, East = -71.378;
const double Lat0 = 41.8240, Lon0 = -71.4129;
const double MetresLat = 111070.0, MetresLon = 82950.0;
const double BuildingCorridor = 260, RoadCorridor = 420;

string outPath = Arg("--out") ?? Path.Combine("src", "RacingStreet2", "Data", "providence-city.json");
string cacheDir = Arg("--cache") ?? Path.Combine(Path.GetTempPath(), "racingstreet2-osm");
Directory.CreateDirectory(cacheDir);

string bbox = string.Create(CultureInfo.InvariantCulture, $"{South},{West},{North},{East}");
string roadsJson = await Fetch(Path.Combine(cacheDir, "roads.json"),
    $"[out:json][timeout:180];way[\"highway\"~\"^(motorway|trunk|primary|secondary|tertiary|motorway_link|trunk_link|primary_link|secondary_link|tertiary_link|residential|unclassified)$\"]({bbox});out body geom;");
string areasJson = await Fetch(Path.Combine(cacheDir, "areas.json"),
    $"[out:json][timeout:180];(way[\"building\"]({bbox});relation[\"building\"]({bbox});way[\"natural\"=\"water\"]({bbox});relation[\"natural\"=\"water\"]({bbox});way[\"leisure\"=\"park\"]({bbox});relation[\"leisure\"=\"park\"]({bbox}););out body geom;");

var graph = BuildGraph(roadsJson, out var ways);
Console.WriteLine($"Road graph: {graph.Count:N0} nodes, {ways.Count:N0} ways.");

StageDef[] defs =
[
    new("Downcity Sprint", "Golden hour from Providence Place, past Kennedy Plaza to India Point.", 0, false,
        [(41.8296, -71.4163), (41.8240, -71.4129), (41.8205, -71.4085), (41.8139, -71.3940)]),
    new("College Hill Climb", "A misty dawn up Waterman Street, past Brown and into Blackstone.", 1, false,
        [(41.8240, -71.4129), (41.8267, -71.4076), (41.8274, -71.3996), (41.8384, -71.3911), (41.8445, -71.3830)]),
    new("Federal Hill Run", "Atwells Avenue and Broadway on a rain-soaked night.", 2, false,
        [(41.8290, -71.4137), (41.8230, -71.4215), (41.8225, -71.4320), (41.8260, -71.4480), (41.8190, -71.4330), (41.8205, -71.4190)]),
    new("Interstate Dash", "Flat out on I-95 and I-195 under a high noon sun.", 3, true,
        [(41.8400, -71.4180), (41.8290, -71.4200), (41.8180, -71.4130), (41.8165, -71.4000), (41.8180, -71.3800)]),
    new("WaterFire Finale", "The river is on fire. Loop the waterfront and finish at the State House.", 4, false,
        [(41.8300, -71.4090), (41.8255, -71.4075), (41.8200, -71.4050), (41.8165, -71.4020), (41.8170, -71.4070), (41.8240, -71.4115), (41.8300, -71.4140)]),
];

var streets = new List<string> { "" };
int Street(string name)
{
    int i = streets.IndexOf(name);
    if (i < 0) { streets.Add(name); i = streets.Count - 1; }
    return i;
}

var stages = new List<object>();
var routePoints = new List<(double x, double z)>();
foreach (var def in defs)
{
    var path = new List<(long node, Edge? via)>();
    long prev = 0;
    foreach (var (lat, lon) in def.Waypoints)
    {
        long id = Snap(graph, lat, lon, def.Highway);
        if (prev != 0 && id != prev)
        {
            var leg = Dijkstra(graph, prev, id, def.Highway);
            if (leg == null) { Console.Error.WriteLine($"!! {def.Name}: no path, skipping a waypoint."); continue; }
            if (path.Count > 0) leg.RemoveAt(0);
            path.AddRange(leg);
        }
        prev = id;
    }
    // Remove out-and-back spurs caused by waypoints that sit on a side street.
    for (int i = 1; i < path.Count - 1; i++)
    {
        if (i > 0 && path[i - 1].node == path[i + 1].node) { path.RemoveRange(i, 2); i = Math.Max(0, i - 2); }
    }

    var pts = new List<double[]>();
    var first = path.Skip(1).First().via!;
    double total = 0;
    var names = new List<string>();
    for (int i = 0; i < path.Count; i++)
    {
        var n = graph[path[i].node];
        var e = path[i].via ?? first;
        if (i > 0) total += Math.Sqrt(Sq(n.X - graph[path[i - 1].node].X) + Sq(n.Z - graph[path[i - 1].node].Z));
        pts.Add([R(n.X), R(n.Z), Street(e.Name), e.Cls, e.Bridge ? 1 : 0]);
        if (e.Name.Length > 0 && !names.Contains(e.Name)) names.Add(e.Name);
    }
    for (int i = 1; i < pts.Count; i++)
    {
        double ax = pts[i - 1][0], az = pts[i - 1][1], bx = pts[i][0], bz = pts[i][1];
        int steps = Math.Max(1, (int)(Math.Sqrt(Sq(bx - ax) + Sq(bz - az)) / 25));
        for (int k = 0; k <= steps; k++) routePoints.Add((ax + (bx - ax) * k / steps, az + (bz - az) * k / steps));
    }
    Console.WriteLine($"{def.Name}: {total / 1000:F2} km via {string.Join(" > ", names)}");
    stages.Add(new { name = def.Name, description = def.Description, theme = def.Theme, points = pts });
}

// Spatial hash of the routes, for corridor filtering.
var cells = new HashSet<(int, int)>[2] { Cover(routePoints, BuildingCorridor), Cover(routePoints, RoadCorridor) };
bool Near(double x, double z, int which) => cells[which].Contains(((int)Math.Floor(x / 40), (int)Math.Floor(z / 40)));

var roads = ways.Where(w => w.Points.Any(p => Near(p.x, p.z, 1)))
    .Select(w => (object)new { c = w.Cls, n = Street(w.Name), b = w.Bridge ? 1 : 0, p = w.Points.SelectMany(p => new[] { R(p.x), R(p.z) }).ToArray() })
    .ToList();

var buildings = new List<object>();
var water = new List<double[]>();
var parks = new List<double[]>();
using (var doc = JsonDocument.Parse(areasJson))
{
    foreach (var el in doc.RootElement.GetProperty("elements").EnumerateArray())
    {
        if (!el.TryGetProperty("tags", out var tags)) continue;
        foreach (var ring in Rings(el))
        {
            if (ring.Count < 3) continue;
            var flat = ring.SelectMany(p => new[] { R(p.x), R(p.z) }).ToArray();
            if (Tag(tags, "natural") == "water") { water.Add(flat); continue; }
            if (Tag(tags, "leisure") == "park") { parks.Add(flat); continue; }
            string kind = Tag(tags, "building");
            if (kind.Length == 0 || !ring.Any(p => Near(p.x, p.z, 0))) continue;
            double height = Number(Tag(tags, "height"));
            double levels = Number(Tag(tags, "building:levels"));
            buildings.Add(new
            {
                p = flat,
                h = Math.Round(height, 1),
                l = (int)levels,
                k = kind,
                n = Tag(tags, "name"),
                m = Tag(tags, "building:material"),
            });
        }
    }
}

Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath))!);
var output = new
{
    attribution = "Map data (c) OpenStreetMap contributors",
    license = "Open Database License (ODbL) 1.0 - https://www.openstreetmap.org/copyright",
    generated = DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
    streets, stages, roads, buildings, water, parks,
};
File.WriteAllText(outPath, JsonSerializer.Serialize(output));
Console.WriteLine($"Wrote {outPath}: {buildings.Count:N0} buildings, {roads.Count:N0} roads, {water.Count} water, {parks.Count} parks ({new FileInfo(outPath).Length / 1024:N0} KB).");
return 0;

// ---------------------------------------------------------------------------------------------

string? Arg(string name)
{
    int i = Array.IndexOf(args, name);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
}

static double Sq(double v) => v * v;
static double R(double v) => Math.Round(v, 1);
static string Tag(JsonElement tags, string key) => tags.TryGetProperty(key, out var v) ? v.GetString() ?? "" : "";
static double Number(string s)
{
    var digits = new string(s.TakeWhile(c => char.IsDigit(c) || c == '.').ToArray());
    return double.TryParse(digits, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0;
}
static (double x, double z) Local(JsonElement g) =>
    ((g.GetProperty("lon").GetDouble() - Lon0) * MetresLon, -(g.GetProperty("lat").GetDouble() - Lat0) * MetresLat);

static HashSet<(int, int)> Cover(List<(double x, double z)> pts, double radius)
{
    var set = new HashSet<(int, int)>();
    int n = (int)(radius / 40);
    foreach (var (x, z) in pts)
        for (int i = -n; i <= n; i++)
            for (int j = -n; j <= n; j++)
                if (i * i + j * j <= n * n) set.Add(((int)Math.Floor(x / 40) + i, (int)Math.Floor(z / 40) + j));
    return set;
}

// Closed outer rings of a way or multipolygon relation.
static IEnumerable<List<(double x, double z)>> Rings(JsonElement el)
{
    if (el.GetProperty("type").GetString() == "way")
    {
        if (el.TryGetProperty("geometry", out var g))
        {
            var ring = g.EnumerateArray().Select(Local).ToList();
            if (ring.Count > 3 && ring[0] == ring[^1]) { ring.RemoveAt(ring.Count - 1); yield return ring; }
        }
        yield break;
    }
    if (!el.TryGetProperty("members", out var members)) yield break;
    var parts = members.EnumerateArray()
        .Where(m => m.TryGetProperty("role", out var r) && r.GetString() == "outer" && m.TryGetProperty("geometry", out _))
        .Select(m => m.GetProperty("geometry").EnumerateArray().Where(p => p.ValueKind == JsonValueKind.Object).Select(Local).ToList())
        .Where(p => p.Count > 1).ToList();
    while (parts.Count > 0)
    {
        var ring = parts[0];
        parts.RemoveAt(0);
        while (ring[0] != ring[^1])
        {
            int i = parts.FindIndex(p => p[0] == ring[^1] || p[^1] == ring[^1]);
            if (i < 0) break;
            var next = parts[i];
            parts.RemoveAt(i);
            if (next[^1] == ring[^1]) next.Reverse();
            ring.AddRange(next.Skip(1));
        }
        if (ring.Count > 3 && ring[0] == ring[^1]) { ring.RemoveAt(ring.Count - 1); yield return ring; }
    }
}

static async Task<string> Fetch(string cachePath, string query)
{
    if (File.Exists(cachePath))
    {
        Console.WriteLine($"Using cached response: {cachePath}");
        return await File.ReadAllTextAsync(cachePath);
    }
    string[] endpoints =
    [
        "https://overpass-api.de/api/interpreter",
        "https://overpass.private.coffee/api/interpreter",
        "https://maps.mail.ru/osm/tools/overpass/api/interpreter",
        "https://overpass.kumi.systems/api/interpreter",
    ];
    using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
    http.DefaultRequestHeaders.UserAgent.ParseAdd("RacingStreetOsmCityTool/1.0");
    http.DefaultRequestHeaders.Accept.ParseAdd("*/*");
    for (int attempt = 0; attempt < 3; attempt++)
    {
        foreach (var endpoint in endpoints)
        {
            try
            {
                Console.WriteLine($"Querying {endpoint} ...");
                using var response = await http.PostAsync(endpoint, new FormUrlEncodedContent([new KeyValuePair<string, string>("data", query)]));
                response.EnsureSuccessStatusCode();
                string body = await response.Content.ReadAsStringAsync();
                if (!body.TrimStart().StartsWith('{') || !body.Contains("\"elements\"")) continue;
                await File.WriteAllTextAsync(cachePath, body);
                Console.WriteLine($"  received {body.Length / 1024:N0} KB");
                return body;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                Console.Error.WriteLine($"  failed: {ex.Message}");
            }
        }
        await Task.Delay(TimeSpan.FromSeconds(20));
    }
    throw new InvalidOperationException("All Overpass endpoints failed.");
}

static Dictionary<long, Node> BuildGraph(string json, out List<Way> ways)
{
    var nodes = new Dictionary<long, Node>();
    ways = [];
    using var doc = JsonDocument.Parse(json);
    foreach (var el in doc.RootElement.GetProperty("elements").EnumerateArray())
    {
        if (!el.TryGetProperty("nodes", out var ids) || !el.TryGetProperty("geometry", out var geom)) continue;
        var idList = ids.EnumerateArray().Select(x => x.GetInt64()).ToArray();
        var pts = geom.EnumerateArray().Select(Local).ToArray();
        if (idList.Length != pts.Length) continue;
        var tags = el.GetProperty("tags");
        string highway = Tag(tags, "highway");
        string name = Tag(tags, "name") is { Length: > 0 } n ? n : Tag(tags, "ref");
        int cls = highway.StartsWith("motorway") || highway.StartsWith("trunk") ? 4
                : highway.StartsWith("primary") ? 3
                : highway.StartsWith("secondary") ? 2
                : highway.StartsWith("tertiary") ? 1 : 0;
        bool bridge = Tag(tags, "bridge") is { Length: > 0 } b && b != "no";
        ways.Add(new Way(name, cls, bridge, pts));
        for (int i = 0; i < idList.Length; i++)
        {
            if (!nodes.TryGetValue(idList[i], out var node)) nodes[idList[i]] = node = new Node(pts[i].x, pts[i].z);
            if (i == 0) continue;
            var prev = nodes[idList[i - 1]];
            double d = Math.Sqrt(Sq(prev.X - node.X) + Sq(prev.Z - node.Z));
            // One-way rules are ignored on purpose: this is an arcade course.
            prev.Edges.Add(new Edge(idList[i], d, name, cls, bridge));
            node.Edges.Add(new Edge(idList[i - 1], d, name, cls, bridge));
        }
    }
    return nodes;
}

static long Snap(Dictionary<long, Node> graph, double lat, double lon, bool highway)
{
    double x = (lon - Lon0) * MetresLon, z = -(lat - Lat0) * MetresLat;
    return graph.Where(kv => kv.Value.Edges.Any(e => highway ? e.Cls == 4 : e.Cls is >= 1 and < 4))
        .MinBy(kv => Sq(kv.Value.X - x) + Sq(kv.Value.Z - z)).Key;
}

static List<(long node, Edge? via)>? Dijkstra(Dictionary<long, Node> graph, long from, long to, bool highway)
{
    var dist = new Dictionary<long, double> { [from] = 0 };
    var prev = new Dictionary<long, (long node, Edge edge)>();
    var queue = new PriorityQueue<long, double>();
    queue.Enqueue(from, 0);
    var done = new HashSet<long>();
    while (queue.TryDequeue(out long u, out double du))
    {
        if (!done.Add(u)) continue;
        if (u == to) break;
        foreach (var e in graph[u].Edges)
        {
            double factor = highway
                ? (e.Cls == 4 ? 1.0 : 4.0)
                : e.Cls switch { 3 => 1.0, 2 => 1.05, 1 => 1.2, 4 => 6.0, _ => 2.2 };
            double nd = du + e.Dist * factor;
            if (!dist.TryGetValue(e.To, out double old) || nd < old)
            {
                dist[e.To] = nd;
                prev[e.To] = (u, e);
                queue.Enqueue(e.To, nd);
            }
        }
    }
    if (!prev.ContainsKey(to)) return null;
    var path = new List<(long, Edge?)>();
    for (long cur = to; cur != from; cur = prev[cur].node) path.Add((cur, prev[cur].edge));
    path.Add((from, null));
    path.Reverse();
    return path;
}

record StageDef(string Name, string Description, int Theme, bool Highway, (double lat, double lon)[] Waypoints);
record Edge(long To, double Dist, string Name, int Cls, bool Bridge);
record Way(string Name, int Cls, bool Bridge, (double x, double z)[] Points);
sealed class Node(double x, double z)
{
    public double X { get; } = x;
    public double Z { get; } = z;
    public List<Edge> Edges { get; } = [];
}

// Builds Data/providence-stages.json for Racing Street from OpenStreetMap data.
//
//   dotnet run --project src/tools/OsmStageTool -- [outputPath] [cachePath]
//
// 1. Downloads major roads for Providence, RI from the Overpass API (cached locally after the first run).
// 2. Builds a road graph and routes through the waypoints of each stage with Dijkstra.
// 3. Writes each stage as a polyline with street names, road class and bridge flags.
//
// Map data (C) OpenStreetMap contributors, available under the Open Database License (ODbL) 1.0.
// https://www.openstreetmap.org/copyright

using System.Globalization;
using System.Text;
using System.Text.Json;

const double South = 41.775, West = -71.480, North = 41.870, East = -71.370;

string outPath = args.Length > 0 ? args[0] : Path.Combine("src", "RacingStreet", "Data", "providence-stages.json");
string cachePath = args.Length > 1 ? args[1] : Path.Combine(Path.GetTempPath(), "racingstreet-overpass-cache.json");

string json = await LoadOverpassAsync(cachePath);
var graph = BuildGraph(json);
Console.WriteLine($"Road graph: {graph.Count:N0} nodes.");

// Waypoints are approximate landmark coordinates; each is snapped to the nearest road node.
var stages = new List<StageDef>
{
    new("Downcity Sprint", "From the Providence Place mall past Kennedy Plaza and down to India Point Park.", 0.5, 0,
        new Wp[] { new("Providence Place", 41.8296, -71.4161), new("Kennedy Plaza", 41.8240, -71.4129), new("India Point Park", 41.8139, -71.3940) }),
    new("College Hill Climb", "Up Thayer and Hope toward the Blackstone neighborhood, past the university campuses.", 1.2, 1,
        new Wp[] { new("Kennedy Plaza", 41.8240, -71.4129), new("Thayer Street", 41.8274, -71.3996), new("Hope Street", 41.8384, -71.3911), new("Blackstone", 41.8445, -71.3830) }),
    new("Federal Hill Run", "Atwells Avenue and Broadway, out to Olneyville after dark.", 0.8, 2,
        new Wp[] { new("Providence Station", 41.8290, -71.4130), new("Federal Hill", 41.8197, -71.4249), new("Broadway", 41.8190, -71.4330), new("Olneyville Square", 41.8260, -71.4480) }),
    new("Interstate Dash", "Cross the city on the highways in broad daylight.", 0.4, 3,
        new Wp[] { new("Olneyville", 41.8240, -71.4510), new("Downtown I-95", 41.8200, -71.4150), new("India Point", 41.8190, -71.3900) }),
};

var output = new List<object>();
foreach (var def in stages)
{
    var route = RouteStage(graph, def);
    if (route == null) { Console.Error.WriteLine($"!! Stage '{def.Name}' could not be routed; skipping."); continue; }
    output.Add(route);
}
if (output.Count == 0) { Console.Error.WriteLine("No stages produced."); return 1; }

Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath))!);
var doc = new
{
    attribution = "Map data (c) OpenStreetMap contributors",
    license = "Open Database License (ODbL) 1.0 - https://www.openstreetmap.org/copyright",
    generated = DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
    stages = output,
};
File.WriteAllText(outPath, JsonSerializer.Serialize(doc, new JsonSerializerOptions { WriteIndented = false }));
Console.WriteLine($"Wrote {outPath} ({new FileInfo(outPath).Length / 1024} KB).");
return 0;

// ---------------------------------------------------------------------------------------------

static async Task<string> LoadOverpassAsync(string cachePath)
{
    if (File.Exists(cachePath))
    {
        Console.WriteLine($"Using cached Overpass response: {cachePath}");
        return await File.ReadAllTextAsync(cachePath);
    }

    string query = string.Create(CultureInfo.InvariantCulture,
        $"[out:json][timeout:120];way[\"highway\"~\"^(motorway|trunk|primary|secondary|tertiary|motorway_link|trunk_link|primary_link|secondary_link|tertiary_link)$\"]({South},{West},{North},{East});out body geom;");

    string[] endpoints =
    {
        "https://overpass-api.de/api/interpreter",
        "https://overpass.private.coffee/api/interpreter",
        "https://maps.mail.ru/osm/tools/overpass/api/interpreter",
        "https://overpass.kumi.systems/api/interpreter",
    };

    using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
    http.DefaultRequestHeaders.UserAgent.ParseAdd("RacingStreetOsmStageTool/1.0");
    http.DefaultRequestHeaders.Accept.ParseAdd("*/*");
    for (int attempt = 0; attempt < 3; attempt++)
    foreach (var ep in endpoints)
    {
        try
        {
            Console.WriteLine($"Querying {ep} ...");
            using var resp = await http.PostAsync(ep, new FormUrlEncodedContent(new[] { new KeyValuePair<string, string>("data", query) }));
            resp.EnsureSuccessStatusCode();
            string body = await resp.Content.ReadAsStringAsync();
            if (!body.TrimStart().StartsWith("{") || !body.Contains("\"elements\"")) { Console.Error.WriteLine("  failed: response was not Overpass JSON."); continue; }
            await File.WriteAllTextAsync(cachePath, body);
            return body;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            Console.Error.WriteLine($"  failed: {ex.Message}");
        }
    }
    throw new InvalidOperationException("All Overpass endpoints failed.");
}

static Dictionary<long, Node> BuildGraph(string json)
{
    var nodes = new Dictionary<long, Node>();
    using var doc = JsonDocument.Parse(json);
    foreach (var el in doc.RootElement.GetProperty("elements").EnumerateArray())
    {
        if (el.GetProperty("type").GetString() != "way") continue;
        if (!el.TryGetProperty("nodes", out var ids) || !el.TryGetProperty("geometry", out var geom)) continue;
        var idList = ids.EnumerateArray().Select(x => x.GetInt64()).ToArray();
        var geoList = geom.EnumerateArray().ToArray();
        if (idList.Length != geoList.Length) continue;

        string highway = "", name = "", refTag = "", bridge = "";
        if (el.TryGetProperty("tags", out var tags))
        {
            highway = tags.TryGetProperty("highway", out var h) ? h.GetString() ?? "" : "";
            name = tags.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
            refTag = tags.TryGetProperty("ref", out var r) ? r.GetString() ?? "" : "";
            bridge = tags.TryGetProperty("bridge", out var b) ? b.GetString() ?? "" : "";
        }
        string label = name.Length > 0 ? name : refTag;
        int cls = highway.StartsWith("motorway") || highway.StartsWith("trunk") ? 4
                : highway.StartsWith("primary") ? 3
                : highway.StartsWith("secondary") ? 2 : 1;
        bool isBridge = bridge.Length > 0 && bridge != "no";

        for (int i = 0; i < idList.Length; i++)
        {
            if (!nodes.TryGetValue(idList[i], out var node))
                nodes[idList[i]] = node = new Node(geoList[i].GetProperty("lat").GetDouble(), geoList[i].GetProperty("lon").GetDouble());
            if (i == 0) continue;
            var prev = nodes[idList[i - 1]];
            double d = Meters(prev.Lat, prev.Lon, node.Lat, node.Lon);
            prev.Edges.Add(new Edge(idList[i], d, label, cls, isBridge));
            node.Edges.Add(new Edge(idList[i - 1], d, label, cls, isBridge)); // one-ways ignored on purpose
        }
    }
    return nodes;
}

static object? RouteStage(Dictionary<long, Node> graph, StageDef def)
{
    var path = new List<(long node, Edge? via)>();
    long? prevSnap = null;
    foreach (var wp in def.Waypoints)
    {
        var (id, dist) = Snap(graph, wp.Lat, wp.Lon);
        Console.WriteLine($"  [{def.Name}] {wp.Name}: snapped {dist:F0} m to node {id}");
        if (dist > 600) Console.Error.WriteLine($"  !! {wp.Name} is {dist:F0} m from the nearest main road; check the coordinates.");
        if (prevSnap != null)
        {
            var leg = Dijkstra(graph, prevSnap.Value, id);
            if (leg == null) { Console.Error.WriteLine($"  !! No path to {wp.Name} (disconnected graph)."); return null; }
            if (path.Count > 0) leg.RemoveAt(0);
            path.AddRange(leg);
        }
        else path.Add((id, null));
        prevSnap = id;
    }

    var streets = new List<string> { "" };
    var points = new List<double[]>();
    double total = 0;
    Edge? first = path.Skip(1).FirstOrDefault().via;
    for (int i = 0; i < path.Count; i++)
    {
        var n = graph[path[i].node];
        var e = path[i].via ?? first;
        string name = e?.Name ?? "";
        int si = streets.IndexOf(name);
        if (si < 0) { streets.Add(name); si = streets.Count - 1; }
        points.Add(new[] { Math.Round(n.Lat, 6), Math.Round(n.Lon, 6), si, e?.Cls ?? 2, e?.Bridge == true ? 1 : 0 });
        if (path[i].via != null) total += path[i].via!.Dist;
    }

    Console.WriteLine($"  [{def.Name}] {total / 1000:F2} km, {points.Count} points, streets: {string.Join(" > ", streets.Where(s => s.Length > 0))}");
    if (total < 2500) Console.Error.WriteLine($"  !! Stage '{def.Name}' is short ({total:F0} m).");

    return new
    {
        name = def.Name,
        description = def.Description,
        hilliness = def.Hilliness,
        theme = def.Theme,
        streets,
        points,
    };
}

static (long id, double dist) Snap(Dictionary<long, Node> graph, double lat, double lon)
{
    long best = 0; double bestD = double.MaxValue;
    foreach (var (id, n) in graph)
    {
        if (n.Edges.Count == 0) continue;
        double d = Meters(lat, lon, n.Lat, n.Lon);
        if (d < bestD) { bestD = d; best = id; }
    }
    return (best, bestD);
}

static List<(long node, Edge? via)>? Dijkstra(Dictionary<long, Node> graph, long from, long to)
{
    var dist = new Dictionary<long, double> { [from] = 0 };
    var prev = new Dictionary<long, (long node, Edge edge)>();
    var pq = new PriorityQueue<long, double>();
    pq.Enqueue(from, 0);
    var done = new HashSet<long>();
    while (pq.TryDequeue(out long u, out double du))
    {
        if (!done.Add(u)) continue;
        if (u == to) break;
        foreach (var e in graph[u].Edges)
        {
            double w = e.Dist * (e.Cls >= 3 ? 1.0 : e.Cls == 2 ? 1.1 : 1.25);
            double nd = du + w;
            if (!dist.TryGetValue(e.To, out double old) || nd < old)
            {
                dist[e.To] = nd;
                prev[e.To] = (u, e);
                pq.Enqueue(e.To, nd);
            }
        }
    }
    if (!prev.ContainsKey(to) && from != to) return null;

    var rev = new List<(long, Edge?)>();
    long cur = to;
    while (cur != from)
    {
        var (p, e) = prev[cur];
        rev.Add((cur, e));
        cur = p;
    }
    rev.Add((from, null));
    rev.Reverse();
    return rev;
}

static double Meters(double lat1, double lon1, double lat2, double lon2)
{
    double dy = (lat2 - lat1) * 110574.0;
    double dx = (lon2 - lon1) * 111320.0 * Math.Cos((lat1 + lat2) * 0.5 * Math.PI / 180.0);
    return Math.Sqrt(dx * dx + dy * dy);
}

record Wp(string Name, double Lat, double Lon);
record StageDef(string Name, string Description, double Hilliness, int Theme, Wp[] Waypoints);
record Edge(long To, double Dist, string Name, int Cls, bool Bridge);
sealed class Node(double lat, double lon)
{
    public double Lat { get; } = lat;
    public double Lon { get; } = lon;
    public List<Edge> Edges { get; } = new();
}

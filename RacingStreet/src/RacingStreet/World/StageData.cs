using System.Text.Json;

namespace RacingStreet.World;

/// <summary>Root of Data/providence-stages.json, produced by tools/OsmStageTool.</summary>
public sealed class StageFile
{
    public string Attribution { get; set; } = "";
    public string License { get; set; } = "";
    public string Generated { get; set; } = "";
    public List<StageData> Stages { get; set; } = new();
}

/// <summary>One drivable route through Providence, as a polyline of OpenStreetMap-derived points.</summary>
public sealed class StageData
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    /// <summary>0..1.5 - how rolling the (synthetic) terrain is. OSM has no elevation data.</summary>
    public double Hilliness { get; set; } = 0.6;
    /// <summary>Index into <see cref="Palette.All"/>.</summary>
    public int Theme { get; set; }
    public List<string> Streets { get; set; } = new();
    /// <summary>Each point: [lat, lon, streetIndex, roadClass(1-4), bridge(0/1)].</summary>
    public double[][] Points { get; set; } = Array.Empty<double[]>();
    public bool Synthetic { get; set; }
}

public static class StageLoader
{
    public static string DefaultPath => Path.Combine(AppContext.BaseDirectory, "Data", "providence-stages.json");

    public static StageFile? TryLoad(string? path = null)
    {
        path ??= DefaultPath;
        try
        {
            if (!File.Exists(path)) return null;
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var file = JsonSerializer.Deserialize<StageFile>(File.ReadAllText(path), opts);
            if (file == null) return null;
            file.Stages.RemoveAll(s => s.Points.Length < 20);
            return file.Stages.Count > 0 ? file : null;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Could not read stage data '{path}': {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Used only when the OSM data file has not been generated yet. It is NOT map data:
    /// a synthetic wavy route near downtown Providence so the game stays playable.
    /// </summary>
    public static StageData CreateFallback()
    {
        const double lat0 = 41.8236, lon0 = -71.4128;
        var pts = new List<double[]>();
        double x = 0, y = 0, heading = 0.9;
        for (int i = 0; i < 400; i++)
        {
            heading += Math.Sin(i * 0.045) * 0.045 + Math.Sin(i * 0.013) * 0.02;
            x += Math.Sin(heading) * 20; y += Math.Cos(heading) * 20;
            pts.Add(new[] { lat0 + y / 110574.0, lon0 + x / (111320.0 * Math.Cos(lat0 * Math.PI / 180)), 0, 2, 0 });
        }
        return new StageData
        {
            Name = "Demo Route",
            Description = "Synthetic route. Run tools/OsmStageTool to generate real Providence streets.",
            Hilliness = 0.8,
            Theme = 0,
            Streets = new List<string> { "DEMO ROUTE" },
            Points = pts.ToArray(),
            Synthetic = true,
        };
    }
}

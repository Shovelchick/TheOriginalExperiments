using System.Text.Json;
using Microsoft.Xna.Framework;

namespace RacingStreet2.World;

/// <summary>The OpenStreetMap extract written by tools/OsmCityTool. Metres, x east, z south.</summary>
public sealed class CityData
{
    public List<string> Streets { get; set; } = [];
    public List<StageData> Stages { get; set; } = [];
    public List<RoadData> Roads { get; set; } = [];
    public List<BuildingData> Buildings { get; set; } = [];
    public List<float[]> Water { get; set; } = [];
    public List<float[]> Parks { get; set; } = [];

    public static string DefaultPath => Path.Combine(AppContext.BaseDirectory, "Data", "providence-city.json");

    public static CityData Load(string? path = null)
    {
        path ??= DefaultPath;
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        using var stream = File.OpenRead(path);
        var data = JsonSerializer.Deserialize<CityData>(stream, options)
                   ?? throw new InvalidDataException($"'{path}' holds no city data.");
        if (data.Stages.Count == 0) throw new InvalidDataException($"'{path}' has no stages.");
        return data;
    }

    public static Vector2[] Points(float[] flat)
    {
        var p = new Vector2[flat.Length / 2];
        for (int i = 0; i < p.Length; i++) p[i] = new Vector2(flat[i * 2], flat[i * 2 + 1]);
        return p;
    }
}

public sealed class StageData
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public int Theme { get; set; }
    /// <summary>Each point is x, z, street index, road class, bridge flag.</summary>
    public float[][] Points { get; set; } = [];
}

public sealed class RoadData
{
    public int C { get; set; }
    public int N { get; set; }
    public int B { get; set; }
    public float[] P { get; set; } = [];
}

public sealed class BuildingData
{
    public float[] P { get; set; } = [];
    public float H { get; set; }
    public int L { get; set; }
    public string K { get; set; } = "";
    public string N { get; set; } = "";
    public string M { get; set; } = "";
}

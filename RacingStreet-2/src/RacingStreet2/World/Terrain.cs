using Microsoft.Xna.Framework;
using RacingStreet2.Core;

namespace RacingStreet2.World;

/// <summary>
/// Ground height and water. OpenStreetMap has no elevation, so the hills Providence is known
/// for (College Hill, Smith Hill, Federal Hill) are modelled by hand.
/// </summary>
public sealed class Terrain
{
    private const float Bucket = 64f;
    private readonly Dictionary<(int, int), List<Vector2[]>> _water = new();

    public IReadOnlyList<Vector2[]> WaterPolygons { get; }

    public Terrain(CityData city)
    {
        var polys = city.Water.Select(CityData.Points).ToList();
        WaterPolygons = polys;
        foreach (var poly in polys)
        {
            var min = poly.Aggregate(Vector2.Min);
            var max = poly.Aggregate(Vector2.Max);
            // Large rivers extend far past the playable area; clamp before bucketing.
            min = Vector2.Max(min, new Vector2(-4500));
            max = Vector2.Min(max, new Vector2(4500));
            for (int x = (int)MathF.Floor(min.X / Bucket); x <= (int)MathF.Floor(max.X / Bucket); x++)
                for (int z = (int)MathF.Floor(min.Y / Bucket); z <= (int)MathF.Floor(max.Y / Bucket); z++)
                {
                    if (!_water.TryGetValue((x, z), out var list)) _water[(x, z)] = list = [];
                    list.Add(poly);
                }
        }
    }

    /// <summary>Street level in metres. The rivers sit at zero.</summary>
    public static float Height(float x, float z)
    {
        float h = 2.2f;
        // College Hill climbs steeply east of the river and runs north to south.
        float college = Maths.Smooth(400, 1050, x) * (1 - Maths.Smooth(1800, 2900, x));
        college *= 1 - Maths.Smooth(150, 800, z);
        h += college * (46f - 14f * Maths.Smooth(-1400, -2600, z));
        // Smith Hill carries the State House.
        h += 14f * MathF.Exp(-(Sq(x + 190) + Sq(z + 800)) / Sq(230));
        // Federal Hill.
        h += 13f * MathF.Exp(-(Sq(x + 1250) / Sq(600) + Sq(z - 250) / Sq(520)));
        return h;
    }

    private static float Sq(float v) => v * v;

    public bool IsWater(Vector2 p)
    {
        if (!_water.TryGetValue(((int)MathF.Floor(p.X / Bucket), (int)MathF.Floor(p.Y / Bucket)), out var list)) return false;
        foreach (var poly in list)
            if (Maths.Inside(p, poly)) return true;
        return false;
    }
}

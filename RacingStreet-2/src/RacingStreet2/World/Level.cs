using Microsoft.Xna.Framework;
using RacingStreet2.Render;

namespace RacingStreet2.World;

/// <summary>A lamp or searchlight that lights the scene around it.</summary>
public record struct WorldLight(Vector3 Position, float Radius, Vector3 Color, Vector3 Direction, float Cone);

/// <summary>A soft halo sprite; blinking ones are aircraft warning lights.</summary>
public record struct Glow(Vector3 Position, float Size, Vector3 Color, float BlinkRate);

/// <summary>Everything static about one stage.</summary>
public sealed class Level : IDisposable
{
    public required Route Route;
    public List<Mesh> Meshes = [];
    public readonly List<WorldLight> Lights = [];
    public readonly List<Glow> Glows = [];
    /// <summary>Triangle list of water surface corners.</summary>
    public readonly List<Vector3> Water = [];
    /// <summary>WaterFire braziers on the river.</summary>
    public readonly List<Vector3> Braziers = [];
    /// <summary>Manholes and vents that breathe steam at night.</summary>
    public readonly List<Vector3> Steam = [];
    public int BuildingCount;

    public void Dispose()
    {
        foreach (var mesh in Meshes) mesh.Dispose();
        Meshes.Clear();
    }
}

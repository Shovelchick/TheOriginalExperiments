using Microsoft.Xna.Framework;

namespace RacingStreet2.Render;

/// <summary>Time of day and weather for a stage.</summary>
public sealed record Atmosphere
{
    public required string Name { get; init; }
    public required Vector3 SunDirection { get; init; }
    public required Vector3 SunColor { get; init; }
    public required Vector3 Zenith { get; init; }
    public required Vector3 Horizon { get; init; }
    public required Vector3 Ground { get; init; }
    public float Clouds { get; init; }
    public float Night { get; init; }
    public float Fog { get; init; }
    public float FogHeight { get; init; } = 45f;
    public float Wetness { get; init; }
    public bool Rain { get; init; }
    /// <summary>How strongly street lamps and headlights light the scene.</summary>
    public float Lamps { get; init; }
    public float Exposure { get; init; } = 1f;
    public Vector3 Grade { get; init; } = Vector3.One;
    public float Saturation { get; init; } = 1.05f;

    private static Vector3 Dir(float azimuth, float elevation)
    {
        float a = MathHelper.ToRadians(azimuth), e = MathHelper.ToRadians(elevation);
        // Azimuth is a compass bearing; north is -Z.
        return new Vector3(MathF.Sin(a) * MathF.Cos(e), MathF.Sin(e), -MathF.Cos(a) * MathF.Cos(e));
    }

    public static readonly Atmosphere[] All =
    [
        new()
        {
            Name = "GOLDEN HOUR", SunDirection = Dir(255, 16), SunColor = new(4.6f, 2.9f, 1.5f),
            Zenith = new(0.13f, 0.24f, 0.52f), Horizon = new(0.95f, 0.55f, 0.34f), Ground = new(0.21f, 0.15f, 0.11f),
            Clouds = 0.48f, Night = 0.22f, Fog = 0.0011f, Lamps = 0.35f, Exposure = 1f, Grade = new(1.04f, 1f, 0.95f),
        },
        new()
        {
            Name = "MISTY DAWN", SunDirection = Dir(100, 13), SunColor = new(3.4f, 2.5f, 1.8f),
            Zenith = new(0.24f, 0.36f, 0.60f), Horizon = new(0.82f, 0.68f, 0.62f), Ground = new(0.19f, 0.18f, 0.17f),
            Clouds = 0.35f, Night = 0.08f, Fog = 0.0048f, FogHeight = 34f, Wetness = 0.3f, Lamps = 0.15f, Exposure = 0.95f, Saturation = 0.98f,
        },
        new()
        {
            Name = "RAINY NIGHT", SunDirection = Dir(150, 42), SunColor = new(0.16f, 0.22f, 0.38f),
            Zenith = new(0.008f, 0.012f, 0.03f), Horizon = new(0.075f, 0.058f, 0.072f), Ground = new(0.035f, 0.026f, 0.024f),
            Clouds = 0.9f, Night = 1f, Fog = 0.0042f, Wetness = 1f, Rain = true, Lamps = 1f, Exposure = 1.35f, Grade = new(0.95f, 1f, 1.08f), Saturation = 1.1f,
        },
        new()
        {
            Name = "HIGH NOON", SunDirection = Dir(195, 58), SunColor = new(4.6f, 4.3f, 3.8f),
            Zenith = new(0.10f, 0.27f, 0.66f), Horizon = new(0.55f, 0.70f, 0.90f), Ground = new(0.28f, 0.26f, 0.22f),
            Clouds = 0.42f, Night = 0f, Fog = 0.00065f, FogHeight = 90f, Lamps = 0f, Exposure = 0.82f,
        },
        new()
        {
            Name = "WATERFIRE DUSK", SunDirection = Dir(285, 5), SunColor = new(1.5f, 0.62f, 0.36f),
            Zenith = new(0.028f, 0.04f, 0.13f), Horizon = new(0.42f, 0.17f, 0.19f), Ground = new(0.06f, 0.038f, 0.034f),
            Clouds = 0.4f, Night = 0.82f, Fog = 0.0018f, Wetness = 0.35f, Lamps = 0.9f, Exposure = 1.2f, Saturation = 1.12f,
        },
    ];

    public static Atmosphere For(int theme) => All[Math.Clamp(theme, 0, All.Length - 1)];
}

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RacingStreet2.Render;

namespace RacingStreet2.World;

/// <summary>The shared textures and materials the city is built from.</summary>
public sealed class Kit
{
    public readonly SurfaceMaps Flat, Brick, Stone, Concrete;

    public readonly Material Asphalt, Sidewalk, Grass, Kerb, RoofFlat, RoofShingle, Masonry, Timber, Bark, Leaves,
        Metal, Chrome, Gold, Copper, Marble, Paint, Lamp, Neon, SignText, SignalRed, SignalAmber, SignalGreen, Glass;

    // Facade materials differ only in the texture behind the window grid.
    public readonly Material FacadeBrick, FacadeStone, FacadeSmooth;

    public Kit(GraphicsDevice device)
    {
        Flat = Textures.Flat(device);
        Brick = Textures.Brick(device);
        Stone = Textures.Stone(device);
        Concrete = Textures.Concrete(device);
        var roof = Textures.Roof(device);

        Asphalt = new Material { Technique = "Road", Maps = Textures.Asphalt(device), CastsShadow = false };
        Sidewalk = new Material { Maps = Textures.Sidewalk(device), Wettable = true };
        Grass = new Material { Maps = Textures.Grass(device), CastsShadow = false };
        Kerb = new Material { Maps = Concrete, Wettable = true };
        RoofFlat = new Material { Maps = roof, Wettable = true, Tint = new Vector3(0.62f) };
        RoofShingle = new Material { Maps = roof, Wettable = true };
        Masonry = new Material { Maps = Brick };
        Timber = new Material { Maps = Concrete, Roughness = 0.75f };
        Bark = new Material { Maps = Textures.Bark(device) };
        Leaves = new Material { Technique = "Leaf", Maps = new SurfaceMaps(Textures.Leaves(device), Flat.Normal), Wind = 0.09f, AlphaCut = 0.45f };
        Metal = Solid(0.45f, 0.85f);
        Chrome = Solid(0.12f, 1f);
        Gold = Solid(0.25f, 1f, tint: new Vector3(1f, 0.76f, 0.34f));
        Copper = new Material { Maps = Concrete, Tint = new Vector3(0.45f, 0.68f, 0.58f), Roughness = 0.6f };
        Marble = new Material { Maps = Stone, Tint = new Vector3(1.04f, 1.02f, 0.98f), Roughness = 0.75f };
        Paint = Solid(0.55f, 0f);
        Glass = Solid(0.05f, 0.6f, tint: new Vector3(0.12f, 0.16f, 0.2f));
        Lamp = Solid(0.3f, 0f, emissive: 3.2f);
        Neon = Solid(0.4f, 0f, emissive: 2.6f);
        SignText = Solid(0.5f, 0f, emissive: 0.5f);
        SignalRed = Solid(0.3f, 0f, emissive: 4f, tint: new Vector3(1f, 0.08f, 0.05f));
        SignalAmber = Solid(0.3f, 0f, emissive: 0.15f, tint: new Vector3(1f, 0.6f, 0.05f));
        SignalGreen = Solid(0.3f, 0f, emissive: 0.15f, tint: new Vector3(0.1f, 1f, 0.45f));
        FacadeBrick = new Material { Technique = "Facade", Maps = Brick };
        FacadeStone = new Material { Technique = "Facade", Maps = Stone };
        FacadeSmooth = new Material { Technique = "Facade", Maps = Concrete };
    }

    private Material Solid(float rough, float metal, float emissive = 0f, Vector3? tint = null) => new()
    {
        Technique = "Solid", Maps = Flat, Roughness = rough, Metallic = metal, Emissive = emissive, Tint = tint ?? Vector3.One,
    };
}

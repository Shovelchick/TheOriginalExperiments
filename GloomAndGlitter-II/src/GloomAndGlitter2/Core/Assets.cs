using GloomAndGlitter2.Art;
using GloomAndGlitter2.Items;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GloomAndGlitter2.Core;

/// <summary>Every GPU texture the game draws with: painted sheets plus a few generated helpers.</summary>
public sealed class Assets : IDisposable
{
    private readonly GraphicsDevice _gd;
    private readonly List<Texture2D> _owned = new();

    public Assets(GraphicsDevice gd)
    {
        _gd = gd;
        Font = new PixelFont(gd);
        var white = new Canvas(1, 1);
        white.Set(0, 0, Color.White);
        Pixel = Make(white);
        Light = Make(MiscArt.RadialLight(128));
        Vignette = Make(MiscArt.Vignette(GlitterGame.VirtualWidth, GlitterGame.VirtualHeight));
        Sparkle = Make(MiscArt.Sparkle());
        Heart = Make(MiscArt.Heart());
        HeartPickup = Make(MiscArt.HeartPickup());
        Coin = Enumerable.Range(0, 4).Select(i => Make(MiscArt.Coin(i))).ToArray();
        Projectiles = Enumerable.Range(0, 10).Select(i => Make(MiscArt.Projectile(i))).ToArray();
        foreach (var item in ItemDatabase.All) Icons[item.Id] = Make(ItemIcons.Build(item));
        Art = new FancyArt(gd);
    }

    public PixelFont Font { get; }
    public Texture2D Pixel { get; }
    public Texture2D Light { get; }
    public Texture2D Vignette { get; }
    public Texture2D Sparkle { get; }
    public Texture2D Heart { get; }
    public Texture2D HeartPickup { get; }
    public Texture2D[] Coin { get; }
    public Texture2D[] Projectiles { get; }
    public Dictionary<string, Texture2D> Icons { get; } = new();
    internal FancyArt Art { get; }

    private Texture2D Make(Canvas c)
    {
        var t = c.ToTexture(_gd);
        _owned.Add(t);
        return t;
    }

    public void Dispose()
    {
        foreach (var t in _owned) t.Dispose();
        Font.Texture.Dispose();
        Art.Dispose();
    }
}

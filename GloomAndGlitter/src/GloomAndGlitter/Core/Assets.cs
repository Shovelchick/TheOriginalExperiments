using GloomAndGlitter.Art;
using GloomAndGlitter.Items;
using GloomAndGlitter.World;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GloomAndGlitter.Core;

/// <summary>GPU textures for all procedurally painted art. Built once at load (areas lazily).</summary>
public sealed class Assets : IDisposable
{
    private readonly GraphicsDevice _gd;
    private readonly List<Texture2D> _owned = new();
    private readonly Dictionary<string, (Texture2D tiles, Texture2D far, Texture2D mid)> _areas = new();
    private PlayerLook? _look;
    private FancyArt? _fancy;
    internal FancyArt? Fancy { get; private set; }

    public Assets(GraphicsDevice gd)
    {
        _gd = gd;
        Font = new PixelFont(gd);
        Pixel = Make(Solid());
        Light = Make(MiscArt.RadialLight(128));
        Vignette = Make(MiscArt.Vignette(GlitterGame.VirtualWidth, GlitterGame.VirtualHeight));
        Sparkle = Make(MiscArt.Sparkle());
        Heart = Make(MiscArt.Heart());
        HeartPickup = Make(MiscArt.HeartPickup());
        Coin = Enumerable.Range(0, 4).Select(i => Make(MiscArt.Coin(i))).ToArray();
        ChestClosed = Make(MiscArt.Chest(false));
        ChestOpen = Make(MiscArt.Chest(true));
        Mirror = Enumerable.Range(0, 4).Select(i => Make(MiscArt.Mirror(i))).ToArray();
        Torch = Enumerable.Range(0, 3).Select(i => Make(MiscArt.Torch(i))).ToArray();
        Hemlock = Enumerable.Range(0, 2).Select(i => Make(MiscArt.Hemlock(i))).ToArray();
        Projectiles = Enumerable.Range(0, 10).Select(i => Make(MiscArt.Projectile(i))).ToArray();
        foreach (var k in Enum.GetValues<EnemyKind>()) Enemies[k] = EnemyArt.Build(k).Select(Make).ToArray();
        foreach (var id in Entities.BossDefs.All.Keys) Bosses[id] = BossArt.Build(id).Select(Make).ToArray();
        Bosses["vauclair_enraged"] = BossArt.Build("vauclair", true).Select(Make).ToArray();
        foreach (var id in Entities.BossDefs.All.Keys) Portraits[id] = Make(PortraitArt.Villain(id));
        Portraits["vauclair_enraged"] = Make(PortraitArt.Villain("vauclair", true));
        Portraits["hemlock"] = Make(PortraitArt.Hemlock());
        foreach (var item in ItemDatabase.All) Icons[item.Id] = Make(ItemIcons.Build(item));
        SetPlayerLook(PlayerLook.Default);
    }

    public PixelFont Font { get; }
    public Texture2D Pixel { get; }
    public Texture2D Light { get; }
    public Texture2D Vignette { get; }
    public Texture2D Sparkle { get; }
    public Texture2D Heart { get; }
    public Texture2D HeartPickup { get; }
    public Texture2D[] Coin { get; }
    public Texture2D ChestClosed { get; }
    public Texture2D ChestOpen { get; }
    public Texture2D[] Mirror { get; }
    public Texture2D[] Torch { get; }
    public Texture2D[] Hemlock { get; }
    public Texture2D[] Projectiles { get; }
    public Dictionary<EnemyKind, Texture2D[]> Enemies { get; } = new();
    public Dictionary<string, Texture2D[]> Bosses { get; } = new();
    public Dictionary<string, Texture2D> Portraits { get; } = new();
    public Dictionary<string, Texture2D> Icons { get; } = new();
    public Dictionary<PlayerAnim, Texture2D[]> Player { get; private set; } = new();

    private static Canvas Solid()
    {
        var c = new Canvas(1, 1);
        c.Set(0, 0, Color.White);
        return c;
    }

    private Texture2D Make(Canvas c)
    {
        var t = c.ToTexture(_gd);
        _owned.Add(t);
        return t;
    }

    private void Replace(Texture2D? old)
    {
        if (old == null) return;
        _owned.Remove(old);
        old.Dispose();
    }

    internal void SetFancy(bool enabled)
    {
        if (enabled)
        {
            _fancy ??= new FancyArt(_gd);
            _fancy.SetPlayerLook(_look ?? PlayerLook.Default);
        }
        Fancy = enabled ? _fancy : null;
    }

    /// <summary>Repaints Lux (sprites and portraits) whenever the outfit changes.</summary>
    public void SetPlayerLook(PlayerLook look)
    {
        if (_look == look) return;
        _look = look;
        _fancy?.SetPlayerLook(look);
        foreach (var frames in Player.Values) foreach (var f in frames) Replace(f);
        Player = PlayerArt.Build(look).ToDictionary(kv => kv.Key, kv => kv.Value.Select(Make).ToArray());
        foreach (var face in Enum.GetValues<PortraitArt.LuxFace>())
        {
            var key = "lux_" + face.ToString().ToLowerInvariant();
            if (Portraits.TryGetValue(key, out var old)) Replace(old);
            Portraits[key] = Make(PortraitArt.Lux(face, look.Jacket));
        }
    }

    public (Texture2D tiles, Texture2D far, Texture2D mid) Area(string id)
    {
        if (!_areas.TryGetValue(id, out var a))
        {
            var def = WorldData.Area(id);
            a = (Make(TileArt.Build(def)), Make(BackgroundArt.Far(def)), Make(BackgroundArt.Mid(def)));
            _areas[id] = a;
        }
        return a;
    }

    public void Dispose()
    {
        foreach (var t in _owned) t.Dispose();
        Font.Texture.Dispose();
        _fancy?.Dispose();
    }
}

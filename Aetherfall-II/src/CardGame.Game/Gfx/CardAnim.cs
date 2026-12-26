using CardGame.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Aetherfall.Client.Gfx;

/// <summary>
/// Fancy mode's animated card art. Original cards bring the Aetherfall illustrations to life with a drifting camera,
/// rippling heat or water and elemental particles; sequel cards use layered paintings. A PNG named for the card id in
/// Content/Fancy/Cards replaces either one.
/// </summary>
internal sealed class CardAnim : IDisposable
{
    private readonly Gx _d;
    private readonly Texture2D? _atlas, _variants;
    private readonly PaintedArt _painted;
    private readonly Dictionary<string, Texture2D?> _custom = [];

    public CardAnim(Gx d)
    {
        _d = d;
        _atlas = FancyVisual.LoadTexture(d.Device, "cards.png");
        _variants = FancyVisual.LoadTexture(d.Device, "cards-variants.png");
        _painted = new PaintedArt(d.Device);
    }

    public void NewFrame() => _painted.NewFrame();

    public bool Paint(CardDef def, Rectangle area, uint hash)
    {
        if (area.Width < 8 || area.Height < 8) return true;
        float t = _d.Time + hash % 997 * 0.013f;
        if (Custom(def.Id) is { } custom) Living(def, area, custom, custom.Bounds, t, false);
        else if (def.Set == 2)
        {
            if (_painted.Get(def, hash) is { } layers) Layered(def, area, layers, t);
            else _d.Rect(area, Gx.FactionDark(def.Faction));
        }
        else
        {
            var (useVariants, tile) = PickIllustration(def, hash);
            var atlas = useVariants ? _variants : _atlas;
            if (atlas is null) return false;
            int width = atlas.Width / 4, height = atlas.Height / 4;
            var source = new Rectangle(tile % 4 * width, tile / 4 * height, width, height);
            source.Inflate(-3, -3);
            Living(def, area, atlas, source, t, ((hash >> 8) & 1) == 0);
        }
        Particles(def, area, hash, t);
        if (def.Rarity >= Rarity.Rare) Sheen(area, t, def.Rarity == Rarity.Mythic ? new Color(255, 214, 150) : new Color(190, 220, 255));
        _d.Shade(area, Color.Black * 0.22f);
        _d.Border(area, 1, Gx.FactionColor(def.Faction) * 0.58f);
        return true;
    }

    private Texture2D? Custom(string id)
    {
        if (_custom.TryGetValue(id, out var texture)) return texture;
        return _custom[id] = FancyVisual.LoadTexture(_d.Device, Path.Combine("Cards", id + ".png"));
    }

    private static Rectangle Cover(Rectangle source, Rectangle area, float zoom, float panX, float panY)
    {
        float aspect = area.Width / (float)area.Height;
        int w = (int)(Math.Min(source.Width, source.Height * aspect) / zoom);
        int h = (int)(Math.Min(source.Height, source.Width / aspect) / zoom);
        int x = source.X + (int)((source.Width - w) * Math.Clamp(0.5f + panX, 0, 1));
        int y = source.Y + (int)((source.Height - h) * Math.Clamp(0.5f + panY, 0, 1));
        return new Rectangle(x, y, w, h);
    }

    /// <summary>A single painting, given a slow camera move and a ripple suited to its element.</summary>
    private void Living(CardDef def, Rectangle area, Texture2D image, Rectangle source, float t, bool flip)
    {
        float zoom = 1.09f + 0.06f * MathF.Sin(t * 0.45f);
        var view = Cover(source, area, zoom, 0.34f * MathF.Sin(t * 0.31f), 0.28f * MathF.Cos(t * 0.23f));
        var (amp, speed, waves) = def.Faction switch
        {
            Faction.Tidecallers => (0.016f, 2.2f, 9f),
            Faction.Cinderborn => (0.009f, 5.5f, 17f),
            Faction.Gravesong => (0.008f, 1.4f, 7f),
            Faction.Thornwild => (0.005f, 1.2f, 4f),
            _ => (0.0035f, 1.6f, 6f),
        };
        int strips = Math.Clamp(area.Height / 4, 8, 34);
        var effects = flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        for (int i = 0; i < strips; i++)
        {
            int y0 = area.Y + i * area.Height / strips, y1 = area.Y + (i + 1) * area.Height / strips;
            int s0 = view.Y + i * view.Height / strips, s1 = view.Y + (i + 1) * view.Height / strips;
            int shift = (int)(MathF.Sin(t * speed + i / (float)strips * waves) * amp * view.Width);
            int x = Math.Clamp(view.X + shift, source.X, source.Right - view.Width);
            _d.Sb.Draw(image, new Rectangle(area.X, y0, area.Width, y1 - y0), new Rectangle(x, s0, view.Width, Math.Max(1, s1 - s0)), Color.White, 0, Vector2.Zero, effects, 0);
        }
        // A breathing light at the heart of the picture.
        Glow(area, new Vector2(0.5f, 0.45f), 0.42f, Gx.FactionColor(def.Faction) * (0.14f + 0.12f * MathF.Sin(t * 1.7f)));
    }

    private void Layered(CardDef def, Rectangle area, PaintedArt.Layers layers, float t)
    {
        var full = new Rectangle(0, 0, PaintedArt.W, PaintedArt.H);
        float sway = MathF.Sin(t * 0.37f);
        _d.Sb.Draw(layers.Back, area, Cover(full, area, 1.12f, 0.45f * sway, 0.2f * MathF.Cos(t * 0.29f)), Color.White);

        // The subject breathes and floats against its background.
        bool magic = def.Type is CardType.Spell or CardType.Reaction;
        bool flies = def.Subtype is "Drake" or "Wyrm" or "Bird" or "Gryphon" or "Seraph" or "Phoenix" or "Eye" or "Spirit" or "Horror";
        float zoom = 1.04f + 0.022f * MathF.Sin(t * (magic ? 3.1f : 1.5f));
        float bob = flies ? MathF.Sin(t * 1.9f) * 0.3f : MathF.Sin(t * 1.5f) * 0.08f;
        var view = Cover(full, area, zoom, -0.2f * sway, bob);
        _d.Sb.Draw(layers.Subject, area, view, Color.White);

        float pulse = 0.5f + 0.5f * MathF.Sin(t * 2.6f);
        foreach (var eye in layers.Eyes)
        {
            var px = new Vector2((eye.X + 1.3333f) * PaintedArt.H / 2, (eye.Y + 1) * PaintedArt.H / 2);
            var at = new Vector2((px.X - view.X) / view.Width, (px.Y - view.Y) / view.Height);
            Glow(area, at, 0.07f + 0.035f * pulse, Color.White * (0.25f + 0.45f * pulse));
        }

        // Mist scrolls past in front.
        int offset = (int)(t * 11) % PaintedArt.W;
        int split = (int)((PaintedArt.W - offset) / (float)PaintedArt.W * area.Width);
        if (split > 0) _d.Sb.Draw(layers.Front, new Rectangle(area.X, area.Y, split, area.Height), new Rectangle(offset, 0, PaintedArt.W - offset, PaintedArt.H), Color.White);
        if (split < area.Width) _d.Sb.Draw(layers.Front, new Rectangle(area.X + split, area.Y, area.Width - split, area.Height), new Rectangle(0, 0, Math.Max(1, offset), PaintedArt.H), Color.White);
    }

    /// <summary>A glow kept inside the art box. <paramref name="at"/> and <paramref name="radius"/> are fractions of it.</summary>
    private void Glow(Rectangle area, Vector2 at, float radius, Color color)
    {
        float unit = Math.Min(area.Width, area.Height);
        float r = radius * unit;
        r = Math.Min(r, MathF.Min(MathF.Min(at.X, 1 - at.X) * area.Width, MathF.Min(at.Y, 1 - at.Y) * area.Height));
        if (r > 1) _d.GlowAt(new Vector2(area.X + at.X * area.Width, area.Y + at.Y * area.Height), r, color);
    }

    private void Particles(CardDef def, Rectangle area, uint hash, float t)
    {
        int count = Math.Clamp(area.Width / 14, 6, 18);
        float scale = area.Width / 120f;
        for (int i = 0; i < count; i++)
        {
            uint h = unchecked(hash * 2654435761u + (uint)i * 40503u);
            float a = (h & 1023) / 1023f, b = (h >> 10 & 1023) / 1023f, speed = 0.08f + (h >> 20 & 255) / 255f * 0.2f;
            float k = (t * speed + b) % 1;
            float fade = MathF.Sin(k * MathHelper.Pi);
            float x = a, y = b;
            Color color;
            switch (def.Faction)
            {
                case Faction.Cinderborn: // embers rise
                    x = a + MathF.Sin(t * 2 + i) * 0.04f; y = 1 - k; color = new Color(255, 150, 60);
                    break;
                case Faction.Tidecallers: // bubbles
                    x = a + MathF.Sin(t * 3 + i) * 0.025f; y = 1 - k; color = new Color(170, 235, 255) * 0.8f;
                    break;
                case Faction.Thornwild: // drifting leaves and fireflies
                    x = (a + k * 0.5f) % 1; y = (k + b) % 1; color = new Color(180, 240, 100);
                    break;
                case Faction.Gravesong: // wisps
                    x = a + MathF.Sin(t * 1.3f + i * 2) * 0.1f; y = 1 - k * 0.8f; color = new Color(190, 140, 255) * 0.85f;
                    break;
                case Faction.Sunforged: // falling light
                    y = k; color = new Color(255, 235, 160);
                    break;
                case Faction.Riftborn: // matter spiralling into the crack
                    float ang = a * MathHelper.TwoPi + t * 0.8f, rad = (1 - k) * 0.55f;
                    x = 0.5f + MathF.Cos(ang) * rad; y = 0.45f + MathF.Sin(ang) * rad;
                    color = i % 2 == 0 ? new Color(90, 245, 225) : new Color(230, 90, 220);
                    break;
                default:
                    x = a + MathF.Sin(t * 0.7f + i) * 0.06f; y = 1 - k; color = new Color(215, 225, 245) * 0.7f;
                    break;
            }
            if (x < 0.04f || x > 0.96f || y < 0.05f || y > 0.95f) continue;
            var p = new Vector2(area.X + x * area.Width, area.Y + y * area.Height);
            _d.Disc(p, Math.Max(0.8f, (0.8f + (i % 3) * 0.5f) * scale), color * fade);
            if (i % 3 == 0) Glow(area, new Vector2(x, y), 0.07f, color * (fade * 0.6f));
        }
    }

    /// <summary>A band of light that crosses rare art now and then.</summary>
    private void Sheen(Rectangle area, float t, Color color)
    {
        float k = t % 5f / 1.1f;
        if (k > 1) return;
        float x = area.X - area.Height * 0.4f + k * (area.Width + area.Height * 0.8f);
        for (int row = 0; row < area.Height; row += 3)
        {
            int left = (int)(x - row * 0.4f);
            int w = Math.Min(area.Right, left + area.Width / 9) - Math.Max(area.X, left);
            if (w > 0) _d.Rect(new Rectangle(Math.Max(area.X, left), area.Y + row, w, Math.Min(3, area.Height - row)), color * (0.2f * MathF.Sin(k * MathHelper.Pi)));
        }
    }

    private static (bool UseVariants, int Tile) PickIllustration(CardDef def, uint hash)
    {
        if (def.IsToken) return (false, 13 + (int)(hash % 3));
        bool variation = (hash & 1) == 0;
        if (def.Faction == Faction.Unbound)
        {
            return def.Type switch
            {
                CardType.Location => (true, variation ? 6 : 14),
                CardType.Relic => (true, variation ? 7 : 15),
                CardType.Spell or CardType.Reaction => variation ? (true, 7) : (false, 14),
                _ when (hash & 3) == 0 => (true, (hash & 4) == 0 ? 5 : 13),
                _ => (false, 10 + (int)(hash % 3)),
            };
        }
        // The two sheets share faction order, with two original portraits per faction.
        int faction = def.Faction switch
        {
            Faction.Cinderborn => 0,
            Faction.Sunforged => 1,
            Faction.Gravesong => 2,
            Faction.Thornwild => 3,
            _ => 4,
        };
        if (!def.IsCreatureLike && variation) return (true, faction);
        if (def.IsCreatureLike && hash % 3 == 0) return (true, faction + 8);
        bool secondPortrait = def.Faction == Faction.Sunforged ? !def.IsCreatureLike : variation;
        return (false, faction * 2 + (secondPortrait ? 1 : 0));
    }

    public void Dispose()
    {
        _painted.Dispose();
        _atlas?.Dispose();
        _variants?.Dispose();
        foreach (var t in _custom.Values) t?.Dispose();
    }
}

using CardGame.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Aetherfall.Client.Gfx;

internal sealed class FancyVisual : IDisposable
{
    internal static readonly Color Brass = new(225, 187, 122);
    internal static readonly Color Teal = new(102, 215, 207);
    internal static readonly Color Surface = new(17, 26, 35);
    internal static readonly Color Edge = new(57, 76, 86);
    private static readonly Rectangle Canvas = new(0, 0, App.VW, App.VH);
    private static readonly Color Midnight = new(6, 12, 19);

    private readonly Gx _d;
    private readonly Texture2D? _menu, _arena, _cards, _cardVariants;
    private readonly Texture2D _fade;
    private readonly List<Burst> _bursts = [];
    internal float Time { get; private set; }

    private readonly record struct Burst(Vector2 Position, Color Color, float Started);

    internal FancyVisual(Gx draw)
    {
        _d = draw;
        _menu = LoadTexture(draw.Device, "menu.png");
        _arena = LoadTexture(draw.Device, "arena.png");
        _cards = LoadTexture(draw.Device, "cards.png");
        _cardVariants = LoadTexture(draw.Device, "cards-variants.png");
        _fade = new Texture2D(draw.Device, 1, 128);
        var ramp = new Color[_fade.Height];
        for (int y = 0; y < ramp.Length; y++)
            ramp[y] = Color.White * (y / (ramp.Length - 1f));
        _fade.SetData(ramp);
    }

    internal static Texture2D? LoadTexture(GraphicsDevice device, string name)
    {
        string path = AssetPath(name);
        if (!File.Exists(path)) return null;
        using var stream = File.OpenRead(path);
        return Texture2D.FromStream(device, stream, DefaultColorProcessors.PremultiplyAlpha);
    }

    internal static string AssetPath(string name) => Path.Combine(AppContext.BaseDirectory, "Content", "Fancy", name);

    public void Dispose()
    {
        _fade.Dispose();
        _cardVariants?.Dispose();
        _cards?.Dispose();
        _arena?.Dispose();
        _menu?.Dispose();
    }

    internal void Advance(float elapsed)
    {
        Time += elapsed;
        _bursts.RemoveAll(burst => Time - burst.Started >= 0.7f);
    }

    internal void ClearBursts() => _bursts.Clear();

    internal void Emit(Vector2 position, Color color) => _bursts.Add(new Burst(position, color, Time));

    internal void DrawBursts()
    {
        foreach (var burst in _bursts)
        {
            float age = (Time - burst.Started) / 0.7f;
            float opacity = 1 - age;
            _d.GlowAt(burst.Position, 50 + age * 105, burst.Color * (opacity * 0.75f));
            _d.RingAt(burst.Position, 12 + age * 98, burst.Color * (opacity * 0.24f));
            for (int i = 0; i < 16; i++)
            {
                float angle = i * MathHelper.TwoPi / 16 + burst.Started;
                var direction = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
                var position = burst.Position + direction * (12 + (46 + i % 4 * 19) * age);
                _d.Line(position, position + direction * (4 + 10 * opacity), 2, burst.Color * opacity);
            }
        }
    }

    internal void Backdrop(bool menu = false, bool arena = false)
    {
        var image = menu ? _menu : _arena;
        _d.Rect(Canvas, Midnight);
        if (image is not null)
        {
            // Align the arena's engraved divider with the boundary between creature rows.
            var view = arena ? new Rectangle(0, -105, App.VW, App.VH) : Canvas;
            DrawCover(image, view, image.Bounds, menu ? Color.White : arena ? new Color(177, 192, 203) : new Color(60, 78, 93));
        }

        if (arena) Shade(new Rectangle(0, 605, App.VW, 190), Midnight);
        else Shade(new Rectangle(0, 590, App.VW, 310), Midnight * 0.88f);
        if (menu)
        {
            _d.Sb.Draw(_fade, new Vector2(770, 0), null, Midnight * 0.88f, MathHelper.PiOver2,
                Vector2.Zero, new Vector2(App.VH, 770f / _fade.Height), SpriteEffects.None, 0);
        }
        else if (!arena)
        {
            _d.Rect(Canvas, Midnight * 0.48f);
        }

        if (menu || arena)
            DrawEmbers(menu);
    }

    internal void Shade(Rectangle area, Color color) => _d.Sb.Draw(_fade, area, color);

    internal void Panel(Rectangle area, Color? accent = null, Color? fill = null)
    {
        var border = accent ?? Edge;
        var shadow = area;
        shadow.Offset(0, 3);
        _d.Panel(shadow, Color.Black * 0.32f, cut: 5);
        _d.Panel(area, fill ?? Surface, border, 5);
        _d.Rect(new Rectangle(area.X + 9, area.Y + 2, area.Width - 18, 1), border * 0.36f);
    }

    internal void Chip(Rectangle area, Color accent, bool active)
    {
        Panel(area, active ? accent : Edge, active ? Color.Lerp(Surface, accent, 0.2f) : Surface);
        if (active)
            _d.Rect(new Rectangle(area.X + 9, area.Bottom - 3, area.Width - 18, 2), accent);
    }

    internal void DrawButton(Rectangle area, string label, Color? accent, bool enabled, bool hover, int dot)
    {
        var color = enabled ? accent ?? Teal : Edge;
        bool bright = enabled && hover;
        Panel(area, bright ? Color.Lerp(color, Gx.Ink, 0.32f) : Color.Lerp(Edge, color, 0.52f),
            Color.Lerp(Surface, color, bright ? 0.24f : 0.08f));
        if (enabled)
            _d.Rect(new Rectangle(area.X + 5, area.Y + 9, 2, area.Height - 18), color * (bright ? 1f : 0.65f));
        _d.TextC(label, area, enabled ? Gx.Ink : Gx.Dim, dot);
    }

    internal bool PaintCard(CardDef def, Rectangle area, uint hash)
    {
        var (useVariants, tile) = PickIllustration(def, hash);
        var atlas = useVariants ? _cardVariants : _cards;
        if (atlas is null) return false;

        int width = atlas.Width / 4, height = atlas.Height / 4;
        var tileArea = new Rectangle(tile % 4 * width, tile / 4 * height, width, height);
        tileArea.Inflate(-3, -3);
        DrawCover(atlas, area, tileArea, Color.White, ((hash >> 8) & 1) == 0);
        Shade(area, Color.Black * 0.34f);
        _d.Border(area, 1, Gx.FactionColor(def.Faction) * 0.58f);
        return true;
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

    private void DrawCover(Texture2D image, Rectangle area, Rectangle source, Color tint, bool flip = false)
    {
        float aspect = area.Width / (float)area.Height;
        int width = Math.Min(source.Width, (int)(source.Height * aspect));
        int height = Math.Min(source.Height, (int)(source.Width / aspect));
        var centered = new Rectangle(source.Center.X - width / 2, source.Center.Y - height / 2, width, height);
        _d.Sb.Draw(image, area, centered, tint, 0, Vector2.Zero, flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
    }

    private void DrawEmbers(bool menu)
    {
        for (int i = 0; i < 46; i++)
        {
            float drift = i % 5 + 1;
            float x = (i * 173 + Time * (8 + drift * 4)) % (menu ? 1040 : 900) + (menu ? 560 : 350);
            float y = App.VH - (i * 127 + Time * (12 + drift * 7)) % App.VH;
            float pulse = 0.17f + 0.12f * MathF.Sin(i * 2.1f + Time * 1.6f);
            var color = i % 3 == 0 ? Teal : Brass;
            var p = new Vector2(x, y);
            _d.GlowAt(p, 5 + drift * 2, color * pulse);
            _d.Disc(p, 1 + drift * 0.18f, color * (pulse * 2));
        }
    }
}

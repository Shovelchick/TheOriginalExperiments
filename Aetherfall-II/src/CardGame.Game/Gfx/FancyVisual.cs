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
    private readonly Texture2D? _arena;
    private readonly Texture2D _fade;
    private float Time => _d.Time;
    internal TitleScene Title { get; }

    internal FancyVisual(Gx draw)
    {
        _d = draw;
        Title = new TitleScene(draw);
        _arena = LoadTexture(draw.Device, "arena.png");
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
        _arena?.Dispose();
        Title.Dispose();
    }

    internal void Backdrop(bool arena = false)
    {
        _d.Rect(Canvas, Midnight);
        if (_arena is not null)
        {
            // Align the arena's engraved divider with the boundary between creature rows.
            var view = arena ? new Rectangle(0, -105, App.VW, App.VH) : Canvas;
            DrawCover(_arena, view, _arena.Bounds, arena ? new Color(177, 192, 203) : new Color(60, 78, 93));
        }
        if (arena) { Shade(new Rectangle(0, 605, App.VW, 190), Midnight); AnimateArena(); }
        else
        {
            Shade(new Rectangle(0, 590, App.VW, 310), Midnight * 0.88f);
            _d.Rect(Canvas, Midnight * 0.48f);
        }
        DrawMotes(arena);
    }

    /// <summary>The engraving comes alive: turning rune circles, orbiting moon splinters and breathing braziers.</summary>
    private void AnimateArena()
    {
        var center = new Vector2(800, 320);
        for (int ring = 0; ring < 3; ring++)
        {
            float radius = 92 + ring * 64, speed = (ring % 2 == 0 ? 0.11f : -0.075f);
            int marks = 10 + ring * 8;
            var color = (ring == 1 ? Teal : Brass) * (0.34f - ring * 0.07f);
            for (int i = 0; i < marks; i++)
            {
                float a = i * MathHelper.TwoPi / marks + Time * speed;
                var dir = new Vector2(MathF.Cos(a), MathF.Sin(a));
                _d.Line(center + dir * radius, center + dir * (radius + 9 + i % 3 * 4), 2, color);
                if (i % 4 == 0) _d.Dia(center + dir * (radius - 8), 8, a, color);
            }
        }
        for (int i = 0; i < 9; i++)
        {
            float a = i * 0.698f + Time * 0.17f;
            var p = center + new Vector2(MathF.Cos(a) * 420, MathF.Sin(a) * 168);
            _d.GlowAt(p, 20, (i % 2 == 0 ? Teal : new Color(230, 90, 200)) * 0.3f);
            _d.Dia(p, 9 + i % 3 * 3, Time + i, new Color(206, 200, 224) * 0.45f);
        }
        // A band of light wandering across the stone.
        float sweep = (Time * 0.07f) % 1;
        _d.GlowAt(new Vector2(360 + sweep * 880, 320), 150, Teal * (0.09f * MathF.Sin(sweep * MathHelper.Pi)));
        float flicker = 0.75f + 0.25f * MathF.Sin(Time * 7.3f) * MathF.Sin(Time * 3.1f);
        _d.GlowAt(new Vector2(1500, 700), 190, new Color(255, 130, 50) * (0.22f * flicker));
        _d.GlowAt(new Vector2(90, 180), 210, Teal * (0.15f + 0.05f * MathF.Sin(Time * 1.2f)));
    }

    private void DrawMotes(bool arena)
    {
        for (int i = 0; i < (arena ? 70 : 40); i++)
        {
            float drift = i % 5 + 1;
            float x = (i * 173 + Time * (6 + drift * 3)) % 920 + 340;
            float y = App.VH - (i * 127 + Time * (8 + drift * 5)) % App.VH;
            float pulse = 0.13f + 0.1f * MathF.Sin(i * 2.1f + Time * 1.6f);
            var color = i % 3 == 0 ? Teal : Brass;
            var p = new Vector2(x, y);
            _d.GlowAt(p, 4 + drift * 1.6f, color * pulse);
            _d.Disc(p, 0.9f + drift * 0.16f, color * (pulse * 2));
        }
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

    private void DrawCover(Texture2D image, Rectangle area, Rectangle source, Color tint, bool flip = false)
    {
        float aspect = area.Width / (float)area.Height;
        int width = Math.Min(source.Width, (int)(source.Height * aspect));
        int height = Math.Min(source.Height, (int)(source.Width / aspect));
        var centered = new Rectangle(source.Center.X - width / 2, source.Center.Y - height / 2, width, height);
        _d.Sb.Draw(image, area, centered, tint, 0, Vector2.Zero, flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
    }

}

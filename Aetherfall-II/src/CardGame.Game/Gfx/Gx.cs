using CardGame.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Aetherfall.Client.Gfx;

/// <summary>Owns the shared drawing resources and provides primitives for both presentation modes.</summary>
public sealed class Gx : IDisposable
{
    public GraphicsDevice Device { get; }
    public SpriteBatch Sb { get; }
    public PixelFont Font { get; }
    public Texture2D Pixel { get; }
    public Texture2D Circle { get; }
    public Texture2D Ring { get; }
    public Texture2D Triangle { get; }
    public Texture2D Diamond { get; }
    public Texture2D Glow { get; }
    internal FancyVisual Fancy { get; }
    internal CardAnim Art { get; }
    /// <summary>Seconds since start; drives every animation in both modes.</summary>
    public float Time { get; private set; }
    internal void Advance(float dt) => Time += dt;
    internal bool IsFancy
    {
        get => Font.UseSmooth;
        set => Font.UseSmooth = value;
    }

    public Gx(GraphicsDevice device)
    {
        Device = device;
        Sb = new SpriteBatch(device);
        Font = new PixelFont(device);
        Pixel = Make(1, (_, _) => 1f);
        Circle = Make(128, (x, y) => Smooth(1f - MathF.Sqrt(x * x + y * y), 0.03f));
        Ring = Make(128, (x, y) => { float r = MathF.Sqrt(x * x + y * y); return MathF.Min(Smooth(1f - r, 0.03f), Smooth(r - 0.78f, 0.03f)); });
        Triangle = Make(128, (x, y) => { float yy = (y + 1) / 2f; return Smooth(yy - MathF.Abs(x), 0.04f); });
        Diamond = Make(128, (x, y) => Smooth(1f - (MathF.Abs(x) + MathF.Abs(y)), 0.04f));
        Glow = Make(128, (x, y) => { float r = MathF.Sqrt(x * x + y * y); float a = MathF.Max(0, 1 - r); return a * a; });
        Fancy = new FancyVisual(this);
        Art = new CardAnim(this);
    }

    /// <summary>Releases the drawing resources owned by the renderer.</summary>
    void IDisposable.Dispose()
    {
        Art.Dispose();
        Fancy.Dispose();
        Font.Dispose();
        Glow.Dispose();
        Diamond.Dispose();
        Triangle.Dispose();
        Ring.Dispose();
        Circle.Dispose();
        Pixel.Dispose();
        Sb.Dispose();
    }

    private static float Smooth(float v, float edge) => Math.Clamp(v / edge, 0f, 1f);

    private Texture2D Make(int size, Func<float, float, float> alpha)
    {
        var t = new Texture2D(Device, size, size);
        var px = new Color[size * size];
        for (int j = 0; j < size; j++)
            for (int i = 0; i < size; i++)
            {
                float x = (i + 0.5f) / size * 2 - 1, y = (j + 0.5f) / size * 2 - 1;
                px[j * size + i] = Color.White * alpha(x, y);
            }
        t.SetData(px);
        return t;
    }

    // ---------------------------------------------------------------- primitives

    public void Rect(Rectangle r, Color c) => Sb.Draw(Pixel, r, c);

    /// <summary>A top-to-bottom fade from clear to the given color.</summary>
    internal void Shade(Rectangle r, Color c) => Fancy.Shade(r, c);

    public void Border(Rectangle r, int t, Color c)
    {
        Rect(new Rectangle(r.X, r.Y, r.Width, t), c);
        Rect(new Rectangle(r.X, r.Bottom - t, r.Width, t), c);
        Rect(new Rectangle(r.X, r.Y, t, r.Height), c);
        Rect(new Rectangle(r.Right - t, r.Y, t, r.Height), c);
    }

    /// <summary>Rectangle with clipped corners (cheap rounded look).</summary>
    public void Panel(Rectangle r, Color fill, Color? border = null, int cut = 3)
    {
        Rect(new Rectangle(r.X + cut, r.Y, r.Width - 2 * cut, r.Height), fill);
        Rect(new Rectangle(r.X, r.Y + cut, r.Width, r.Height - 2 * cut), fill);
        if (border is { } b)
        {
            Rect(new Rectangle(r.X + cut, r.Y, r.Width - 2 * cut, 1), b);
            Rect(new Rectangle(r.X + cut, r.Bottom - 1, r.Width - 2 * cut, 1), b);
            Rect(new Rectangle(r.X, r.Y + cut, 1, r.Height - 2 * cut), b);
            Rect(new Rectangle(r.Right - 1, r.Y + cut, 1, r.Height - 2 * cut), b);
            for (int i = 0; i < cut; i++)
            {
                Rect(new Rectangle(r.X + cut - i - 1, r.Y + i, 1, 1), b);
                Rect(new Rectangle(r.Right - cut + i, r.Y + i, 1, 1), b);
                Rect(new Rectangle(r.X + cut - i - 1, r.Bottom - 1 - i, 1, 1), b);
                Rect(new Rectangle(r.Right - cut + i, r.Bottom - 1 - i, 1, 1), b);
            }
        }
    }

    public void Line(Vector2 a, Vector2 b, float thickness, Color c)
    {
        var d = b - a;
        Sb.Draw(Pixel, a, null, c, MathF.Atan2(d.Y, d.X), Vector2.Zero, new Vector2(d.Length(), thickness), SpriteEffects.None, 0);
    }

    public void Disc(Vector2 center, float radius, Color c) =>
        Sb.Draw(Circle, center, null, c, 0, new Vector2(64), radius / 64f, SpriteEffects.None, 0);

    public void RingAt(Vector2 center, float radius, Color c) =>
        Sb.Draw(Ring, center, null, c, 0, new Vector2(64), radius / 64f, SpriteEffects.None, 0);

    public void Tri(Vector2 center, float size, float rotation, Color c) =>
        Sb.Draw(Triangle, center, null, c, rotation, new Vector2(64), size / 128f, SpriteEffects.None, 0);

    public void Dia(Vector2 center, float size, float rotation, Color c) =>
        Sb.Draw(Diamond, center, null, c, rotation, new Vector2(64), size / 128f, SpriteEffects.None, 0);

    public void GlowAt(Vector2 center, float radius, Color c) =>
        Sb.Draw(Glow, center, null, c, 0, new Vector2(64), radius / 64f, SpriteEffects.None, 0);

    public void Text(string s, Vector2 p, Color c, int dot = 2) => Font.Draw(Sb, s, p, c, dot);
    public void TextS(string s, Vector2 p, Color c, int dot = 2) => Font.DrawShadow(Sb, s, p, c, dot);
    public void TextC(string s, Rectangle r, Color c, int dot = 2, bool shadow = false) => Font.DrawCentered(Sb, s, r, c, dot, shadow);

    // ---------------------------------------------------------------- palette

    public static Color FactionColor(Faction f) => f switch
    {
        Faction.Cinderborn => new Color(214, 78, 44),
        Faction.Tidecallers => new Color(52, 130, 210),
        Faction.Thornwild => new Color(70, 160, 76),
        Faction.Gravesong => new Color(124, 78, 170),
        Faction.Sunforged => new Color(228, 188, 64),
        Faction.Riftborn => new Color(214, 62, 168),
        _ => new Color(150, 152, 160),
    };

    public static Color FactionDark(Faction f) => Color.Lerp(FactionColor(f), new Color(12, 12, 20), 0.72f);

    public static Color RarityColor(Rarity r) => r switch
    {
        Rarity.Common => new Color(190, 190, 200),
        Rarity.Uncommon => new Color(120, 220, 150),
        Rarity.Rare => new Color(110, 170, 255),
        _ => new Color(255, 150, 60),
    };

    public static readonly Color Ink = new(236, 232, 220);
    public static readonly Color Dim = new(150, 150, 165);
    public static readonly Color Bg = new(14, 14, 24);
    public static readonly Color PanelFill = new(26, 26, 42, 235);
    public static readonly Color Gold = new(240, 200, 90);
}

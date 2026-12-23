using GloomAndGlitter2.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GloomAndGlitter2.Scenes;

/// <summary>Shared UI drawing: gothic panels trimmed in tarnished gold with rainbow gems.</summary>
public static class Ui
{
    public static readonly Color Bone = new(232, 224, 208);
    public static readonly Color Gold = new(200, 160, 70);
    public static readonly Color Dim = new(140, 128, 150);
    public static readonly Color Blood = new(200, 30, 50);
    public static readonly Color Good = new(120, 255, 160);
    public static readonly Color Bad = new(255, 100, 120);

    public static void Rect(SpriteBatch sb, Assets a, Rectangle r, Color c) => sb.Draw(a.Pixel, r, c);

    public static void Frame(SpriteBatch sb, Assets a, Rectangle r, Color c)
    {
        Rect(sb, a, new Rectangle(r.X, r.Y, r.Width, 1), c);
        Rect(sb, a, new Rectangle(r.X, r.Bottom - 1, r.Width, 1), c);
        Rect(sb, a, new Rectangle(r.X, r.Y, 1, r.Height), c);
        Rect(sb, a, new Rectangle(r.Right - 1, r.Y, 1, r.Height), c);
    }

    public static void Panel(SpriteBatch sb, Assets a, Rectangle r, float time, float alpha = 0.92f)
    {
        Rect(sb, a, r, new Color(14, 8, 20) * alpha);
        Frame(sb, a, r, Gold * 0.9f);
        Frame(sb, a, new Rectangle(r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4), new Color(70, 40, 60));
        // rainbow gems in the corners
        var corners = new[] { new Point(r.X, r.Y), new Point(r.Right - 3, r.Y), new Point(r.X, r.Bottom - 3), new Point(r.Right - 3, r.Bottom - 3) };
        for (int i = 0; i < 4; i++)
            Rect(sb, a, new Rectangle(corners[i].X, corners[i].Y, 3, 3), ColorUtil.Rainbow(time * 0.3f + i * 0.25f));
    }

    public static void Bar(SpriteBatch sb, Assets a, Rectangle r, float frac, Color from, Color to, bool rainbow, float time)
    {
        Rect(sb, a, new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), new Color(0, 0, 0, 200));
        Rect(sb, a, r, new Color(40, 20, 40));
        int w = (int)(r.Width * Math.Clamp(frac, 0, 1));
        for (int x = 0; x < w; x++)
        {
            var col = rainbow ? ColorUtil.Rainbow(x / (float)r.Width * 0.85f + time * 0.15f) : ColorUtil.Lerp(from, to, x / (float)r.Width);
            Rect(sb, a, new Rectangle(r.X + x, r.Y, 1, r.Height), col);
        }
        Rect(sb, a, new Rectangle(r.X, r.Y, w, 1), new Color(255, 255, 255, 90));
    }

    public static void Text(SpriteBatch sb, Assets a, string text, Vector2 pos, Color c) => a.Font.DrawShadow(sb, text, pos, c);
}

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SurviveThis;

/// <summary>Procedurally generated textures (no content pipeline). All pixels are premultiplied alpha.</summary>
public static class Art
{
    public const int CircleSize = 128;
    public static readonly Vector2 CircleOrigin = new(CircleSize / 2f);

    public static Texture2D Pixel = null!;
    public static Texture2D Circle = null!;
    public static Texture2D Glow = null!;
    public static Texture2D Ring = null!;
    public static Texture2D Vignette = null!;

    public static void Load(GraphicsDevice gd)
    {
        Pixel = new Texture2D(gd, 1, 1);
        Pixel.SetData([Color.White]);

        Circle = Build(gd, CircleSize, (d) => Math.Clamp((1f - d) * 64f * 0.5f + 0.5f, 0f, 1f));
        Glow = Build(gd, CircleSize, (d) => d >= 1f ? 0f : MathF.Pow(1f - d, 2.2f));
        Ring = Build(gd, CircleSize, (d) =>
        {
            float edge = Math.Clamp((1f - d) * 64f * 0.5f + 0.5f, 0f, 1f);
            float inner = Math.Clamp((d - 0.86f) * 64f * 0.5f + 0.5f, 0f, 1f);
            return edge * inner;
        });

        // Night vignette: transparent in the middle, dark towards the corners.
        const int vw = 256, vh = 144;
        var data = new Color[vw * vh];
        for (int y = 0; y < vh; y++)
        {
            for (int x = 0; x < vw; x++)
            {
                float nx = (x + 0.5f) / vw * 2f - 1f;
                float ny = (y + 0.5f) / vh * 2f - 1f;
                float d = MathF.Sqrt(nx * nx + ny * ny) / 1.35f;
                float t = Math.Clamp((d - 0.35f) / 0.65f, 0f, 1f);
                t = t * t * (3f - 2f * t);
                int a = (int)(t * 0.82f * 255f);
                data[y * vw + x] = new Color((int)(a * 0.04f), (int)(a * 0.05f), (int)(a * 0.10f), a);
            }
        }
        Vignette = new Texture2D(gd, vw, vh);
        Vignette.SetData(data);
    }

    private static Texture2D Build(GraphicsDevice gd, int size, Func<float, float> alphaAtDistance)
    {
        var data = new Color[size * size];
        float half = size / 2f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - half) / half;
                float dy = (y + 0.5f - half) / half;
                float d = MathF.Sqrt(dx * dx + dy * dy);
                int a = (int)(Math.Clamp(alphaAtDistance(d), 0f, 1f) * 255f);
                data[y * size + x] = new Color(a, a, a, a);
            }
        }
        var tex = new Texture2D(gd, size, size);
        tex.SetData(data);
        return tex;
    }
}

public static class Gfx
{
    public static void Circle(this SpriteBatch sb, Vector2 p, float r, Color c) =>
        sb.Draw(Art.Circle, p, null, c, 0f, Art.CircleOrigin, r / 64f, SpriteEffects.None, 0f);

    public static void Ellipse(this SpriteBatch sb, Vector2 p, float rx, float ry, Color c, float rot = 0f) =>
        sb.Draw(Art.Circle, p, null, c, rot, Art.CircleOrigin, new Vector2(rx / 64f, ry / 64f), SpriteEffects.None, 0f);

    public static void Glow(this SpriteBatch sb, Vector2 p, float r, Color c) =>
        sb.Draw(Art.Glow, p, null, c, 0f, Art.CircleOrigin, r / 64f, SpriteEffects.None, 0f);

    public static void Ring(this SpriteBatch sb, Vector2 p, float r, Color c) =>
        sb.Draw(Art.Ring, p, null, c, 0f, Art.CircleOrigin, r / 64f, SpriteEffects.None, 0f);

    public static void Rect(this SpriteBatch sb, Rectangle r, Color c) => sb.Draw(Art.Pixel, r, c);

    public static void Line(this SpriteBatch sb, Vector2 a, Vector2 b, float thickness, Color c)
    {
        Vector2 d = b - a;
        float len = d.Length();
        if (len < 0.01f) return;
        sb.Draw(Art.Pixel, a, null, c, MathF.Atan2(d.Y, d.X), new Vector2(0f, 0.5f), new Vector2(len, thickness), SpriteEffects.None, 0f);
    }
}

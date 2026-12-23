using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GloomAndGlitter2.Core;

/// <summary>
/// A CPU-side RGBA pixel buffer used to paint all of the game's procedural art.
/// It has no GPU dependency, so art generation can be unit tested.
/// </summary>
public sealed class Canvas
{
    public Canvas(int width, int height)
    {
        Width = width;
        Height = height;
        Pixels = new Color[width * height];
    }

    public int Width { get; }
    public int Height { get; }
    public Color[] Pixels { get; }

    public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

    public Color Get(int x, int y) => InBounds(x, y) ? Pixels[y * Width + x] : Color.Transparent;

    public void Set(int x, int y, Color c)
    {
        if (InBounds(x, y)) Pixels[y * Width + x] = c;
    }

    /// <summary>Alpha-blends <paramref name="c"/> over the existing pixel.</summary>
    public void Blend(int x, int y, Color c)
    {
        if (!InBounds(x, y) || c.A == 0) return;
        if (c.A == 255) { Pixels[y * Width + x] = c; return; }
        var d = Pixels[y * Width + x];
        float a = c.A / 255f;
        float da = d.A / 255f;
        float oa = a + da * (1 - a);
        if (oa <= 0) return;
        byte Mix(byte s, byte t) => (byte)Math.Clamp((s * a + t * da * (1 - a)) / oa, 0, 255);
        Pixels[y * Width + x] = new Color(Mix(c.R, d.R), Mix(c.G, d.G), Mix(c.B, d.B), (byte)(oa * 255));
    }

    public void Clear(Color c) => Array.Fill(Pixels, c);

    public void FillRect(int x, int y, int w, int h, Color c)
    {
        for (int j = y; j < y + h; j++)
            for (int i = x; i < x + w; i++)
                Blend(i, j, c);
    }

    public void Rect(int x, int y, int w, int h, Color c)
    {
        for (int i = x; i < x + w; i++) { Blend(i, y, c); Blend(i, y + h - 1, c); }
        for (int j = y + 1; j < y + h - 1; j++) { Blend(x, j, c); Blend(x + w - 1, j, c); }
    }

    public void Line(int x0, int y0, int x1, int y1, Color c, int thickness = 1)
    {
        int dx = Math.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
        int dy = -Math.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
        int err = dx + dy;
        while (true)
        {
            if (thickness <= 1) Blend(x0, y0, c);
            else FillRect(x0 - thickness / 2, y0 - thickness / 2, thickness, thickness, c);
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x0 += sx; }
            if (e2 <= dx) { err += dx; y0 += sy; }
        }
    }

    public void FillCircle(float cx, float cy, float r, Color c) => FillEllipse(cx, cy, r, r, c);

    public void FillEllipse(float cx, float cy, float rx, float ry, Color c)
    {
        for (int y = (int)MathF.Floor(cy - ry); y <= (int)MathF.Ceiling(cy + ry); y++)
            for (int x = (int)MathF.Floor(cx - rx); x <= (int)MathF.Ceiling(cx + rx); x++)
            {
                float nx = (x + 0.5f - cx) / rx, ny = (y + 0.5f - cy) / ry;
                if (nx * nx + ny * ny <= 1f) Blend(x, y, c);
            }
    }

    public void Circle(float cx, float cy, float r, Color c)
    {
        for (int a = 0; a < 64; a++)
        {
            float t = a / 64f * MathHelper.TwoPi;
            Blend((int)MathF.Round(cx + MathF.Cos(t) * r), (int)MathF.Round(cy + MathF.Sin(t) * r), c);
        }
    }

    /// <summary>Fills a triangle using barycentric coverage.</summary>
    public void FillTriangle(Vector2 a, Vector2 b, Vector2 c, Color col)
    {
        int minX = (int)MathF.Floor(MathF.Min(a.X, MathF.Min(b.X, c.X)));
        int maxX = (int)MathF.Ceiling(MathF.Max(a.X, MathF.Max(b.X, c.X)));
        int minY = (int)MathF.Floor(MathF.Min(a.Y, MathF.Min(b.Y, c.Y)));
        int maxY = (int)MathF.Ceiling(MathF.Max(a.Y, MathF.Max(b.Y, c.Y)));
        float Edge(Vector2 p, Vector2 q, Vector2 r) => (q.X - p.X) * (r.Y - p.Y) - (q.Y - p.Y) * (r.X - p.X);
        float area = Edge(a, b, c);
        if (MathF.Abs(area) < 0.001f) return;
        for (int y = minY; y <= maxY; y++)
            for (int x = minX; x <= maxX; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float w0 = Edge(b, c, p) / area, w1 = Edge(c, a, p) / area, w2 = Edge(a, b, p) / area;
                if (w0 >= 0 && w1 >= 0 && w2 >= 0) Blend(x, y, col);
            }
    }

    /// <summary>Adds a 1px outline around every opaque pixel.</summary>
    public void Outline(Color c)
    {
        var copy = (Color[])Pixels.Clone();
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                if (copy[y * Width + x].A > 0) continue;
                bool edge = false;
                for (int k = 0; k < 4 && !edge; k++)
                {
                    int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                    if (nx >= 0 && ny >= 0 && nx < Width && ny < Height && copy[ny * Width + nx].A > 128) edge = true;
                }
                if (edge) Pixels[y * Width + x] = c;
            }
    }

    /// <summary>Returns a copy scaled horizontally about the centre (negative mirrors).</summary>
    public Canvas ScaleX(float s)
    {
        var o = new Canvas(Width, Height);
        float cx = Width / 2f;
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                if (MathF.Abs(s) < 0.05f) continue;
                int sx = (int)MathF.Floor((x + 0.5f - cx) / s + cx);
                o.Pixels[y * Width + x] = Get(sx, y);
            }
        return o;
    }

    public Canvas Clone()
    {
        var o = new Canvas(Width, Height);
        Array.Copy(Pixels, o.Pixels, Pixels.Length);
        return o;
    }

    /// <summary>Draws another canvas onto this one.</summary>
    public void Stamp(Canvas src, int dx, int dy)
    {
        for (int y = 0; y < src.Height; y++)
            for (int x = 0; x < src.Width; x++)
                Blend(dx + x, dy + y, src.Pixels[y * src.Width + x]);
    }

    public int OpaqueCount() => Pixels.Count(p => p.A > 0);

    public Texture2D ToTexture(GraphicsDevice gd)
    {
        var t = new Texture2D(gd, Width, Height);
        t.SetData(Pixels);
        return t;
    }
}

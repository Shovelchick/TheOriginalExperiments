using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace RacingStreet.Gfx;

/// <summary>
/// Immediate-mode 2D triangle batcher. Everything in the game (road, sprites, HUD, text) is
/// drawn as coloured polygons in painter's order, so no textures or content pipeline are needed.
/// </summary>
public sealed class Canvas
{
    private readonly GraphicsDevice _gd;
    private readonly BasicEffect _fx;
    private readonly VertexPositionColor[] _buf = new VertexPositionColor[3 * 20000];
    private int _n;

    public Canvas(GraphicsDevice gd)
    {
        _gd = gd;
        _fx = new BasicEffect(gd)
        {
            VertexColorEnabled = true,
            TextureEnabled = false,
            LightingEnabled = false,
            World = Matrix.Identity,
            View = Matrix.Identity,
            Projection = Matrix.CreateOrthographicOffCenter(0, Cfg.W, Cfg.H, 0, 0, 1),
        };
    }

    public void Begin()
    {
        _gd.BlendState = BlendState.NonPremultiplied;
        _gd.DepthStencilState = DepthStencilState.None;
        _gd.RasterizerState = RasterizerState.CullNone;
        _n = 0;
    }

    public void End() => Flush();

    private void Flush()
    {
        if (_n == 0) return;
        _fx.CurrentTechnique.Passes[0].Apply();
        _gd.DrawUserPrimitives(PrimitiveType.TriangleList, _buf, 0, _n / 3);
        _n = 0;
    }

    private void V(float x, float y, Color c) => _buf[_n++] = new VertexPositionColor(new Vector3(x, y, 0f), c);

    public void Tri(float x1, float y1, float x2, float y2, float x3, float y3, Color c)
    {
        if (_n + 3 > _buf.Length) Flush();
        V(x1, y1, c); V(x2, y2, c); V(x3, y3, c);
    }

    public void Quad(float x1, float y1, float x2, float y2, float x3, float y3, float x4, float y4, Color c)
    {
        if (_n + 6 > _buf.Length) Flush();
        V(x1, y1, c); V(x2, y2, c); V(x3, y3, c);
        V(x1, y1, c); V(x3, y3, c); V(x4, y4, c);
    }

    public void Rect(float x, float y, float w, float h, Color c) =>
        Quad(x, y, x + w, y, x + w, y + h, x, y + h, c);

    /// <summary>A horizontal-edged trapezoid: top edge centred on xTop, bottom edge on xBot.</summary>
    public void Strip(float yTop, float xTop, float halfTop, float yBot, float xBot, float halfBot, Color c) =>
        Quad(xTop - halfTop, yTop, xTop + halfTop, yTop, xBot + halfBot, yBot, xBot - halfBot, yBot, c);

    public void Disc(float cx, float cy, float r, Color c, int segments = 14)
    {
        float step = MathF.Tau / segments;
        float px = cx + r, py = cy;
        for (int i = 1; i <= segments; i++)
        {
            float a = i * step;
            float nx = cx + MathF.Cos(a) * r, ny = cy + MathF.Sin(a) * r;
            Tri(cx, cy, px, py, nx, ny, c);
            px = nx; py = ny;
        }
    }

    public void Line(float x1, float y1, float x2, float y2, float thickness, Color c)
    {
        float dx = x2 - x1, dy = y2 - y1;
        float len = MathF.Sqrt(dx * dx + dy * dy);
        if (len < 0.001f) return;
        float nx = -dy / len * thickness * 0.5f, ny = dx / len * thickness * 0.5f;
        Quad(x1 + nx, y1 + ny, x2 + nx, y2 + ny, x2 - nx, y2 - ny, x1 - nx, y1 - ny, c);
    }

    public static float TextWidth(string s, float scale) => s.Length * PixelFont.Advance * scale - scale;

    public void Text(string s, float x, float y, float scale, Color c, bool shadow = true)
    {
        if (shadow) DrawText(s, x + scale, y + scale, scale, new Color(0, 0, 0, (int)(c.A * 0.7f)));
        DrawText(s, x, y, scale, c);
    }

    public void TextCentered(string s, float cx, float y, float scale, Color c, bool shadow = true) =>
        Text(s, cx - TextWidth(s, scale) * 0.5f, y, scale, c, shadow);

    public void TextRight(string s, float right, float y, float scale, Color c, bool shadow = true) =>
        Text(s, right - TextWidth(s, scale), y, scale, c, shadow);

    private void DrawText(string s, float x, float y, float scale, Color c)
    {
        float cx = x;
        foreach (char ch in s)
        {
            var g = PixelFont.Get(ch);
            if (g != null)
            {
                for (int row = 0; row < PixelFont.GlyphH; row++)
                {
                    var line = g[row];
                    int col = 0;
                    while (col < PixelFont.GlyphW)
                    {
                        if (line[col] != '#') { col++; continue; }
                        int start = col;
                        while (col < PixelFont.GlyphW && line[col] == '#') col++;
                        Rect(cx + start * scale, y + row * scale, (col - start) * scale, scale, c);
                    }
                }
            }
            cx += PixelFont.Advance * scale;
        }
    }
}

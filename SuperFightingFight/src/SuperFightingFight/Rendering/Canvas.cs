using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SuperFightingFight.Rendering;

/// <summary>Immediate-mode drawing of flat shapes. All art in the game is built from these.</summary>
public sealed class Canvas : IDisposable
{
    private const int Capacity = 3 * 8192;

    private readonly GraphicsDevice _device;
    private readonly BasicEffect _effect;
    private readonly VertexPositionColor[] _vertices = new VertexPositionColor[Capacity];
    private readonly SpriteBatch _sprites;
    private int _count;

    public Canvas(GraphicsDevice device)
    {
        _device = device;
        _effect = new BasicEffect(device) { VertexColorEnabled = true };
        _sprites = new SpriteBatch(device);
    }

    /// <summary>Scale applied to every point before <see cref="Offset"/>.</summary>
    public float Scale { get; set; } = 1;

    public Vector2 Offset { get; set; }

    public void Camera(float scale, Vector2 offset) => (Scale, Offset) = (scale, offset);

    public void ResetCamera() => Camera(1, Vector2.Zero);

    public void Begin()
    {
        var viewport = _device.Viewport;
        _effect.Projection = Matrix.CreateOrthographicOffCenter(0, viewport.Width, viewport.Height, 0, 0, 1);
        ResetCamera();
    }

    public void End() => Flush();

    public void Flush()
    {
        if (_count == 0)
        {
            return;
        }

        _device.BlendState = BlendState.AlphaBlend;
        _device.DepthStencilState = DepthStencilState.None;
        _device.RasterizerState = RasterizerState.CullNone;
        foreach (var pass in _effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _device.DrawUserPrimitives(PrimitiveType.TriangleList, _vertices, 0, _count / 3);
        }

        _count = 0;
    }

    /// <summary>Draws an image at a screen position, ignoring the camera, above everything drawn so far.</summary>
    public void Image(Texture2D texture, Vector2 position, Color tint, float scale = 1, SpriteEffects flip = SpriteEffects.None, Rectangle? source = null, BlendState? blend = null)
    {
        Flush();
        _sprites.Begin(blendState: blend ?? BlendState.AlphaBlend, samplerState: SamplerState.LinearClamp);
        _sprites.Draw(texture, position, source, tint, 0, Vector2.Zero, scale, flip, 0);
        _sprites.End();
    }

    private void Vertex(Vector2 p, Color color) =>
        _vertices[_count++] = new VertexPositionColor(new Vector3((p * Scale) + Offset, 0), color);

    public void Triangle(Vector2 a, Vector2 b, Vector2 c, Color ca, Color cb, Color cc)
    {
        if (_count + 3 > Capacity)
        {
            Flush();
        }

        Vertex(a, ca);
        Vertex(b, cb);
        Vertex(c, cc);
    }

    public void Triangle(Vector2 a, Vector2 b, Vector2 c, Color color) => Triangle(a, b, c, color, color, color);

    public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
    {
        Triangle(a, b, c, color);
        Triangle(a, c, d, color);
    }

    public void Rect(float x, float y, float width, float height, Color color) =>
        Quad(new(x, y), new(x + width, y), new(x + width, y + height), new(x, y + height), color);

    /// <summary>A rectangle shading from one colour at the top to another at the bottom.</summary>
    public void Gradient(float x, float y, float width, float height, Color top, Color bottom)
    {
        Vector2 a = new(x, y), b = new(x + width, y), c = new(x + width, y + height), d = new(x, y + height);
        Triangle(a, b, c, top, top, bottom);
        Triangle(a, c, d, top, bottom, bottom);
    }

    public void Frame(float x, float y, float width, float height, float thickness, Color color)
    {
        Rect(x, y, width, thickness, color);
        Rect(x, y + height - thickness, width, thickness, color);
        Rect(x, y, thickness, height, color);
        Rect(x + width - thickness, y, thickness, height, color);
    }

    public void Ellipse(Vector2 centre, float rx, float ry, Color color) => Glow(centre, rx, ry, color, color);

    public void Circle(Vector2 centre, float radius, Color color) => Glow(centre, radius, radius, color, color);

    /// <summary>An ellipse shading from the centre colour to the rim colour.</summary>
    public void Glow(Vector2 centre, float rx, float ry, Color inner, Color outer)
    {
        var segments = Math.Clamp((int)(MathF.Max(rx, ry) * Scale / 2), 10, 48);
        var previous = centre + new Vector2(rx, 0);
        for (var i = 1; i <= segments; i++)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * i / segments);
            var next = centre + new Vector2(cos * rx, sin * ry);
            Triangle(centre, previous, next, inner, outer, outer);
            previous = next;
        }
    }

    public void Ring(Vector2 centre, float radius, float thickness, Color color)
    {
        const int Segments = 32;
        var previous = new Vector2(1, 0);
        for (var i = 1; i <= Segments; i++)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * i / Segments);
            var next = new Vector2(cos, sin);
            Quad(centre + (previous * radius), centre + (next * radius), centre + (next * (radius - thickness)), centre + (previous * (radius - thickness)), color);
            previous = next;
        }
    }

    /// <summary>A tapered line with rounded ends.</summary>
    public void Capsule(Vector2 from, Vector2 to, float fromRadius, float toRadius, Color color)
    {
        var direction = to - from;
        if (direction.LengthSquared() > 0.001f)
        {
            direction.Normalize();
            var normal = new Vector2(-direction.Y, direction.X);
            Quad(from + (normal * fromRadius), to + (normal * toRadius), to - (normal * toRadius), from - (normal * fromRadius), color);
        }

        Circle(from, fromRadius, color);
        Circle(to, toRadius, color);
    }

    public void Line(Vector2 from, Vector2 to, float width, Color color) => Capsule(from, to, width / 2, width / 2, color);

    /// <summary>Fills a convex polygon.</summary>
    public void Polygon(Color color, params ReadOnlySpan<Vector2> points)
    {
        for (var i = 2; i < points.Length; i++)
        {
            Triangle(points[0], points[i - 1], points[i], color);
        }
    }

    public static float Measure(string text, float size) => ((text.Length * 6) - 1) * size;

    /// <summary>Draws pixel-font text; <paramref name="size"/> is the width of one font pixel.</summary>
    public void Text(string text, float x, float y, float size, Color color, bool shadow = true)
    {
        if (shadow)
        {
            Text(text, x + size, y + size, size, Color.Black * (color.A / 255f * 0.8f), false);
        }

        foreach (var character in text)
        {
            var rows = PixelFont.Glyph(character);
            for (var row = 0; row < rows.Length; row++)
            {
                for (var column = 0; column < 5; column++)
                {
                    if ((rows[row] & (16 >> column)) != 0)
                    {
                        Rect(x + (column * size), y + (row * size), size, size, color);
                    }
                }
            }

            x += 6 * size;
        }
    }

    public void Centered(string text, float x, float y, float size, Color color) =>
        Text(text, x - (Measure(text, size) / 2), y, size, color);

    public void Dispose()
    {
        _effect.Dispose();
        _sprites.Dispose();
    }
}

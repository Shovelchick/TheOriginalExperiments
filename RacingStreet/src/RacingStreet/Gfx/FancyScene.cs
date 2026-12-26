using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RacingStreet.World;

namespace RacingStreet.Gfx;

/// <summary>Draws fixed artwork in track depth order. Coordinates in the atlas tables
/// are measured on a 360-unit square, independent of PNG resolution.</summary>
public sealed class FancyScene : IDisposable
{
    private readonly GraphicsDevice _device;
    private readonly BasicEffect _effect;
    private readonly Texture2D _sky, _road, _cars, _props;
    private readonly VertexPositionColorTexture[] _vertices = new VertexPositionColorTexture[6144];
    private int _count;
    private static readonly Rectangle[] Cars =
    [
        new(3, 19, 174, 141), new(190, 16, 163, 145),
        new(6, 198, 169, 150), new(185, 182, 172, 172)
    ];
    private static readonly Rectangle[] Props =
    [
        new(4, 0, 111, 122), new(120, 0, 119, 121), new(270, 0, 90, 123),
        new(0, 145, 122, 81), new(136, 125, 85, 106), new(235, 132, 125, 93),
        new(1, 250, 116, 96), new(118, 238, 121, 117), new(242, 236, 118, 124)
    ];

    public FancyScene(GraphicsDevice device)
    {
        _device = device;
        _effect = new BasicEffect(device)
        {
            TextureEnabled = true, VertexColorEnabled = true,
            // Preserve camera depth in clip W for perspective-correct UV interpolation.
            Projection = Matrix.CreatePerspectiveFieldOfView(MathF.PI / 2, 1, 0.001f, 10000f)
        };
        Texture2D Load(string name)
        {
            using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Fancy", name + ".png"));
            return Texture2D.FromStream(device, stream);
        }
        _sky = Load("sky");
        _road = Load("road");
        _cars = Load("cars");
        _props = Load("props");
    }

    public void Dispose()
    {
        _effect.Dispose();
        _sky.Dispose();
        _road.Dispose();
        _cars.Dispose();
        _props.Dispose();
    }

    public void Flush()
    {
        if (_count == 0) return;
        _effect.CurrentTechnique.Passes[0].Apply();
        _device.DrawUserPrimitives(PrimitiveType.TriangleList, _vertices, 0, _count / 3);
        _count = 0;
    }

    private void Strip(Texture2D image, float left, float right, float top,
        float left2, float right2, float bottom, float u, float v, float u2, float v2, Color tint, float far = 1, float near = 1)
    {
        if (image != _effect.Texture || _count == _vertices.Length)
        {
            Flush();
            _effect.Texture = image;
        }
        VertexPositionColorTexture Point(float x, float y, float tx, float ty) =>
            new(new Vector3(2 * x / Cfg.W - 1, 1 - 2 * y / Cfg.H, -1) * (y == top ? far : near),
                tint, new Vector2(tx, ty));
        var a = Point(left, top, u, v);
        var b = Point(right, top, u2, v);
        var c = Point(right2, bottom, u2, v2);
        var d = Point(left2, bottom, u, v2);
        _vertices[_count++] = a; _vertices[_count++] = b; _vertices[_count++] = c;
        _vertices[_count++] = a; _vertices[_count++] = c; _vertices[_count++] = d;
    }

    public void Begin(float scroll)
    {
        _device.SamplerStates[0] = SamplerState.LinearClamp;
        float left = -Cfg.W * 0.2f - Math.Clamp(scroll, -200f, 200f);
        float right = left + Cfg.W * 1.4f;
        Strip(_sky, left, right, -105, left, right, Cfg.Horizon + 28, 0, 0, 1, 1, Color.White);
        Strip(_sky, 0, Cfg.W, Cfg.Horizon + 28, 0, Cfg.W, Cfg.H, 0, 0.96f, 1, 1, Color.White);
    }

    public void Road(int index, float xf, float yf, float wf, float xn, float yn, float wn)
    {
        // A complete asphalt tile spans 24 world segments. Reverse V toward the camera.
        float v = 1 - (index % 24 + 1) / 24f;
        float end = v + 1 / 24f;
        // Sample unmarked pavement for the shoulders.
        Strip(_road, 0, Cfg.W, yf, 0, Cfg.W, yn, 0.09f, v, 0.45f, end, Color.Gray);
        // Repeat the painted divider at both lane boundaries of the three-lane track.
        Strip(_road, xf - wf, xf, yf, xn - wn, xn, yn, 0, v, 0.75f, end, Color.White, Cfg.W / wf, Cfg.W / wn);
        Strip(_road, xf, xf + wf, yf, xn, xn + wn, yn, 0.25f, v, 1, end, Color.White, Cfg.W / wf, Cfg.W / wn);
    }

    private void Sprite(Texture2D image, Rectangle cell, float x, float y, float width, float height,
        float fade, bool flip = false, float lean = 0)
    {
        float l = x - width / 2, r = x + width / 2;
        if (r < 0 || l > Cfg.W || y < 0 || y - height > Cfg.H) return;
        Strip(image, l + lean, r + lean, y - height, l, r, y,
            (flip ? cell.Right : cell.Left) / 360f, cell.Top / 360f,
            (flip ? cell.Left : cell.Right) / 360f, cell.Bottom / 360f,
            new Color(1f, 1f, 1f, 1f - fade));
    }

    public void Car(int id, float x, float y, float width, float fog, float steer = 0) =>
        Sprite(_cars, Cars[id], x, y, width, width * (id == 3 ? 0.84f : 0.71f), fog, lean: steer * width * 0.08f);

    public void Object(int id, float x, float y, float width, float fog) =>
        Sprite(_props, Props[id], x, y, width, width * Props[id].Height / Props[id].Width, fog);

    public void Scenery(Prop prop, float x, float y, float w, float h, float fog)
    {
        int id = prop.Kind switch
        {
            PropKind.Building => 0, PropKind.Tree => 1, PropKind.LampPost => 2,
            PropKind.StreetSign => 4, PropKind.Gantry => 5, _ => 3
        };
        if (id == 2)
        {
            w = h * 0.73f;
            x += MathF.CopySign(w * 0.27f, -prop.Offset);
        }
        Sprite(_props, Props[id], x, y, w, h, fog, prop.Offset > 0);
    }
}

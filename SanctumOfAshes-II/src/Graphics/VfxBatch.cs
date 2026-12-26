using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SanctumOfAshesII.Graphics.Shaders;

namespace SanctumOfAshesII.Graphics;

public enum VfxSprite
{
    Glow,
    Spark,
    Smoke,
    Ring,
    Rune,
    Bolt,
    Streak,
    Flake
}

/// <summary>Dynamic textured quads for particles, trails, lightning, decals and weather.</summary>
public sealed class VfxBatch : IDisposable
{
    private const int MaxQuads = 4096;

    private sealed class Bucket
    {
        public VertexPositionColorTexture[] Vertices = new VertexPositionColorTexture[256];
        public int Count;
    }

    private readonly GraphicsDevice _device;
    private readonly Effect _effect;
    private readonly Dictionary<VfxSprite, Texture2D> _textures = [];
    private readonly Bucket[] _additive;
    private readonly Bucket[] _alpha;
    private readonly short[] _indices = new short[MaxQuads * 6];
    private Vector3 _right = Vector3.Right;
    private Vector3 _up = Vector3.Up;
    private Vector3 _eye;

    public VfxBatch(GraphicsDevice device)
    {
        _device = device;
        _effect = GameShaders.CreateParticle(device);
        int kinds = Enum.GetValues<VfxSprite>().Length;
        _additive = new Bucket[kinds];
        _alpha = new Bucket[kinds];
        for (int i = 0; i < kinds; i++)
        {
            _additive[i] = new Bucket();
            _alpha[i] = new Bucket();
        }
        for (int q = 0; q < MaxQuads; q++)
        {
            int v = q * 4;
            int i = q * 6;
            _indices[i] = (short)v;
            _indices[i + 1] = (short)(v + 1);
            _indices[i + 2] = (short)(v + 2);
            _indices[i + 3] = (short)(v + 2);
            _indices[i + 4] = (short)(v + 1);
            _indices[i + 5] = (short)(v + 3);
        }
        BuildTextures();
    }

    public void Begin(IsometricCamera camera)
    {
        Matrix inverse = Matrix.Invert(camera.View);
        _right = inverse.Right;
        _up = inverse.Up;
        _eye = camera.Position;
        _effect.Parameters["ViewProjection"].SetValue(camera.View * camera.Projection);
    }

    public void Quad(VfxSprite sprite, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color colorA, Color colorB, bool additive = true)
    {
        var bucket = (additive ? _additive : _alpha)[(int)sprite];
        if (bucket.Count >= MaxQuads * 4) return;
        if (bucket.Count + 4 > bucket.Vertices.Length) Array.Resize(ref bucket.Vertices, bucket.Vertices.Length * 2);
        var v = bucket.Vertices;
        int n = bucket.Count;
        v[n] = new VertexPositionColorTexture(a, colorA, new Vector2(0f, 0f));
        v[n + 1] = new VertexPositionColorTexture(b, colorA, new Vector2(1f, 0f));
        v[n + 2] = new VertexPositionColorTexture(c, colorB, new Vector2(0f, 1f));
        v[n + 3] = new VertexPositionColorTexture(d, colorB, new Vector2(1f, 1f));
        bucket.Count = n + 4;
    }

    /// <summary>Camera-facing sprite.</summary>
    public void Billboard(VfxSprite sprite, Vector3 position, float size, Color color, float rotation = 0f, bool additive = true)
    {
        float c = MathF.Cos(rotation) * size * 0.5f;
        float s = MathF.Sin(rotation) * size * 0.5f;
        Vector3 x = _right * c + _up * s;
        Vector3 y = _up * c - _right * s;
        Quad(sprite, position - x + y, position + x + y, position - x - y, position + x - y, color, color, additive);
    }

    /// <summary>Camera-facing segment between two points, for sparks, bolts, beams and rain.</summary>
    public void Segment(VfxSprite sprite, Vector3 from, Vector3 to, float width, Color colorFrom, Color colorTo, bool additive = true)
    {
        Vector3 along = to - from;
        Vector3 side = Vector3.Cross(along, _eye - from);
        if (side.LengthSquared() < 1e-6f) return;
        side = Vector3.Normalize(side) * width * 0.5f;
        Quad(sprite, from - side, from + side, to - side, to + side, colorFrom, colorTo, additive);
    }

    /// <summary>Sprite lying flat on the ground.</summary>
    public void Ground(VfxSprite sprite, Vector3 position, float radius, Color color, float rotation = 0f, bool additive = true)
    {
        float c = MathF.Cos(rotation) * radius;
        float s = MathF.Sin(rotation) * radius;
        var x = new Vector3(c, 0f, s);
        var z = new Vector3(-s, 0f, c);
        Quad(sprite, position - x - z, position + x - z, position - x + z, position + x + z, color, color, additive);
    }

    public void Flush(float additiveIntensity = 1.7f)
    {
        _device.DepthStencilState = DepthStencilState.DepthRead;
        _device.RasterizerState = RasterizerState.CullNone;
        _device.BlendState = BlendState.NonPremultiplied;
        Draw(_alpha, 1f);
        _device.BlendState = BlendState.Additive;
        Draw(_additive, additiveIntensity);
    }

    private void Draw(Bucket[] buckets, float intensity)
    {
        _effect.Parameters["Intensity"].SetValue(intensity);
        for (int i = 0; i < buckets.Length; i++)
        {
            var bucket = buckets[i];
            if (bucket.Count == 0) continue;
            var texture = _textures[(VfxSprite)i];
            _effect.Parameters["ps_s0"].SetValue(texture);
            _effect.CurrentTechnique.Passes[0].Apply();
            _device.Textures[0] = texture;
            _device.SamplerStates[0] = SamplerState.LinearClamp;
            _device.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, bucket.Vertices, 0, bucket.Count, _indices, 0, bucket.Count / 2);
            bucket.Count = 0;
        }
    }

    private void BuildTextures()
    {
        const int size = 128;

        void Make(VfxSprite kind, Func<float, float, float> alpha)
        {
            var data = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f;
                    float v = (y + 0.5f) / size * 2f - 1f;
                    float a = Math.Clamp(alpha(u, v), 0f, 1f);
                    data[y * size + x] = new Color((byte)255, (byte)255, (byte)255, (byte)(a * 255f));
                }
            }
            var texture = new Texture2D(_device, size, size);
            texture.SetData(data);
            _textures[kind] = texture;
        }

        static float Falloff(float d, float power) => MathF.Pow(Math.Clamp(1f - d, 0f, 1f), power);
        static float Radius(float u, float v) => MathF.Sqrt(u * u + v * v);

        static float Noise(float x, float y)
        {
            int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            static float H(int a, int b)
            {
                int n = a * 374761393 + b * 668265263;
                n = (n ^ (n >> 13)) * 1274126177;
                return ((n ^ (n >> 16)) & 0xffff) / 65535f;
            }
            return MathHelper.Lerp(MathHelper.Lerp(H(ix, iy), H(ix + 1, iy), fx), MathHelper.Lerp(H(ix, iy + 1), H(ix + 1, iy + 1), fx), fy);
        }

        Make(VfxSprite.Glow, (u, v) => Falloff(Radius(u, v), 2.1f));
        Make(VfxSprite.Spark, (u, v) => Falloff(Radius(u, v), 4f) + Falloff(MathF.Abs(u) * 9f + MathF.Abs(v), 1.5f) * 0.6f + Falloff(MathF.Abs(v) * 9f + MathF.Abs(u), 1.5f) * 0.6f);
        Make(VfxSprite.Smoke, (u, v) => Falloff(Radius(u, v), 1.3f) * (0.25f + Noise(u * 3.1f + 7f, v * 3.1f) * 0.75f + Noise(u * 7f, v * 7f + 3f) * 0.3f));
        Make(VfxSprite.Ring, (u, v) =>
        {
            float r = Radius(u, v);
            return Falloff(MathF.Abs(r - 0.86f) / 0.13f, 1.6f) + (r < 0.86f ? MathF.Pow(r, 5f) * 0.28f : 0f);
        });
        Make(VfxSprite.Rune, (u, v) =>
        {
            float r = Radius(u, v);
            float angle = MathF.Atan2(v, u);
            float rings = Falloff(MathF.Abs(r - 0.93f) / 0.035f, 1f) + Falloff(MathF.Abs(r - 0.70f) / 0.025f, 1f);
            float cell = MathF.Floor((angle + MathHelper.Pi) / MathHelper.TwoPi * 18f);
            float glyph = r is > 0.74f and < 0.89f && Noise(angle * 22f, r * 26f + cell * 3f) > 0.6f ? 0.9f : 0f;
            float star = r < 0.70f ? Falloff(MathF.Abs(MathF.Sin(angle * 3f) * r) / 0.03f, 1f) * 0.6f : 0f;
            return rings + glyph + star + (r < 0.95f ? 0.08f : 0f);
        });
        Make(VfxSprite.Bolt, (u, v) => Falloff(MathF.Abs(u), 3.5f) + Falloff(MathF.Abs(u) * 6f, 1f));
        Make(VfxSprite.Streak, (u, v) => Falloff(MathF.Abs(u), 2f) * Falloff(MathF.Abs(v), 0.8f));
        Make(VfxSprite.Flake, (u, v) => Falloff(Radius(u, v) * 1.15f, 1.2f));
    }

    public void Dispose()
    {
        _effect.Dispose();
        foreach (var texture in _textures.Values) texture.Dispose();
    }
}

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace RacingStreet2.Render;

public struct SpriteVertex : IVertexType
{
    public Vector3 Position;
    public Vector4 Color;
    public Vector2 Uv;
    public Vector2 Data;

    public static readonly VertexDeclaration Declaration = new(
        new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
        new VertexElement(12, VertexElementFormat.Vector4, VertexElementUsage.Color, 0),
        new VertexElement(28, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0),
        new VertexElement(36, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 1));

    readonly VertexDeclaration IVertexType.VertexDeclaration => Declaration;
}

public struct Particle
{
    public Vector3 Position, Velocity, Color;
    public float Life, MaxLife, Size, Growth, Gravity, Drag, Intensity;
    /// <summary>0 is additive light; above 0 occludes like smoke.</summary>
    public float Opacity;
    /// <summary>Seconds of velocity to smear the sprite along (sparks, rain).</summary>
    public float Stretch;
    public bool Puff;
}

/// <summary>Camera-facing sprites collected each frame, split by which texture they use.</summary>
public sealed class SpriteBatch3D
{
    public readonly List<SpriteVertex> Soft = [];
    public readonly List<SpriteVertex> Puffs = [];

    public void Clear() { Soft.Clear(); Puffs.Clear(); }

    public static void Quad(List<SpriteVertex> into, Vector3 centre, Vector3 halfX, Vector3 halfY, Vector4 color, float intensity, float softness)
    {
        var data = new Vector2(intensity, softness);
        SpriteVertex V(Vector3 p, float u, float v) => new() { Position = p, Color = color, Uv = new Vector2(u, v), Data = data };
        var a = V(centre - halfX + halfY, 0, 0);
        var b = V(centre + halfX + halfY, 1, 0);
        var c = V(centre + halfX - halfY, 1, 1);
        var d = V(centre - halfX - halfY, 0, 1);
        into.Add(a); into.Add(b); into.Add(c);
        into.Add(a); into.Add(c); into.Add(d);
    }
}

public sealed class ParticleSystem
{
    private const int Capacity = 6000;
    private readonly List<Particle> _items = [];

    public int Count => _items.Count;

    public void Clear() => _items.Clear();

    public void Add(in Particle p)
    {
        if (_items.Count < Capacity) _items.Add(p with { MaxLife = p.Life });
    }

    public void Update(float dt)
    {
        for (int i = _items.Count - 1; i >= 0; i--)
        {
            var p = _items[i];
            p.Life -= dt;
            if (p.Life <= 0)
            {
                _items[i] = _items[^1];
                _items.RemoveAt(_items.Count - 1);
                continue;
            }
            p.Velocity.Y -= p.Gravity * dt;
            p.Velocity *= MathF.Max(0, 1 - p.Drag * dt);
            p.Position += p.Velocity * dt;
            p.Size += p.Growth * dt;
            _items[i] = p;
        }
    }

    public void Collect(SpriteBatch3D batch, Vector3 camera, Vector3 right, Vector3 up)
    {
        foreach (var p in _items)
        {
            float t = p.Life / p.MaxLife;
            float fade = MathF.Min(1, t * 2.5f) * MathF.Min(1, (1 - t) * 8 + 0.2f);
            var color = p.Opacity > 0
                ? new Vector4(p.Color * p.Opacity * fade, p.Opacity * fade)
                : new Vector4(p.Color * fade, 0);
            var x = right * p.Size;
            var y = up * p.Size;
            if (p.Stretch > 0)
            {
                var along = p.Velocity * p.Stretch;
                var side = Vector3.Cross(along, camera - p.Position);
                if (side.LengthSquared() > 1e-8f)
                {
                    x = Vector3.Normalize(side) * p.Size;
                    y = along * 0.5f;
                }
            }
            SpriteBatch3D.Quad(p.Puff ? batch.Puffs : batch.Soft, p.Position, x, y, color, p.Intensity, p.Size);
        }
    }
}

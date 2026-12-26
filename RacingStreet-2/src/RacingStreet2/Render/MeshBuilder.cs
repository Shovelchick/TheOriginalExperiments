using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace RacingStreet2.Render;

public struct Vertex : IVertexType
{
    public Vector3 Position;
    public Vector3 Normal;
    public Vector2 Uv;
    public Vector2 Data;
    public Color Color;

    public static readonly VertexDeclaration Declaration = new(
        new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
        new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
        new VertexElement(24, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0),
        new VertexElement(32, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 1),
        new VertexElement(40, VertexElementFormat.Color, VertexElementUsage.Color, 0));

    readonly VertexDeclaration IVertexType.VertexDeclaration => Declaration;
}

public sealed class Material
{
    public string Technique = "Standard";
    public SurfaceMaps? Maps;
    public Vector3 Tint = Vector3.One;
    public float Roughness = 1f;
    public float Metallic;
    public float Emissive;
    public float Wind;
    public float AlphaCut;
    /// <summary>Darkens and glosses with rain.</summary>
    public bool Wettable;
    public bool CastsShadow = true;
}

public sealed class Mesh : IDisposable
{
    public required VertexBuffer Vertices;
    public required IndexBuffer Indices;
    public required Material Material;
    public BoundingBox Bounds;
    public int Triangles;

    public void Dispose()
    {
        Vertices.Dispose();
        Indices.Dispose();
    }
}

/// <summary>Collects geometry per material and map cell, so the renderer can cull it.</summary>
public sealed class MeshBuilder(float cell = 128f)
{
    private sealed class Batch
    {
        public readonly List<Vertex> Vertices = [];
        public readonly List<int> Indices = [];
    }

    private readonly Dictionary<(Material, int, int), Batch> _batches = new();

    private Batch For(Material material, Vector3 at)
    {
        var key = cell > 0 ? (material, (int)MathF.Floor(at.X / cell), (int)MathF.Floor(at.Z / cell)) : (material, 0, 0);
        if (!_batches.TryGetValue(key, out var batch)) _batches[key] = batch = new Batch();
        return batch;
    }

    public void Triangle(Material m, Vertex a, Vertex b, Vertex c)
    {
        var batch = For(m, a.Position);
        int i = batch.Vertices.Count;
        batch.Vertices.Add(a); batch.Vertices.Add(b); batch.Vertices.Add(c);
        batch.Indices.Add(i); batch.Indices.Add(i + 1); batch.Indices.Add(i + 2);
    }

    /// <summary>A quad with corners in order around its edge.</summary>
    public void Quad(Material m, Vertex a, Vertex b, Vertex c, Vertex d)
    {
        var batch = For(m, a.Position);
        int i = batch.Vertices.Count;
        batch.Vertices.Add(a); batch.Vertices.Add(b); batch.Vertices.Add(c); batch.Vertices.Add(d);
        batch.Indices.Add(i); batch.Indices.Add(i + 1); batch.Indices.Add(i + 2);
        batch.Indices.Add(i); batch.Indices.Add(i + 2); batch.Indices.Add(i + 3);
    }

    /// <summary>Flat quad whose texture is laid out in metres.</summary>
    public void Face(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, Vector3? normal = null, float uvScale = 0.4f)
    {
        var n = normal ?? Vector3.Normalize(Vector3.Cross(b - a, d - a));
        var u = Vector3.Normalize(b - a);
        var v = Vector3.Normalize(Vector3.Cross(n, u));
        Vertex V(Vector3 p) => new() { Position = p, Normal = n, Uv = new Vector2(Vector3.Dot(p - a, u), Vector3.Dot(p - a, v)) * uvScale, Color = color };
        Quad(m, V(a), V(b), V(c), V(d));
    }

    /// <summary>A box centred on <paramref name="centre"/>, rotated about the vertical by yaw.</summary>
    public void Box(Material m, Vector3 centre, Vector3 size, float yaw, Color color)
    {
        var x = new Vector3(MathF.Cos(yaw), 0, MathF.Sin(yaw)) * size.X * 0.5f;
        var z = new Vector3(-MathF.Sin(yaw), 0, MathF.Cos(yaw)) * size.Z * 0.5f;
        var y = new Vector3(0, size.Y * 0.5f, 0);
        var xn = Vector3.Normalize(x);
        var zn = Vector3.Normalize(z);
        Face(m, centre - x + z - y, centre + x + z - y, centre + x + z + y, centre - x + z + y, color, zn);
        Face(m, centre + x - z - y, centre - x - z - y, centre - x - z + y, centre + x - z + y, color, -zn);
        Face(m, centre + x + z - y, centre + x - z - y, centre + x - z + y, centre + x + z + y, color, xn);
        Face(m, centre - x - z - y, centre - x + z - y, centre - x + z + y, centre - x - z + y, color, -xn);
        Face(m, centre - x + z + y, centre + x + z + y, centre + x - z + y, centre - x - z + y, color, Vector3.Up);
        Face(m, centre - x - z - y, centre + x - z - y, centre + x + z - y, centre - x + z - y, color, Vector3.Down);
    }

    /// <summary>A round shaft from base upwards; radii may differ to make cones.</summary>
    public void Cylinder(Material m, Vector3 from, Vector3 to, float r0, float r1, int sides, Color color)
    {
        var axis = Vector3.Normalize(to - from);
        var side = Vector3.Normalize(Vector3.Cross(axis, MathF.Abs(axis.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY));
        var other = Vector3.Cross(axis, side);
        float length = Vector3.Distance(from, to);
        for (int i = 0; i < sides; i++)
        {
            float a0 = MathHelper.TwoPi * i / sides, a1 = MathHelper.TwoPi * (i + 1) / sides;
            var n0 = side * MathF.Cos(a0) + other * MathF.Sin(a0);
            var n1 = side * MathF.Cos(a1) + other * MathF.Sin(a1);
            var slope = axis * ((r0 - r1) / length);
            float u0 = (float)i / sides * 2, u1 = (float)(i + 1) / sides * 2;
            Quad(m,
                new Vertex { Position = from + n0 * r0, Normal = Vector3.Normalize(n0 + slope), Uv = new Vector2(u0, 0), Color = color },
                new Vertex { Position = from + n1 * r0, Normal = Vector3.Normalize(n1 + slope), Uv = new Vector2(u1, 0), Color = color },
                new Vertex { Position = to + n1 * r1, Normal = Vector3.Normalize(n1 + slope), Uv = new Vector2(u1, length * 0.4f), Color = color },
                new Vertex { Position = to + n0 * r1, Normal = Vector3.Normalize(n0 + slope), Uv = new Vector2(u0, length * 0.4f), Color = color });
        }
    }

    /// <summary>A dome (half ellipsoid) sitting on its base.</summary>
    public void Dome(Material m, Vector3 centre, float radius, float height, int sides, Color color, int rings = 8)
    {
        for (int r = 0; r < rings; r++)
        {
            float p0 = MathHelper.PiOver2 * r / rings, p1 = MathHelper.PiOver2 * (r + 1) / rings;
            for (int i = 0; i < sides; i++)
            {
                float a0 = MathHelper.TwoPi * i / sides, a1 = MathHelper.TwoPi * (i + 1) / sides;
                Vertex V(float a, float p)
                {
                    var unit = new Vector3(MathF.Cos(a) * MathF.Cos(p), MathF.Sin(p), MathF.Sin(a) * MathF.Cos(p));
                    return new Vertex
                    {
                        Position = centre + new Vector3(unit.X * radius, unit.Y * height, unit.Z * radius),
                        Normal = Vector3.Normalize(new Vector3(unit.X / radius, unit.Y / height, unit.Z / radius)),
                        Uv = new Vector2(a * radius * 0.3f, p * height * 0.3f),
                        Color = color,
                    };
                }
                Quad(m, V(a0, p0), V(a1, p0), V(a1, p1), V(a0, p1));
            }
        }
    }

    public List<Mesh> Build(GraphicsDevice device)
    {
        var meshes = new List<Mesh>(_batches.Count);
        foreach (var ((material, _, _), batch) in _batches)
        {
            var vertices = new VertexBuffer(device, Vertex.Declaration, batch.Vertices.Count, BufferUsage.WriteOnly);
            vertices.SetData(batch.Vertices.ToArray());
            var indices = new IndexBuffer(device, IndexElementSize.ThirtyTwoBits, batch.Indices.Count, BufferUsage.WriteOnly);
            indices.SetData(batch.Indices.ToArray());
            var bounds = BoundingBox.CreateFromPoints(batch.Vertices.Select(v => v.Position));
            meshes.Add(new Mesh { Vertices = vertices, Indices = indices, Material = material, Bounds = bounds, Triangles = batch.Indices.Count / 3 });
        }
        // Grouping by material keeps state changes down.
        meshes.Sort((a, b) => a.Material.GetHashCode().CompareTo(b.Material.GetHashCode()));
        _batches.Clear();
        return meshes;
    }
}

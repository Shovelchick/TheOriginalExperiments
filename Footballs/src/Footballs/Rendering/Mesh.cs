using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Footballs.Rendering;

internal sealed class Mesh : IDisposable
{
    private readonly VertexBuffer _vertices;
    private readonly IndexBuffer _indices;

    public Mesh(GraphicsDevice device, List<VertexPositionNormalTexture> vertices, List<int> indices)
    {
        _vertices = new VertexBuffer(device, VertexPositionNormalTexture.VertexDeclaration, vertices.Count, BufferUsage.WriteOnly);
        _vertices.SetData(vertices.ToArray());
        _indices = new IndexBuffer(device, IndexElementSize.ThirtyTwoBits, indices.Count, BufferUsage.WriteOnly);
        _indices.SetData(indices.ToArray());
    }

    public void Draw(BasicEffect effect)
    {
        var device = effect.GraphicsDevice;
        device.SetVertexBuffer(_vertices);
        device.Indices = _indices;
        foreach (var pass in effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, _indices.IndexCount / 3);
        }
    }

    public void Dispose()
    {
        _vertices.Dispose();
        _indices.Dispose();
    }

    private static Mesh Grid(GraphicsDevice device, int rows, int columns, Func<float, float, VertexPositionNormalTexture> at)
    {
        var vertices = new List<VertexPositionNormalTexture>();
        var indices = new List<int>();
        for (int r = 0; r <= rows; r++)
        {
            for (int c = 0; c <= columns; c++)
            {
                vertices.Add(at((float)c / columns, (float)r / rows));
            }
        }

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < columns; c++)
            {
                int a = r * (columns + 1) + c, b = a + columns + 1;
                indices.AddRange([a, a + 1, b, a + 1, b + 1, b]);
            }
        }

        return new Mesh(device, vertices, indices);
    }

    public static Mesh Ellipsoid(GraphicsDevice device, Vector3 radius, Vector3 centre = default, int detail = 12,
        float fromLatitude = 0f, float toLatitude = 1f) =>
        Grid(device, detail, detail * 2, (u, v) =>
        {
            float lat = MathF.PI * MathHelper.Lerp(fromLatitude, toLatitude, v), lon = MathF.Tau * u;
            var n = new Vector3(MathF.Sin(lat) * MathF.Cos(lon), MathF.Cos(lat), MathF.Sin(lat) * MathF.Sin(lon));
            return new VertexPositionNormalTexture(
                centre + n * radius, Vector3.Normalize(n / radius), new Vector2(u, v));
        });

    /// <summary>
    /// A tapered, round-ended tube hanging from the origin down to -length. Depth and width scale the cross section.
    /// </summary>
    public static Mesh Limb(GraphicsDevice device, float length, float topRadius, float bottomRadius,
        float depth = 1f, float width = 1f) =>
        Grid(device, 14, 14, (u, v) =>
        {
            // Rows 0..4 cap the top, 5..9 run down the side, 10..14 cap the bottom.
            int row = (int)MathF.Round(v * 14f);
            float lat, y, radius;
            if (row <= 4)
            {
                lat = MathHelper.PiOver2 * (row / 4f);
                (y, radius) = (topRadius * MathF.Cos(lat) * 0.6f, topRadius);
            }
            else if (row >= 10)
            {
                lat = MathHelper.PiOver2 + MathHelper.PiOver2 * ((row - 10) / 4f);
                (y, radius) = (-length + bottomRadius * MathF.Cos(lat) * 0.6f, bottomRadius);
            }
            else
            {
                float t = (row - 4) / 6f;
                lat = MathHelper.PiOver2;
                // A little muscle bulge.
                radius = MathHelper.Lerp(topRadius, bottomRadius, t) * (1f + 0.1f * MathF.Sin(t * MathF.PI));
                y = -length * t;
            }

            float lon = MathF.Tau * u, ring = MathF.Sin(lat);
            var position = new Vector3(MathF.Cos(lon) * ring * radius * depth, y, MathF.Sin(lon) * ring * radius * width);
            var normal = Vector3.Normalize(new Vector3(MathF.Cos(lon) * ring / depth, MathF.Cos(lat), MathF.Sin(lon) * ring / width));
            return new VertexPositionNormalTexture(position, normal, new Vector2(u, v));
        });

    /// <summary>A flat quad with corners in order top-left, top-right, bottom-left, bottom-right.</summary>
    public static Mesh Quad(GraphicsDevice device, Vector3 topLeft, Vector3 topRight, Vector3 bottomLeft, Vector3 bottomRight,
        Vector2 repeat)
    {
        var normal = Vector3.Normalize(Vector3.Cross(bottomLeft - topLeft, topRight - topLeft));
        return Grid(device, 1, 1, (u, v) => new VertexPositionNormalTexture(
            Vector3.Lerp(Vector3.Lerp(topLeft, topRight, u), Vector3.Lerp(bottomLeft, bottomRight, u), v),
            normal, new Vector2(u, v) * repeat));
    }
}

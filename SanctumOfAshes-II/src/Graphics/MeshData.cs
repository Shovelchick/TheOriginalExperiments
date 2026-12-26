using Microsoft.Xna.Framework.Graphics;

namespace SanctumOfAshesII.Graphics;

/// <summary>
/// GPU-resident indexed triangle mesh using <see cref="VertexPositionNormalTexture"/>.
/// </summary>
public sealed class MeshData : IDisposable
{
    public VertexBuffer VertexBuffer { get; }
    public IndexBuffer IndexBuffer { get; }
    public int PrimitiveCount { get; }

    public MeshData(GraphicsDevice device, VertexPositionNormalTexture[] vertices, int[] indices, bool dynamic = false)
    {
        ArgumentNullException.ThrowIfNull(device);
        ArgumentNullException.ThrowIfNull(vertices);
        ArgumentNullException.ThrowIfNull(indices);

        VertexBuffer = dynamic
            ? new DynamicVertexBuffer(device, typeof(VertexPositionNormalTexture), vertices.Length, BufferUsage.WriteOnly)
            : new VertexBuffer(device, typeof(VertexPositionNormalTexture), vertices.Length, BufferUsage.WriteOnly);
        VertexBuffer.SetData(vertices);

        IndexBuffer = new IndexBuffer(device, IndexElementSize.ThirtyTwoBits, indices.Length, BufferUsage.WriteOnly);
        IndexBuffer.SetData(indices);

        PrimitiveCount = indices.Length / 3;
    }

    /// <summary>Replaces the vertices of a mesh created as dynamic.</summary>
    public void Update(VertexPositionNormalTexture[] vertices) => VertexBuffer.SetData(vertices);

    public void Draw(GraphicsDevice device, BasicEffect effect)
    {
        device.SetVertexBuffer(VertexBuffer);
        device.Indices = IndexBuffer;

        foreach (EffectPass pass in effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, PrimitiveCount);
        }
    }

    public void Dispose()
    {
        VertexBuffer.Dispose();
        IndexBuffer.Dispose();
    }
}

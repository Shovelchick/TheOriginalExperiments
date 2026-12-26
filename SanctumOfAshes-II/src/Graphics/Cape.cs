using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SanctumOfAshesII.Graphics;

/// <summary>A Verlet cloth sheet pinned along its top edge, kept behind the wearer's back.</summary>
public sealed class Cape : IDisposable
{
    private const int Columns = 7;
    private const int Rows = 10;

    private readonly Vector3[] _position = new Vector3[Columns * Rows];
    private readonly Vector3[] _previous = new Vector3[Columns * Rows];
    private readonly VertexPositionNormalTexture[] _vertices = new VertexPositionNormalTexture[Columns * Rows];
    private bool _initialized;

    public MeshData Mesh { get; }

    public Cape(GraphicsDevice device)
    {
        var indices = new List<int>((Columns - 1) * (Rows - 1) * 6);
        for (int y = 0; y < Rows - 1; y++)
        {
            for (int x = 0; x < Columns - 1; x++)
            {
                int i = y * Columns + x;
                indices.AddRange([i, i + 1, i + Columns, i + Columns, i + 1, i + Columns + 1]);
            }
        }
        Mesh = new MeshData(device, _vertices, [.. indices], dynamic: true);
    }

    public void Simulate(float dt, Matrix upperBody, Matrix root, Vector3 anchor, float width, float length, float time)
    {
        Vector3 back = Vector3.Normalize(Vector3.TransformNormal(Vector3.Forward, root));
        Vector3 side = Vector3.Normalize(Vector3.TransformNormal(Vector3.Right, root));
        Vector3 origin = root.Translation;
        float segment = length / (Rows - 1);

        Vector3 Pin(int x) => Vector3.Transform(anchor + new Vector3((x / (float)(Columns - 1) - 0.5f) * width, 0f, 0f), upperBody);

        if (!_initialized || Vector3.DistanceSquared(_position[Columns / 2], Pin(Columns / 2)) > 9f)
        {
            _initialized = true;
            for (int y = 0; y < Rows; y++)
            {
                for (int x = 0; x < Columns; x++)
                {
                    int i = y * Columns + x;
                    _position[i] = _previous[i] = Pin(x) + Vector3.Down * (segment * y) + back * (0.03f * y);
                }
            }
        }

        if (dt > 0f)
        {
            float step = dt * dt;
            for (int i = Columns; i < _position.Length; i++)
            {
                int column = i % Columns, row = i / Columns;
                Vector3 velocity = (_position[i] - _previous[i]) * 0.93f;
                float gust = MathF.Sin(time * 3.1f + column * 0.9f + row * 0.55f) * 1.6f + 1.8f;
                _previous[i] = _position[i];
                _position[i] += velocity + (Vector3.Down * 15f + back * gust) * step;
            }
        }

        for (int x = 0; x < Columns; x++) _position[x] = Pin(x);

        for (int iteration = 0; iteration < 5; iteration++)
        {
            for (int y = 0; y < Rows; y++)
            {
                // The cape flares wider toward the hem.
                float spacing = width * (1f + y / (float)Rows * 0.55f) / (Columns - 1);
                for (int x = 0; x < Columns; x++)
                {
                    int i = y * Columns + x;
                    if (y > 0) Constrain(i - Columns, i, segment, pinnedA: y == 1);
                    if (x > 0 && y > 0) Constrain(i - 1, i, spacing, pinnedA: false);
                }
            }

            for (int i = Columns; i < _position.Length; i++)
            {
                // Keep the cloth behind the body and above the ground.
                Vector3 offset = _position[i] - origin;
                float depth = Vector3.Dot(offset, back);
                float lateral = Vector3.Dot(offset, side);
                float needed = 0.27f - lateral * lateral * 0.35f;
                if (depth < needed) _position[i] += back * (needed - depth);
                if (_position[i].Y < origin.Y + 0.12f) _position[i].Y = origin.Y + 0.12f;
            }
        }

        for (int y = 0; y < Rows; y++)
        {
            for (int x = 0; x < Columns; x++)
            {
                int i = y * Columns + x;
                Vector3 across = _position[y * Columns + Math.Min(x + 1, Columns - 1)] - _position[y * Columns + Math.Max(x - 1, 0)];
                Vector3 down = _position[Math.Min(y + 1, Rows - 1) * Columns + x] - _position[Math.Max(y - 1, 0) * Columns + x];
                Vector3 normal = Vector3.Cross(down, across);
                if (normal.LengthSquared() > 1e-8f) normal.Normalize();
                if (Vector3.Dot(normal, back) < 0f) normal = -normal;
                _vertices[i] = new VertexPositionNormalTexture(_position[i], normal, new Vector2(x / (float)(Columns - 1), y / (float)(Rows - 1) * 1.6f));
            }
        }
        Mesh.Update(_vertices);
    }

    private void Constrain(int a, int b, float rest, bool pinnedA)
    {
        Vector3 delta = _position[b] - _position[a];
        float distance = delta.Length();
        if (distance < 1e-5f) return;
        Vector3 correction = delta * ((distance - rest) / distance);
        if (pinnedA)
        {
            _position[b] -= correction;
        }
        else
        {
            _position[a] += correction * 0.5f;
            _position[b] -= correction * 0.5f;
        }
    }

    public void Dispose() => Mesh.Dispose();
}

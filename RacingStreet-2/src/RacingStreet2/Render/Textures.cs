using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RacingStreet2.Core;

namespace RacingStreet2.Render;

public record SurfaceMaps(Texture2D Albedo, Texture2D Normal);

/// <summary>Every surface texture is synthesised here at start-up, with full mip chains.</summary>
public static class Textures
{
    public delegate (Vector3 color, float rough, float height) Surface(float u, float v);

    public static SurfaceMaps Make(GraphicsDevice device, int size, float bump, Surface surface)
    {
        var albedo = new Color[size * size];
        var height = new float[size * size];
        Parallel.For(0, size, y =>
        {
            for (int x = 0; x < size; x++)
            {
                var (c, rough, h) = surface((x + 0.5f) / size, (y + 0.5f) / size);
                albedo[y * size + x] = new Color(c.X, c.Y, c.Z, rough);
                height[y * size + x] = h;
            }
        });
        var normal = new Color[size * size];
        Parallel.For(0, size, y =>
        {
            for (int x = 0; x < size; x++)
            {
                float dx = height[y * size + Maths.Mod(x + 1, size)] - height[y * size + Maths.Mod(x - 1, size)];
                float dy = height[Maths.Mod(y + 1, size) * size + x] - height[Maths.Mod(y - 1, size) * size + x];
                var n = Vector3.Normalize(new Vector3(-dx * bump, -dy * bump, 1));
                normal[y * size + x] = new Color(n.X * 0.5f + 0.5f, n.Y * 0.5f + 0.5f, n.Z * 0.5f + 0.5f);
            }
        });
        return new SurfaceMaps(Upload(device, albedo, size), Upload(device, normal, size));
    }

    public static Texture2D Upload(GraphicsDevice device, Color[] data, int size)
    {
        var texture = new Texture2D(device, size, size, true, SurfaceFormat.Color);
        int level = 0;
        while (true)
        {
            texture.SetData(level, null, data, 0, data.Length);
            if (size == 1) return texture;
            int half = size / 2;
            var next = new Color[half * half];
            for (int y = 0; y < half; y++)
                for (int x = 0; x < half; x++)
                {
                    var a = data[y * 2 * size + x * 2].ToVector4();
                    var b = data[y * 2 * size + x * 2 + 1].ToVector4();
                    var c = data[(y * 2 + 1) * size + x * 2].ToVector4();
                    var d = data[(y * 2 + 1) * size + x * 2 + 1].ToVector4();
                    next[y * half + x] = new Color((a + b + c + d) * 0.25f);
                }
            data = next;
            size = half;
            level++;
        }
    }

    private static Vector3 Grey(float v) => new(v);

    public static SurfaceMaps Flat(GraphicsDevice device) => Make(device, 4, 0, (_, _) => (Vector3.One, 1f, 0f));

    public static SurfaceMaps Asphalt(GraphicsDevice device) => Make(device, 512, 3.2f, (u, v) =>
    {
        float grain = Maths.TileFbm(u, v, 160, 2, 3);
        float stone = Maths.TileNoise(u * 220, v * 220, 220, 9);
        float blotch = Maths.TileFbm(u, v, 6, 4, 5);
        float c = 0.17f + (blotch - 0.5f) * 0.09f + (stone > 0.78f ? 0.09f : 0f) + (grain - 0.5f) * 0.08f;
        return (new Vector3(c, c, c * 1.03f), 0.82f - (stone > 0.78f ? 0.15f : 0f), grain * 0.6f + stone * 0.4f);
    });

    /// <summary>Red brick in running bond; covers 2.4 x 2.4 metres.</summary>
    public static SurfaceMaps Brick(GraphicsDevice device) => Make(device, 512, 2.5f, (u, v) =>
    {
        const int rows = 32, cols = 11;
        float ry = v * rows;
        int row = (int)ry;
        float rx = u * cols + (row % 2) * 0.5f;
        int col = Maths.Mod((int)MathF.Floor(rx), cols);
        float fx = rx - MathF.Floor(rx), fy = ry - row;
        bool mortar = fy < 0.14f || fx < 0.05f;
        float tone = Maths.Hash(col, row, 11);
        float grain = Maths.TileFbm(u, v, 90, 3, 17);
        float soot = Maths.TileFbm(u, v, 3, 4, 23);
        var c = mortar ? Grey(0.62f + grain * 0.14f) : new Vector3(0.82f, 0.62f, 0.54f) * (0.72f + tone * 0.36f + (grain - 0.5f) * 0.25f);
        return (c * (0.86f + soot * 0.28f), mortar ? 0.95f : 0.8f, mortar ? 0f : 0.7f + grain * 0.3f);
    });

    /// <summary>Dressed stone blocks, tinted by the mesh colour (limestone, granite, marble).</summary>
    public static SurfaceMaps Stone(GraphicsDevice device) => Make(device, 512, 2f, (u, v) =>
    {
        const int rows = 6, cols = 3;
        float ry = v * rows;
        int row = (int)ry;
        float rx = u * cols + (row % 2) * 0.5f;
        float fx = rx - MathF.Floor(rx), fy = ry - row;
        bool joint = fy < 0.025f || fx < 0.012f;
        float tone = Maths.Hash(Maths.Mod((int)MathF.Floor(rx), cols), row, 41);
        float speck = Maths.TileNoise(u * 180, v * 180, 180, 43);
        float vein = Maths.TileFbm(u, v, 5, 5, 47);
        float c = joint ? 0.6f : 0.86f + tone * 0.1f + (speck - 0.5f) * 0.14f + (vein - 0.5f) * 0.18f;
        return (Grey(c), 0.7f, joint ? 0f : 0.8f + speck * 0.2f);
    });

    public static SurfaceMaps Concrete(GraphicsDevice device) => Make(device, 256, 1.5f, (u, v) =>
    {
        float n = Maths.TileFbm(u, v, 8, 5, 51), s = Maths.TileNoise(u * 96, v * 96, 96, 53);
        float c = 0.74f + (n - 0.5f) * 0.4f + (s - 0.5f) * 0.1f;
        return (Grey(c), 0.86f, n * 0.5f + s * 0.5f);
    });

    /// <summary>Sidewalk paving slabs; covers 3 x 3 metres.</summary>
    public static SurfaceMaps Sidewalk(GraphicsDevice device) => Make(device, 512, 2f, (u, v) =>
    {
        float fx = u * 2 % 1, fy = v * 2 % 1;
        bool joint = fx < 0.015f || fy < 0.015f;
        float n = Maths.TileFbm(u, v, 10, 5, 57), s = Maths.TileNoise(u * 150, v * 150, 150, 59);
        float tone = Maths.Hash((int)(u * 2), (int)(v * 2), 61);
        float c = joint ? 0.2f : 0.40f + tone * 0.07f + (n - 0.5f) * 0.2f + (s - 0.5f) * 0.09f;
        return (new Vector3(c, c * 0.98f, c * 0.95f), 0.85f, joint ? 0f : 1f + s * 0.25f);
    });

    public static SurfaceMaps Grass(GraphicsDevice device) => Make(device, 512, 3f, (u, v) =>
    {
        float n = Maths.TileFbm(u, v, 9, 4, 67), blade = Maths.TileNoise(u * 200, v * 200, 200, 71);
        var c = Vector3.Lerp(new Vector3(0.13f, 0.22f, 0.06f), new Vector3(0.34f, 0.42f, 0.14f), Math.Clamp(n * 1.6f - 0.3f + (blade - 0.5f) * 0.7f, 0, 1));
        return (c, 0.95f, blade);
    });

    /// <summary>Roof gravel and shingles.</summary>
    public static SurfaceMaps Roof(GraphicsDevice device) => Make(device, 256, 2.5f, (u, v) =>
    {
        float row = v * 14;
        float course = row - MathF.Floor(row);
        float s = Maths.TileNoise(u * 120, v * 120, 120, 73), n = Maths.TileFbm(u, v, 5, 4, 79);
        float tab = Maths.Hash(Maths.Mod((int)(u * 20 + (int)row % 2 * 0.5f), 20), (int)row, 83);
        float c = 0.55f + (s - 0.5f) * 0.35f + (n - 0.5f) * 0.3f + (tab - 0.5f) * 0.2f - (course < 0.12f ? 0.2f : 0f);
        return (Grey(c), 0.9f, course * 0.7f + s * 0.3f);
    });

    public static SurfaceMaps Bark(GraphicsDevice device) => Make(device, 256, 4f, (u, v) =>
    {
        float n = Maths.TileFbm(u * 3 % 1, v, 8, 4, 89);
        float ridge = 1 - MathF.Abs(Maths.TileNoise(u * 18, v * 4, 18, 97) - 0.5f) * 2;
        return (new Vector3(0.30f, 0.23f, 0.17f) * (0.5f + n * 0.7f + ridge * 0.25f), 0.95f, ridge + n);
    });

    /// <summary>A clump of leaves with an alpha cut-out (alpha is coverage, not roughness).</summary>
    public static Texture2D Leaves(GraphicsDevice device)
    {
        const int size = 256;
        var data = new Color[size * size];
        var fill = new Color(62, 92, 30, 0);
        Array.Fill(data, fill);
        var rng = new Random(5);
        for (int leaf = 0; leaf < 420; leaf++)
        {
            float a = (float)rng.NextDouble() * MathHelper.TwoPi, r = MathF.Sqrt((float)rng.NextDouble()) * size * 0.44f;
            float cx = size / 2 + MathF.Cos(a) * r, cy = size / 2 + MathF.Sin(a) * r;
            float rot = (float)rng.NextDouble() * MathHelper.TwoPi, len = 8 + (float)rng.NextDouble() * 8, wid = len * 0.48f;
            float tone = 0.65f + (float)rng.NextDouble() * 0.7f, yellow = (float)rng.NextDouble();
            float cos = MathF.Cos(rot), sin = MathF.Sin(rot);
            for (int y = (int)(cy - len); y <= cy + len; y++)
                for (int x = (int)(cx - len); x <= cx + len; x++)
                {
                    if (x < 0 || y < 0 || x >= size || y >= size) continue;
                    float lx = (x - cx) * cos + (y - cy) * sin, ly = -(x - cx) * sin + (y - cy) * cos;
                    float e = lx * lx / (len * len) + ly * ly / (wid * wid);
                    if (e > 1) continue;
                    float vein = MathF.Abs(ly) < 0.8f ? 1.2f : 1f;
                    data[y * size + x] = new Color(
                        (int)((38 + yellow * 34) * tone * vein), (int)((70 + yellow * 20) * tone * vein), (int)(24 * tone), 255);
                }
        }
        return Upload(device, data, size);
    }

    /// <summary>Soft round particle, or a harder-edged puff when <paramref name="noisy"/>.</summary>
    public static Texture2D Dot(GraphicsDevice device, bool noisy)
    {
        const int size = 128;
        var data = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                float d = MathF.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 2;
                float a = Math.Clamp(1 - d, 0, 1);
                a *= noisy ? Math.Clamp(Maths.TileFbm(u, v, 5, 4, 101) * 2.2f - 0.45f, 0, 1) : a;
                data[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        return Upload(device, data, size);
    }
}

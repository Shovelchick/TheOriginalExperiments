using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SurviveThis;

/// <summary>Generated "Fancy mode" art: lit sphere sprites, a textured ground, soft shadows.</summary>
public static class FancyArt
{
    private static GraphicsDevice _gd = null!;
    private static readonly Dictionary<uint, Texture2D> Balls = [];
    public static Texture2D Ground = null!;
    public const int GroundSize = 512;

    public static void Load(GraphicsDevice gd)
    {
        _gd = gd;
        Ground = BuildGround(gd);
    }

    /// <summary>A 128px sphere lit from the upper left with specular highlight and a cool rim light, cached per colour.</summary>
    public static Texture2D Ball(Color baseColor)
    {
        if (Balls.TryGetValue(baseColor.PackedValue, out var cached)) return cached;
        const int S = 128;
        var data = new Color[S * S];
        Vector3 l = Vector3.Normalize(new Vector3(-0.45f, -0.65f, 0.62f));
        Vector3 h = Vector3.Normalize(l + Vector3.UnitZ);
        Vector3 rimDir = Vector3.Normalize(new Vector3(0.75f, 0.55f, 0.15f));
        Vector3 bc = baseColor.ToVector3();
        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float nx = (x + 0.5f - S / 2f) / (S / 2f), ny = (y + 0.5f - S / 2f) / (S / 2f);
                float r2 = nx * nx + ny * ny;
                float r = MathF.Sqrt(r2);
                float alpha = Math.Clamp((1f - r) * 64f * 0.5f + 0.5f, 0f, 1f);
                if (alpha <= 0f) continue;
                float nz = MathF.Sqrt(MathF.Max(0f, 1f - r2));
                var n = new Vector3(nx, ny, nz);
                float diff = MathF.Max(0f, Vector3.Dot(n, l));
                float spec = MathF.Pow(MathF.Max(0f, Vector3.Dot(n, h)), 36f) * 0.55f;
                float rim = MathF.Pow(MathF.Max(0f, Vector3.Dot(n, rimDir)), 2f) * 0.32f;
                float ao = MathHelper.Lerp(0.5f, 1f, MathF.Sqrt(nz));
                Vector3 c = bc * (0.2f + 0.95f * diff) * ao + new Vector3(spec) + new Vector3(0.25f, 0.45f, 0.8f) * rim;
                c = Vector3.Clamp(c, Vector3.Zero, Vector3.One) * alpha;
                data[y * S + x] = new Color(c.X, c.Y, c.Z, alpha);
            }
        }
        var tex = new Texture2D(_gd, S, S);
        tex.SetData(data);
        Balls[baseColor.PackedValue] = tex;
        return tex;
    }

    // ---------------------------------------------------------------- ground

    private static float Lattice(int x, int y, int period, int seed)
    {
        x = ((x % period) + period) % period;
        y = ((y % period) + period) % period;
        uint h = (uint)(x * 374761393 + y * 668265263 + seed * 2246822519u);
        h = (h ^ (h >> 13)) * 1274126177u;
        return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
    }

    /// <summary>Tileable value noise: <paramref name="period"/> lattice cells across the texture.</summary>
    private static float Noise(float u, float v, int period, int seed)
    {
        float x = u * period, y = v * period;
        int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
        float fx = x - ix, fy = y - iy;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        float a = Lattice(ix, iy, period, seed), b = Lattice(ix + 1, iy, period, seed);
        float c = Lattice(ix, iy + 1, period, seed), d = Lattice(ix + 1, iy + 1, period, seed);
        return MathHelper.Lerp(MathHelper.Lerp(a, b, fx), MathHelper.Lerp(c, d, fx), fy);
    }

    private static Texture2D BuildGround(GraphicsDevice gd)
    {
        const int S = GroundSize;
        var height = new float[S * S];
        var moss = new float[S * S];
        var rng = new Random(7);
        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float u = x / (float)S, v = y / (float)S;
                height[y * S + x] = Noise(u, v, 8, 1) * 0.45f + Noise(u, v, 16, 2) * 0.28f + Noise(u, v, 32, 3) * 0.17f + Noise(u, v, 64, 4) * 0.10f;
                moss[y * S + x] = Noise(u, v, 6, 11) * 0.6f + Noise(u, v, 24, 12) * 0.4f;
            }
        }
        var data = new Color[S * S];
        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                int i = y * S + x;
                float hgt = height[i];
                float hx = height[y * S + (x + 1) % S] - height[y * S + (x + S - 1) % S];
                float hy = height[((y + 1) % S) * S + x] - height[((y + S - 1) % S) * S + x];
                float shade = 1f + (-hx - hy) * 5.5f;
                var soil = Vector3.Lerp(new Vector3(0.12f, 0.105f, 0.115f), new Vector3(0.25f, 0.26f, 0.29f), Math.Clamp((hgt - 0.3f) * 2.4f, 0f, 1f));
                float m = Math.Clamp((moss[i] - 0.56f) * 6f, 0f, 1f);
                soil = Vector3.Lerp(soil, new Vector3(0.09f, 0.19f, 0.12f), m * 0.85f);
                // Ridged cracks.
                float crack = MathF.Abs(Noise(x / (float)S, y / (float)S, 10, 21) - 0.5f);
                if (crack < 0.004f) soil *= 0.8f;
                float grain = 1f + (rng.NextSingle() - 0.5f) * 0.16f;
                soil *= shade * grain;
                soil = Vector3.Clamp(soil, Vector3.Zero, Vector3.One);
                data[i] = new Color(soil.X, soil.Y, soil.Z, 1f);
            }
        }
        var tex = new Texture2D(gd, S, S);
        tex.SetData(data);
        return tex;
    }
}

public static class FancyGfx
{
    public static void Ball(this SpriteBatch sb, Vector2 p, float rx, float ry, Color baseColor, float alpha = 1f, float rot = 0f) =>
        sb.Draw(FancyArt.Ball(baseColor), p, null, Color.White * alpha, rot, Art.CircleOrigin, new Vector2(rx / 64f, ry / 64f), SpriteEffects.None, 0f);

    public static void Ball(this SpriteBatch sb, Vector2 p, float r, Color baseColor, float alpha = 1f) => sb.Ball(p, r, r, baseColor, alpha);

    /// <summary>Soft contact shadow on the ground.</summary>
    public static void SoftShadow(this SpriteBatch sb, Vector2 p, float rx, float ry, float strength = 0.55f) =>
        sb.Draw(Art.Glow, p, null, Color.Black * strength, 0f, Art.CircleOrigin, new Vector2(rx / 64f, ry / 64f), SpriteEffects.None, 0f);
}

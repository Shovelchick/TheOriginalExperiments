using Microsoft.Xna.Framework;

namespace RacingStreet2.Core;

public static class Maths
{
    public static float Smooth(float a, float b, float v)
    {
        float t = Math.Clamp((v - a) / (b - a), 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    public static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            return (h ^ (h >> 16)) / (float)uint.MaxValue;
        }
    }

    /// <summary>Value noise that repeats every <paramref name="period"/> cells.</summary>
    public static float TileNoise(float x, float y, int period, int seed)
    {
        int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y);
        float fx = x - xi, fy = y - yi;
        fx = fx * fx * (3 - 2 * fx);
        fy = fy * fy * (3 - 2 * fy);
        int x0 = Mod(xi, period), x1 = Mod(xi + 1, period), y0 = Mod(yi, period), y1 = Mod(yi + 1, period);
        float a = Hash(x0, y0, seed), b = Hash(x1, y0, seed), c = Hash(x0, y1, seed), d = Hash(x1, y1, seed);
        return MathHelper.Lerp(MathHelper.Lerp(a, b, fx), MathHelper.Lerp(c, d, fx), fy);
    }

    /// <summary>Tiling fractal noise over u, v in 0..1.</summary>
    public static float TileFbm(float u, float v, int cells, int octaves, int seed)
    {
        float sum = 0, amp = 0.5f, norm = 0;
        for (int o = 0; o < octaves; o++)
        {
            sum += amp * TileNoise(u * cells, v * cells, cells, seed + o * 31);
            norm += amp;
            amp *= 0.5f;
            cells *= 2;
        }
        return sum / norm;
    }

    public static int Mod(int a, int m) => ((a % m) + m) % m;

    public static int StableHash(string s)
    {
        unchecked
        {
            int h = 17;
            foreach (char c in s) h = h * 31 + c;
            return h;
        }
    }

    public static Vector3 Flat(Vector2 p, float y) => new(p.X, y, p.Y);

    public static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

    public static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
    {
        var ab = b - a;
        float t = Math.Clamp(Vector2.Dot(p - a, ab) / Math.Max(ab.LengthSquared(), 1e-6f), 0f, 1f);
        return Vector2.Distance(p, a + ab * t);
    }

    public static bool Inside(Vector2 p, Vector2[] poly)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            var a = poly[i];
            var b = poly[j];
            if ((a.Y > p.Y) != (b.Y > p.Y) && p.X < (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y) + a.X) inside = !inside;
        }
        return inside;
    }

    public static float SignedArea(IReadOnlyList<Vector2> poly)
    {
        float area = 0;
        for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++) area += Cross(poly[j], poly[i]);
        return area * 0.5f;
    }

    /// <summary>
    /// Turns a camera target toward the subject when a sharp bend would leave the subject more than
    /// <paramref name="limit"/> radians off the view axis, measured over the ground.
    /// </summary>
    public static Vector3 KeepInView(Vector3 eye, Vector3 subject, Vector3 target, float limit)
    {
        var to = target - eye;
        var car = subject - eye;
        float angle = MathHelper.WrapAngle(MathF.Atan2(to.Z, to.X) - MathF.Atan2(car.Z, car.X));
        float excess = angle - Math.Clamp(angle, -limit, limit);
        return eye + Vector3.Transform(to, Matrix.CreateRotationY(excess));
    }

    /// <summary>Ear-clipping triangulation of a simple polygon; returns vertex indices.</summary>
    public static List<int> Triangulate(Vector2[] poly)
    {
        var result = new List<int>();
        var idx = Enumerable.Range(0, poly.Length).ToList();
        if (SignedArea(poly) < 0) idx.Reverse();
        int guard = poly.Length * poly.Length;
        int i = 0;
        while (idx.Count > 3 && guard-- > 0)
        {
            int n = idx.Count;
            int ia = idx[(i + n - 1) % n], ib = idx[i % n], ic = idx[(i + 1) % n];
            Vector2 a = poly[ia], b = poly[ib], c = poly[ic];
            bool ear = Cross(b - a, c - b) > 0;
            for (int k = 0; ear && k < n; k++)
            {
                int ip = idx[k];
                if (ip == ia || ip == ib || ip == ic) continue;
                var p = poly[ip];
                if (Cross(b - a, p - a) >= 0 && Cross(c - b, p - b) >= 0 && Cross(a - c, p - c) >= 0) ear = false;
            }
            if (ear)
            {
                result.Add(ia); result.Add(ib); result.Add(ic);
                idx.RemoveAt(i % n);
            }
            else i++;
            if (i >= idx.Count) i = 0;
        }
        if (idx.Count == 3) result.AddRange(idx);
        return result;
    }
}

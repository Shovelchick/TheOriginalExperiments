using Microsoft.Xna.Framework;
using BrinewickLamp.Engine;

namespace BrinewickLamp.Fancy;

/// <summary>What a stretch of picture is made of; decides which procedural texture it receives.</summary>
public enum Mat { Dark, Air, Water, Sand, Wood, Roof, Stone, Grass, Glow, Metal, Paint, Skin, Glass, Cloth }

/// <summary>What kind of picture is being stylized.</summary>
public enum Kind
{
    /// <summary>An opaque scene backdrop: dither is removed, vignette and grading are applied.</summary>
    Scene,

    /// <summary>A person: transparent background, smooth silhouette, cloth and skin materials.</summary>
    Person,

    /// <summary>An animal with a fur-like coat.</summary>
    Animal,

    /// <summary>A small object (inventory icon): transparent background, materials from the palette.</summary>
    Object,
}

/// <summary>
/// Turns the game's 320x200 pixel-art layouts into 4x resolution textured images. Each region of the layout is
/// classified into a material (stone, wood, water, sand...), the dithering is smoothed away, and every material is
/// given its own procedural texture, relief lighting, ambient shading and bloom. The result is what Fancy mode shows;
/// the output is written to PNG files once (see <c>--genfancy</c>) so the game itself only ever loads images.
/// </summary>
public static class Stylizer
{
    /// <summary>Resolution multiplier between the layout and the finished image.</summary>
    public const int K = 4;

    private static readonly (Color C, Mat M)[] Table =
    [
        (P.Ink, Mat.Dark), (P.UiBg, Mat.Dark),
        (P.Navy, Mat.Air), (P.Indigo, Mat.Air), (P.Slate, Mat.Air), (P.Dusk, Mat.Air), (P.Haze, Mat.Air), (P.Pink, Mat.Air), (P.Peach, Mat.Air), (P.Fog, Mat.Air),
        // Twilight passes close to the masonry palette between the sky stops.
        (Color.Lerp(P.Dusk, P.Pink, 0.25f), Mat.Air),
        (Color.Lerp(P.Dusk, P.Pink, 0.33f), Mat.Air),
        (Color.Lerp(P.Dusk, P.Pink, 0.40f), Mat.Air),
        (Color.Lerp(P.Dusk, P.Pink, 0.50f), Mat.Air),
        (Color.Lerp(P.Dusk, P.Pink, 0.75f), Mat.Air),
        (P.Sea, Mat.Water), (P.SeaDeep, Mat.Water), (P.Teal, Mat.Water), (P.Foam, Mat.Water),
        (P.Sand, Mat.Sand), (P.SandDark, Mat.Sand), (P.SandLight, Mat.Sand),
        (P.Wood, Mat.Wood), (P.WoodDark, Mat.Wood), (P.WoodLight, Mat.Wood),
        (P.Roof, Mat.Roof), (P.RoofDark, Mat.Roof),
        (P.Stone, Mat.Stone), (P.StoneDark, Mat.Stone), (P.StoneLight, Mat.Stone), (P.Cobble, Mat.Stone),
        (P.Grass, Mat.Grass), (P.GrassDark, Mat.Grass), (P.GrassLight, Mat.Grass),
        (P.Lamp, Mat.Glow), (P.Amber, Mat.Glow), (P.Ember, Mat.Glow),
        (P.Brass, Mat.Metal), (P.BrassDark, Mat.Metal),
        (P.White, Mat.Paint), (P.Red, Mat.Paint), (P.Yellow, Mat.Paint),
        (P.Skin, Mat.Skin), (P.Glass, Mat.Glass),
    ];

    private const int MatCount = 14;

    /// <summary>Creates the 4x textured version of <paramref name="lo"/>.</summary>
    public static Canvas Stylize(Canvas lo, Kind kind, int seed)
    {
        int w = lo.W, h = lo.H, hw = w * K, hh = h * K;
        bool sprite = kind != Kind.Scene;

        // 1. remove dithering (scenes only) and classify every layout pixel.
        var den = sprite ? lo.Px : Denoise(lo);
        var mat = new Mat[w * h];
        for (int i = 0; i < mat.Length; i++) mat[i] = Classify(den[i], kind);

        // 2. smooth colour + material-weighted texture at full resolution.
        var r = new float[hw * hh]; var g = new float[hw * hh]; var b = new float[hw * hh];
        var a = new float[hw * hh]; var ht = new float[hw * hh]; var glow = new float[hw * hh];
        Parallel.For(0, hh, y =>
        {
            Span<float> mw = stackalloc float[MatCount];
            float v = (y + 0.5f) / K - 0.5f;
            int y0 = (int)MathF.Floor(v);
            float fy = v - y0;
            for (int x = 0; x < hw; x++)
            {
                float u = (x + 0.5f) / K - 0.5f;
                int x0 = (int)MathF.Floor(u);
                float fx = u - x0;
                Sample(den, w, h, u, v, sprite, out float cr, out float cg, out float cb, out float ca);
                int idx = y * hw + x;
                a[idx] = ca;
                if (ca < 0.003f) continue;

                mw.Clear();
                for (int dy = 0; dy < 2; dy++)
                    for (int dx = 0; dx < 2; dx++)
                    {
                        int sx = Math.Clamp(x0 + dx, 0, w - 1), sy = Math.Clamp(y0 + dy, 0, h - 1);
                        if (sprite && den[sy * w + sx].A == 0) continue;
                        mw[(int)mat[sy * w + sx]] += (dx == 0 ? 1 - fx : fx) * (dy == 0 ? 1 - fy : fy);
                    }
                float tot = 0;
                for (int m = 0; m < MatCount; m++) tot += mw[m];
                float d = 0, hgt = 0, gl = 0;
                if (tot > 0)
                    for (int m = 0; m < MatCount; m++)
                    {
                        if (mw[m] <= 0) continue;
                        Texture((Mat)m, x, y, seed, out float td, out float th);
                        float wgt = mw[m] / tot;
                        d += td * wgt; hgt += th * wgt;
                        if (m == (int)Mat.Glow) gl = wgt;
                    }
                float tint = kind == Kind.Scene ? 1f : 0.8f;
                r[idx] = cr * (1 + d * tint); g[idx] = cg * (1 + d * tint); b[idx] = cb * (1 + d * tint);
                ht[idx] = hgt; glow[idx] = gl;
            }
        });

        // 3. relief lighting from material height plus layout brightness, and ambient occlusion.
        var lum = new float[hw * hh];
        for (int i = 0; i < lum.Length; i++) lum[i] = (0.3f * r[i] + 0.59f * g[i] + 0.11f * b[i]) / 255f;
        var lumSoft = Blur(lum, hw, hh, kind == Kind.Scene ? 3 : 2, 2);
        var lumWide = Blur(lum, hw, hh, kind == Kind.Scene ? 12 : 5, 2);
        for (int i = 0; i < ht.Length; i++) ht[i] += lumSoft[i] * (kind == Kind.Scene ? 2.2f : 3.2f);
        var hsoft = Blur(ht, hw, hh, 1, 1);

        var glowLayer = new float[hw * hh];
        for (int i = 0; i < glowLayer.Length; i++) glowLayer[i] = glow[i] * lum[i];
        var bloom = Blur(glowLayer, hw, hh, 14, 3);
        var bloomWide = Blur(glowLayer, hw, hh, 40, 3);

        if (sprite) a = Blur(a, hw, hh, 5, 2);
        var o = new Canvas(hw, hh);
        Parallel.For(0, hh, y =>
        {
            for (int x = 0; x < hw; x++)
            {
                int i = y * hw + x;
                if (a[i] < 0.003f) continue;
                int xl = Math.Max(0, x - 2), xr = Math.Min(hw - 1, x + 2), yu = Math.Max(0, y - 2), yd = Math.Min(hh - 1, y + 2);
                float gx = hsoft[y * hw + xr] - hsoft[y * hw + xl];
                float gy = hsoft[yd * hw + x] - hsoft[yu * hw + x];
                float lit = -(gx * -0.62f + gy * -0.78f) * 1.6f;
                float shade = 1f + Math.Clamp(lit, -0.38f, 0.38f);
                float ao = Math.Clamp((lum[i] - lumWide[i]) * 1.6f, -0.3f, 0.12f);
                shade += ao;

                float cr = r[i] * shade, cg = g[i] * shade, cb = b[i] * shade;
                float bl = bloom[i] * 0.9f + bloomWide[i] * 0.7f;
                cr += 255 * bl * 1.0f; cg += 255 * bl * 0.78f; cb += 255 * bl * 0.38f;

                if (kind == Kind.Scene)
                {
                    float vx = (x / (float)hw - 0.5f) * 2, vy = (y / (float)hh - 0.5f) * 2;
                    float vig = 1f - 0.22f * (vx * vx * 0.7f + vy * vy * 0.9f);
                    cr *= vig; cg *= vig; cb *= vig;
                }
                // cool shadows, warm highlights
                float l2 = (0.3f * cr + 0.59f * cg + 0.11f * cb) / 255f;
                float warm = (l2 - 0.45f) * 14f;
                cr += warm; cb -= warm * 0.6f;
                float grain = (Hash(x, y, seed + 9) - 0.5f) * (sprite ? 5f : 7f);
                cr += grain; cg += grain; cb += grain;

                byte al = (byte)Math.Clamp((int)MathF.Round(Smooth(a[i]) * 255), 0, 255);
                o.Px[i] = new Color(ToByte(cr), ToByte(cg), ToByte(cb), kind == Kind.Scene ? (byte)255 : al);
            }
        });
        return o;
    }

    private static byte ToByte(float v) => (byte)Math.Clamp((int)MathF.Round(v), 0, 255);

    private static float Smooth(float a)
    {
        float t = Math.Clamp((a - 0.32f) / 0.36f, 0, 1);
        return t * t * (3 - 2 * t);
    }

    // ---- classification --------------------------------------------------------------------

    private static Mat Classify(Color c, Kind kind)
    {
        if (kind == Kind.Person || kind == Kind.Animal)
        {
            if (c.A == 0) return Mat.Dark;
            float lumin = (0.3f * c.R + 0.59f * c.G + 0.11f * c.B) / 255f;
            if (lumin < 0.1f) return Mat.Dark;
            if (kind == Kind.Animal) return Mat.Grass;
            bool skin = c.R > c.G && c.G > c.B && c.R - c.B > 40 && c.R - c.B < 130 && lumin > 0.52f && c.R > 200;
            return skin ? Mat.Skin : Mat.Cloth;
        }
        int best = 0, bestD = int.MaxValue;
        for (int i = 0; i < Table.Length; i++)
        {
            int dr = c.R - Table[i].C.R, dg = c.G - Table[i].C.G, db = c.B - Table[i].C.B;
            int d = dr * dr * 3 + dg * dg * 4 + db * db * 2;
            if (d < bestD) { bestD = d; best = i; }
        }
        return Table[best].M;
    }

    // ---- smooth sampling -------------------------------------------------------------------

    private static Color[] Denoise(Canvas lo)
    {
        int w = lo.W, h = lo.H;
        var res = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var c = lo.Px[y * w + x];
                float sr = 0, sg = 0, sb = 0, sw = 0;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        var n = lo.Get(x + dx, y + dy);
                        if (n.A == 0) n = c;
                        float dist = (n.R - c.R) * (n.R - c.R) + (n.G - c.G) * (n.G - c.G) + (n.B - c.B) * (n.B - c.B);
                        float wt = MathF.Exp(-dist / (2 * 55f * 55f)) * (dx == 0 && dy == 0 ? 1.4f : 1f);
                        sr += n.R * wt; sg += n.G * wt; sb += n.B * wt; sw += wt;
                    }
                res[y * w + x] = new Color((byte)(sr / sw), (byte)(sg / sw), (byte)(sb / sw), (byte)255);
            }
        return res;
    }

    private static float Mitchell(float t)
    {
        t = MathF.Abs(t);
        const float B = 1f / 3f, C = 1f / 3f;
        if (t < 1) return ((12 - 9 * B - 6 * C) * t * t * t + (-18 + 12 * B + 6 * C) * t * t + (6 - 2 * B)) / 6f;
        if (t < 2) return ((-B - 6 * C) * t * t * t + (6 * B + 30 * C) * t * t + (-12 * B - 48 * C) * t + (8 * B + 24 * C)) / 6f;
        return 0;
    }

    private static void Sample(Color[] src, int w, int h, float u, float v, bool premult, out float r, out float g, out float b, out float a)
    {
        int x0 = (int)MathF.Floor(u), y0 = (int)MathF.Floor(v);
        float sr = 0, sg = 0, sb = 0, sa = 0, sw = 0;
        for (int dy = -1; dy <= 2; dy++)
        {
            float wy = Mitchell(v - (y0 + dy));
            int yy = Math.Clamp(y0 + dy, 0, h - 1);
            for (int dx = -1; dx <= 2; dx++)
            {
                float wgt = wy * Mitchell(u - (x0 + dx));
                int xx = Math.Clamp(x0 + dx, 0, w - 1);
                var c = src[yy * w + xx];
                float al = premult ? c.A / 255f : 1f;
                sr += c.R * al * wgt; sg += c.G * al * wgt; sb += c.B * al * wgt; sa += al * wgt; sw += wgt;
            }
        }
        a = Math.Clamp(sa / sw, 0, 1);
        if (premult && sa > 0.002f) { r = Math.Clamp(sr / sa, 0, 255); g = Math.Clamp(sg / sa, 0, 255); b = Math.Clamp(sb / sa, 0, 255); }
        else { r = Math.Clamp(sr / sw, 0, 255); g = Math.Clamp(sg / sw, 0, 255); b = Math.Clamp(sb / sw, 0, 255); }
    }

    private static float[] Blur(float[] src, int w, int h, int radius, int passes)
    {
        var a = (float[])src.Clone();
        var t = new float[a.Length];
        for (int p = 0; p < passes; p++)
        {
            Parallel.For(0, h, y =>
            {
                float sum = 0; int row = y * w;
                for (int x = -radius; x <= radius; x++) sum += a[row + Math.Clamp(x, 0, w - 1)];
                for (int x = 0; x < w; x++)
                {
                    t[row + x] = sum / (radius * 2 + 1);
                    sum += a[row + Math.Min(w - 1, x + radius + 1)] - a[row + Math.Max(0, x - radius)];
                }
            });
            Parallel.For(0, w, x =>
            {
                float sum = 0;
                for (int y = -radius; y <= radius; y++) sum += t[Math.Clamp(y, 0, h - 1) * w + x];
                for (int y = 0; y < h; y++)
                {
                    a[y * w + x] = sum / (radius * 2 + 1);
                    sum += t[Math.Min(h - 1, y + radius + 1) * w + x] - t[Math.Max(0, y - radius) * w + x];
                }
            });
        }
        return a;
    }

    // ---- noise -----------------------------------------------------------------------------

    private static float Hash(int x, int y, int s)
    {
        uint n = unchecked((uint)(x * 374761393 + y * 668265263 + s * 1274126177));
        n = unchecked((n ^ (n >> 13)) * 1274126177u);
        n ^= n >> 16;
        return (n & 0xFFFFFF) / (float)0x1000000;
    }

    private static float Value(float x, float y, int s)
    {
        int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y);
        float fx = x - xi, fy = y - yi;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float a = Hash(xi, yi, s), b = Hash(xi + 1, yi, s), c = Hash(xi, yi + 1, s), d = Hash(xi + 1, yi + 1, s);
        return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
    }

    /// <summary>Samples smooth, seeded noise at successively finer scales.</summary>
    internal static float Fbm(float x, float y, int s, int oct = 4)
    {
        float sum = 0, amp = 0.5f, norm = 0;
        for (int i = 0; i < oct; i++)
        {
            sum += Value(x, y, s + i * 31) * amp; norm += amp;
            x *= 2.03f; y *= 2.03f; amp *= 0.5f;
        }
        return sum / norm;
    }

    private static void Worley(float x, float y, int s, out float f1, out float f2)
    {
        int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y);
        f1 = f2 = 9;
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int cx = xi + dx, cy = yi + dy;
                float px = cx + Hash(cx, cy, s), py = cy + Hash(cx, cy, s + 77);
                float d = MathF.Sqrt((px - x) * (px - x) + (py - y) * (py - y));
                if (d < f1) { f2 = f1; f1 = d; } else if (d < f2) f2 = d;
            }
    }

    /// <summary>Brightness variation (<paramref name="d"/>, around 0) and surface height of a material at a full-resolution pixel.</summary>
    private static void Texture(Mat m, float x, float y, int s, out float d, out float h)
    {
        switch (m)
        {
            case Mat.Stone:
            {
                float wear = Fbm(x / 13, y / 11, s + 20) - 0.5f;
                Worley(x / 44f + wear * 0.22f, y / 25f + wear * 0.31f, s, out float f1, out float f2);
                float edge = Math.Clamp((f2 - f1) / 0.22f, 0, 1);
                float n = Fbm(x / 9f, y / 9f, s + 3);
                d = (n - 0.5f) * 0.43f + wear * 0.28f - (1 - edge) * 0.24f + (Value(x / 1.3f, y / 1.3f, s + 5) - 0.5f) * 0.05f;
                h = edge * 0.5f + n * 0.5f;
                break;
            }
            case Mat.Sand:
            {
                float rip = MathF.Sin((y + Fbm(x / 45f, y / 45f, s) * 38f) * 0.32f);
                d = (Value(x / 1.1f, y / 1.1f, s) - 0.5f) * 0.14f + (Fbm(x / 30f, y / 8f, s + 1) - 0.5f) * 0.2f + rip * 0.03f;
                h = rip * 0.14f + (Value(x / 1.5f, y / 1.5f, s + 2) - 0.5f) * 0.1f;
                break;
            }
            case Mat.Wood:
            {
                float g = Fbm(x / 110f, y / 30f, s);
                float pores = Value(x / 34, y / 2, s + 32);
                float split = MathF.Max(0, pores - 0.73f) * 1.3f;
                float grain = MathF.Sin((y + g * 46f) * 0.52f);
                float fine = Value(x / 22f, y / 1.2f, s + 4) - 0.5f;
                d = grain * 0.08f + fine * 0.21f + (g - 0.5f) * 0.38f - split;
                h = grain * 0.13f + fine * 0.2f - split;
                break;
            }
            case Mat.Roof:
            {
                float row = MathF.Floor(y / 14f);
                float ex = ((x + (((int)row & 1) * 10f)) % 20f) / 20f, ey = (y % 14f) / 14f;
                float edge = MathF.Min(MathF.Min(ex, 1 - ex) * 4f, MathF.Min(ey * 3f, 1f));
                float n = Fbm(x / 6f, y / 6f, s + 8);
                d = (n - 0.5f) * 0.3f - (1 - Math.Clamp(edge, 0, 1)) * 0.28f;
                h = Math.Clamp(edge, 0, 1) * 0.6f + n * 0.2f;
                break;
            }
            case Mat.Grass:
            {
                float blade = Value(x / 1.1f, y / 4.5f, s + 11);
                d = (blade - 0.5f) * 0.45f + (Fbm(x / 22f, y / 22f, s) - 0.5f) * 0.25f;
                h = blade * 0.35f;
                break;
            }
            case Mat.Water:
            {
                float wave = MathF.Sin(y * 0.55f + Fbm(x / 70f, y / 14f, s) * 16f) * 0.5f + 0.5f;
                float swell = Fbm(x / 95, y / 16, s + 16);
                float glint = Value(x / 18f, y / 1.8f + swell * 3, s + 6);
                d = (wave - 0.5f) * 0.16f + (swell - 0.5f) * 0.46f
                    + MathF.Max(0, glint + wave * 0.18f - 0.87f) * 2.5f;
                h = wave * 0.2f;
                break;
            }
            case Mat.Air:
                d = (Fbm(x / 110f, y / 44f, s + 2, 5) - 0.5f) * 0.29f + (Value(x, y, s + 12) - 0.5f) * 0.012f;
                h = 0;
                break;
            case Mat.Dark:
                d = (Value(x / 4f, y / 4f, s + 1) - 0.5f) * 0.12f;
                h = 0;
                break;
            case Mat.Glow:
                d = (Fbm(x / 6f, y / 6f, s + 4) - 0.5f) * 0.12f + 0.06f;
                h = 0;
                break;
            case Mat.Metal:
            {
                float streak = Value(x / 34f, y / 1.4f, s + 13);
                d = (streak - 0.5f) * 0.3f;
                h = streak * 0.25f;
                break;
            }
            case Mat.Paint:
                d = (Fbm(x / 16f, y / 16f, s + 14) - 0.5f) * 0.1f + (Value(x / 1.4f, y / 1.4f, s + 15) - 0.5f) * 0.05f;
                h = d * 0.5f;
                break;
            case Mat.Skin:
                d = (Fbm(x / 7f, y / 7f, s + 16) - 0.5f) * 0.07f;
                h = 0.1f;
                break;
            case Mat.Glass:
                d = (Value(x / 40f, y / 9f, s + 17) - 0.5f) * 0.12f + 0.04f;
                h = 0;
                break;
            default: // Cloth
            {
                float weave = (MathF.Sin(x * 1.57f) * MathF.Sin(y * 1.57f)) * 0.5f + 0.5f;
                float n = Fbm(x / 5f, y / 5f, s + 18, 3);
                d = (weave - 0.5f) * 0.09f + (n - 0.5f) * 0.14f;
                h = weave * 0.2f + n * 0.25f;
                break;
            }
        }
    }
}

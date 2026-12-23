using Microsoft.Xna.Framework;
using BrinewickLamp.Engine;

namespace BrinewickLamp.Fancy;

/// <summary>Pixel operations on the full-resolution (4x) Fancy frame.</summary>
public static class FancyCompositor
{
    private const int K = Stylizer.K;

    private static void Blend(ref Color dst, float r, float g, float b, float a)
    {
        if (a <= 0) return;
        if (a >= 0.999f) { dst = new Color((byte)r, (byte)g, (byte)b, (byte)255); return; }
        dst = new Color(
            (byte)(dst.R + (r - dst.R) * a), (byte)(dst.G + (g - dst.G) * a), (byte)(dst.B + (b - dst.B) * a), (byte)255);
    }

    /// <summary>Copies an opaque low-resolution canvas into the frame with nearest-neighbour enlargement.</summary>
    public static void Enlarge(Canvas lo, Canvas hi)
    {
        for (int y = 0; y < lo.H * K && y < hi.H; y++)
            for (int x = 0; x < lo.W * K && x < hi.W; x++)
                hi.Px[y * hi.W + x] = lo.Px[(y / K) * lo.W + x / K];
    }

    /// <summary>Lays a low-resolution layer over the frame; each layer pixel becomes a crisp K x K block.</summary>
    public static void OverlayCrisp(Canvas hi, Canvas layer)
    {
        for (int ly = 0; ly < layer.H; ly++)
            for (int lx = 0; lx < layer.W; lx++)
            {
                var p = layer.Px[ly * layer.W + lx];
                if (p.A == 0) continue;
                for (int dy = 0; dy < K; dy++)
                {
                    int row = (ly * K + dy) * hi.W + lx * K;
                    for (int dx = 0; dx < K; dx++) Blend(ref hi.Px[row + dx], p.R, p.G, p.B, p.A / 255f);
                }
            }
    }

    /// <summary>Lays a low-resolution layer over the frame, smoothing it so dithered effects become soft translucency.</summary>
    public static void OverlaySmooth(Canvas hi, Canvas layer)
    {
        int lw = layer.W, lh = layer.H;
        Parallel.For(0, lh, ly =>
        {
            for (int lx = 0; lx < lw; lx++)
            {
                if (!AnyAlpha(layer, lx, ly)) continue;
                for (int dy = 0; dy < K; dy++)
                    for (int dx = 0; dx < K; dx++)
                    {
                        int hx = lx * K + dx, hy = ly * K + dy;
                        float u = (hx + 0.5f) / K - 0.5f, v = (hy + 0.5f) / K - 0.5f;
                        int x0 = (int)MathF.Floor(u), y0 = (int)MathF.Floor(v);
                        float fx = u - x0, fy = v - y0, r = 0, g = 0, b = 0, a = 0;
                        for (int j = 0; j < 2; j++)
                            for (int i = 0; i < 2; i++)
                            {
                                var p = layer.Get(x0 + i, y0 + j);
                                float wgt = (i == 0 ? 1 - fx : fx) * (j == 0 ? 1 - fy : fy) * p.A / 255f;
                                r += p.R * wgt; g += p.G * wgt; b += p.B * wgt; a += wgt;
                            }
                        if (a > 0.004f) Blend(ref hi.Px[hy * hi.W + hx], r / a, g / a, b / a, a);
                    }
            }
        });
    }

    private static bool AnyAlpha(Canvas c, int x, int y)
    {
        for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
                if (c.Get(x + i, y + j).A > 0) return true;
        return false;
    }

    /// <summary>Draws a full-resolution sprite scaled about its bottom centre (all coordinates in frame pixels).</summary>
    public static void Sprite(Canvas hi, Canvas src, float footX, float footY, float scale, bool flip)
    {
        int dw = Math.Max(1, (int)MathF.Round(src.W * scale)), dh = Math.Max(1, (int)MathF.Round(src.H * scale));
        int left = (int)MathF.Round(footX) - dw / 2, top = (int)MathF.Round(footY) - dh + K;
        for (int y = 0; y < dh; y++)
        {
            int hy = top + y;
            if ((uint)hy >= (uint)hi.H) continue;
            float v = (y + 0.5f) * src.H / dh - 0.5f;
            int y0 = (int)MathF.Floor(v);
            float fy = v - y0;
            for (int x = 0; x < dw; x++)
            {
                int hx = left + x;
                if ((uint)hx >= (uint)hi.W) continue;
                float u = (x + 0.5f) * src.W / dw - 0.5f;
                int x0 = (int)MathF.Floor(u);
                float fx = u - x0, r = 0, g = 0, b = 0, a = 0;
                for (int j = 0; j < 2; j++)
                    for (int i = 0; i < 2; i++)
                    {
                        int sx = x0 + i;
                        if (flip) sx = src.W - 1 - sx;
                        var p = src.Get(sx, y0 + j);
                        float wgt = (i == 0 ? 1 - fx : fx) * (j == 0 ? 1 - fy : fy) * p.A / 255f;
                        r += p.R * wgt; g += p.G * wgt; b += p.B * wgt; a += wgt;
                    }
                if (a > 0.004f) Blend(ref hi.Px[hy * hi.W + hx], r / a, g / a, b / a, a);
            }
        }
    }

    /// <summary>Draws a full-resolution icon with its top-left corner at the given frame pixel.</summary>
    public static void Icon(Canvas hi, Canvas src, int x, int y)
    {
        for (int j = 0; j < src.H; j++)
            for (int i = 0; i < src.W; i++)
            {
                int hx = x + i, hy = y + j;
                if ((uint)hx >= (uint)hi.W || (uint)hy >= (uint)hi.H) continue;
                var p = src.Px[j * src.W + i];
                if (p.A > 0) Blend(ref hi.Px[hy * hi.W + hx], p.R, p.G, p.B, p.A / 255f);
            }
    }

    // Sample the moving banks on a coarse grid and interpolate at display resolution.
    private const int Step = 8;
    private const int Stride = World.W * K / Step + 1;
    private static readonly float[] Mist = new float[Stride * (World.PlayH * K / Step + 1)];

    /// <summary>Drifts overlapping banks of sea mist across the distant scenery.</summary>
    public static void Fog(Canvas hi, float density, float t, int rows)
    {
        var fog = P.Fog;
        Parallel.For(0, rows / Step + 1, j =>
        {
            float y = j * Step;
            float distance = (y / rows - 0.47f) / 0.29f;
            float depth = MathF.Exp(-distance * distance);
            for (int i = 0; i < Stride; i++)
            {
                float x = i * Step;
                float bank = Stylizer.Fbm((x - t * 12) / 245, y / 85 + t * 0.018f, 97);
                float curl = Stylizer.Fbm((x - t * 26) / 118, y / 32 + bank * 1.7f, 113, 3);
                float cloud = Math.Clamp(1.6f * bank + curl - 0.91f, 0, 1);
                Mist[j * Stride + i] = density * (0.12f + depth * (0.18f + cloud * 1.15f));
            }
        });
        Parallel.For(0, rows, y =>
        {
            float fy = y % Step / (float)Step;
            for (int x = 0; x < hi.W; x += Step)
            {
                int i = y / Step * Stride + x / Step;
                float left = float.Lerp(Mist[i], Mist[i + Stride], fy);
                float right = float.Lerp(Mist[i + 1], Mist[i + Stride + 1], fy);
                for (int k = 0; k < Step; k++)
                    Blend(ref hi.Px[y * hi.W + x + k], fog.R, fog.G, fog.B, float.Lerp(left, right, k / (float)Step));
            }
        });
    }
}

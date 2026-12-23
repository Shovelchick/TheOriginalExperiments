using System.IO.Compression;
using Microsoft.Xna.Framework;

namespace BrinewickLamp.Engine;

/// <summary>
/// A tiny software pixel canvas. The whole game is composed into one of these every frame,
/// which keeps rendering deterministic and lets the game run (and take screenshots) headless.
/// </summary>
public sealed class Canvas
{
    private static readonly int[] Bayer = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5];

    /// <summary>Width in pixels.</summary>
    public int W { get; }

    /// <summary>Height in pixels.</summary>
    public int H { get; }

    /// <summary>Row-major pixel buffer (transparent black by default).</summary>
    public Color[] Px { get; }

    /// <summary>Creates a transparent canvas.</summary>
    public Canvas(int w, int h)
    {
        W = w;
        H = h;
        Px = new Color[w * h];
    }

    /// <summary>4x4 ordered-dither threshold (0..15) for a pixel position.</summary>
    public static int BayerAt(int x, int y) => Bayer[((y & 3) << 2) | (x & 3)];

    /// <summary>Fills the whole canvas.</summary>
    public void Clear(Color c) => Array.Fill(Px, c);

    /// <summary>Sets a pixel if it is inside the canvas.</summary>
    public void Set(int x, int y, Color c)
    {
        if ((uint)x < (uint)W && (uint)y < (uint)H) Px[y * W + x] = c;
    }

    /// <summary>Reads a pixel (transparent when outside).</summary>
    public Color Get(int x, int y) => (uint)x < (uint)W && (uint)y < (uint)H ? Px[y * W + x] : default;

    /// <summary>Filled rectangle.</summary>
    public void Rect(int x, int y, int w, int h, Color c)
    {
        int x0 = Math.Max(0, x), y0 = Math.Max(0, y), x1 = Math.Min(W, x + w), y1 = Math.Min(H, y + h);
        for (int yy = y0; yy < y1; yy++)
            Array.Fill(Px, c, yy * W + x0, Math.Max(0, x1 - x0));
    }

    /// <summary>One-pixel rectangle outline.</summary>
    public void Frame(int x, int y, int w, int h, Color c)
    {
        Rect(x, y, w, 1, c);
        Rect(x, y + h - 1, w, 1, c);
        Rect(x, y, 1, h, c);
        Rect(x + w - 1, y, 1, h, c);
    }

    /// <summary>Bresenham line.</summary>
    public void Line(int x0, int y0, int x1, int y1, Color c)
    {
        int dx = Math.Abs(x1 - x0), dy = -Math.Abs(y1 - y0);
        int sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, err = dx + dy;
        while (true)
        {
            Set(x0, y0, c);
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x0 += sx; }
            if (e2 <= dx) { err += dx; y0 += sy; }
        }
    }

    /// <summary>Filled ellipse.</summary>
    public void Ellipse(int cx, int cy, int rx, int ry, Color c)
    {
        for (int y = -ry; y <= ry; y++)
        {
            double t = ry == 0 ? 0 : (double)y / ry;
            int half = (int)Math.Round(rx * Math.Sqrt(Math.Max(0, 1 - t * t)));
            Rect(cx - half, cy + y, half * 2 + 1, 1, c);
        }
    }

    /// <summary>Filled circle.</summary>
    public void Disc(int cx, int cy, int r, Color c) => Ellipse(cx, cy, r, r, c);

    /// <summary>Filled polygon (even-odd scanline).</summary>
    public void Poly(Color c, params (int X, int Y)[] p)
    {
        int minY = int.MaxValue, maxY = int.MinValue;
        foreach (var (_, y) in p) { minY = Math.Min(minY, y); maxY = Math.Max(maxY, y); }
        var xs = new List<int>();
        for (int y = minY; y <= maxY; y++)
        {
            xs.Clear();
            for (int i = 0; i < p.Length; i++)
            {
                var (x0, y0) = p[i];
                var (x1, y1) = p[(i + 1) % p.Length];
                if ((y0 <= y && y1 > y) || (y1 <= y && y0 > y))
                    xs.Add(x0 + (y - y0) * (x1 - x0) / (y1 - y0));
            }
            xs.Sort();
            for (int i = 0; i + 1 < xs.Count; i += 2) Rect(xs[i], y, xs[i + 1] - xs[i] + 1, 1, c);
        }
    }

    /// <summary>When set, dithers and gradients blend colours smoothly instead of using the ordered-dither pattern (used when generating the Fancy images).</summary>
    public static bool NoDither { get; set; }

    /// <summary>Ordered-dither mix of two colours (a transparent colour leaves the pixel untouched); <paramref name="level"/> is 0..16 (16 = all <paramref name="b"/>).</summary>
    public void Dither(int x, int y, int w, int h, Color a, Color b, int level)
    {
        if (NoDither)
        {
            if (b.A == 0) return;
            for (int yy = y; yy < y + h; yy++)
                for (int xx = x; xx < x + w; xx++)
                {
                    var under = a.A > 0 ? a : Get(xx, yy);
                    if ((uint)xx < (uint)W && (uint)yy < (uint)H) Px[yy * W + xx] = under.A == 0 ? new Color(b.R, b.G, b.B, (byte)(b.A * Math.Clamp(level, 0, 16) / 16)) : Color.Lerp(under, b, Math.Clamp(level, 0, 16) / 16f);
                }
            return;
        }
        for (int yy = y; yy < y + h; yy++)
            for (int xx = x; xx < x + w; xx++)
            {
                var col = BayerAt(xx, yy) < level ? b : a;
                if (col.A > 0) Set(xx, yy, col);
            }
    }

    /// <summary>Vertical gradient through several colour stops using ordered dithering.</summary>
    public void VGrad(int x, int y, int w, int h, params Color[] stops)
    {
        for (int yy = 0; yy < h; yy++)
        {
            float t = h <= 1 ? 0 : (float)yy / (h - 1) * (stops.Length - 1);
            int i = Math.Min((int)t, stops.Length - 2);
            int level = (int)((t - i) * 16);
            if (NoDither)
            {
                var mix = Color.Lerp(stops[i], stops[i + 1], t - i);
                Rect(x, y + yy, w, 1, mix);
                continue;
            }
            for (int xx = x; xx < x + w; xx++)
                Set(xx, y + yy, BayerAt(xx, y + yy) < level ? stops[i + 1] : stops[i]);
        }
    }

    /// <summary>Scatters pixels pseudo-randomly (stars, sparkles, sand grain).</summary>
    public void Speckle(int x, int y, int w, int h, Color c, int count, int seed)
    {
        var r = new Random(seed);
        for (int i = 0; i < count; i++) Set(x + r.Next(w), y + r.Next(h), c);
    }

    /// <summary>Copies opaque pixels of <paramref name="src"/> at the given position.</summary>
    public void Blit(Canvas src, int dx, int dy, bool flip = false)
    {
        for (int y = 0; y < src.H; y++)
            for (int x = 0; x < src.W; x++)
            {
                var p = src.Px[y * src.W + (flip ? src.W - 1 - x : x)];
                if (p.A > 0) Set(dx + x, dy + y, p);
            }
    }

    /// <summary>Draws a sprite scaled, anchored at its bottom centre.</summary>
    public void BlitScaled(Canvas src, int footX, int footY, float scale, bool flip)
    {
        int dw = Math.Max(1, (int)MathF.Round(src.W * scale)), dh = Math.Max(1, (int)MathF.Round(src.H * scale));
        int left = footX - dw / 2, top = footY - dh + 1;
        for (int y = 0; y < dh; y++)
        {
            int sy = Math.Min(src.H - 1, (int)((y + 0.5f) / scale));
            for (int x = 0; x < dw; x++)
            {
                int sx = Math.Min(src.W - 1, (int)((x + 0.5f) / scale));
                var p = src.Px[sy * src.W + (flip ? src.W - 1 - sx : sx)];
                if (p.A > 0) Set(left + x, top + y, p);
            }
        }
    }

    /// <summary>Returns a copy with a one-pixel outline around opaque pixels.</summary>
    public Canvas WithOutline(Color outline)
    {
        var o = new Canvas(W + 2, H + 2);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                if (Px[y * W + x].A == 0) continue;
                for (int oy = -1; oy <= 1; oy++)
                    for (int ox = -1; ox <= 1; ox++)
                        if (o.Get(x + 1 + ox, y + 1 + oy).A == 0) o.Set(x + 1 + ox, y + 1 + oy, outline);
            }
        o.Blit(this, 1, 1);
        return o;
    }

    /// <summary>Darkens the whole canvas (0 = black, 1 = unchanged).</summary>
    public void Brightness(float k, int y0 = 0, int y1 = int.MaxValue)
    {
        y1 = Math.Min(y1, H);
        for (int i = y0 * W; i < y1 * W; i++)
        {
            var p = Px[i];
            Px[i] = new Color((byte)(p.R * k), (byte)(p.G * k), (byte)(p.B * k), p.A);
        }
    }

    /// <summary>Writes the canvas as a PNG, optionally enlarged by an integer factor.</summary>
    public void SavePng(string path, int scale = 1, bool opaque = false, bool small = false)
    {
        int w = W * scale, h = H * scale;
        using var raw = new MemoryStream();
        for (int y = 0; y < h; y++)
        {
            raw.WriteByte(0);
            for (int x = 0; x < w; x++)
            {
                var p = Px[(y / scale) * W + x / scale];
                raw.WriteByte(p.R); raw.WriteByte(p.G); raw.WriteByte(p.B);
                if (!opaque) raw.WriteByte(p.A);
            }
        }
        using var z = new MemoryStream();
        using (var zl = new ZLibStream(z, small ? CompressionLevel.SmallestSize : CompressionLevel.Fastest, true)) zl.Write(raw.GetBuffer(), 0, (int)raw.Length);

        using var fs = File.Create(path);
        fs.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        var ihdr = new byte[13];
        WriteBe(ihdr, 0, w); WriteBe(ihdr, 4, h);
        ihdr[8] = 8; ihdr[9] = (byte)(opaque ? 2 : 6);
        Chunk(fs, "IHDR", ihdr);
        Chunk(fs, "IDAT", z.ToArray());
        Chunk(fs, "IEND", []);
    }

    /// <summary>Reads an 8-bit, non-interlaced RGB or RGBA PNG (the kind <see cref="SavePng"/> writes).</summary>
    public static Canvas LoadPng(string path)
    {
        var d = File.ReadAllBytes(path);
        int Be(int o) => (d[o] << 24) | (d[o + 1] << 16) | (d[o + 2] << 8) | d[o + 3];
        if (d.Length < 33 || d[1] != 0x50) throw new InvalidDataException("Not a PNG: " + path);
        int pos = 8, w = 0, h = 0, ct = 0;
        using var idat = new MemoryStream();
        while (pos + 8 <= d.Length)
        {
            int len = Be(pos);
            string type = System.Text.Encoding.ASCII.GetString(d, pos + 4, 4);
            int body = pos + 8;
            if (type == "IHDR")
            {
                w = Be(body); h = Be(body + 4); ct = d[body + 9];
                if (d[body + 8] != 8 || d[body + 12] != 0 || (ct != 2 && ct != 6)) throw new NotSupportedException("Unsupported PNG format: " + path);
            }
            else if (type == "IDAT") idat.Write(d, body, len);
            else if (type == "IEND") break;
            pos = body + len + 4;
        }
        idat.Position = 0;
        int bpp = ct == 6 ? 4 : 3, stride = w * bpp;
        var data = new byte[(stride + 1) * h];
        using (var zl = new ZLibStream(idat, CompressionMode.Decompress)) zl.ReadExactly(data);

        var cur = new byte[stride];
        var prev = new byte[stride];
        var c = new Canvas(w, h);
        for (int y = 0; y < h; y++)
        {
            int f = data[y * (stride + 1)], row = y * (stride + 1) + 1;
            for (int i = 0; i < stride; i++)
            {
                int a = i >= bpp ? cur[i - bpp] : 0, b = prev[i], cc = i >= bpp ? prev[i - bpp] : 0, x = data[row + i];
                cur[i] = (byte)(f switch
                {
                    0 => x,
                    1 => x + a,
                    2 => x + b,
                    3 => x + ((a + b) >> 1),
                    _ => x + Paeth(a, b, cc),
                });
            }
            for (int x = 0; x < w; x++)
                c.Px[y * w + x] = new Color(cur[x * bpp], cur[x * bpp + 1], cur[x * bpp + 2], bpp == 4 ? cur[x * bpp + 3] : (byte)255);
            (cur, prev) = (prev, cur);
        }
        return c;
    }

    private static int Paeth(int a, int b, int c)
    {
        int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
        return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
    }

    private static void WriteBe(byte[] b, int o, int v)
    {
        b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v;
    }

    private static void Chunk(Stream s, string type, byte[] data)
    {
        var len = new byte[4];
        WriteBe(len, 0, data.Length);
        s.Write(len);
        var td = new byte[4 + data.Length];
        for (int i = 0; i < 4; i++) td[i] = (byte)type[i];
        data.CopyTo(td, 4);
        s.Write(td);
        uint crc = 0xFFFFFFFF;
        foreach (var b in td)
        {
            crc ^= b;
            for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
        }
        crc ^= 0xFFFFFFFF;
        var c = new byte[4];
        WriteBe(c, 0, (int)crc);
        s.Write(c);
    }
}


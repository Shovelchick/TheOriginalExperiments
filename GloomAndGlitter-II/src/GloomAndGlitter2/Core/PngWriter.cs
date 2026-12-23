using System.IO.Compression;

namespace GloomAndGlitter2.Core;

/// <summary>Minimal dependency-free PNG encoder for <see cref="Canvas"/> (used by tools and tests).</summary>
public static class PngWriter
{
    private static readonly uint[] Crc = Enumerable.Range(0, 256).Select(n =>
    {
        uint c = (uint)n;
        for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
        return c;
    }).ToArray();

    public static void Save(Canvas canvas, string path, int scale = 1)
    {
        int w = canvas.Width * scale, h = canvas.Height * scale;
        var raw = new byte[(w * 4 + 1) * h];
        for (int y = 0; y < h; y++)
        {
            int row = y * (w * 4 + 1);
            raw[row] = 0;
            for (int x = 0; x < w; x++)
            {
                var p = canvas.Pixels[(y / scale) * canvas.Width + x / scale];
                int i = row + 1 + x * 4;
                raw[i] = p.R; raw[i + 1] = p.G; raw[i + 2] = p.B; raw[i + 3] = p.A;
            }
        }
        using var ms = new MemoryStream();
        using (var z = new ZLibStream(ms, CompressionLevel.Fastest, leaveOpen: true)) z.Write(raw);
        using var f = File.Create(path);
        f.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        var ihdr = new byte[13];
        WriteBE(ihdr, 0, (uint)w);
        WriteBE(ihdr, 4, (uint)h);
        ihdr[8] = 8; ihdr[9] = 6;
        Chunk(f, "IHDR", ihdr);
        Chunk(f, "IDAT", ms.ToArray());
        Chunk(f, "IEND", []);
    }

    private static void WriteBE(byte[] b, int o, uint v)
    {
        b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v;
    }

    private static void Chunk(Stream s, string type, byte[] data)
    {
        var len = new byte[4];
        WriteBE(len, 0, (uint)data.Length);
        s.Write(len);
        var td = new byte[4 + data.Length];
        for (int i = 0; i < 4; i++) td[i] = (byte)type[i];
        Array.Copy(data, 0, td, 4, data.Length);
        s.Write(td);
        uint c = 0xFFFFFFFF;
        foreach (var b in td) c = Crc[(c ^ b) & 0xFF] ^ (c >> 8);
        var crc = new byte[4];
        WriteBE(crc, 0, c ^ 0xFFFFFFFF);
        s.Write(crc);
    }
}

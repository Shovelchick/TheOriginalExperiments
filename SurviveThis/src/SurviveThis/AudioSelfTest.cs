namespace SurviveThis;

/// <summary>
/// <c>--audiotest [dir]</c>: renders the soundtrack and a voice line without opening a window, prints sanity
/// statistics (length, peak, RMS, NaNs, loop-seam jump) and writes the loop as a WAV so it can be auditioned.
/// </summary>
public static class AudioSelfTest
{
    public static void Run(string[] args)
    {
        int i = Array.IndexOf(args, "--audiotest");
        string dir = i + 1 < args.Length && !args[i + 1].StartsWith("--") ? args[i + 1] : AppContext.BaseDirectory;
        Directory.CreateDirectory(dir);

        var sw = System.Diagnostics.Stopwatch.StartNew();
        float[] m = Music.Render();
        long ms = sw.ElapsedMilliseconds;
        float peak = 0, sum = 0;
        int nan = 0;
        foreach (float s in m)
        {
            if (float.IsNaN(s) || float.IsInfinity(s)) { nan++; continue; }
            peak = MathF.Max(peak, MathF.Abs(s));
            sum += s * s;
        }
        float rms = MathF.Sqrt(sum / m.Length);
        float seam = MathF.Abs(m[0] - m[^1]);
        string wavPath = Path.Combine(dir, "soundtrack-loop.wav");
        WriteWav(wavPath, Music.ToPcm(m), Music.Rate);

        var lines = new List<string>
        {
            $"music: {m.Length} samples = {m.Length / (float)Music.Rate:F2}s, rendered in {ms} ms, peak={peak:F3} rms={rms:F3} nan/inf={nan} seamJump={seam:F4}",
            $"music wav: {wavPath}",
            $"voice supported={Voice.Supported} lines={Voice.Lines.Count} killMilestones={Voice.KillMilestones.Length} (first {Voice.KillMilestones[0]}, last {Voice.KillMilestones[^1]})",
        };
        if (Voice.Supported)
        {
            foreach (var key in new[] { "kills100", "lowhealth" })
            {
                int bytes = Voice.RenderOneForTest(key);
                lines.Add($"voice '{Voice.Lines[key]}': {bytes} bytes of audio ({(bytes > 0 ? bytes / 2 / 22050f : 0):F2}s approx)");
            }
        }

        // The macOS `say` path cannot run here, so exercise its WAV parsing with a synthetic stereo file
        // that has an extra metadata chunk before the data chunk.
        {
            const int frames = 1000;
            var data = new byte[frames * 4];
            for (int f = 0; f < frames; f++)
            {
                BitConverter.GetBytes((short)1000).CopyTo(data, f * 4);       // left
                BitConverter.GetBytes((short)3000).CopyTo(data, f * 4 + 2);   // right
            }
            using var wavMs = new MemoryStream();
            using (var bw = new BinaryWriter(wavMs, System.Text.Encoding.ASCII, leaveOpen: true))
            {
                bw.Write("RIFF"u8); bw.Write(0); bw.Write("WAVE"u8);
                bw.Write("fmt "u8); bw.Write(16); bw.Write((short)1); bw.Write((short)2); bw.Write(22050); bw.Write(22050 * 4); bw.Write((short)4); bw.Write((short)16);
                bw.Write("LIST"u8); bw.Write(5); bw.Write(new byte[] { 1, 2, 3, 4, 5 }); bw.Write((byte)0); // odd-sized chunk plus pad byte
                bw.Write("data"u8); bw.Write(data.Length); bw.Write(data);
            }
            bool ok = Voice.TryParseWave(wavMs.ToArray(), out byte[] mono, out int rate);
            bool good = ok && rate == 22050 && mono.Length == frames * 2 && BitConverter.ToInt16(mono, 0) == 2000;
            lines.Add($"wav parser (stereo + extra chunk, as macOS say may produce): {(good ? "OK" : "FAILED")} (rate={rate}, mono bytes={(ok ? mono.Length : -1)})");
        }
        File.WriteAllLines(Path.Combine(dir, "audio-report.txt"), lines);
        foreach (var l in lines) Console.WriteLine(l);
    }

    private static void WriteWav(string path, byte[] pcm, int rate)
    {
        using var w = new BinaryWriter(File.Create(path));
        w.Write("RIFF"u8); w.Write(36 + pcm.Length); w.Write("WAVE"u8);
        w.Write("fmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write("data"u8); w.Write(pcm.Length); w.Write(pcm);
    }
}

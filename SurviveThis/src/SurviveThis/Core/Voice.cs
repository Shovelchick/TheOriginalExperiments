using System.Collections.Concurrent;
using System.Runtime.Versioning;
using Microsoft.Xna.Framework.Audio;

namespace SurviveThis;

/// <summary>
/// Announcer voice lines for Fancy mode ("100 KILLS!", "LOW HEALTH!" ...). Lines are rendered once with the
/// Windows speech engine (System.Speech) or, on macOS, the system `say` command, on a background thread, given a bit of
/// echo and a lower pitch, then played as sound effects.
/// On other platforms (or if the engine is missing) this silently does nothing; the on-screen banners still appear.
/// </summary>
public static class Voice
{
    /// <summary>Every 100 kills to 1000, then every 500 to 6000. (Declared first: Lines uses it during initialisation.)</summary>
    public static readonly int[] KillMilestones =
        [.. Enumerable.Range(1, 10).Select(i => i * 100), .. Enumerable.Range(3, 10).Select(i => i * 500)];

    public static readonly Dictionary<string, string> Lines = BuildLines();

    private static Dictionary<string, string> BuildLines()
    {
        var d = new Dictionary<string, string>
        {
            ["lowhealth"] = "Low health!",
            ["levelup"] = "Level up!",
            ["boss"] = "Boss incoming!",
            ["bossdown"] = "Boss defeated!",
            ["swarm"] = "Swarm incoming!",
            ["dawn"] = "Dawn has come. You survived!",
            ["dead"] = "You have fallen.",
        };
        foreach (int k in KillMilestones) d[$"kills{k}"] = $"{k} kills!";
        return d;
    }


    private static readonly ConcurrentQueue<(string Key, byte[] Pcm, int Rate)> Ready = new();
    private static readonly Dictionary<string, SoundEffect> Effects = [];
    private static SoundEffectInstance? _current;
    private static int _currentPriority;
    private static bool _started;

    public static int LoadedCount => Effects.Count;
    /// <summary>True on Windows (System.Speech) and on macOS when the system <c>say</c> command exists.</summary>
    public static bool Supported => OperatingSystem.IsWindows() || (OperatingSystem.IsMacOS() && File.Exists(SayPath));

    private const string SayPath = "/usr/bin/say";

    public static void StartRendering()
    {
        if (_started || !Supported) return;
        _started = true;
        Task.Run(() =>
        {
            try
            {
                if (OperatingSystem.IsWindows()) RenderAll();
                else if (OperatingSystem.IsMacOS()) RenderAllMac();
            }
            catch { /* no usable speech engine */ }
        });
    }

    /// <summary>Call on the game thread every frame: turns finished renders into playable effects.</summary>
    public static void Update()
    {
        while (Ready.TryDequeue(out var r))
        {
            try { Effects[r.Key] = new SoundEffect(r.Pcm, r.Rate, AudioChannels.Mono); } catch { /* audio unavailable */ }
        }
    }

    public static void Say(string key, int priority)
    {
        if (!Effects.TryGetValue(key, out var fx)) return;
        try
        {
            if (_current is { State: SoundState.Playing } && priority < _currentPriority) return;
            _current?.Stop();
            _current = fx.CreateInstance();
            _current.Volume = 1f;
            _current.Play();
            _currentPriority = priority;
        }
        catch { /* audio device lost */ }
    }

    [SupportedOSPlatform("windows")]
    private static void RenderAll()
    {
        using var synth = new System.Speech.Synthesis.SpeechSynthesizer();
        PickVoice(synth);
        synth.Rate = 1;
        foreach (var (key, text) in Lines)
        {
            using var ms = new MemoryStream();
            synth.SetOutputToWaveStream(ms);
            synth.Speak(text);
            if (TryParseWave(ms.ToArray(), out byte[] pcm, out int rate))
            {
                pcm = AddAnnouncerEcho(pcm, rate);
                Ready.Enqueue((key, pcm, (int)(rate * 0.92f))); // slightly slower and deeper
            }
        }
    }

    // ------------------------------------------------------------------ macOS

    /// <summary>
    /// macOS: renders each line to a temporary 22.05 kHz 16-bit WAV with the system <c>say</c> command,
    /// then post-processes it exactly like the Windows lines. Untested on real Mac hardware.
    /// </summary>
    private static void RenderAllMac()
    {
        foreach (var (key, text) in Lines)
        {
            if (SayToWave(text) is { } wav && TryParseWave(wav, out byte[] pcm, out int rate))
            {
                pcm = AddAnnouncerEcho(pcm, rate);
                Ready.Enqueue((key, pcm, (int)(rate * 0.92f)));
            }
        }
    }

    private static byte[]? SayToWave(string text)
    {
        string file = Path.Combine(Path.GetTempPath(), $"survivethis-voice-{Guid.NewGuid():N}.wav");
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo(SayPath)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };
            // Arguments are passed as a list (no shell), and the text comes only from the fixed Lines table.
            foreach (string a in new[] { "-o", file, "--file-format=WAVE", "--data-format=LEI16@22050", text })
                psi.ArgumentList.Add(a);
            using var proc = System.Diagnostics.Process.Start(psi);
            if (proc == null) return null;
            if (!proc.WaitForExit(15000)) { try { proc.Kill(); } catch { } return null; }
            return proc.ExitCode == 0 && File.Exists(file) ? File.ReadAllBytes(file) : null;
        }
        catch
        {
            return null;
        }
        finally
        {
            try { if (File.Exists(file)) File.Delete(file); } catch { /* best effort */ }
        }
    }

    /// <summary>Renders one line synchronously on whichever platform engine is available; returns the byte count or -1.</summary>
    public static int RenderOneForTest(string key)
    {
        if (OperatingSystem.IsWindows()) return RenderOneWindows(key);
        if (OperatingSystem.IsMacOS() && SayToWave(Lines[key]) is { } wav && TryParseWave(wav, out byte[] pcm, out int rate))
            return AddAnnouncerEcho(pcm, rate).Length;
        return -1;
    }

    /// <summary>Prefers a male adult voice by name (SelectVoiceByHints misbehaves with invariant globalization).</summary>
    [SupportedOSPlatform("windows")]
    private static void PickVoice(System.Speech.Synthesis.SpeechSynthesizer synth)
    {
        try
        {
            var candidates = synth.GetInstalledVoices().Where(v => v.Enabled).Select(v => v.VoiceInfo)
                .OrderByDescending(v => v.Gender == System.Speech.Synthesis.VoiceGender.Male)
                .ThenByDescending(v => v.Name?.EndsWith("Desktop", StringComparison.Ordinal) == true)
                .ToList();
            foreach (var v in candidates)
            {
                try
                {
                    synth.SelectVoice(v.Name!);
                    synth.SetOutputToNull();
                    synth.Speak("a"); // some voices are listed but cannot be instantiated; skip those
                    return;
                }
                catch { /* try the next one */ }
            }
        }
        catch { /* keep the default voice */ }
    }

    /// <summary>Renders a single line synchronously (used by the automated test).</summary>
    [SupportedOSPlatform("windows")]
    private static int RenderOneWindows(string key)
    {
        using var synth = new System.Speech.Synthesis.SpeechSynthesizer();
        PickVoice(synth);
        using var ms = new MemoryStream();
        synth.SetOutputToWaveStream(ms);
        synth.Speak(Lines[key]);
        return TryParseWave(ms.ToArray(), out byte[] pcm, out int rate) ? AddAnnouncerEcho(pcm, rate).Length : -1;
    }

    /// <summary>Accepts 16-bit mono PCM WAV only.</summary>
    internal static bool TryParseWave(byte[] wav, out byte[] pcm, out int rate)
    {
        pcm = [];
        rate = 0;
        if (wav.Length < 44) return false;
        int pos = 12, channels = 0, bits = 0;
        while (pos + 8 <= wav.Length)
        {
            string id = System.Text.Encoding.ASCII.GetString(wav, pos, 4);
            int size = BitConverter.ToInt32(wav, pos + 4);
            if (id == "fmt ")
            {
                channels = BitConverter.ToInt16(wav, pos + 10);
                rate = BitConverter.ToInt32(wav, pos + 12);
                bits = BitConverter.ToInt16(wav, pos + 22);
            }
            else if (id == "data")
            {
                if ((channels != 1 && channels != 2) || bits != 16 || rate <= 0) return false;
                int len = Math.Min(size < 0 ? int.MaxValue : size, wav.Length - (pos + 8));
                int frame = 2 * channels;
                len -= len % frame;
                if (len <= 0) return false;
                if (channels == 1)
                {
                    pcm = new byte[len];
                    Buffer.BlockCopy(wav, pos + 8, pcm, 0, len);
                }
                else
                {
                    // Downmix stereo to mono by averaging the two channels.
                    pcm = new byte[len / 2];
                    for (int i = 0; i < len / frame; i++)
                    {
                        short l = BitConverter.ToInt16(wav, pos + 8 + i * 4), r = BitConverter.ToInt16(wav, pos + 8 + i * 4 + 2);
                        short m = (short)((l + r) / 2);
                        pcm[i * 2] = (byte)(m & 0xFF);
                        pcm[i * 2 + 1] = (byte)((m >> 8) & 0xFF);
                    }
                }
                return pcm.Length > 0;
            }
            pos += 8 + size + (size & 1);
        }
        return false;
    }

    private static byte[] AddAnnouncerEcho(byte[] pcm, int rate)
    {
        int n = pcm.Length / 2;
        // Trim the engine's leading/trailing silence so the line lands immediately.
        int first = 0, last = n - 1;
        while (first < n - 1 && Math.Abs((int)BitConverter.ToInt16(pcm, first * 2)) < 400) first++;
        while (last > first && Math.Abs((int)BitConverter.ToInt16(pcm, last * 2)) < 400) last--;
        first = Math.Max(0, first - (int)(rate * 0.02f));
        last = Math.Min(n - 1, last + (int)(rate * 0.05f));
        pcm = pcm[(first * 2)..((last + 1) * 2)];
        n = pcm.Length / 2;
        int delay = (int)(rate * 0.14f);
        int tail = delay * 3;
        var f = new float[n + tail];
        for (int i = 0; i < n; i++) f[i] = BitConverter.ToInt16(pcm, i * 2) / 32768f;
        for (int i = delay; i < f.Length; i++) f[i] += f[i - delay] * 0.32f;       // feedback echo
        float peak = 0.0001f;
        for (int i = 0; i < f.Length; i++) { f[i] = MathF.Tanh(f[i] * 1.6f); peak = MathF.Max(peak, MathF.Abs(f[i])); }
        var outBytes = new byte[f.Length * 2];
        for (int i = 0; i < f.Length; i++)
        {
            short v = (short)(f[i] / peak * 0.95f * short.MaxValue);
            outBytes[i * 2] = (byte)(v & 0xFF);
            outBytes[i * 2 + 1] = (byte)((v >> 8) & 0xFF);
        }
        return outBytes;
    }
}

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace SurviveThis;

/// <summary>
/// "Fancy mode" soundtrack: an 8-bar, 144 BPM hard-rock loop in A minor, fully synthesised
/// (distorted power chords, bass, drum kit and a lead guitar with echo). Rendered once on a background thread.
/// </summary>
public static class Music
{
    public const int Rate = 32000;
    private const float Bpm = 144f;
    private const int Bars = 8, StepsPerBar = 16;

    private static volatile byte[]? _pcm;
    private static bool _started;
    private static SoundEffect? _fx;
    private static SoundEffectInstance? _inst;

    public static bool Ready => _fx != null;

    public static void StartRendering()
    {
        if (_started) return;
        _started = true;
        Task.Run(() => { try { _pcm = ToPcm(Render()); } catch { _pcm = null; } });
    }

    /// <summary>Call every frame. Starts/pauses the loop according to <paramref name="active"/> and ducks the volume.</summary>
    public static void Update(bool active, float volume)
    {
        if (_fx == null && _pcm != null)
        {
            try
            {
                _fx = new SoundEffect(_pcm, Rate, AudioChannels.Mono);
                _inst = _fx.CreateInstance();
                _inst.IsLooped = true;
            }
            catch { _pcm = null; _started = true; return; }
        }
        if (_inst == null) return;
        try
        {
            _inst.Volume = Math.Clamp(volume, 0f, 1f);
            if (active && _inst.State != SoundState.Playing) _inst.Play();
            else if (!active && _inst.State == SoundState.Playing) _inst.Pause();
        }
        catch { /* audio device lost */ }
    }

    // --------------------------------------------------------------- synthesis

    private static float Hz(int midi) => 440f * MathF.Pow(2f, (midi - 69) / 12f);

    /// <summary>Renders one loop; exposed for tests. Returns mono float samples in [-1, 1].</summary>
    public static float[] Render()
    {
        float stepSec = 60f / Bpm / 4f;
        int stepLen = (int)(stepSec * Rate);
        int total = stepLen * StepsPerBar * Bars;
        var drums = new float[total];
        var bass = new float[total];
        var guitar = new float[total];
        var lead = new float[total];
        var rng = new Random(99);

        int[] roots = [45, 45, 41, 41, 48, 43, 45, 40];
        bool[] kickA = new bool[16], kickB = new bool[16];
        foreach (int s in new[] { 0, 6, 8, 10 }) kickA[s] = true;
        foreach (int s in new[] { 0, 3, 6, 8, 10, 14 }) kickB[s] = true;
        int[] chugSteps = [3, 4, 6, 8, 10, 11, 12, 14, 15];

        for (int bar = 0; bar < Bars; bar++)
        {
            int barStart = bar * StepsPerBar * stepLen;
            int root = roots[bar];
            for (int s = 0; s < StepsPerBar; s++)
            {
                int at = barStart + s * stepLen;
                // Drums.
                if ((bar % 2 == 0 ? kickA : kickB)[s]) Kick(drums, at);
                if (s == 4 || s == 12) Snare(drums, at, rng);
                if (s % 2 == 0) Hat(drums, at, s == 14 ? 0.16f : 0.045f, s % 4 == 0 ? 0.22f : 0.14f, rng);
                if (bar % 4 == 0 && s == 0) Crash(drums, at, rng);
                if (bar == 7 && s >= 12) Snare(drums, at, rng);

                // Bass: driving eighths with octave jumps.
                if (s % 2 == 0)
                {
                    int note = root - 12 + ((s == 6 || s == 14) ? 12 : 0);
                    Bass(bass, at, Hz(note), stepLen * 2 * 0.9f / Rate);
                }
            }

            // Rhythm guitar: held chord on the one, palm-muted chugs after.
            Power(guitar, barStart, root + 12, 3.2f * stepSec);
            foreach (int s in chugSteps) Power(guitar, barStart + s * stepLen, root + 12, 0.09f);
        }

        foreach (var (bar, step, len, midi) in Melody)
            Lead(lead, bar * StepsPerBar * stepLen + step * stepLen, Hz(midi), len * stepSec * 0.95f);
        Echo(lead, (int)(stepLen * 3), 0.38f);
        Echo(lead, (int)(stepLen * 6), 0.2f);

        var mix = new float[total];
        for (int i = 0; i < total; i++)
        {
            float g = SoftClip(guitar[i] * 1.0f);
            mix[i] = drums[i] * 0.9f + bass[i] * 0.75f + g * 0.55f + lead[i] * 0.34f;
        }

        // Master: gentle glue compression via soft clip, then normalise.
        float peak = 0.0001f;
        for (int i = 0; i < total; i++) { mix[i] = SoftClip(mix[i] * 1.1f); peak = MathF.Max(peak, MathF.Abs(mix[i])); }
        float norm = 0.92f / peak;
        for (int i = 0; i < total; i++) mix[i] *= norm;
        return mix;
    }

    private static readonly (int Bar, int Step, int Len, int Midi)[] Melody =
    [
        (0, 0, 3, 69), (0, 4, 2, 72), (0, 6, 2, 74), (0, 8, 6, 76), (0, 14, 2, 74),
        (1, 0, 3, 72), (1, 4, 2, 74), (1, 6, 2, 76), (1, 8, 4, 79), (1, 12, 4, 76),
        (2, 0, 3, 77), (2, 4, 2, 76), (2, 6, 2, 72), (2, 8, 6, 69), (2, 14, 2, 72),
        (3, 0, 4, 72), (3, 4, 4, 77), (3, 8, 4, 76), (3, 12, 4, 72),
        (4, 0, 3, 79), (4, 4, 2, 76), (4, 6, 2, 72), (4, 8, 6, 76), (4, 14, 2, 79),
        (5, 0, 3, 74), (5, 4, 2, 79), (5, 6, 2, 83), (5, 8, 6, 81), (5, 14, 2, 79),
        (6, 0, 2, 81), (6, 2, 2, 79), (6, 4, 2, 76), (6, 6, 2, 74), (6, 8, 4, 72), (6, 12, 4, 69),
        (7, 0, 4, 76), (7, 4, 4, 80), (7, 8, 4, 83), (7, 12, 4, 80),
    ];

    private static float SoftClip(float x) => MathF.Tanh(x);

    private static void Add(float[] buf, int start, float[] src)
    {
        for (int i = 0; i < src.Length; i++) buf[(start + i) % buf.Length] += src[i]; // wraps so tails loop seamlessly
    }

    private static void Kick(float[] buf, int at)
    {
        int n = (int)(0.22f * Rate);
        var s = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float f = 42f + 110f * MathF.Exp(-t * 28f);
            phase += MathHelper.TwoPi * f / Rate;
            s[i] = MathF.Sin(phase) * MathF.Exp(-t * 14f) * 1.0f + (i < 90 ? (1f - i / 90f) * 0.35f : 0f);
        }
        Add(buf, at, s);
    }

    private static void Snare(float[] buf, int at, Random rng)
    {
        int n = (int)(0.2f * Rate);
        var s = new float[n];
        float lp = 0f, phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float noise = (float)(rng.NextDouble() * 2 - 1);
            lp += (noise - lp) * 0.65f;           // brighten
            phase += MathHelper.TwoPi * 185f / Rate;
            s[i] = (noise * 0.55f + MathF.Sin(phase) * 0.4f) * MathF.Exp(-t * 20f) * 0.8f;
        }
        Add(buf, at, s);
    }

    private static void Hat(float[] buf, int at, float len, float amp, Random rng)
    {
        int n = (int)(len * Rate);
        var s = new float[n];
        float prev = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float noise = (float)(rng.NextDouble() * 2 - 1);
            float hp = noise - prev; prev = noise;            // crude high-pass
            s[i] = hp * 0.5f * MathF.Exp(-t / (len * 0.35f)) * amp * 2f;
        }
        Add(buf, at, s);
    }

    private static void Crash(float[] buf, int at, Random rng)
    {
        int n = (int)(1.2f * Rate);
        var s = new float[n];
        float prev = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float noise = (float)(rng.NextDouble() * 2 - 1);
            float hp = noise - prev * 0.9f; prev = noise;
            s[i] = hp * MathF.Exp(-t * 3.2f) * 0.18f;
        }
        Add(buf, at, s);
    }

    private static void Bass(float[] buf, int at, float hz, float seconds)
    {
        int n = Math.Max(1, (int)(seconds * Rate));
        var s = new float[n];
        float ph = 0f, lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            ph += hz / Rate;
            float saw = 2f * (ph - MathF.Floor(ph)) - 1f;
            float sub = MathF.Sin(MathHelper.TwoPi * ph);
            lp += (saw - lp) * 0.12f;
            float env = MathF.Min(1f, i / 60f) * MathF.Exp(-t * 3.5f);
            s[i] = MathF.Tanh((lp * 1.6f + sub * 0.9f) * 1.4f) * env * 0.7f;
        }
        Add(buf, at, s);
    }

    /// <summary>Distorted power chord: root + fifth + octave, three slightly detuned saws each, heavy overdrive.</summary>
    private static void Power(float[] buf, int at, int rootMidi, float seconds)
    {
        int n = Math.Max(1, (int)(seconds * Rate));
        var s = new float[n];
        float[] hz = [Hz(rootMidi), Hz(rootMidi + 7), Hz(rootMidi + 12)];
        var ph = new float[9];
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float sum = 0f;
            for (int k = 0; k < 9; k++)
            {
                float detune = 1f + ((k % 3) - 1) * 0.004f;
                ph[k] += hz[k / 3] * detune / Rate;
                sum += 2f * (ph[k] - MathF.Floor(ph[k])) - 1f;
            }
            float driven = MathF.Tanh(sum * 0.55f * 5f);          // heavy distortion
            lp += (driven - lp) * 0.32f;                          // tame fizz
            float env = MathF.Min(1f, i / 40f) * (seconds > 0.5f ? MathF.Exp(-t * 1.1f) : MathF.Exp(-t * 18f));
            s[i] = lp * env * 0.7f;
        }
        Add(buf, at, s);
    }

    private static void Lead(float[] buf, int at, float hz, float seconds)
    {
        int n = Math.Max(1, (int)(seconds * Rate));
        var s = new float[n];
        float ph = 0f, ph2 = 0f, lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float vib = 1f + 0.006f * MathF.Sin(MathHelper.TwoPi * 5.6f * t) * MathF.Min(1f, t * 6f);
            ph += hz * vib / Rate;
            ph2 += hz * vib * 1.003f / Rate;
            float saw = (2f * (ph - MathF.Floor(ph)) - 1f) * 0.5f + (2f * (ph2 - MathF.Floor(ph2)) - 1f) * 0.5f;
            float driven = MathF.Tanh(saw * 3.2f);
            lp += (driven - lp) * 0.28f;
            float env = MathF.Min(1f, i / 120f) * MathF.Min(1f, (n - i) / 400f) * (0.75f + 0.25f * MathF.Exp(-t * 4f));
            s[i] = lp * env * 0.8f;
        }
        Add(buf, at, s);
    }

    private static void Echo(float[] buf, int delay, float feedback)
    {
        var copy = (float[])buf.Clone();
        for (int i = 0; i < buf.Length; i++)
            buf[i] += copy[(i - delay + buf.Length) % buf.Length] * feedback; // circular so the loop point stays clean
    }

    public static byte[] ToPcm(float[] samples)
    {
        var bytes = new byte[samples.Length * 2];
        for (int i = 0; i < samples.Length; i++)
        {
            short v = (short)(Math.Clamp(samples[i], -1f, 1f) * short.MaxValue);
            bytes[i * 2] = (byte)(v & 0xFF);
            bytes[i * 2 + 1] = (byte)((v >> 8) & 0xFF);
        }
        return bytes;
    }
}

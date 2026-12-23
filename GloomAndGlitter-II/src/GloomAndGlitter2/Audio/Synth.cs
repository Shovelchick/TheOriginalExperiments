namespace GloomAndGlitter2.Audio;

/// <summary>Tiny offline software synthesiser. Everything renders to mono float buffers at <see cref="Rate"/>.</summary>
public static class Synth
{
    public const int Rate = 22050;

    public enum Inst { Organ, Choir, Bell, Harpsichord, Bass, Strings, Chime, DiscoSynth, Kick, Snare, Hat, Timpani, PipeLead }

    public static float MidiToHz(float midi) => 440f * MathF.Pow(2f, (midi - 69f) / 12f);

    /// <summary>Renders one note into <paramref name="buf"/>, wrapping past the end (for seamless loops) when <paramref name="wrap"/>.</summary>
    public static void Note(float[] buf, double startSec, double durSec, float midi, Inst inst, float vol, Random rng, bool wrap = true)
    {
        float f = MidiToHz(midi);
        int start = (int)(startSec * Rate);
        float release = inst switch
        {
            Inst.Bell or Inst.Chime => 2.5f,
            Inst.Harpsichord => 0.6f,
            Inst.Organ or Inst.PipeLead => 0.25f,
            Inst.Choir or Inst.Strings => 0.8f,
            Inst.Timpani => 1.2f,
            _ => 0.15f,
        };
        int len = (int)((durSec + release) * Rate);
        float attack = inst switch { Inst.Choir => 0.25f, Inst.Strings => 0.18f, Inst.Organ => 0.03f, Inst.PipeLead => 0.04f, _ => 0.003f };
        int dur = (int)(durSec * Rate);

        float[]? ks = null;
        if (inst == Inst.Harpsichord)
        {
            int period = Math.Max(2, (int)(Rate / f));
            ks = new float[period];
            for (int i = 0; i < period; i++) ks[i] = (float)(rng.NextDouble() * 2 - 1);
        }
        double ph = 0, ph2 = 0, ph3 = 0;
        float lp = 0;
        float detune = 1.0035f;
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)Rate;
            float env = t < attack ? t / attack : 1f;
            if (i > dur) env *= MathF.Max(0, 1f - (i - dur) / (release * Rate));
            float s = 0;
            double inc = f / (double)Rate;
            switch (inst)
            {
                case Inst.Organ:
                {
                    float trem = 1 + 0.04f * MathF.Sin(t * 6.2f * MathF.Tau);
                    s = (float)(Math.Sin(ph * Math.Tau) * 0.5 + Math.Sin(ph * 2 * Math.Tau) * 0.35 + Math.Sin(ph * 3 * Math.Tau) * 0.2
                        + Math.Sin(ph * 4 * Math.Tau) * 0.15 + Math.Sin(ph * 6 * Math.Tau) * 0.08 + Math.Sin(ph * 8 * Math.Tau) * 0.06) * trem;
                    break;
                }
                case Inst.PipeLead:
                    s = (float)(Math.Sin(ph * Math.Tau) * 0.6 + Math.Sin(ph * 2 * Math.Tau) * 0.3 + Math.Sin(ph * 3 * Math.Tau) * 0.25 + Math.Sin(ph * 5 * Math.Tau) * 0.1);
                    s *= 1 + 0.03f * MathF.Sin(t * 5.5f * MathF.Tau);
                    break;
                case Inst.Choir:
                case Inst.Strings:
                {
                    float vib = 1 + 0.004f * MathF.Sin(t * 5f * MathF.Tau);
                    float saw = (float)((ph % 1) * 2 - 1) + (float)((ph2 % 1) * 2 - 1) + (float)((ph3 % 1) * 2 - 1);
                    ph2 += inc * detune * vib;
                    ph3 += inc / detune * vib;
                    float cutoff = inst == Inst.Choir ? 0.06f : 0.12f;
                    lp += (saw / 3 - lp) * cutoff;
                    s = lp * 2.2f;
                    inc *= vib;
                    break;
                }
                case Inst.Bell:
                {
                    s = (float)(Math.Sin(ph * Math.Tau) * MathF.Exp(-t * 1.2f) + Math.Sin(ph * 2.76 * Math.Tau) * 0.5 * MathF.Exp(-t * 2.5f)
                        + Math.Sin(ph * 5.4 * Math.Tau) * 0.3 * MathF.Exp(-t * 4f) + Math.Sin(ph * 0.5 * Math.Tau) * 0.3 * MathF.Exp(-t * 0.8f));
                    env = MathF.Min(1, t / 0.002f);
                    break;
                }
                case Inst.Chime:
                    s = (float)(Math.Sin(ph * Math.Tau) + Math.Sin(ph * 4.2 * Math.Tau) * 0.3) * MathF.Exp(-t * 3.5f);
                    env = MathF.Min(1, t / 0.002f);
                    break;
                case Inst.Harpsichord:
                {
                    int p = ks!.Length;
                    int idx = i % p;
                    float next = ks[(idx + 1) % p];
                    float v = ks[idx];
                    ks[idx] = (v + next) * 0.5f * 0.996f;
                    s = v * 0.8f;
                    break;
                }
                case Inst.Bass:
                    s = (float)(Math.Sin(ph * Math.Tau) * 0.8 + (Math.Abs((ph % 1) * 4 - 2) - 1) * 0.3);
                    break;
                case Inst.DiscoSynth:
                {
                    float sq = (ph % 1) < 0.5 ? 1 : -1;
                    lp += (sq - lp) * (0.05f + 0.4f * MathF.Exp(-t * 6));
                    s = lp * 0.7f;
                    break;
                }
                case Inst.Kick:
                {
                    float kf = 45 + 110 * MathF.Exp(-t * 30);
                    ph += kf / Rate - inc;
                    s = MathF.Sin((float)(ph * Math.Tau)) * MathF.Exp(-t * 9);
                    break;
                }
                case Inst.Snare:
                    s = ((float)rng.NextDouble() * 2 - 1) * MathF.Exp(-t * 18) * 0.8f + MathF.Sin(t * 190 * MathF.Tau) * MathF.Exp(-t * 25) * 0.4f;
                    break;
                case Inst.Hat:
                {
                    float n = (float)rng.NextDouble() * 2 - 1;
                    s = (n - lp) * MathF.Exp(-t * 60) * 0.5f;
                    lp = n;
                    break;
                }
                case Inst.Timpani:
                    s = (float)(Math.Sin(ph * Math.Tau) * 0.9 + Math.Sin(ph * 1.5 * Math.Tau) * 0.3) * MathF.Exp(-t * 2.2f)
                        + ((float)rng.NextDouble() * 2 - 1) * MathF.Exp(-t * 40) * 0.2f;
                    env = 1;
                    break;
            }
            ph += inc;
            int at = start + i;
            if (at >= buf.Length)
            {
                if (!wrap) break;
                at %= buf.Length;
            }
            if (at >= 0) buf[at] += s * env * vol;
        }
    }

    /// <summary>Schroeder reverb: four combs and two all-passes. Big, cold, cathedral-like.</summary>
    public static float[] Reverb(float[] dry, float mix, float room, bool wrap)
    {
        int extra = wrap ? 0 : Rate * 2;
        var wet = new float[dry.Length + extra];
        int[] combs = [1557, 1617, 1491, 1422];
        foreach (var d in combs)
        {
            var line = new float[d];
            int idx = 0;
            // Two passes over the input when wrapping so the tail flows into the loop start.
            int total = wrap ? dry.Length * 2 : wet.Length;
            for (int n = 0; n < total; n++)
            {
                float x = n < dry.Length ? dry[n] : (wrap ? dry[n - dry.Length] : 0);
                float y = line[idx];
                line[idx] = x + y * room;
                idx = (idx + 1) % d;
                int o = wrap ? n % dry.Length : n;
                if (!wrap || n >= dry.Length) wet[o] += y * 0.25f;
            }
        }
        foreach (var d in new[] { 225, 556 })
        {
            var line = new float[d];
            int idx = 0;
            for (int n = 0; n < wet.Length; n++)
            {
                float b = line[idx];
                float y = -wet[n] + b;
                line[idx] = wet[n] + b * 0.5f;
                wet[n] = y;
                idx = (idx + 1) % d;
            }
        }
        var outBuf = new float[wet.Length];
        for (int n = 0; n < outBuf.Length; n++) outBuf[n] = (n < dry.Length ? dry[n] : 0) * (1 - mix) + wet[n] * mix;
        return outBuf;
    }

    /// <summary>Normalises to a peak and converts to 16-bit little-endian PCM.</summary>
    public static byte[] ToPcm16(float[] buf, float peak = 0.85f)
    {
        float max = 0.0001f;
        foreach (var v in buf) max = MathF.Max(max, MathF.Abs(v));
        float k = peak / max;
        var bytes = new byte[buf.Length * 2];
        for (int i = 0; i < buf.Length; i++)
        {
            short s = (short)Math.Clamp(buf[i] * k * 32767f, -32768f, 32767f);
            bytes[i * 2] = (byte)s;
            bytes[i * 2 + 1] = (byte)(s >> 8);
        }
        return bytes;
    }
}

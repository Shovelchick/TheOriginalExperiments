using System.Buffers.Binary;

namespace Aetherfall.Client.Audio;

/// <summary>
/// A small offline software synthesizer: modelled instruments mixed into a stereo buffer with a room reverb.
/// Everything is computed from code, so the game ships no recordings. Deterministic for a given score.
/// </summary>
internal sealed class Synth
{
    public const int Rate = 44100;
    private readonly float[] _l, _r, _send;
    private readonly bool _loop;
    private uint _noise = 0x9E3779B9;

    public Synth(double seconds, bool loop)
    {
        int n = (int)(seconds * Rate);
        _l = new float[n]; _r = new float[n]; _send = new float[n];
        _loop = loop;
    }

    public static double Hz(double midi) => 440 * Math.Pow(2, (midi - 69) / 12.0);

    private float Noise()
    {
        _noise ^= _noise << 13; _noise ^= _noise >> 17; _noise ^= _noise << 5;
        return (_noise & 0xFFFF) / 32768f - 1f;
    }

    private void Put(int index, float sample, float pan, float wet)
    {
        if (index >= _l.Length)
        {
            if (!_loop) return;
            index %= _l.Length;
        }
        _l[index] += sample * MathF.Sqrt((1 - pan) * 0.5f);
        _r[index] += sample * MathF.Sqrt((1 + pan) * 0.5f);
        _send[index] += sample * wet;
    }

    private static float Env(double t, double dur, double attack, double release) =>
        (float)(Math.Min(1, t / attack) * (t > dur ? Math.Max(0, 1 - (t - dur) / release) : 1));

    private static double PolySaw(double phase, double step)
    {
        double v = 2 * phase - 1;
        if (phase < step) { double x = phase / step; v -= x + x - x * x - 1; }
        else if (phase > 1 - step) { double x = (phase - 1) / step; v -= x * x + x + x + 1; }
        return v;
    }

    /// <summary>String section: detuned bowed voices through a gentle low-pass, with delayed vibrato.</summary>
    public void Strings(double start, double dur, double midi, double vol, float pan = 0, double attack = 0.45, double bright = 2200)
    {
        const double release = 0.9;
        double[] phase = [0.13, 0.51, 0.87, 0.31];
        double[] detune = [0.9952, 0.9989, 1.0016, 1.0051];
        double f = Hz(midi), lp1 = 0, lp2 = 0;
        double k = 1 - Math.Exp(-2 * Math.PI * Math.Min(bright + f, 9000) / Rate);
        int offset = (int)(start * Rate), count = (int)((dur + release) * Rate);
        for (int i = 0; i < count; i++)
        {
            double t = i / (double)Rate;
            double vib = 1 + 0.0035 * Math.Min(1, t) * Math.Sin(2 * Math.PI * 5.1 * t);
            double s = 0;
            for (int v = 0; v < 4; v++)
            {
                double step = f * detune[v] * vib / Rate;
                phase[v] += step; if (phase[v] >= 1) phase[v] -= 1;
                s += PolySaw(phase[v], step);
            }
            lp1 += k * (s * 0.25 - lp1); lp2 += k * (lp1 - lp2);
            Put(offset + i, (float)(lp2 * vol) * Env(t, dur, attack, release), pan, 0.5f);
        }
    }

    /// <summary>Brass: harmonics open up as the note swells.</summary>
    public void Horn(double start, double dur, double midi, double vol, float pan = 0)
    {
        const double release = 0.35;
        double f = Hz(midi), phase = 0;
        int offset = (int)(start * Rate), count = (int)((dur + release) * Rate);
        for (int i = 0; i < count; i++)
        {
            double t = i / (double)Rate;
            float env = Env(t, dur, 0.09, release);
            double bright = 0.32 + 0.45 * env * Math.Exp(-0.5 * t);
            phase += f * (1 + 0.004 * Math.Min(1, t * 0.8) * Math.Sin(2 * Math.PI * 4.6 * t)) / Rate;
            double w = 2 * Math.PI * phase, s = 0, amp = 1;
            for (int h = 1; h <= 7 && f * h < Rate / 2.0; h++) { s += amp * Math.Sin(w * h); amp *= bright; }
            Put(offset + i, (float)(s * 0.45 * vol) * env, pan, 0.55f);
        }
    }

    /// <summary>Plucked string (Karplus-Strong): harp or lute depending on damping.</summary>
    public void Harp(double start, double midi, double vol, float pan = 0, double sustain = 2.2)
    {
        int period = Math.Max(2, (int)(Rate / Hz(midi)));
        var line = new float[period];
        float last = 0;
        for (int i = 0; i < period; i++) { last = 0.55f * Noise() + 0.45f * last; line[i] = last; }
        int offset = (int)(start * Rate), count = (int)(sustain * Rate);
        for (int i = 0, p = 0; i < count; i++, p = (p + 1) % period)
        {
            float s = line[p];
            line[p] = 0.4975f * (s + line[(p + 1) % period]);
            float fade = Math.Min(1, (count - i) / (0.2f * Rate));
            Put(offset + i, (float)(s * vol) * fade, pan, 0.4f);
        }
    }

    private struct Band
    {
        private double _b0, _a1, _a2, _x1, _x2, _y1, _y2;
        public Band(double freq, double q)
        {
            double w = 2 * Math.PI * freq / Rate, alpha = Math.Sin(w) / (2 * q), a0 = 1 + alpha;
            _b0 = alpha / a0; _a1 = -2 * Math.Cos(w) / a0; _a2 = (1 - alpha) / a0;
            _x1 = _x2 = _y1 = _y2 = 0;
        }
        public double Run(double x)
        {
            double y = _b0 * (x - _x2) - _a1 * _y1 - _a2 * _y2;
            _x2 = _x1; _x1 = x; _y2 = _y1; _y1 = y;
            return y;
        }
    }

    /// <summary>Wordless choir: a voiced source shaped by the formants of an "ah" vowel.</summary>
    public void Choir(double start, double dur, double midi, double vol, float pan = 0)
    {
        const double release = 1.1;
        double f = Hz(midi);
        double[] phase = [0.2, 0.6, 0.9];
        double[] detune = [0.994, 1.0, 1.0063];
        Band a = new(730, 7), b = new(1100, 8), c = new(2650, 9);
        int offset = (int)(start * Rate), count = (int)((dur + release) * Rate);
        for (int i = 0; i < count; i++)
        {
            double t = i / (double)Rate, s = 0;
            for (int v = 0; v < 3; v++)
            {
                double step = f * detune[v] * (1 + 0.006 * Math.Sin(2 * Math.PI * (4.7 + v * 0.4) * t + v)) / Rate;
                phase[v] += step; if (phase[v] >= 1) phase[v] -= 1;
                s += PolySaw(phase[v], step);
            }
            s = s / 3 + 0.04 * Noise();
            double o = a.Run(s) * 3.2 + b.Run(s) * 2.1 + c.Run(s) * 0.9;
            Put(offset + i, (float)(o * vol) * Env(t, dur, 0.6, release), pan, 0.75f);
        }
    }

    public void Flute(double start, double dur, double midi, double vol, float pan = 0)
    {
        const double release = 0.25;
        double f = Hz(midi), phase = 0;
        Band breath = new(Math.Min(f * 2, 8000), 4);
        int offset = (int)(start * Rate), count = (int)((dur + release) * Rate);
        for (int i = 0; i < count; i++)
        {
            double t = i / (double)Rate;
            phase += f * (1 + 0.007 * Math.Min(1, Math.Max(0, t - 0.25) * 2) * Math.Sin(2 * Math.PI * 5.4 * t)) / Rate;
            double w = 2 * Math.PI * phase;
            double s = Math.Sin(w) + 0.22 * Math.Sin(2 * w) + 0.07 * Math.Sin(3 * w) + breath.Run(Noise()) * (0.5 + 2 * Math.Exp(-18 * t));
            Put(offset + i, (float)(s * 0.7 * vol) * Env(t, dur, 0.07, release), pan, 0.55f);
        }
    }

    public void Bell(double start, double midi, double vol, float pan = 0, double length = 2.5)
    {
        double f = Hz(midi);
        (double ratio, double amp, double decay)[] partials = [(1, 1, 1.6), (2.76, 0.5, 2.6), (5.4, 0.28, 4.5), (8.9, 0.12, 7)];
        int offset = (int)(start * Rate), count = (int)(length * Rate);
        for (int i = 0; i < count; i++)
        {
            double t = i / (double)Rate, s = 0;
            foreach (var (ratio, amp, decay) in partials)
                if (f * ratio < Rate / 2.0) s += amp * Math.Exp(-decay * t) * Math.Sin(2 * Math.PI * f * ratio * t);
            Put(offset + i, (float)(s * 0.5 * vol * Math.Min(1, t / 0.002)) * Math.Min(1f, (count - i) / (0.1f * Rate)), pan, 0.6f);
        }
    }

    /// <summary>Large skin drum (taiko / timpani): a falling membrane tone plus the stick's noise.</summary>
    public void Drum(double start, double midi, double vol, float pan = 0, double decay = 6)
    {
        double f = Hz(midi), phase = 0, lp = 0;
        int offset = (int)(start * Rate), count = (int)(Math.Min(2.5, 7 / decay) * Rate);
        for (int i = 0; i < count; i++)
        {
            double t = i / (double)Rate;
            phase += f * (1 + 1.1 * Math.Exp(-28 * t)) / Rate;
            lp += 0.16 * (Noise() - lp);
            double s = Math.Sin(2 * Math.PI * phase) * Math.Exp(-decay * t)
                     + 0.35 * Math.Sin(2 * Math.PI * phase * 1.59) * Math.Exp(-decay * 2 * t)
                     + 1.4 * lp * Math.Exp(-38 * t);
            Put(offset + i, (float)(s * vol * Math.Min(1, t / 0.003)), pan, 0.3f);
        }
    }

    /// <summary>Filtered noise with a rise and fall: cymbals, wind, fire, surf.</summary>
    public void Wash(double start, double rise, double fall, double vol, double lowHz, double highHz, float pan = 0, double wet = 0.4, double sweep = 0)
    {
        double a = 0, b = 0;
        int offset = (int)(start * Rate), count = (int)((rise + fall) * Rate);
        for (int i = 0; i < count; i++)
        {
            double t = i / (double)Rate;
            double slide = 1 + sweep * t / (rise + fall);
            double hi = 1 - Math.Exp(-2 * Math.PI * Math.Min(highHz * slide, 16000) / Rate);
            double lo = 1 - Math.Exp(-2 * Math.PI * lowHz * slide / Rate);
            a += hi * (Noise() - a); b += lo * (a - b);
            double env = t < rise ? Math.Pow(t / rise, 2) : Math.Pow(Math.Max(0, 1 - (t - rise) / fall), 2);
            Put(offset + i, (float)((a - b) * env * vol), pan, (float)wet);
        }
    }

    /// <summary>A sine or square sweep, used for magical and chip-style effects.</summary>
    public void Sweep(double start, double dur, double fromHz, double toHz, double vol, bool square = false, float pan = 0, double wet = 0.3)
    {
        double phase = 0;
        int offset = (int)(start * Rate), count = (int)(dur * Rate);
        for (int i = 0; i < count; i++)
        {
            double p = i / (double)count;
            phase += fromHz * Math.Pow(toHz / fromHz, p) / Rate;
            double s = square ? (phase % 1 < 0.5 ? 0.6 : -0.6) : Math.Sin(2 * Math.PI * phase);
            double env = Math.Min(1, i / (0.006 * Rate)) * Math.Pow(1 - p, square ? 0.6 : 1.6);
            Put(offset + i, (float)(s * env * vol), pan, (float)wet);
        }
    }

    /// <summary>Chip voice: pulse (duty &gt; 0) or stepped triangle (duty == 0).</summary>
    public void Chip(double start, double dur, double midi, double vol, double duty = 0.5, float pan = 0)
    {
        double f = Hz(midi), phase = 0;
        int offset = (int)(start * Rate), count = (int)(dur * Rate);
        for (int i = 0; i < count; i++)
        {
            phase += f / Rate; if (phase >= 1) phase -= 1;
            double s = duty > 0 ? (phase < duty ? 1 : -1) : Math.Round((Math.Abs(phase * 4 - 2) - 1) * 7) / 7;
            double env = Math.Min(1, i / 90.0) * Math.Min(1, (count - i) / (0.02 * Rate)) * (1 - 0.45 * i / count);
            Put(offset + i, (float)(s * env * vol), pan, 0.08f);
        }
    }

    public void ChipNoise(double start, double dur, double vol, int hold = 6)
    {
        int offset = (int)(start * Rate), count = (int)(dur * Rate);
        float v = 0;
        for (int i = 0; i < count; i++)
        {
            if (i % hold == 0) v = Noise() > 0 ? 1 : -1;
            Put(offset + i, (float)(v * vol * Math.Pow(1 - i / (double)count, 2)), 0, 0);
        }
    }

    private void Reverb(float amount, float room)
    {
        int[] combs = [1557, 1617, 1491, 1422, 1277, 1356];
        int[] passes = [556, 441, 341];
        for (int ch = 0; ch < 2; ch++)
        {
            var target = ch == 0 ? _l : _r;
            var wet = new float[_send.Length];
            // A looping piece is run through twice so the tail of the end is already sounding at the start.
            var cb = combs.Select(c => new float[c + ch * 23]).ToArray();
            var store = new float[combs.Length];
            var ap = passes.Select(c => new float[c + ch * 23]).ToArray();
            for (int pass = _loop ? 0 : 1; pass < 2; pass++)
                for (int i = 0; i < _send.Length; i++)
                {
                    float input = _send[i] * 0.16f, sum = 0;
                    int clock = i + (pass * _send.Length);
                    for (int c = 0; c < cb.Length; c++)
                    {
                        int p = clock % cb[c].Length;
                        float o = cb[c][p];
                        store[c] = o * 0.72f + store[c] * 0.28f;
                        cb[c][p] = input + store[c] * room;
                        sum += o;
                    }
                    for (int a = 0; a < ap.Length; a++)
                    {
                        int p = clock % ap[a].Length;
                        float o = ap[a][p];
                        ap[a][p] = sum + o * 0.5f;
                        sum = o - sum;
                    }
                    if (pass == 1) wet[i] = sum;
                }
            for (int i = 0; i < wet.Length; i++) target[i] += wet[i] * amount;
        }
    }

    /// <summary>Applies the reverb, normalizes to the requested peak and returns interleaved 16-bit stereo PCM.</summary>
    public byte[] Render(float peak = 0.9f, float reverb = 0.5f, float room = 0.84f)
    {
        Reverb(reverb, room);
        float max = 1e-6f;
        for (int i = 0; i < _l.Length; i++) max = MathF.Max(max, MathF.Max(MathF.Abs(_l[i]), MathF.Abs(_r[i])));
        float gain = peak / max;
        var pcm = new byte[_l.Length * 4];
        for (int i = 0; i < _l.Length; i++)
        {
            BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i * 4), (short)(_l[i] * gain * short.MaxValue));
            BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i * 4 + 2), (short)(_r[i] * gain * short.MaxValue));
        }
        return pcm;
    }
}

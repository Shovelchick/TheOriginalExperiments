using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace SanctumOfAshesII.Core;

/// <summary>
/// Synthesizes all sound effects in memory: layered, filtered and lightly reverberated PCM with
/// several variations per cue, positioned in stereo relative to the listener. No audio assets.
/// </summary>
public sealed class AudioSynth : IDisposable
{
    private const int Rate = 44100;
    private readonly Dictionary<string, SoundEffect[]> _sounds = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _lastPlayed = new(StringComparer.Ordinal);
    private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
    private readonly Random _rng = new(5);
    private bool _available = true;

    public float MasterVolume { get; set; } = 0.8f;

    /// <summary>World position of the hero; positional cues pan and fade around it.</summary>
    public Vector3 Listener { get; set; }

    /// <summary>World-space direction that corresponds to screen right.</summary>
    public Vector3 ListenerRight { get; set; } = Vector3.Right;

    public AudioSynth()
    {
        try
        {
            Add("slash", 4, (v, r) => Mix(0.2f,
                Noise(r, 0.17f, t => MathHelper.Lerp(5200f, 900f, t) + v * 300f, t => Swell(t, 0.35f), 0.55f, highPass: 500f),
                Tone(0.12f, t => MathHelper.Lerp(2400f, 1300f, t) + v * 90f, t => MathF.Exp(-t * 6f), 0.05f)), 0.12f);
            Add("cleave", 3, (v, r) => Mix(0.42f,
                Noise(r, 0.34f, t => MathHelper.Lerp(3200f, 300f, t), t => Swell(t, 0.3f), 0.8f, highPass: 120f),
                Tone(0.3f, t => MathHelper.Lerp(190f - v * 14f, 52f, t), t => MathF.Exp(-t * 4f), 0.4f),
                Tone(0.25f, t => 1650f + v * 120f, t => MathF.Exp(-t * 9f), 0.06f)), 0.2f);
            Add("hit", 5, (v, r) => Mix(0.2f,
                Tone(0.16f, t => MathHelper.Lerp(160f + v * 18f, 45f, t), t => MathF.Exp(-t * 7f), 0.6f),
                Noise(r, 0.09f, _ => 2400f + v * 260f, t => MathF.Exp(-t * 9f), 0.5f, highPass: 300f)), 0.1f);
            Add("crit", 3, (v, r) => Mix(0.34f,
                Tone(0.24f, t => MathHelper.Lerp(230f, 55f, t), t => MathF.Exp(-t * 6f), 0.62f),
                Noise(r, 0.14f, _ => 5200f, t => MathF.Exp(-t * 8f), 0.55f, highPass: 900f),
                Bell(0.32f, 1180f + v * 140f, 0.16f)), 0.2f);
            Add("death", 4, (v, r) => Mix(0.5f,
                Tone(0.34f, t => MathHelper.Lerp(260f - v * 30f, 60f, t) * (1f + MathF.Sin(t * 70f) * 0.08f), t => Swell(t, 0.15f), 0.26f, saw: true),
                Noise(r, 0.4f, t => MathHelper.Lerp(1500f, 180f, t), t => MathF.Exp(-t * 4f), 0.45f)), 0.25f);
            Add("meteor", 3, (v, r) => Mix(1.3f,
                Tone(1.0f, t => MathHelper.Lerp(110f - v * 9f, 24f, MathF.Sqrt(t)), t => MathF.Exp(-t * 4f), 0.8f),
                Noise(r, 1.1f, t => MathHelper.Lerp(2600f, 110f, MathF.Sqrt(t)), t => MathF.Exp(-t * 4.2f), 1.0f),
                Noise(r, 0.12f, _ => 9000f, t => MathF.Exp(-t * 6f), 0.5f, highPass: 2000f)), 0.3f);
            Add("frost", 3, (v, r) => Mix(0.8f,
                Bell(0.7f, 1174.7f + v * 40f, 0.14f), Bell(0.6f, 1568f + v * 52f, 0.11f), Bell(0.5f, 2349f, 0.08f),
                Noise(r, 0.4f, _ => 9000f, t => MathF.Exp(-t * 6f), 0.3f, highPass: 3500f)), 0.35f);
            Add("lightning", 3, (v, r) => Mix(0.7f,
                Noise(r, 0.45f, t => 7000f - t * 4000f, t => MathF.Exp(-t * 5f) * (MathF.Sin(t * (150f + v * 23f)) > -0.2f ? 1f : 0.2f), 0.9f, highPass: 900f),
                Tone(0.35f, t => MathHelper.Lerp(900f, 70f, t), t => MathF.Exp(-t * 6f), 0.28f, saw: true),
                Tone(0.6f, _ => 52f + v * 4f, t => MathF.Exp(-t * 3f), 0.35f)), 0.3f);
            Add("aegis", 1, (v, r) => Mix(1.2f,
                Tone(1.0f, _ => 220f, t => Swell(t, 0.25f), 0.2f), Tone(1.0f, _ => 329.6f, t => Swell(t, 0.3f), 0.17f),
                Tone(1.0f, _ => 440.8f, t => Swell(t, 0.35f), 0.14f), Bell(0.9f, 880f, 0.1f)), 0.4f);
            Add("roar", 3, (v, r) => Mix(1.6f,
                Tone(1.3f, t => (78f - v * 7f) * (1f + MathF.Sin(t * 95f) * 0.07f) * (1f - t * 0.35f), t => Swell(t, 0.18f), 0.45f, saw: true),
                Tone(1.3f, t => (117f - v * 9f) * (1f - t * 0.4f), t => Swell(t, 0.22f), 0.2f, saw: true),
                Noise(r, 1.3f, t => 700f + MathF.Sin(t * 60f) * 250f, t => Swell(t, 0.2f), 0.7f)), 0.35f);
            Add("dash", 3, (v, r) => Mix(0.3f,
                Noise(r, 0.24f, t => MathHelper.Lerp(500f, 4200f + v * 300f, t), t => Swell(t, 0.5f), 0.55f, highPass: 250f)), 0.15f);
            Add("cast", 3, (v, r) => Mix(0.45f,
                Tone(0.3f, t => MathHelper.Lerp(280f + v * 20f, 760f, t), t => Swell(t, 0.4f), 0.18f),
                Tone(0.3f, t => MathHelper.Lerp(423f + v * 30f, 1140f, t), t => Swell(t, 0.45f), 0.1f),
                Noise(r, 0.3f, t => 1200f + t * 3000f, t => Swell(t, 0.5f), 0.18f, highPass: 600f)), 0.3f);
            Add("hurt", 3, (v, r) => Mix(0.3f,
                Tone(0.22f, t => MathHelper.Lerp(150f + v * 12f, 55f, t), t => MathF.Exp(-t * 5f), 0.5f, saw: true),
                Noise(r, 0.16f, _ => 1100f, t => MathF.Exp(-t * 7f), 0.55f)), 0.15f);
            Add("potion", 1, (v, r) => Mix(0.6f,
                Bell(0.45f, 440f, 0.2f), Delay(0.07f, Bell(0.45f, 554.4f, 0.18f)), Delay(0.14f, Bell(0.45f, 659.3f, 0.16f))), 0.3f);
            Add("loot", 2, (v, r) => Mix(0.55f,
                Bell(0.35f, 880f + v * 60f, 0.2f), Delay(0.08f, Bell(0.45f, 1318.5f + v * 90f, 0.18f))), 0.3f);
            Add("legendary", 1, (v, r) => Mix(1.8f,
                Bell(1.5f, 523.3f, 0.2f), Delay(0.1f, Bell(1.4f, 659.3f, 0.18f)), Delay(0.2f, Bell(1.3f, 784f, 0.17f)),
                Delay(0.3f, Bell(1.4f, 1046.5f, 0.16f)), Tone(1.3f, _ => 130.8f, t => Swell(t, 0.2f), 0.2f)), 0.45f);
            Add("levelup", 1, (v, r) => Mix(1.5f,
                Bell(0.8f, 392f, 0.22f), Delay(0.12f, Bell(0.8f, 493.9f, 0.22f)), Delay(0.24f, Bell(0.8f, 587.3f, 0.22f)),
                Delay(0.36f, Bell(1.1f, 784f, 0.26f)), Delay(0.36f, Tone(0.9f, _ => 196f, t => Swell(t, 0.15f), 0.2f, saw: true))), 0.4f);
        }
        catch
        {
            _available = false;
        }
    }

    public void Play(string name, float volume = 0.55f, float pitch = 0f, Vector3? position = null)
    {
        if (!_available || MasterVolume <= 0.001f || !_sounds.TryGetValue(name, out var variants)) return;

        // Dozens of simultaneous identical cues only clip; keep them a few milliseconds apart.
        double now = _clock.Elapsed.TotalSeconds;
        if (_lastPlayed.TryGetValue(name, out double last) && now - last < 0.035) return;

        float pan = 0f;
        float gain = volume * MasterVolume;
        if (position is Vector3 p)
        {
            Vector3 offset = p - Listener;
            offset.Y = 0f;
            float distance = offset.Length();
            gain *= Math.Clamp(1f - (distance - 4f) / 34f, 0f, 1f);
            pan = Math.Clamp(Vector3.Dot(offset, ListenerRight) / 18f, -0.85f, 0.85f);
        }
        if (gain <= 0.01f) return;

        try
        {
            _lastPlayed[name] = now;
            float jitter = (float)(_rng.NextDouble() - 0.5) * 0.07f;
            variants[_rng.Next(variants.Length)].Play(Math.Clamp(gain, 0f, 1f), Math.Clamp(pitch + jitter, -1f, 1f), pan);
        }
        catch
        {
            _available = false;
        }
    }

    private void Add(string name, int count, Func<int, Random, float[]> build, float reverb)
    {
        var variants = new SoundEffect[count];
        for (int v = 0; v < count; v++)
        {
            float[] samples = build(v, new Random(name.Sum(c => c) * 31 + v));
            if (reverb > 0f) samples = Reverb(samples, reverb);
            var pcm = new byte[samples.Length * 2];
            for (int i = 0; i < samples.Length; i++)
            {
                short value = (short)(Math.Clamp(MathF.Tanh(samples[i] * 1.1f), -1f, 1f) * 30000f);
                pcm[i * 2] = (byte)value;
                pcm[i * 2 + 1] = (byte)(value >> 8);
            }
            variants[v] = new SoundEffect(pcm, Rate, AudioChannels.Mono);
        }
        _sounds[name] = variants;
    }

    private static float Swell(float t, float peak) =>
        t < peak ? t / peak : MathF.Pow(MathF.Max(0f, 1f - (t - peak) / (1f - peak)), 1.6f);

    private static float[] Tone(float seconds, Func<float, float> frequency, Func<float, float> envelope, float gain, bool saw = false)
    {
        var s = new float[(int)(Rate * seconds)];
        double phase = 0;
        float low = 0f;
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)s.Length;
            float f = frequency(t);
            phase += f / Rate;
            float wave = saw
                ? (float)(phase - Math.Floor(phase)) * 2f - 1f
                : (float)Math.Sin(phase * Math.PI * 2);
            if (saw)
            {
                low += (wave - low) * 0.18f;
                wave = low * 1.6f;
            }
            s[i] = wave * envelope(t) * gain * MathF.Min(1f, i / 90f);
        }
        return s;
    }

    private static float[] Bell(float seconds, float frequency, float gain)
    {
        var s = new float[(int)(Rate * seconds)];
        for (int i = 0; i < s.Length; i++)
        {
            float time = i / (float)Rate;
            float t = i / (float)s.Length;
            float w = MathHelper.TwoPi * frequency * time;
            float wave = MathF.Sin(w) + 0.5f * MathF.Sin(w * 2.756f) * MathF.Exp(-t * 5f) + 0.25f * MathF.Sin(w * 5.404f) * MathF.Exp(-t * 11f);
            s[i] = wave * MathF.Exp(-t * 4.5f) * MathF.Min(1f, i / 120f) * (1f - t) * gain;
        }
        return s;
    }

    private static float[] Noise(Random rng, float seconds, Func<float, float> cutoff, Func<float, float> envelope, float gain, float highPass = 0f)
    {
        var s = new float[(int)(Rate * seconds)];
        float low = 0f, low2 = 0f, floor = 0f;
        float hp = 1f - MathF.Exp(-MathHelper.TwoPi * highPass / Rate);
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)s.Length;
            float a = 1f - MathF.Exp(-MathHelper.TwoPi * cutoff(t) / Rate);
            low += ((float)(rng.NextDouble() * 2 - 1) - low) * a;
            low2 += (low - low2) * a;
            float value = low2 * 1.8f;
            if (highPass > 0f)
            {
                floor += (value - floor) * hp;
                value -= floor;
            }
            s[i] = value * envelope(t) * gain * MathF.Min(1f, i / 60f);
        }
        return s;
    }

    private static float[] Delay(float seconds, float[] source)
    {
        int offset = (int)(Rate * seconds);
        var s = new float[source.Length + offset];
        source.CopyTo(s, offset);
        return s;
    }

    private static float[] Mix(float seconds, params float[][] layers)
    {
        var s = new float[(int)(Rate * seconds)];
        foreach (var layer in layers)
        {
            for (int i = 0; i < Math.Min(s.Length, layer.Length); i++) s[i] += layer[i];
        }
        return s;
    }

    private static float[] Reverb(float[] dry, float amount)
    {
        var output = new float[dry.Length + (int)(Rate * amount * 1.4f)];
        int[] delays = [1557, 1617, 1491, 1422, 1277, 1356];
        foreach (int delay in delays)
        {
            var line = new float[delay];
            float damp = 0f;
            for (int i = 0; i < output.Length; i++)
            {
                float read = line[i % delay];
                damp += (read - damp) * 0.4f;
                line[i % delay] = (i < dry.Length ? dry[i] : 0f) + damp * 0.76f;
                output[i] += read * amount * 0.22f;
            }
        }
        for (int i = 0; i < dry.Length; i++) output[i] += dry[i];
        // Fade the tail so truncation never clicks.
        int fade = Math.Min(output.Length, Rate / 20);
        for (int i = 0; i < fade; i++) output[output.Length - 1 - i] *= i / (float)fade;
        return output;
    }

    public void Dispose()
    {
        foreach (var variants in _sounds.Values)
        {
            foreach (var sfx in variants) sfx.Dispose();
        }
        _sounds.Clear();
    }
}

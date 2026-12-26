using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace SanctumOfAshes.Core;

/// <summary>
/// Synthesizes crisp procedural PCM sound effects in memory so the prototype has rich audio
/// feedback with zero external audio assets or MGCB dependencies.
/// </summary>
public sealed class AudioSynth : IDisposable
{
    private const int SampleRate = 22050;
    private readonly Dictionary<string, SoundEffect> _sounds = new(StringComparer.Ordinal);
    private bool _audioAvailable = true;
    public float MasterVolume { get; set; } = 0.8f;

    public AudioSynth()
    {
        try
        {
            _sounds["slash"] = CreateSweepNoise(0.14f, 680f, 180f, 0.28f, 0.35f);
            _sounds["cleave"] = CreateSweepNoise(0.24f, 520f, 110f, 0.42f, 0.45f);
            _sounds["hit"] = CreateImpact(0.12f, 150f, 55f, 0.42f);
            _sounds["crit"] = CreateCritHit();
            _sounds["meteor"] = CreateExplosion(0.55f);
            _sounds["frost"] = CreateFrostChime();
            _sounds["dash"] = CreateSweepNoise(0.15f, 340f, 920f, 0.22f, 0.30f);
            _sounds["potion"] = CreateChord([440f, 554.37f, 659.25f], 0.24f, 0.24f);
            _sounds["loot"] = CreateChord([880f, 1318.5f], 0.22f, 0.20f);
            _sounds["legendary"] = CreateChord([523.25f, 659.25f, 783.99f, 1046.5f], 0.58f, 0.32f);
            _sounds["levelup"] = CreateArpeggio([392f, 493.88f, 587.33f, 783.99f], 0.52f, 0.30f);
            _sounds["hurt"] = CreateImpact(0.16f, 110f, 48f, 0.38f);
            _sounds["cast"] = CreateSweepNoise(0.18f, 420f, 760f, 0.18f, 0.20f);
        }
        catch
        {
            _audioAvailable = false;
        }
    }

    public void Play(string name, float volume = 0.55f, float pitch = 0f)
    {
        if (!_audioAvailable || MasterVolume <= 0.001f || !_sounds.TryGetValue(name, out var sfx))
        {
            return;
        }

        try
        {
            float effectiveVol = Math.Clamp(volume * MasterVolume, 0f, 1f);
            if (effectiveVol <= 0.001f) return;
            sfx.Play(effectiveVol, Math.Clamp(pitch, -1f, 1f), 0f);
        }
        catch
        {
            _audioAvailable = false;
        }
    }

    private static SoundEffect FromSamples(float[] samples)
    {
        byte[] pcm = new byte[samples.Length * 2];
        for (int i = 0; i < samples.Length; i++)
        {
            short val = (short)Math.Clamp(samples[i] * short.MaxValue, short.MinValue, short.MaxValue);
            pcm[i * 2] = (byte)(val & 0xFF);
            pcm[i * 2 + 1] = (byte)((val >> 8) & 0xFF);
        }
        return new SoundEffect(pcm, SampleRate, AudioChannels.Mono);
    }

    private static SoundEffect CreateSweepNoise(float duration, float startFreq, float endFreq, float noiseMix, float gain)
    {
        int count = (int)(SampleRate * duration);
        float[] samples = new float[count];
        var rng = new Random(1337);
        double phase = 0;

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count;
            float env = MathF.Sin(MathF.PI * MathF.Pow(t, 0.55f)) * (1f - t * 0.7f);
            float freq = MathHelper.Lerp(startFreq, endFreq, t);
            phase += 2.0 * Math.PI * freq / SampleRate;
            float tone = (float)Math.Sin(phase);
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            samples[i] = (tone * (1f - noiseMix) + noise * noiseMix) * env * gain;
        }
        return FromSamples(samples);
    }

    private static SoundEffect CreateImpact(float duration, float startFreq, float endFreq, float gain)
    {
        int count = (int)(SampleRate * duration);
        float[] samples = new float[count];
        var rng = new Random(42);
        double phase = 0;

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count;
            float env = MathF.Exp(-t * 9.5f);
            float freq = MathHelper.Lerp(startFreq, endFreq, t);
            phase += 2.0 * Math.PI * freq / SampleRate;
            float thud = (float)Math.Sin(phase);
            float crack = (float)(rng.NextDouble() * 2.0 - 1.0) * MathF.Exp(-t * 24f) * 0.45f;
            samples[i] = (thud + crack) * env * gain;
        }
        return FromSamples(samples);
    }

    private static SoundEffect CreateCritHit()
    {
        float duration = 0.22f;
        int count = (int)(SampleRate * duration);
        float[] samples = new float[count];
        var rng = new Random(77);
        double p1 = 0, p2 = 0;

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count;
            float env = MathF.Exp(-t * 7.5f);
            p1 += 2.0 * Math.PI * MathHelper.Lerp(210f, 65f, t) / SampleRate;
            p2 += 2.0 * Math.PI * 1080f / SampleRate;
            float low = (float)Math.Sin(p1) * 0.7f;
            float ring = (float)Math.Sin(p2) * 0.35f * MathF.Exp(-t * 10f);
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * MathF.Exp(-t * 20f) * 0.4f;
            samples[i] = (low + ring + noise) * env * 0.48f;
        }
        return FromSamples(samples);
    }

    private static SoundEffect CreateExplosion(float duration)
    {
        int count = (int)(SampleRate * duration);
        float[] samples = new float[count];
        var rng = new Random(9001);
        double phase = 0;
        float lp = 0f;

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count;
            float env = MathF.Exp(-t * 4.5f);
            phase += 2.0 * Math.PI * MathHelper.Lerp(95f, 28f, t) / SampleRate;
            float rawNoise = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (rawNoise - lp) * 0.14f;
            float boom = (float)Math.Sin(phase) * 0.65f + lp * 0.9f;
            samples[i] = Math.Clamp(boom * env * 0.6f, -1f, 1f);
        }
        return FromSamples(samples);
    }

    private static SoundEffect CreateFrostChime()
    {
        float duration = 0.38f;
        int count = (int)(SampleRate * duration);
        float[] samples = new float[count];
        float[] freqs = [1174.66f, 1567.98f, 2093f, 2637f];

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count;
            float env = MathF.Exp(-t * 5.8f) * MathF.Min(1f, t * 40f);
            float sum = 0f;
            for (int f = 0; f < freqs.Length; f++)
            {
                sum += MathF.Sin(2f * MathF.PI * freqs[f] * (i / (float)SampleRate)) / freqs.Length;
            }
            samples[i] = sum * env * 0.35f;
        }
        return FromSamples(samples);
    }

    private static SoundEffect CreateChord(float[] freqs, float duration, float gain)
    {
        int count = (int)(SampleRate * duration);
        float[] samples = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count;
            float env = MathF.Exp(-t * 4.2f) * MathF.Min(1f, t * 35f);
            float sum = 0f;
            foreach (float freq in freqs)
            {
                sum += MathF.Sin(2f * MathF.PI * freq * (i / (float)SampleRate));
            }
            samples[i] = (sum / freqs.Length) * env * gain;
        }
        return FromSamples(samples);
    }

    private static SoundEffect CreateArpeggio(float[] freqs, float duration, float gain)
    {
        int count = (int)(SampleRate * duration);
        float[] samples = new float[count];
        float step = duration / freqs.Length;

        for (int i = 0; i < count; i++)
        {
            float sec = i / (float)SampleRate;
            int idx = Math.Min(freqs.Length - 1, (int)(sec / step));
            float localT = (sec - idx * step) / step;
            float env = MathF.Exp(-localT * 3.5f) * MathF.Min(1f, localT * 25f);
            float wave = MathF.Sin(2f * MathF.PI * freqs[idx] * sec) * 0.7f
                       + MathF.Sin(4f * MathF.PI * freqs[idx] * sec) * 0.3f;
            samples[i] = wave * env * gain;
        }
        return FromSamples(samples);
    }

    public void Dispose()
    {
        foreach (var sfx in _sounds.Values)
        {
            sfx.Dispose();
        }
        _sounds.Clear();
    }
}

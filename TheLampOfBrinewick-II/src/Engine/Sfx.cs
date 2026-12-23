using Microsoft.Xna.Framework.Audio;

namespace BrinewickLamp2.Engine;

/// <summary>Procedurally generated sound effects (no audio files). Fails silently without an audio device.</summary>
public sealed class Sfx
{
    private const int Rate = 22050;
    private readonly Dictionary<string, SoundEffect> _fx = [];

    public Sfx()
    {
        try
        {
            Add("pickup", Tones((660, 0.06f, 0), (990, 0.1f, 0)));
            Add("score", Tones((523, 0.07f, 0), (659, 0.07f, 0), (784, 0.07f, 0), (1047, 0.14f, 0)));
            Add("light", Tones((392, 0.12f, 0), (523, 0.12f, 0), (659, 0.12f, 0), (784, 0.12f, 0), (1047, 0.5f, 0)));
            Add("horn", Tones((92, 1.4f, 1)));
            Add("splash", Tones((300, 0.5f, 2)));
            Add("bell", Tones((392, 0.7f, 0), (784, 0.4f, 0)));
        }
        catch (Exception)
        {
            // No audio hardware: carry on silently.
        }
    }

    /// <summary>Plays a named effect if it exists.</summary>
    public void Play(string name)
    {
        try { if (_fx.TryGetValue(name, out var s)) s.Play(0.45f, 0f, 0f); }
        catch (Exception) { /* ignore audio failures */ }
    }

    private void Add(string name, byte[] pcm) => _fx[name] = new SoundEffect(pcm, Rate, AudioChannels.Mono);

    // wave: 0 = soft square, 1 = sawtooth, 2 = noise
    private static byte[] Tones(params (float Freq, float Dur, int Wave)[] notes)
    {
        var rnd = new Random(5);
        using var ms = new MemoryStream();
        foreach (var (freq, dur, wave) in notes)
        {
            int n = (int)(dur * Rate);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, env = MathF.Min(1, i / 120f) * MathF.Pow(1 - i / (float)n, wave == 0 ? 1.4f : 0.8f);
                float v = wave switch
                {
                    0 => MathF.Sin(2 * MathF.PI * freq * t) * 0.6f + MathF.Sign(MathF.Sin(2 * MathF.PI * freq * t)) * 0.15f,
                    1 => (2 * ((freq * t) % 1f) - 1f) * 0.5f + MathF.Sin(2 * MathF.PI * freq * 0.5f * t) * 0.3f,
                    _ => (float)(rnd.NextDouble() * 2 - 1) * 0.5f,
                };
                short s = (short)(v * env * 0.6f * short.MaxValue);
                ms.WriteByte((byte)(s & 0xFF));
                ms.WriteByte((byte)(s >> 8));
            }
        }
        return ms.ToArray();
    }
}

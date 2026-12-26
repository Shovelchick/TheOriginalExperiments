using Microsoft.Xna.Framework.Audio;
using RacingStreet.Sim;

namespace RacingStreet.Audio;

/// <summary>Procedurally generated sound effects and engine loop. No audio assets.</summary>
public sealed class Sfx : IDisposable
{
    private const int Rate = 22050;
    private readonly Dictionary<SfxId, SoundEffect> _fx = new();
    private SoundEffect? _engineFx;
    private SoundEffectInstance? _engine;
    private bool _ok;

    public bool Muted { get; set; }

    public Sfx()
    {
        try
        {
            var rng = new Random(7);
            _fx[SfxId.Shoot] = Make(Sweep(0.11f, 1500f, 320f, 0.35f, square: true));
            _fx[SfxId.Hit] = Make(Noise(0.07f, 40f, rng, 0.35f));
            _fx[SfxId.Explosion] = Make(Noise(0.55f, 5f, rng, 0.8f, smooth: 0.82f));
            _fx[SfxId.Crash] = Make(Mix(Noise(0.35f, 7f, rng, 0.6f, smooth: 0.7f), Sweep(0.35f, 110f, 45f, 0.6f, square: false)));
            _fx[SfxId.Checkpoint] = Make(Concat(Sweep(0.1f, 880f, 880f, 0.3f, true), Sweep(0.2f, 1320f, 1320f, 0.3f, true)));
            _fx[SfxId.Finish] = Make(Concat(Sweep(0.1f, 660f, 660f, 0.3f, true), Sweep(0.1f, 880f, 880f, 0.3f, true), Sweep(0.3f, 1320f, 1320f, 0.3f, true)));
            _fx[SfxId.Go] = Make(Sweep(0.35f, 1320f, 1320f, 0.3f, true));

            // Engine loop: integer number of cycles so it loops without a click.
            const int cycle = 245, cycles = 20;
            var eng = new short[cycle * cycles];
            for (int i = 0; i < eng.Length; i++)
            {
                float ph = (i % cycle) / (float)cycle;
                float saw = ph * 2f - 1f;
                float sq = ph < 0.5f ? 1f : -1f;
                float v = saw * 0.55f + sq * 0.2f + MathF.Sin(ph * MathF.Tau * 2f) * 0.25f;
                eng[i] = (short)(v * 5000f);
            }
            _engineFx = Make(eng);
            _engine = _engineFx.CreateInstance();
            _engine.IsLooped = true;
            _engine.Volume = 0f;
            _ok = true;
        }
        catch (Exception ex) when (ex is NoAudioHardwareException or InvalidOperationException or DllNotFoundException)
        {
            Console.Error.WriteLine($"Audio disabled: {ex.Message}");
        }
    }

    public void Play(SfxId id)
    {
        if (!_ok || Muted) return;
        if (_fx.TryGetValue(id, out var fx)) fx.Play(0.5f, 0f, 0f);
    }

    public void UpdateEngine(float speedPercent, bool active)
    {
        if (!_ok || _engine == null) return;
        if (!active || Muted)
        {
            if (_engine.State == SoundState.Playing) _engine.Pause();
            return;
        }
        if (_engine.State != SoundState.Playing) _engine.Play();
        _engine.Pitch = Math.Clamp(-0.55f + speedPercent * 1.45f, -1f, 1f);
        _engine.Volume = 0.18f + 0.12f * speedPercent;
    }

    private static SoundEffect Make(short[] samples)
    {
        var bytes = new byte[samples.Length * 2];
        Buffer.BlockCopy(samples, 0, bytes, 0, bytes.Length);
        return new SoundEffect(bytes, Rate, AudioChannels.Mono);
    }

    private static short[] Sweep(float seconds, float f0, float f1, float gain, bool square)
    {
        int n = (int)(seconds * Rate);
        var s = new short[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float f = f0 + (f1 - f0) * t;
            phase += f / Rate;
            float wave = square ? (phase % 1f < 0.5f ? 1f : -1f) : MathF.Sin(phase * MathF.Tau);
            s[i] = (short)(wave * (1f - t) * gain * 20000f);
        }
        return s;
    }

    private static short[] Noise(float seconds, float decay, Random rng, float gain, float smooth = 0f)
    {
        int n = (int)(seconds * Rate);
        var s = new short[n];
        float last = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
            last = last * smooth + raw * (1f - smooth);
            s[i] = (short)(last * MathF.Exp(-t * decay) * gain * 20000f);
        }
        return s;
    }

    private static short[] Mix(short[] a, short[] b)
    {
        var s = new short[Math.Max(a.Length, b.Length)];
        for (int i = 0; i < s.Length; i++)
        {
            int v = (i < a.Length ? a[i] : 0) + (i < b.Length ? b[i] : 0);
            s[i] = (short)Math.Clamp(v, short.MinValue, short.MaxValue);
        }
        return s;
    }

    private static short[] Concat(params short[][] parts) => parts.SelectMany(p => p).ToArray();

    public void Dispose()
    {
        _engine?.Dispose();
        _engineFx?.Dispose();
        foreach (var fx in _fx.Values) fx.Dispose();
    }
}

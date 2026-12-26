using Footballs.Sim;
using Microsoft.Xna.Framework.Audio;

namespace Footballs.Audio;

/// <summary>Synthesised effects. The game stays silent, without failing, on machines with no audio device.</summary>
internal sealed class SoundBank : IDisposable
{
    private const int Rate = 44100;
    private readonly SoundEffect? _whistle, _kick, _thud, _cheer, _murmur;
    private readonly SoundEffectInstance? _ambience;

    public SoundBank()
    {
        try
        {
            var random = new Random(3);
            _whistle = Make(0.32f, (t, _) =>
                (MathF.Sin(MathF.Tau * 2350f * t + MathF.Sin(MathF.Tau * 34f * t) * 3f) * 0.25f) * Envelope(t, 0.32f, 0.02f));
            _kick = Make(0.16f, (t, _) =>
                MathF.Sin(MathF.Tau * (130f - 320f * t) * t) * MathF.Exp(-t * 28f) + (random.NextSingle() - 0.5f) * MathF.Exp(-t * 90f));
            float smooth = 0f;
            _thud = Make(0.2f, (t, _) =>
            {
                smooth += (random.NextSingle() - 0.5f - smooth) * 0.08f;
                return smooth * 3f * MathF.Exp(-t * 18f);
            });
            float low = 0f;
            _cheer = Make(2.8f, (t, _) =>
            {
                low += (random.NextSingle() - 0.5f - low) * 0.22f;
                return low * (1.1f + 0.3f * MathF.Sin(t * 11f)) * Envelope(t, 2.8f, 0.4f);
            });
            float drone = 0f;
            _murmur = Make(4f, (t, _) =>
            {
                drone += (random.NextSingle() - 0.5f - drone) * 0.05f;
                return drone * (0.8f + 0.2f * MathF.Sin(MathF.Tau * t / 4f)) * MathF.Min(1f, MathF.Min(t, 4f - t) * 8f);
            });
            _ambience = _murmur.CreateInstance();
            _ambience.IsLooped = true;
            _ambience.Volume = 0.35f;
            _ambience.Play();
        }
        catch (NoAudioHardwareException)
        {
        }
    }

    public bool Muted
    {
        get;
        set
        {
            field = value;
            if (_ambience is not null)
            {
                _ambience.Volume = value ? 0f : 0.35f;
            }
        }
    }

    private static float Envelope(float t, float length, float ramp) => Math.Clamp(MathF.Min(t, length - t) / ramp, 0f, 1f);

    private static SoundEffect Make(float seconds, Func<float, int, float> sample)
    {
        var bytes = new byte[(int)(seconds * Rate) * 2];
        for (int i = 0; i < bytes.Length / 2; i++)
        {
            short value = (short)(Math.Clamp(sample((float)i / Rate, i), -1f, 1f) * short.MaxValue * 0.8f);
            bytes[i * 2] = (byte)value;
            bytes[i * 2 + 1] = (byte)(value >> 8);
        }

        return new SoundEffect(bytes, Rate, AudioChannels.Mono);
    }

    public void Play(MatchEvent e)
    {
        if (Muted)
        {
            return;
        }

        switch (e)
        {
            case BallStruck(var power): _kick?.Play(Math.Clamp(power, 0f, 1f), 0f, 0f); break;
            case Collision(var force): _thud?.Play(Math.Clamp(force, 0f, 1f), 0f, 0f); break;
            case WhistleBlown: _whistle?.Play(0.5f, 0f, 0f); break;
            case Scored: _cheer?.Play(0.9f, 0f, 0f); break;
            case Announcement: break;
        }
    }

    public void Dispose()
    {
        _ambience?.Dispose();
        foreach (var sound in new[] { _whistle, _kick, _thud, _cheer, _murmur })
        {
            sound?.Dispose();
        }
    }
}

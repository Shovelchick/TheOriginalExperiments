using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace SurviveThis;

/// <summary>Procedurally synthesised sound effects. Silently disabled if no audio device is available.</summary>
public static class Sfx
{
    private const int Rate = 22050;
    private static bool _enabled;
    private static SoundEffect? _shoot, _hit, _kill, _gem, _level, _hurt, _boss, _zap;
    private static readonly Dictionary<SoundEffect, long> LastPlayed = new();

    public static void Init(bool enable)
    {
        if (!enable) return;
        try
        {
            _shoot = Make(620, 260, 0.09f, 0.22f, 0.0f);
            _hit = Make(190, 120, 0.05f, 0.25f, 0.5f);
            _kill = Make(300, 70, 0.14f, 0.30f, 0.35f);
            _gem = Make(780, 1250, 0.07f, 0.20f, 0f);
            _level = Make(440, 1320, 0.45f, 0.30f, 0f);
            _hurt = Make(150, 55, 0.25f, 0.45f, 0.4f);
            _boss = Make(90, 40, 0.8f, 0.5f, 0.3f);
            _zap = Make(1500, 200, 0.12f, 0.2f, 0.6f);
            _enabled = true;
        }
        catch
        {
            _enabled = false;
        }
    }

    public static void Shoot() => Play(_shoot, 0.5f, 25);
    public static void Hit() => Play(_hit, 0.35f, 35);
    public static void Kill() => Play(_kill, 0.45f, 40);
    public static void Gem() => Play(_gem, 0.35f, 30);
    public static void LevelUp() => Play(_level, 0.8f, 100);
    public static void Hurt() => Play(_hurt, 0.9f, 90);
    public static void Boss() => Play(_boss, 1f, 400);
    public static void Zap() => Play(_zap, 0.5f, 60);

    private static void Play(SoundEffect? fx, float volume, int minGapMs)
    {
        if (!_enabled || fx is null) return;
        long now = Environment.TickCount64;
        if (LastPlayed.TryGetValue(fx, out long last) && now - last < minGapMs) return;
        LastPlayed[fx] = now;
        try { fx.Play(volume * 0.6f, Rand.Range(-0.15f, 0.15f), 0f); } catch { /* audio device lost */ }
    }

    private static SoundEffect Make(float f0, float f1, float seconds, float amp, float noise)
    {
        int n = (int)(Rate * seconds);
        var bytes = new byte[n * 2];
        float phase = 0f;
        var rng = new Random(1234);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float f = MathHelper.Lerp(f0, f1, t);
            phase += MathHelper.TwoPi * f / Rate;
            float tone = MathF.Sign(MathF.Sin(phase)) * 0.35f + MathF.Sin(phase) * 0.65f;
            float nz = (float)(rng.NextDouble() * 2 - 1);
            float env = MathF.Pow(1f - t, 2f) * Math.Min(1f, i / 60f);
            short s = (short)(Math.Clamp((tone * (1f - noise) + nz * noise) * env * amp, -1f, 1f) * short.MaxValue);
            bytes[i * 2] = (byte)(s & 0xFF);
            bytes[i * 2 + 1] = (byte)((s >> 8) & 0xFF);
        }
        return new SoundEffect(bytes, Rate, AudioChannels.Mono);
    }
}

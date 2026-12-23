using static GloomAndGlitter2.Audio.Synth;

namespace GloomAndGlitter2.Audio;

// Modal instruments, filtered foley and stereo room reflections for the Fancy mix.
internal static class FancyAudio
{
    private sealed record Voice(float Attack, float Release, float Sustain, float Air, float[] Ratios, float[] Levels, float Decay);

    private static readonly Voice[] Voices =
    [
        new(0.085f, 0.65f, 0.94f, 0.025f, [0.5f, 1, 2, 3, 4, 6], [0.14f, 0.62f, 0.26f, 0.16f, 0.06f, 0.035f], 0.2f),
        new(0.30f, 0.95f, 0.92f, 0.025f, [0.998f, 1.002f, 2, 3, 4, 5], [0.34f, 0.35f, 0.20f, 0.24f, 0.17f, 0.06f], 0.3f),
        new(0.003f, 3.1f, 0, 0.013f, [0.5f, 1, 1.198f, 1.51f, 2.003f, 2.76f, 4.19f], [0.27f, 0.61f, 0.30f, 0.16f, 0.22f, 0.17f, 0.13f], 1.5f),
        new(0.004f, 0.60f, 0, 0.035f, [1, 2.001f, 3.006f, 4.016f, 5.031f, 7.056f], [0.55f, 0.34f, 0.19f, 0.15f, 0.12f, 0.09f], 3.6f),
        new(0.072f, 0.32f, 0.76f, 0.021f, [0.5f, 1, 2, 3, 4], [0.17f, 0.62f, 0.26f, 0.12f, 0.10f], 1.5f),
        new(0.18f, 0.77f, 0.81f, 0.032f, [0.997f, 1.002f, 2, 3, 4, 5, 7], [0.35f, 0.36f, 0.27f, 0.20f, 0.12f, 0.06f, 0.04f], 0.8f),
        new(0.002f, 1.9f, 0, 0.009f, [1, 2.002f, 2.76f, 4.07f, 5.43f], [0.51f, 0.18f, 0.28f, 0.2f, 0.13f], 2.4f),
        new(0.015f, 0.58f, 0.38f, 0.020f, [0.997f, 1, 2, 3, 4, 6], [0.20f, 0.55f, 0.20f, 0.20f, 0.13f, 0.07f], 3),
        new(0.002f, 0.19f, 0, 0.07f, [1, 1.53f, 2.18f], [0.75f, 0.25f, 0.12f], 11),
        new(0.002f, 0.16f, 0, 1.15f, [1, 1.48f, 2.13f, 2.52f], [0.21f, 0.14f, 0.11f, 0.09f], 18),
        new(0.001f, 0.12f, 0, 0.54f, [1, 1.31f, 1.96f, 2.44f], [0.20f, 0.19f, 0.16f, 0.11f], 31),
        new(0.003f, 1.3f, 0, 0.050f, [1, 1.501f, 1.98f, 2.43f], [0.62f, 0.30f, 0.16f, 0.12f], 3.1f),
        new(0.07f, 0.48f, 0.82f, 0.043f, [1, 2, 3, 4, 5], [0.60f, 0.20f, 0.15f, 0.07f, 0.03f], 0.48f),
    ];

    internal static void Note(float[] buffer, double start, double duration, float midi, Inst instrument, float gain, Random rng, bool wrap = true)
    {
        var voice = Voices[(int)instrument];
        int first = (int)(start * Rate);
        int length = (int)((duration + voice.Release) * Rate);
        if (!wrap) length = Math.Min(length, buffer.Length - first);
        if (length <= 0) return;
        float pitch = MidiToHz(midi + (float)(rng.NextDouble() - 0.5) * 0.14f);
        float strength = gain * (0.86f + (float)rng.NextDouble() * 0.26f);
        for (int harmonic = 0; harmonic < voice.Ratios.Length; harmonic++)
        {
            float hz = pitch * voice.Ratios[harmonic];
            if (hz >= Rate * 0.45f) break;
            float angle = MathF.Tau * hz / Rate;
            float rotationX = MathF.Cos(angle), rotationY = MathF.Sin(angle);
            float sine = 0, cosine = 1;
            float decay = MathF.Exp(-voice.Decay * (1 + harmonic * 0.28f) / Rate);
            float attack = 1f / (voice.Attack * Rate);
            float transient = strength * voice.Levels[harmonic] * (1 - voice.Sustain);
            float sustained = strength * voice.Levels[harmonic] * voice.Sustain;
            float envelope = 0;
            for (int i = 0, index = first % buffer.Length; i < length; i++)
            {
                if (i < voice.Attack * Rate) envelope = Math.Min(1, envelope + attack);
                float release = Math.Clamp((length - i) / (voice.Release * Rate), 0, 1);
                buffer[index] += sine * envelope * release * release * (transient + sustained);
                (sine, cosine) = (sine * rotationX + cosine * rotationY, cosine * rotationX - sine * rotationY);
                transient *= decay;
                if (++index == buffer.Length) index = 0;
            }
        }
        if (voice.Air > 0)
            Foley(buffer, first, Math.Min(length, (int)(Rate * (voice.Sustain > 0 ? 0.22f : 0.46f))),
                strength * voice.Air, instrument == Inst.Hat ? 0.8f : 0.27f, rng, wrap);
    }

    internal static float[] RenderEffect(Sfx effect)
    {
        var rng = new Random(5801 + (int)effect * 23);
        var buffer = new float[(int)(Rate * (effect is Sfx.BossRoar or Sfx.BossDie or Sfx.Save or Sfx.Fanfare or Sfx.Thunder or Sfx.DeathDrop ? 2.3 : 1.15))];
        void Hit(double start, double length, float gain, float brightness) =>
            Foley(buffer, (int)(start * Rate), (int)(length * Rate), gain, brightness, rng, false);
        void Tone(double start, float key, Inst instrument, float gain = 0.35f, double duration = 0.16) =>
            Note(buffer, start, duration, key, instrument, gain, rng, false);

        switch (effect)
        {
            case Sfx.Jump: case Sfx.Land: case Sfx.Hit: case Sfx.Hurt:
                Tone(0, effect == Sfx.Land ? 37 : 44, Inst.Kick, 0.51f);
                Hit(0, 0.17, 0.8f, 0.19f);
                Hit(0.029, 0.10, 0.28f, 0.67f);
                break;
            case Sfx.Slash: case Sfx.Dash: case Sfx.Shot: case Sfx.EnemyShot: case Sfx.DoubleJump:
                Hit(0, effect == Sfx.Dash ? 0.38 : 0.22, 0.91f, 0.58f);
                Tone(0.027, effect == Sfx.Slash ? 86 : 68, Inst.Chime, 0.22f);
                Tone(0, 41, Inst.Kick, 0.23f);
                break;
            case Sfx.Door: case Sfx.Chest: case Sfx.WallBreak: case Sfx.Bomb:
                Tone(0, effect == Sfx.Bomb ? 32 : 41, Inst.Timpani, 0.66f);
                for (int i = 0; i < 7; i++)
                    Hit(i * 0.062 + rng.NextDouble() * 0.035, 0.18, (0.90f - i * 0.09f), 0.1f + i * 0.055f);
                Tone(0.28, 58, effect == Sfx.Chest ? Inst.Bell : Inst.Bass, 0.22f);
                break;
            case Sfx.BossRoar: case Sfx.BossDie: case Sfx.EnemyDie: case Sfx.GameOver:
                for (int i = 0; i < 4; i++)
                {
                    Tone(i * 0.11, 39 - i * 2, Inst.Bass, 0.43f, 0.51);
                    Hit(i * 0.15, 0.6, 0.75f - i * 0.12f, 0.07f);
                }
                Tone(0.28, 36, Inst.Timpani, 0.5f);
                break;
            case Sfx.MenuMove: case Sfx.MenuSelect: case Sfx.BlipLux: case Sfx.BlipVillain:
                Hit(0, 0.042, 0.47f, 0.44f);
                Tone(0, effect == Sfx.BlipVillain ? 48 : 74, Inst.Harpsichord, 0.46f, 0.03);
                break;
            case Sfx.Coin: case Sfx.Crit:
                Tone(0, effect == Sfx.Coin ? 95 : 82, Inst.Bell, 0.46f);
                Tone(0.055, 100, Inst.Chime, 0.27f);
                Hit(0, 0.05, 0.44f, 0.71f);
                break;
            case Sfx.Camera:
                Hit(0, 0.03, 0.9f, 0.9f);
                Hit(0.07, 0.05, 0.7f, 0.75f);
                Tone(0.02, 103, Inst.Chime, 0.15f);
                break;
            case Sfx.Charge:
                for (int i = 0; i < 12; i++) Tone(i * 0.052, 55 + i * 3, Inst.DiscoSynth, 0.07f + i * 0.018f, 0.07);
                break;
            case Sfx.Thunder:
                Tone(0, 28, Inst.Kick, 0.8f);
                Tone(0, 31, Inst.Timpani, 0.55f);
                Hit(0, 0.12, 1f, 0.8f);
                for (int i = 0; i < 8; i++) Hit(0.05 + i * 0.13, 0.4, 0.8f - i * 0.085f, 0.09f);
                break;
            case Sfx.DeathDrop:
                for (int i = 0; i < 6; i++) Tone(i * 0.022, 84 - i * 7, Inst.DiscoSynth, 0.2f, 0.05);
                Tone(0.15, 26, Inst.Kick, 0.9f);
                Tone(0.15, 29, Inst.Timpani, 0.6f);
                Hit(0.15, 0.3, 0.9f, 0.35f);
                Tone(0.19, 84, Inst.Bell, 0.2f);
                Tone(0.24, 91, Inst.Chime, 0.2f);
                break;
            case Sfx.Firework:
                Tone(0, 38, Inst.Kick, 0.45f);
                Hit(0, 0.25, 0.7f, 0.3f);
                for (int i = 0; i < 18; i++) Hit(0.12 + rng.NextDouble() * 0.6, 0.025, 0.5f - i * 0.02f, 0.85f);
                break;
            case Sfx.Clap:
                for (int i = 0; i < 3; i++) Hit(i * 0.012, 0.03, 0.8f, 0.55f);
                Hit(0.036, 0.16, 0.65f, 0.45f);
                break;
            case Sfx.Rank:
                for (int i = 0; i < 4; i++) Tone(i * 0.045, 72 + i * 5, Inst.DiscoSynth, 0.22f, 0.09);
                Tone(0.18, 91, Inst.Bell, 0.25f);
                break;
            default:
                Hit(0, 0.061, 0.56f, 0.68f);
                int[] chord = [60, 64, 67, 72, 76];
                for (int i = 0; i < chord.Length; i++)
                {
                    Tone(i * 0.074, chord[i], Inst.Harpsichord, 0.30f, 0.26);
                    Tone(i * 0.074 + 0.045, chord[i] + 12, Inst.Chime, 0.16f);
                }
                if (effect is Sfx.Fanfare or Sfx.Save) Tone(0.12, 48, Inst.Organ, 0.24f, 0.62);
                break;
        }
        return buffer;
    }

    private static void Foley(float[] dest, int offset, int count, float gain, float brightness, Random rng, bool wrap)
    {
        float low = 0, body = 0;
        for (int i = 0; i < count; i++)
        {
            int at = offset + i;
            if (at >= dest.Length)
            {
                if (!wrap) break;
                at %= dest.Length;
            }
            float raw = (float)(rng.NextDouble() * 2 - 1);
            low += (raw - low) * brightness;
            body += (low - body) * 0.057f;
            float t = i / (float)count;
            float contour = Math.Min(1, i / 50f) * (1 - t) * (1 - t);
            dest[at] += (low - body * 0.38f) * contour * gain;
        }
    }

    internal static byte[] Stereo(float[] dry, bool loop, float level)
    {
        var left = new float[dry.Length];
        var right = new float[dry.Length];
        ReadOnlySpan<int> leftDelays = [331, 1031, 2111, 3661, 5417];
        ReadOnlySpan<int> rightDelays = [457, 1319, 2437, 3253, 5867];
        ReadOnlySpan<float> reflect = [0.21f, 0.13f, 0.090f, 0.053f, 0.038f];
        float peak = 0.001f, dampLeft = 0, dampRight = 0;
        for (int i = 0; i < dry.Length; i++)
        {
            float l = 0, r = 0;
            for (int echo = 0; echo < reflect.Length; echo++)
            {
                l += Sample(i - leftDelays[echo]) * reflect[echo];
                r += Sample(i - rightDelays[echo]) * reflect[echo];
            }
            dampLeft += (l - dampLeft) * 0.39f;
            dampRight += (r - dampRight) * 0.39f;
            float tail = loop ? 1 : Math.Min(1, (dry.Length - 1 - i) / (Rate * 0.08f));
            left[i] = (dry[i] * 0.80f + dampLeft) * tail;
            right[i] = (dry[i] * 0.80f + dampRight) * tail;
            peak = Math.Max(peak, Math.Max(Math.Abs(left[i]), Math.Abs(right[i])));
        }
        var pcm = new byte[dry.Length * 4];
        float normalize = level * short.MaxValue / peak;
        for (int i = 0; i < dry.Length; i++)
        {
            short l = (short)(left[i] * normalize), r = (short)(right[i] * normalize);
            pcm[i * 4] = (byte)l;
            pcm[i * 4 + 1] = (byte)(l >> 8);
            pcm[i * 4 + 2] = (byte)r;
            pcm[i * 4 + 3] = (byte)(r >> 8);
        }
        return pcm;

        float Sample(int i) => i >= 0 ? dry[i] : loop ? dry[(i % dry.Length + dry.Length) % dry.Length] : 0;
    }

    internal static void AddAmbience(float[] samples, string track)
    {
        int seed = track switch { "manor" => 73, "neon" => 157, "citadel" => 613, _ => 317 };
        var random = new Random(seed);
        float slow = 0, fast = 0;
        for (int i = 0; i < samples.Length * 2; i++)
        {
            float n = (float)(random.NextDouble() * 2 - 1);
            slow += (n - slow) * 0.012f;
            fast += (n - fast) * 0.16f;
            if (i < samples.Length) continue;
            int j = i - samples.Length;
            float wind = 0.66f + MathF.Sin(j * MathF.Tau * 3 / samples.Length) * 0.34f;
            samples[j] += (slow * 0.046f + fast * (track == "neon" ? 0.026f : 0.006f)) * wind;
        }
        if (track == "disco")
            for (int i = 5; i < samples.Length / Rate; i += 5)
                Note(samples, i + 0.33, 0.05, 94 - i % 3, Inst.Chime, 0.022f, random);
    }
}


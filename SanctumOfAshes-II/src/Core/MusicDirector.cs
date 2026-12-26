using Microsoft.Xna.Framework.Audio;

namespace SanctumOfAshesII.Core;

public enum MusicMood
{
    Town,
    Wilds,
    Frost,
    Cinder,
    Fen,
    Boss
}

/// <summary>
/// Composes looping stereo scores per region at run time (on a worker thread), with a percussion
/// layer that swells during combat, and crossfades between them.
/// </summary>
public sealed class MusicDirector : IDisposable
{
    private const int Rate = 32000;

    private sealed class Track
    {
        public Task<(byte[] Score, byte[] Battle)>? Pending;
        public SoundEffect? Score;
        public SoundEffect? Battle;
        public SoundEffectInstance? ScoreVoice;
        public SoundEffectInstance? BattleVoice;
        public float Level;
    }

    private readonly Dictionary<MusicMood, Track> _tracks = [];
    private float _battle;
    private bool _available = true;

    public float Volume { get; set; } = 0.5f;

    public void Update(float dt, MusicMood mood, bool inCombat)
    {
        if (!_available) return;
        try
        {
            if (Volume > 0.001f && !_tracks.ContainsKey(mood))
            {
                _tracks[mood] = new Track { Pending = Task.Run(() => Compose(mood)) };
            }

            _battle = Math.Clamp(_battle + (inCombat ? dt * 1.4f : -dt * 0.45f), 0f, 1f);
            bool ready = _tracks.TryGetValue(mood, out var wanted) && wanted.Score is not null;

            foreach (var (key, track) in _tracks)
            {
                if (track.Pending is { IsCompletedSuccessfully: true } done)
                {
                    track.Score = new SoundEffect(done.Result.Score, Rate, AudioChannels.Stereo);
                    track.Battle = new SoundEffect(done.Result.Battle, Rate, AudioChannels.Stereo);
                    track.Pending = null;
                }
                if (track.Score is null) continue;

                // Keep the outgoing score until its replacement is ready.
                float target = key == mood ? 1f : ready ? 0f : track.Level;
                track.Level = Math.Clamp(track.Level + Math.Sign(target - track.Level) * dt * 0.6f, 0f, 1f);

                if (track.Level > 0f && Volume > 0.001f)
                {
                    if (track.ScoreVoice is null)
                    {
                        track.ScoreVoice = track.Score.CreateInstance();
                        track.BattleVoice = track.Battle!.CreateInstance();
                        track.ScoreVoice.IsLooped = track.BattleVoice.IsLooped = true;
                        track.ScoreVoice.Volume = track.BattleVoice.Volume = 0f;
                        track.ScoreVoice.Play();
                        track.BattleVoice.Play();
                    }
                    track.ScoreVoice.Volume = Math.Clamp(track.Level * Volume, 0f, 1f);
                    track.BattleVoice!.Volume = Math.Clamp(track.Level * _battle * Volume, 0f, 1f);
                }
                else if (track.ScoreVoice is not null)
                {
                    track.ScoreVoice.Dispose();
                    track.BattleVoice!.Dispose();
                    track.ScoreVoice = track.BattleVoice = null;
                }
            }
        }
        catch
        {
            _available = false;
        }
    }

    private static (byte[], byte[]) Compose(MusicMood mood)
    {
        // Root note (MIDI), chord roots relative to it, chord quality, beats per minute.
        (int root, int[] chords, bool major, float bpm) = mood switch
        {
            MusicMood.Town => (50, [0, 5, 7, 0, 9, 5, 7, 0], true, 76f),
            MusicMood.Wilds => (45, [0, 0, 8, 10, 0, 3, 8, 7], false, 84f),
            MusicMood.Frost => (52, [0, 8, 3, 10, 0, 8, 5, 7], false, 66f),
            MusicMood.Cinder => (41, [0, 1, 0, 8, 0, 1, 6, 1], false, 96f),
            MusicMood.Fen => (43, [0, 6, 0, 1, 0, 6, 5, 1], false, 70f),
            _ => (38, new[] { 0, 0, 8, 7, 0, 3, 1, 1 }, false, 128f)
        };

        float beat = 60f / bpm;
        int bar = (int)(beat * 4f * Rate);
        int length = bar * chords.Length;
        var score = new float[length * 2];
        var battle = new float[length * 2];
        var rng = new Random(9000 + (int)mood);

        static float Frequency(int midi) => 440f * MathF.Pow(2f, (midi - 69) / 12f);

        void Note(float[] target, int start, float seconds, float frequency, float gain, float pan, float attack, int voice)
        {
            int count = (int)(seconds * Rate);
            float left = gain * MathF.Sqrt((1f - pan) * 0.5f);
            float right = gain * MathF.Sqrt((1f + pan) * 0.5f);
            double p1 = rng.NextDouble(), p2 = rng.NextDouble(), p3 = rng.NextDouble();
            float low = 0f;
            float[]? pluck = null;
            if (voice == 1)
            {
                pluck = new float[Math.Max(2, (int)(Rate / frequency))];
                for (int i = 0; i < pluck.Length; i++) pluck[i] = (float)(rng.NextDouble() * 2 - 1);
            }

            for (int i = 0; i < count; i++)
            {
                float time = i / (float)Rate;
                float envelope = MathF.Min(1f, time / attack) * MathF.Min(1f, (seconds - time) / MathF.Min(seconds * 0.4f, 1.2f));
                float sample;
                switch (voice)
                {
                    case 0: // detuned string pad
                        p1 += frequency / Rate;
                        p2 += frequency * 1.006f / Rate;
                        p3 += frequency * 0.994f / Rate;
                        float saws = (float)(p1 % 1.0 + p2 % 1.0 + p3 % 1.0) * 0.667f - 1f;
                        low += (saws - low) * 0.09f;
                        sample = low;
                        break;
                    case 1: // plucked string (Karplus-Strong)
                        int k = i % pluck!.Length;
                        sample = pluck[k];
                        pluck[k] = (pluck[k] + pluck[(k + 1) % pluck.Length]) * 0.4975f;
                        break;
                    case 2: // glass bell
                        float w = MathF.Tau * frequency * time;
                        sample = (MathF.Sin(w) + 0.35f * MathF.Sin(w * 2.76f) * MathF.Exp(-time * 3f)) * MathF.Exp(-time * 1.6f);
                        break;
                    case 3: // choir
                        p1 += frequency / Rate * (1f + MathF.Sin(time * 31f) * 0.006f);
                        float a = (float)p1 * MathF.Tau;
                        sample = MathF.Sin(a) + MathF.Sin(a * 2f) * 0.45f + MathF.Sin(a * 3f) * 0.28f + MathF.Sin(a * 4f) * 0.1f;
                        sample *= 0.55f;
                        break;
                    default: // drum
                        p1 += frequency * (1f + 2.2f * MathF.Exp(-time * 34f)) / Rate;
                        low += ((float)(rng.NextDouble() * 2 - 1) - low) * 0.22f;
                        sample = MathF.Sin((float)(p1 % 1.0) * MathF.Tau) * MathF.Exp(-time * 9f) + low * MathF.Exp(-time * 26f) * 0.8f;
                        break;
                }

                // Tails wrap around so the loop is seamless.
                int at = (start + i) % length;
                target[at * 2] += sample * envelope * left;
                target[at * 2 + 1] += sample * envelope * right;
            }
        }

        int[] minor = [0, 2, 3, 5, 7, 8, 10];
        int[] ionian = [0, 2, 4, 5, 7, 9, 11];
        int melody = 4;

        for (int c = 0; c < chords.Length; c++)
        {
            int start = c * bar;
            int chord = root + chords[c];
            int third = major && chords[c] != 9 ? 4 : 3;
            float barSeconds = beat * 4f;

            Note(score, start, barSeconds * 1.25f, Frequency(chord - 12), 0.16f, 0f, 0.6f, 0);
            Note(score, start, barSeconds * 1.2f, Frequency(chord), 0.085f, -0.5f, 0.9f, 0);
            Note(score, start, barSeconds * 1.2f, Frequency(chord + 7), 0.075f, 0.5f, 1.0f, 0);
            Note(score, start, barSeconds * 1.2f, Frequency(chord + 12 + third), 0.06f, 0.15f, 1.3f, mood == MusicMood.Town ? 0 : 3);

            if (mood == MusicMood.Town)
            {
                int[] pattern = [0, 7, 12, 12 + third, 19, 12 + third, 12, 7];
                for (int step = 0; step < 8; step++)
                {
                    Note(score, start + (int)(step * beat * 0.5f * Rate), 1.6f, Frequency(chord + pattern[step]), 0.16f, -0.25f + step * 0.07f, 0.003f, 1);
                }
            }
            else
            {
                for (int step = 0; step < 4; step++)
                {
                    if (rng.NextDouble() < (mood == MusicMood.Boss ? 0.15 : 0.42)) continue;
                    melody = Math.Clamp(melody + rng.Next(-2, 3), 0, 9);
                    int[] scale = major ? ionian : minor;
                    int note = root + 12 + scale[melody % 7] + 12 * (melody / 7);
                    int at = start + (int)(step * beat * Rate);
                    int voice = mood is MusicMood.Frost or MusicMood.Wilds ? 2 : mood == MusicMood.Fen ? 1 : 3;
                    Note(score, at, beat * 2.5f, Frequency(voice == 2 ? note + 12 : note), voice == 1 ? 0.2f : 0.07f, (float)rng.NextDouble() - 0.5f, voice == 3 ? 0.2f : 0.004f, voice);
                }
                Note(score, start, 0.9f, Frequency(root - 12), 0.13f, 0f, 0.002f, 4);
                if (mood == MusicMood.Fen) Note(score, start + bar / 2, 0.5f, Frequency(root), 0.07f, 0.4f, 0.002f, 4);
            }

            for (int step = 0; step < 8; step++)
            {
                int at = start + (int)(step * beat * 0.5f * Rate);
                bool accent = step is 0 or 3 or 6;
                Note(battle, at, 0.55f, accent ? 58f : 96f, accent ? 0.5f : 0.18f, step % 2 == 0 ? -0.2f : 0.2f, 0.001f, 4);
                Note(battle, at, beat * 0.45f, Frequency(chord + (step % 4 == 3 ? 1 : 0)), accent ? 0.2f : 0.13f, 0.3f, 0.01f, 0);
                if (step % 2 == 1) Note(battle, at + (int)(beat * 0.25f * Rate), 0.2f, 190f, 0.09f, -0.4f, 0.001f, 4);
            }
        }

        return (Master(score), Master(battle));
    }

    private static byte[] Master(float[] stereo)
    {
        int frames = stereo.Length / 2;
        var wet = new float[stereo.Length];
        int[] delays = [1116, 1356, 1557, 1933];
        for (int channel = 0; channel < 2; channel++)
        {
            foreach (int delay in delays)
            {
                var line = new float[delay + channel * 37];
                float damp = 0f;
                // Two passes over the loop so the reverb tail carries across the seam.
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int i = 0; i < frames; i++)
                    {
                        int k = (i + pass * frames) % line.Length;
                        float read = line[k];
                        damp += (read - damp) * 0.35f;
                        line[k] = stereo[i * 2 + channel] + damp * 0.8f;
                        if (pass == 1) wet[i * 2 + channel] += read * 0.11f;
                    }
                }
            }
        }

        var pcm = new byte[stereo.Length * 2];
        for (int i = 0; i < stereo.Length; i++)
        {
            short value = (short)(MathF.Tanh((stereo[i] + wet[i]) * 0.9f) * 26000f);
            pcm[i * 2] = (byte)value;
            pcm[i * 2 + 1] = (byte)(value >> 8);
        }
        return pcm;
    }

    public void Dispose()
    {
        foreach (var track in _tracks.Values)
        {
            track.ScoreVoice?.Dispose();
            track.BattleVoice?.Dispose();
            track.Score?.Dispose();
            track.Battle?.Dispose();
        }
        _tracks.Clear();
    }
}

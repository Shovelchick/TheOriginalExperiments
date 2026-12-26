using Microsoft.Xna.Framework.Audio;
using NLayer;
using SuperFightingFight.Core;

namespace SuperFightingFight;

public enum Sound
{
    Swing,
    HitLight,
    HitHeavy,
    Block,
    Special,
    Super,
    Land,
    Vanish,
    Knockout,
    Menu,
    Select,
    Bell,
}

/// <summary>Synthesises every sound and tune at start-up; silently does nothing without an audio device.</summary>
public sealed class Audio : IDisposable
{
    private const int Rate = 22050;

    private readonly Dictionary<Sound, SoundEffect> _effects = [];
    private readonly Dictionary<int, SoundEffect> _songs = [];
    private readonly Random _noise = new(11);
    private SoundEffectInstance? _music;
    private Mp3Stream? _stream;
    private (int, bool) _playing = (int.MinValue, false);
    private bool _enabled = true;
    private bool _muted;

    public Audio()
    {
        try
        {
            _effects[Sound.Swing] = Effect(0.09f, t => Noise() * MathF.Sin(t * MathF.PI / 0.09f) * 0.18f);
            _effects[Sound.HitLight] = Effect(0.11f, t => ((Noise() * 0.5f) + Sine(220 - (t * 900), t)) * Decay(t, 0.11f) * 0.7f);
            _effects[Sound.HitHeavy] = Effect(0.24f, t => ((Noise() * 0.6f) + Square(110 - (t * 250), t)) * Decay(t, 0.24f) * 0.7f);
            _effects[Sound.Block] = Effect(0.08f, t => (Square(640, t) + Noise()) * Decay(t, 0.08f) * 0.25f);
            _effects[Sound.Special] = Effect(0.4f, t => (Square(260 + (t * 900), t) + Sine(520 + (t * 1800), t)) * Decay(t, 0.4f) * 0.22f);
            _effects[Sound.Super] = Effect(0.9f, t => (Square(120 + (t * 500), t) + Sine(240 + (t * 1400), t) + (Noise() * 0.3f)) * Decay(t, 0.9f) * 0.25f);
            _effects[Sound.Land] = Effect(0.12f, t => ((Noise() * 0.3f) + Sine(90, t)) * Decay(t, 0.12f) * 0.5f);
            _effects[Sound.Vanish] = Effect(0.25f, t => Sine(900 - (t * 2800), t) * Decay(t, 0.25f) * 0.3f);
            _effects[Sound.Knockout] = Effect(1.2f, t => ((Square(180 - (t * 110), t) * 0.5f) + (Noise() * 0.4f)) * Decay(t, 1.2f) * 0.6f);
            _effects[Sound.Menu] = Effect(0.06f, t => Square(520, t) * Decay(t, 0.06f) * 0.18f);
            _effects[Sound.Select] = Effect(0.18f, t => Square(t < 0.06f ? 660 : 990, t) * Decay(t, 0.18f) * 0.2f);
            _effects[Sound.Bell] = Effect(0.7f, t => (Sine(880, t) + Sine(1318, t)) * Decay(t, 0.7f) * 0.2f);
        }
        catch (NoAudioHardwareException)
        {
            _enabled = false;
        }
    }

    public void Play(Sound sound, float volume = 1)
    {
        if (_enabled && !_muted)
        {
            _effects[sound].Play(volume, 0, 0);
        }
    }

    /// <summary>Whether stages play their recorded songs instead of the synthesised tunes.</summary>
    public bool Fancy { get; set; }

    /// <summary>Loops the theme for a stage, or the menu theme for null.</summary>
    public void Music(Stage? stage)
    {
        var key = (stage is null ? -1 : (int)stage.Theme, Fancy);
        if (!_enabled || key == _playing)
        {
            return;
        }

        _playing = key;
        _music?.Dispose();
        _stream?.Dispose();
        _stream = null;

        var recording = stage is null ? "" : Path.Combine(AppContext.BaseDirectory, "Assets", "Fancy", "music", stage.Theme + ".mp3");
        if (Fancy && File.Exists(recording))
        {
            _stream = new Mp3Stream(recording);
            _music = _stream.Instance;
            _music.Volume = 0.55f;
        }
        else
        {
            var theme = key.Item1;
            if (!_songs.TryGetValue(theme, out var song))
            {
                _songs[theme] = song = Compose(theme, stage?.Tempo ?? 100, stage?.RootNote ?? 48);
            }

            _music = song.CreateInstance();
            _music.IsLooped = true;
            _music.Volume = 0.35f;
        }

        if (!_muted)
        {
            _music.Play();
        }
    }

    public void ToggleMute()
    {
        _muted = !_muted;
        if (_muted)
        {
            _music?.Pause();
        }
        else if (_music?.State == SoundState.Paused)
        {
            _music.Resume();
        }
        else
        {
            _music?.Play();
        }
    }

    private float Noise() => ((float)_noise.NextDouble() * 2) - 1;

    private static float Sine(float frequency, float t) => MathF.Sin(MathF.Tau * frequency * t);

    private static float Square(float frequency, float t) => Sine(frequency, t) >= 0 ? 1 : -1;

    private static float Decay(float t, float duration) => MathF.Pow(MathF.Max(0, 1 - (t / duration)), 2);

    private static SoundEffect Effect(float seconds, Func<float, float> wave)
    {
        var samples = new float[(int)(seconds * Rate)];
        for (var i = 0; i < samples.Length; i++)
        {
            samples[i] = wave(i / (float)Rate);
        }

        return Encode(samples);
    }

    private static SoundEffect Encode(float[] samples)
    {
        var bytes = new byte[samples.Length * 2];
        for (var i = 0; i < samples.Length; i++)
        {
            var value = (short)(Math.Clamp(samples[i], -1, 1) * short.MaxValue);
            bytes[i * 2] = (byte)value;
            bytes[(i * 2) + 1] = (byte)(value >> 8);
        }

        return new SoundEffect(bytes, Rate, AudioChannels.Mono);
    }

    // Eight bars of bass, drums and melody, seeded so each theme is always the same tune.
    private SoundEffect Compose(int theme, int tempo, int root)
    {
        var random = new Random(theme + 100);
        var step = (int)(Rate * 60f / tempo / 4);
        var samples = new float[step * 16 * 8];
        ReadOnlySpan<int> scale = theme is 1 or 2 ? [0, 2, 3, 7, 8, 12, 14, 15] : [0, 3, 5, 7, 10, 12, 15, 17];
        ReadOnlySpan<int> progression = [0, 0, -4, -2, 0, 3, -4, -5];
        int[] motif = [.. Enumerable.Range(0, 16).Select(_ => random.Next(10))];

        void Note(int start, int length, float frequency, float volume, bool square)
        {
            for (var i = 0; i < length && start + i < samples.Length; i++)
            {
                var t = i / (float)Rate;
                var envelope = MathF.Min(1, i / 100f) * (1 - (i / (float)length));
                var wave = square ? Square(frequency, t) : (2 * MathF.Abs(2 * ((frequency * t) - MathF.Floor((frequency * t) + 0.5f)))) - 1;
                samples[start + i] += wave * envelope * volume;
            }
        }

        static float Pitch(int note) => 440 * MathF.Pow(2, (note - 69) / 12f);

        for (var bar = 0; bar < 8; bar++)
        {
            var shift = progression[bar];
            for (var s = 0; s < 16; s++)
            {
                var start = ((bar * 16) + s) * step;
                if (s % 2 == 0)
                {
                    Note(start, step * 2, Pitch(root + shift + (s % 8 == 6 ? 7 : 0) - 12), 0.34f, false);
                }

                var pick = motif[(s + (bar / 4 * 3)) % 16];
                if (pick < scale.Length && (s % 2 == 0 || pick < 3))
                {
                    Note(start, step * (pick % 3 == 0 ? 3 : 1), Pitch(root + shift + scale[pick] + 12), 0.1f, true);
                }

                if (s % 8 == 0)
                {
                    for (var i = 0; i < 2600 && start + i < samples.Length; i++)
                    {
                        samples[start + i] += Sine(70 - (i * 0.012f), i / (float)Rate) * (1 - (i / 2600f)) * 0.5f;
                    }
                }

                var snare = s % 8 == 4;
                var length = snare ? 2400 : 500;
                if (snare || s % 2 == 0)
                {
                    for (var i = 0; i < length && start + i < samples.Length; i++)
                    {
                        samples[start + i] += Noise() * MathF.Pow(1 - (i / (float)length), 2) * (snare ? 0.28f : 0.07f);
                    }
                }
            }
        }

        return Encode(samples);
    }

    public void Dispose()
    {
        _music?.Dispose();
        _stream?.Dispose();
        foreach (var effect in _effects.Values.Concat(_songs.Values))
        {
            effect.Dispose();
        }
    }

    // Decodes an MP3 a little at a time, starting over at its end.
    private sealed class Mp3Stream : IDisposable
    {
        private readonly MpegFile _file;
        private readonly float[] _samples;
        private readonly byte[] _bytes;

        public Mp3Stream(string path)
        {
            _file = new MpegFile(path);
            _samples = new float[_file.SampleRate / 4 * _file.Channels];
            _bytes = new byte[_samples.Length * 2];
            Instance = new DynamicSoundEffectInstance(_file.SampleRate, _file.Channels == 1 ? AudioChannels.Mono : AudioChannels.Stereo);
            Instance.BufferNeeded += (_, _) => Fill();
            Fill();
        }

        public DynamicSoundEffectInstance Instance { get; }

        public void Dispose()
        {
            Instance.Dispose();
            _file.Dispose();
        }

        private void Fill()
        {
            while (Instance.PendingBufferCount < 3)
            {
                var count = _file.ReadSamples(_samples, 0, _samples.Length);
                if (count == 0)
                {
                    _file.Position = 0;
                    count = _file.ReadSamples(_samples, 0, _samples.Length);
                    if (count == 0)
                    {
                        return;
                    }
                }

                for (var i = 0; i < count; i++)
                {
                    var value = (short)(Math.Clamp(_samples[i], -1, 1) * short.MaxValue);
                    _bytes[i * 2] = (byte)value;
                    _bytes[(i * 2) + 1] = (byte)(value >> 8);
                }

                // Whole frames only: every channel of each sample.
                Instance.SubmitBuffer(_bytes, 0, (count - (count % _file.Channels)) * 2);
            }
        }
    }
}

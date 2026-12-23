using System.Collections.Concurrent;
using Microsoft.Xna.Framework.Audio;

namespace GloomAndGlitter.Audio;

/// <summary>
/// Owns all generated audio. Music is composed on a background thread so start-up stays snappy;
/// if the machine has no audio device the game simply runs silently.
/// </summary>
public sealed class AudioManager : IDisposable
{
    private readonly Dictionary<Sfx, SoundEffect> _sfx = new();
    private readonly Dictionary<Sfx, SoundEffect> _fancySfx = new();
    private readonly ConcurrentDictionary<(string Track, bool Fancy), byte[]> _musicPcm = new();
    private readonly Dictionary<(string Track, bool Fancy), SoundEffect> _music = new();
    private readonly CancellationTokenSource _composition = new();
    private SoundEffectInstance? _current, _fading;
    private (string Track, bool Fancy)? _currentTrack;
    private string? _wanted;
    private bool _fancy;
    private float _fade, _rise;
    private readonly Dictionary<Sfx, double> _lastPlayed = new();
    private double _clock;

    public bool Enabled { get; private set; }
    public float MusicVolume { get; set; } = 0.7f;
    public float SfxVolume { get; set; } = 0.8f;

    public void Initialize()
    {
        try
        {
            foreach (var s in Enum.GetValues<Sfx>())
                _sfx[s] = new SoundEffect(Synth.ToPcm16(SfxBank.Render(s), s is Sfx.BlipLux or Sfx.BlipVillain or Sfx.MenuMove ? 0.5f : 0.8f), Synth.Rate, AudioChannels.Mono);
            Enabled = true;
        }
        catch (Exception e) when (e is NoAudioHardwareException or InvalidOperationException or TypeInitializationException or DllNotFoundException or NotSupportedException)
        {
            Enabled = false;
            Console.WriteLine($"Audio disabled: {e.Message}");
            return;
        }
        // Prepare both mixes, title first. GPU/audio devices stay on the game thread.
        var cancellation = _composition.Token;
        Task.Run(() =>
        {
            foreach (var track in MusicComposer.Tracks)
            {
                if (cancellation.IsCancellationRequested) return;
                _musicPcm[(track, false)] = Synth.ToPcm16(MusicComposer.Compose(track), 0.6f);
                if (cancellation.IsCancellationRequested) return;
                _musicPcm[(track, true)] = FancyAudio.Stereo(MusicComposer.Compose(track, fancy: true), loop: true, 0.60f);
            }
        }, cancellation);
    }

    public void Play(Sfx s, float volume = 1f, float pitch = 0f)
    {
        if (!Enabled) return;
        // avoid machine-gunning the same sound in a single frame
        if (_lastPlayed.TryGetValue(s, out var last) && _clock - last < 0.03) return;
        var bank = _fancy ? _fancySfx : _sfx;
        if (!bank.TryGetValue(s, out var sound))
        {
            if (!_fancy) return;
            bool quiet = s is Sfx.BlipLux or Sfx.BlipVillain or Sfx.MenuMove;
            sound = new SoundEffect(FancyAudio.Stereo(FancyAudio.RenderEffect(s), loop: false, quiet ? 0.33f : 0.72f),
                Synth.Rate, AudioChannels.Stereo);
            bank.Add(s, sound);
        }
        _lastPlayed[s] = _clock;
        try { sound.Play(Math.Clamp(volume * SfxVolume, 0, 1), Math.Clamp(pitch, -1, 1), 0); } catch (InstancePlayLimitException) { }
    }

    /// <summary>Requests a music track; it starts (cross-fading) as soon as it has been composed.</summary>
    public void PlayMusic(string? track)
    {
        _wanted = track;
    }

    internal void SetFancy(bool enabled)
    {
        _fancy = enabled;
        _lastPlayed.Clear();
    }

    public void Update(float dt)
    {
        _clock += dt;
        if (!Enabled) return;
        (string Track, bool Fancy)? target = _wanted is null ? null : (_wanted, _fancy);
        if (target != _currentTrack)
        {
            if (target is not { } key)
            {
                StartFade();
                _currentTrack = null;
            }
            else if (_musicPcm.TryGetValue(key, out var pcm))
            {
                if (!_music.TryGetValue(key, out var sound))
                {
                    sound = new SoundEffect(pcm, Synth.Rate, key.Fancy ? AudioChannels.Stereo : AudioChannels.Mono);
                    _music[key] = sound;
                }
                StartFade();
                _current = sound.CreateInstance();
                _current.IsLooped = true;
                _current.Volume = 0;
                _current.Play();
                _currentTrack = key;
                _rise = 0;
            }
        }
        if (_fading != null)
        {
            _fade -= dt * 0.8f;
            if (_fade <= 0) { _fading.Stop(); _fading.Dispose(); _fading = null; }
            else _fading.Volume = Math.Clamp(_fade * MusicVolume, 0, 1);
        }
        if (_current != null)
        {
            _rise = Math.Min(1, _rise + dt);
            _current.Volume = Math.Clamp(_rise * MusicVolume, 0, 1);
        }
    }

    private void StartFade()
    {
        if (_current == null) return;
        _fading?.Stop();
        _fading?.Dispose();
        _fading = _current;
        _fade = _rise;
        _current = null;
    }

    public void Dispose()
    {
        _composition.Cancel();
        _composition.Dispose();
        _current?.Dispose();
        _fading?.Dispose();
        foreach (var e in _sfx.Values) e.Dispose();
        foreach (var e in _fancySfx.Values) e.Dispose();
        foreach (var e in _music.Values) e.Dispose();
    }
}

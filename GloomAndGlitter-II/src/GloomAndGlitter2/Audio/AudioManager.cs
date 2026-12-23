using System.Collections.Concurrent;
using Microsoft.Xna.Framework.Audio;

namespace GloomAndGlitter2.Audio;

/// <summary>
/// Owns all generated audio. Sound is composed on a background thread so start-up stays snappy;
/// if the machine has no audio device the game simply runs silently.
/// </summary>
public sealed class AudioManager : IDisposable
{
    private readonly Dictionary<Sfx, SoundEffect> _sfx = new();
    private readonly ConcurrentDictionary<string, byte[]> _musicPcm = new();
    private readonly Dictionary<string, SoundEffect> _music = new();
    private readonly CancellationTokenSource _composition = new();
    private SoundEffectInstance? _current, _fading;
    private string? _currentTrack, _wanted;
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
            // Probe the device with something tiny; effects render lazily or in the background.
            using var probe = new SoundEffect(new byte[64], Synth.Rate, AudioChannels.Mono);
            Enabled = true;
        }
        catch (Exception e) when (e is NoAudioHardwareException or InvalidOperationException or TypeInitializationException or DllNotFoundException or NotSupportedException)
        {
            Enabled = false;
            Console.WriteLine($"Audio disabled: {e.Message}");
            return;
        }
        var cancellation = _composition.Token;
        Task.Run(() =>
        {
            foreach (var track in MusicComposer.Tracks)
            {
                if (cancellation.IsCancellationRequested) return;
                _musicPcm[track] = FancyAudio.Stereo(MusicComposer.Compose(track), loop: true, 0.62f);
            }
        }, cancellation);
    }

    /// <param name="pan">-1 is hard left, 1 hard right.</param>
    public void Play(Sfx s, float volume = 1f, float pitch = 0f, float pan = 0f)
    {
        if (!Enabled) return;
        // avoid machine-gunning the same sound in a single frame
        if (_lastPlayed.TryGetValue(s, out var last) && _clock - last < 0.03) return;
        if (!_sfx.TryGetValue(s, out var sound))
        {
            bool quiet = s is Sfx.BlipLux or Sfx.BlipVillain or Sfx.MenuMove;
            sound = new SoundEffect(FancyAudio.Stereo(FancyAudio.RenderEffect(s), loop: false, quiet ? 0.33f : 0.72f),
                Synth.Rate, AudioChannels.Stereo);
            _sfx.Add(s, sound);
        }
        _lastPlayed[s] = _clock;
        try { sound.Play(Math.Clamp(volume * SfxVolume, 0, 1), Math.Clamp(pitch, -1, 1), Math.Clamp(pan, -1, 1)); } catch (InstancePlayLimitException) { }
    }

    /// <summary>Requests a music track; it starts (cross-fading) as soon as it has been composed.</summary>
    public void PlayMusic(string? track) => _wanted = track;

    public void Update(float dt)
    {
        _clock += dt;
        if (!Enabled) return;
        if (_wanted != _currentTrack)
        {
            if (_wanted is null)
            {
                StartFade();
                _currentTrack = null;
            }
            else if (_musicPcm.TryGetValue(_wanted, out var pcm))
            {
                if (!_music.TryGetValue(_wanted, out var sound))
                    _music[_wanted] = sound = new SoundEffect(pcm, Synth.Rate, AudioChannels.Stereo);
                StartFade();
                _current = sound.CreateInstance();
                _current.IsLooped = true;
                _current.Volume = 0;
                // Effects share the voice pool with music; if it is full, try again next frame.
                try { _current.Play(); }
                catch (InstancePlayLimitException) { _current.Dispose(); _current = null; return; }
                _currentTrack = _wanted;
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
        foreach (var e in _music.Values) e.Dispose();
    }
}

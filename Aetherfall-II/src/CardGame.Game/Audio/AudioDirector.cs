using System.Diagnostics;
using Microsoft.Xna.Framework.Audio;

namespace Aetherfall.Client.Audio;

public enum Cue { Navigate, Card, Draw, Shard, Clash, Fire, Water, Nature, Death, Light, Rift, Quake, Fanfare, Victory, Defeat }

public enum MusicTrack { Title, Battle }

/// <summary>
/// Plays the soundtrack and effects for the active presentation mode. Audio is synthesized on a background thread
/// the first time it is needed. A file in Content/Audio (title.wav, battle.wav or a cue name such as fire.wav)
/// replaces the synthesized Fancy sound of the same name.
/// </summary>
internal sealed class AudioDirector : IDisposable
{
    private sealed record Key(bool Fancy, string Name);

    private readonly Dictionary<Key, Task<byte[]>> _rendering = [];
    private readonly Dictionary<Key, SoundEffect> _sounds = [];
    private readonly Dictionary<Key, SoundEffectInstance> _voices = [];
    private readonly Dictionary<Key, float> _musicLevels = [];
    private readonly Dictionary<Cue, double> _lastPlayed = [];
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private bool _unavailable;
    private bool _fancy = true, _active = true;
    private MusicTrack _track = MusicTrack.Title;

    public bool Muted { get; set; }
    public MusicTrack Track { set => _track = value; }

    public AudioDirector()
    {
        foreach (var cue in Enum.GetValues<Cue>()) { Request(true, cue.ToString()); Request(false, cue.ToString()); }
    }

    private static string OverridePath(string name) => Path.Combine(AppContext.BaseDirectory, "Content", "Audio", name.ToLowerInvariant() + ".wav");

    private Task<byte[]> Request(bool fancy, string name)
    {
        var key = new Key(fancy, name);
        if (_rendering.TryGetValue(key, out var task)) return task;
        task = Task.Run(() => name switch
        {
            "Title" => fancy ? Score.Title() : Score.ChipTitle(),
            "Battle" => fancy ? Score.Battle() : Score.ChipBattle(),
            _ => fancy ? Score.Effect(Enum.Parse<Cue>(name)) : Score.ChipEffect(Enum.Parse<Cue>(name)),
        });
        return _rendering[key] = task;
    }

    private SoundEffectInstance? Voice(bool fancy, string name, bool looped)
    {
        var key = new Key(fancy, name);
        if (_voices.TryGetValue(key, out var voice)) return voice;
        SoundEffect sound;
        if (fancy && File.Exists(OverridePath(name)))
        {
            using var stream = File.OpenRead(OverridePath(name));
            sound = SoundEffect.FromStream(stream);
        }
        else
        {
            var task = Request(fancy, name);
            if (!task.IsCompletedSuccessfully) return null;
            sound = new SoundEffect(task.Result, Synth.Rate, AudioChannels.Stereo);
        }
        _sounds[key] = sound;
        voice = sound.CreateInstance();
        voice.IsLooped = looped;
        return _voices[key] = voice;
    }

    public void Update(float dt, bool fancy, bool active)
    {
        _fancy = fancy; _active = active;
        if (_unavailable) return;
        try
        {
            var wanted = new Key(fancy, _track.ToString());
            if (active && !Muted && Voice(fancy, wanted.Name, true) is { } music && !_musicLevels.ContainsKey(wanted))
            {
                _musicLevels[wanted] = 0;
                music.Volume = 0;
                music.Play();
            }
            // Cross-fade between tracks; a mode switch or loss of focus stops at once.
            foreach (var key in _musicLevels.Keys.ToList())
            {
                var voice = _voices[key];
                bool keep = active && !Muted && key.Fancy == fancy;
                float target = keep && key == wanted ? (fancy ? 0.5f : 0.32f) : 0;
                float level = _musicLevels[key];
                level = keep ? level + Math.Clamp(target - level, -dt * 0.4f, dt * 0.25f) : 0;
                voice.Volume = level;
                if (level <= 0 && target <= 0) { voice.Stop(); _musicLevels.Remove(key); }
                else _musicLevels[key] = level;
            }
        }
        catch (NoAudioHardwareException ex) { Fail(ex); }
    }

    public void Play(Cue cue)
    {
        if (_unavailable || !_active || Muted) return;
        double now = _clock.Elapsed.TotalSeconds;
        if (_lastPlayed.TryGetValue(cue, out var last) && now - last < 0.09) return;
        _lastPlayed[cue] = now;
        try
        {
            if (Voice(_fancy, cue.ToString(), false) is not { } voice) return;
            voice.Stop();
            voice.Volume = cue is Cue.Navigate or Cue.Draw ? 0.45f : 0.75f;
            voice.Play();
        }
        catch (NoAudioHardwareException ex) { Fail(ex); }
    }

    private void Fail(Exception ex)
    {
        _unavailable = true;
        Trace.TraceWarning("Audio unavailable: {0}", ex.Message);
    }

    public void Dispose()
    {
        foreach (var v in _voices.Values) v.Dispose();
        foreach (var s in _sounds.Values) s.Dispose();
        _voices.Clear(); _sounds.Clear(); _musicLevels.Clear();
    }
}

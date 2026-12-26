using System.Buffers.Binary;
using System.Diagnostics;
using Microsoft.Xna.Framework.Audio;

namespace Aetherfall.Client.Gfx;

internal enum FancyCue { Navigate, Card, Clash }

internal sealed class FancyAudio : IDisposable
{
    private const int SampleRate = 22050;
    private SoundEffect? _score;
    private SoundEffectInstance? _music;
    private readonly Dictionary<FancyCue, SoundEffect> _cues = [];
    private readonly Dictionary<FancyCue, SoundEffectInstance> _voices = [];
    private bool _unavailable;

    internal void SetPlaying(bool playing)
    {
        if (_unavailable) return;
        if (!playing)
        {
            _music?.Pause();
            foreach (var voice in _voices.Values) voice.Stop();
            return;
        }

        try
        {
            if (_music is null) Load();
            if (_music?.State == SoundState.Paused) _music.Resume();
            else if (_music?.State == SoundState.Stopped) _music.Play();
        }
        catch (NoAudioHardwareException ex)
        {
            _unavailable = true;
            Trace.TraceWarning("Fancy audio unavailable: {0}", ex.Message);
            Dispose();
        }
    }

    internal void Play(FancyCue cue)
    {
        if (_music?.State != SoundState.Playing || !_voices.TryGetValue(cue, out var voice)) return;
        voice.Stop();
        voice.Play();
    }

    private void Load()
    {
        _score = ComposeScore();
        _music = _score.CreateInstance();
        _music.IsLooped = true;
        _music.Volume = 0.42f;
        _cues.Add(FancyCue.Navigate, MakeCue(0.18, (t, p) => Tone(640, t) + p * Tone(960, t)));
        _cues.Add(FancyCue.Card, MakeCue(0.42, (t, p) => Tone(240 + 320 * p, t) + 0.4 * Tone(880, t)));
        _cues.Add(FancyCue.Clash, MakeCue(0.48, (t, p) => 1.2 * Tone(96 - 50 * p, t) + 0.55 * Tone(63, t) * Tone(517, t)));
        foreach (var (cue, effect) in _cues)
        {
            var voice = effect.CreateInstance();
            voice.Volume = 0.36f;
            _voices.Add(cue, voice);
        }
    }

    private static SoundEffect ComposeScore()
    {
        const double barLength = 3.6;
        int[][] chords =
        [
            [38, 57, 60, 64], [34, 53, 57, 60], [41, 57, 60, 64], [36, 55, 62, 64],
            [38, 57, 60, 65], [34, 53, 57, 62], [43, 58, 62, 65], [36, 55, 60, 64],
        ];
        int[] melody = [74, 81, 77, 76, 72, 77, 74, 69, 76, 81, 79, 72, 74, 77, 76, 67];
        var samples = new double[(int)(SampleRate * barLength) * chords.Length];
        for (int bar = 0; bar < chords.Length; bar++)
        {
            int[] chord = chords[bar];
            AddNote(samples, bar * barLength, barLength + 0.8, chord[0], 0.23, pad: true);
            for (int voice = 1; voice < chord.Length; voice++)
                AddNote(samples, bar * barLength + 0.08 * voice, barLength + 0.55, chord[voice], 0.105, pad: true);

            for (int beat = 0; beat < 4; beat++)
                AddNote(samples, (bar + beat / 4.0) * barLength, 1.05, chord[1 + (bar + beat) % 3] + 12, 0.10, pad: false);
            for (int note = 0; note < 2; note++)
            {
                double start = bar * barLength + 0.45 + note * 1.8;
                int pitch = melody[bar * 2 + note];
                AddNote(samples, start, 1.65, pitch, 0.12, pad: false);
                AddNote(samples, start + 0.33, 1.65, pitch, 0.032, pad: false);
            }
        }
        return ToSound(samples);
    }

    private static void AddNote(double[] samples, double start, double duration, int midi, double volume, bool pad)
    {
        int offset = (int)(start * SampleRate);
        double pitch = 440 * Math.Pow(2, (midi - 69) / 12.0);
        for (int i = 0; i < duration * SampleRate; i++)
        {
            double t = i / (double)SampleRate;
            double fade = Math.Min(1, (duration - t) / (pad ? 1.05 : 0.25));
            double envelope = pad ? Math.Min(1, t / 0.85) * fade : Math.Min(1, t / 0.016) * Math.Exp(-3.4 * t) * fade;
            double wave = Tone(pitch, t) + 0.24 * Tone(pitch * (pad ? 1.004 : 2.003), t);
            samples[(offset + i) % samples.Length] += volume * envelope * wave;
        }
    }

    private static double Tone(double pitch, double time) => Math.Sin(2 * Math.PI * pitch * time);

    private static SoundEffect MakeCue(double length, Func<double, double, double> voice)
    {
        var samples = new double[(int)(length * SampleRate)];
        for (int i = 0; i < samples.Length; i++)
        {
            double t = i / (double)SampleRate, progress = t / length;
            samples[i] = 0.5 * Math.Min(1, t / 0.012) * Math.Pow(1 - progress, 2.6) * voice(t, progress);
        }
        return ToSound(samples);
    }

    private static SoundEffect ToSound(double[] samples)
    {
        var pcm = new byte[samples.Length * sizeof(short)];
        for (int i = 0; i < samples.Length; i++)
            BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i * sizeof(short)), (short)(short.MaxValue * Math.Clamp(samples[i], -1, 1)));
        return new SoundEffect(pcm, SampleRate, AudioChannels.Mono);
    }

    public void Dispose()
    {
        _music?.Dispose();
        _music = null;
        _score?.Dispose();
        _score = null;
        foreach (var voice in _voices.Values) voice.Dispose();
        _voices.Clear();
        foreach (var effect in _cues.Values) effect.Dispose();
        _cues.Clear();
    }
}

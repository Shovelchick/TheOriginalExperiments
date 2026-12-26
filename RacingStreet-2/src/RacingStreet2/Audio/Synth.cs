using Microsoft.Xna.Framework.Audio;

namespace RacingStreet2.Audio;

/// <summary>What the continuous sound bed should be doing this frame.</summary>
public struct SoundState
{
    public float Speed;       // 0..1
    public float Throttle;
    public float Skid;
    public float Rain;
    public float Siren;       // loudness of a nearby interceptor
    public bool Engine;
    public float MusicVolume;
}

public enum Cue { Shot, EnemyShot, Explosion, Crash, Scrape, Checkpoint, Finish, Count, Go, Pickup, NearMiss, Boost, Fail, Hit, Thunder, Select, Confirm, Firework }

/// <summary>
/// A small stereo software mixer: engine, road and weather beds, one-shot effects with
/// reverb, and synthwave music composed in code.
/// </summary>
public sealed class Synth : IDisposable
{
    private const int Rate = 44100;
    private const int Frames = 1024;

    private sealed class Voice
    {
        public required float[] Data;
        public float Position, Step, Left, Right;
    }

    private readonly DynamicSoundEffectInstance? _output;
    private readonly byte[] _bytes = new byte[Frames * 4];
    private readonly float[] _mix = new float[Frames * 2];
    private readonly float[] _send = new float[Frames];
    private readonly Dictionary<Cue, float[]> _cues = new();
    private readonly List<Voice> _voices = [];
    private readonly float[][] _combs = [new float[1557], new float[1617], new float[1491], new float[1422]];
    private readonly float[][] _passes = [new float[225], new float[556]];
    private readonly int[] _combAt = new int[4], _passAt = new int[2];
    private readonly Random _rng = new(7);
    private readonly Music _music = new(Rate);

    private SoundState _state;
    private float _rpm = 0.15f, _engineGain, _skid, _rain, _siren, _musicGain;
    private double _phaseA, _phaseB, _phaseC, _phaseSiren, _sirenSweep;
    private float _lowEngine, _lowWind, _lowRain, _bandA, _bandB;
    private int _gear = 1;

    public bool Muted;

    public Synth()
    {
        foreach (var cue in Enum.GetValues<Cue>()) _cues[cue] = Render(cue);
        try
        {
            _output = new DynamicSoundEffectInstance(Rate, AudioChannels.Stereo);
            _output.Play();
        }
        catch (NoAudioHardwareException ex)
        {
            Console.Error.WriteLine($"Audio disabled: {ex.Message}");
        }
    }

    public void SetSong(int song) => _music.SetSong(song);

    public void Play(Cue cue, float volume = 1f, float pan = 0f, float pitch = 1f)
    {
        if (_output == null || Muted) return;
        if (_voices.Count > 40) _voices.RemoveAt(0);
        _voices.Add(new Voice
        {
            Data = _cues[cue], Step = pitch,
            Left = volume * MathF.Sqrt(Math.Clamp(0.5f - pan * 0.5f, 0, 1)),
            Right = volume * MathF.Sqrt(Math.Clamp(0.5f + pan * 0.5f, 0, 1)),
        });
    }

    public void Update(in SoundState state)
    {
        if (_output == null) return;
        _state = state;
        while (_output.PendingBufferCount < 4)
        {
            Fill();
            _output.SubmitBuffer(_bytes);
        }
    }

    private float Noise() => (float)_rng.NextDouble() * 2 - 1;

    private void Fill()
    {
        Array.Clear(_mix);
        Array.Clear(_send);
        var s = _state;

        // Six-speed gearbox: revs climb through each gear and drop on the change.
        float scaled = s.Speed * 6.2f;
        _gear = Math.Clamp((int)scaled + 1, 1, 6);
        float inGear = Math.Clamp(scaled - (_gear - 1), 0, 1);
        float wantedRpm = s.Speed < 0.02f ? 0.12f + s.Throttle * 0.35f : 0.3f + inGear * 0.55f + _gear * 0.025f;

        for (int i = 0; i < Frames; i++)
        {
            _rpm += (wantedRpm - _rpm) * 0.0006f;
            _engineGain += ((s.Engine ? 0.16f + s.Throttle * 0.1f : 0) - _engineGain) * 0.0008f;
            _skid += (s.Skid - _skid) * 0.001f;
            _rain += (s.Rain - _rain) * 0.0002f;
            _siren += (s.Siren - _siren) * 0.0005f;
            _musicGain += (s.MusicVolume - _musicGain) * 0.0002f;

            // A V8 as a stack of detuned saws at the firing frequency and its halves.
            float freq = 34 + _rpm * 165;
            _phaseA = (_phaseA + freq / Rate) % 1;
            _phaseB = (_phaseB + freq * 0.5013f / Rate) % 1;
            _phaseC = (_phaseC + freq * 2.006f / Rate) % 1;
            float raw = (float)(_phaseA * 2 - 1) * 0.55f + (float)(_phaseB < 0.5 ? 1 : -1) * 0.34f + (float)(_phaseC * 2 - 1) * 0.18f;
            raw += Noise() * 0.12f * (float)(1 - _phaseA);
            _lowEngine += (raw - _lowEngine) * (0.05f + _rpm * 0.16f + s.Throttle * 0.06f);
            float engine = MathF.Tanh(_lowEngine * 2.2f) * _engineGain;

            float noise = Noise();
            _lowWind += (noise - _lowWind) * 0.035f;
            float wind = _lowWind * s.Speed * s.Speed * 0.5f;
            _bandA += (noise - _bandA) * 0.28f;
            _bandB += (_bandA - _bandB) * 0.09f;
            float skid = (_bandA - _bandB) * _skid * 0.42f;
            _lowRain += (noise - _lowRain) * 0.45f;
            float rain = (noise - _lowRain) * _rain * 0.11f;
            if (_rain > 0.1f && _rng.Next(2400) == 0) rain += Noise() * _rain * 0.25f;

            float siren = 0;
            if (_siren > 0.001f)
            {
                _sirenSweep = (_sirenSweep + 2.6 / Rate) % 1;
                double pitch = 620 + 420 * Math.Abs(_sirenSweep * 2 - 1);
                _phaseSiren = (_phaseSiren + pitch / Rate) % 1;
                siren = (float)Math.Sin(_phaseSiren * Math.PI * 2) * _siren * 0.09f;
            }

            _music.Next(out float ml, out float mr);
            float left = engine + wind + skid + rain + siren + ml * _musicGain;
            float right = engine + wind + skid + rain * 0.9f + siren + mr * _musicGain;
            _mix[i * 2] = left;
            _mix[i * 2 + 1] = right;
            _send[i] = (ml + mr) * 0.05f * _musicGain;
        }

        for (int v = _voices.Count - 1; v >= 0; v--)
        {
            var voice = _voices[v];
            for (int i = 0; i < Frames; i++)
            {
                int at = (int)voice.Position;
                if (at >= voice.Data.Length - 1) { _voices.RemoveAt(v); break; }
                float t = voice.Position - at;
                float sample = voice.Data[at] * (1 - t) + voice.Data[at + 1] * t;
                _mix[i * 2] += sample * voice.Left;
                _mix[i * 2 + 1] += sample * voice.Right;
                _send[i] += sample * (voice.Left + voice.Right) * 0.14f;
                voice.Position += voice.Step;
            }
        }

        for (int i = 0; i < Frames; i++)
        {
            // Schroeder reverb: parallel combs into serial all-passes.
            float input = _send[i], wet = 0;
            for (int c = 0; c < 4; c++)
            {
                var line = _combs[c];
                float y = line[_combAt[c]];
                line[_combAt[c]] = input + y * 0.8f;
                _combAt[c] = (_combAt[c] + 1) % line.Length;
                wet += y * 0.25f;
            }
            for (int p = 0; p < 2; p++)
            {
                var line = _passes[p];
                float y = line[_passAt[p]];
                float x = wet + y * 0.5f;
                line[_passAt[p]] = x;
                _passAt[p] = (_passAt[p] + 1) % line.Length;
                wet = y - x * 0.5f;
            }
            for (int c = 0; c < 2; c++)
            {
                float sample = Muted ? 0 : MathF.Tanh((_mix[i * 2 + c] + wet * 0.7f) * 0.9f);
                short value = (short)(sample * 32000);
                _bytes[i * 4 + c * 2] = (byte)value;
                _bytes[i * 4 + c * 2 + 1] = (byte)(value >> 8);
            }
        }
    }

    private float[] Render(Cue cue)
    {
        float[] Make(float seconds, Func<float, float> wave)
        {
            var data = new float[(int)(seconds * Rate)];
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / Rate;
                // A few milliseconds of fade at each end avoids clicks.
                data[i] = wave(t) * MathF.Min(1, t * 400) * MathF.Min(1, (seconds - t) * 60);
            }
            return data;
        }
        float low = 0;
        float Filtered(float k) => low += (Noise() - low) * k;
        static float Sine(float f, float t) => MathF.Sin(MathF.Tau * f * t);
        static float Square(float f, float t) => MathF.Sin(MathF.Tau * f * t) >= 0 ? 1 : -1;
        float Chime(float t, params float[] notes)
        {
            float sum = 0;
            for (int i = 0; i < notes.Length; i++)
            {
                float u = t - i * 0.085f;
                if (u > 0) sum += (Sine(notes[i], u) + 0.3f * Sine(notes[i] * 2.01f, u)) * MathF.Exp(-u * 7);
            }
            return sum * 0.22f;
        }

        return cue switch
        {
            Cue.Shot => Make(0.14f, t => (Noise() * MathF.Exp(-t * 60) * 0.5f + Square(1500 - t * 8000, t) * 0.18f) * MathF.Exp(-t * 24)),
            Cue.EnemyShot => Make(0.25f, t => Square(520 - t * 1300, t) * 0.22f * MathF.Exp(-t * 12)),
            Cue.Explosion => Make(1.8f, t => (Filtered(0.06f) * 2.4f * MathF.Exp(-t * 2.4f) + Sine(62 - t * 20, t) * 0.8f * MathF.Exp(-t * 3) + Noise() * 0.5f * MathF.Exp(-t * 16)) * 0.8f),
            Cue.Crash => Make(0.6f, t => Filtered(0.3f) * 1.3f * MathF.Exp(-t * 9) + Sine(90, t) * 0.5f * MathF.Exp(-t * 12) + Sine(1270, t) * Sine(311, t) * 0.25f * MathF.Exp(-t * 8)),
            Cue.Scrape => Make(0.12f, t => (Filtered(0.6f) - low * 0.4f) * 0.35f + Sine(2300, t) * Noise() * 0.12f),
            Cue.Checkpoint => Make(0.9f, t => Chime(t, 784, 1047, 1319)),
            Cue.Finish => Make(2.2f, t => Chime(t, 523, 659, 784, 1047, 1319, 1568, 2093)),
            Cue.Count => Make(0.22f, t => Sine(440, t) * 0.35f * MathF.Exp(-t * 8)),
            Cue.Go => Make(0.6f, t => (Sine(880, t) + Sine(1320, t) * 0.5f) * 0.3f * MathF.Exp(-t * 4)),
            Cue.Pickup => Make(0.5f, t => Chime(t, 988, 1319, 1976)),
            Cue.NearMiss => Make(0.45f, t => Filtered(0.02f + 0.4f * MathF.Exp(-MathF.Pow((t - 0.18f) * 12, 2))) * 1.4f * MathF.Exp(-MathF.Pow((t - 0.18f) * 8, 2))),
            Cue.Boost => Make(1.2f, t => (Filtered(0.02f + t * 0.3f) * 1.2f + Sine(70 + t * 90, t) * 0.3f) * MathF.Exp(-t * 2.2f)),
            Cue.Fail => Make(1.4f, t => Chime(t, 392, 330, 262, 196) + Sine(98, t) * 0.2f * MathF.Exp(-t * 2)),
            Cue.Hit => Make(0.1f, t => (Noise() * 0.35f + Sine(1800, t) * 0.2f) * MathF.Exp(-t * 50)),
            Cue.Thunder => Make(3.5f, t => Filtered(0.012f) * 5f * MathF.Exp(-t * 0.9f) * (1 + 0.6f * Sine(5.3f, t) * Sine(1.7f, t)) * MathF.Min(1, t * 8)),
            Cue.Select => Make(0.08f, t => Sine(660, t) * 0.22f * MathF.Exp(-t * 30)),
            Cue.Confirm => Make(0.4f, t => Chime(t, 660, 990)),
            Cue.Firework => Make(1.3f, t => (t < 0.35f ? Sine(500 + t * 1800, t) * 0.08f : Filtered(0.1f) * 1.6f * MathF.Exp(-(t - 0.35f) * 4) + (_rng.Next(90) == 0 ? Noise() * 0.6f * MathF.Exp(-(t - 0.35f) * 2) : 0))),
            _ => Make(0.1f, _ => 0),
        };
    }

    public void Dispose() => _output?.Dispose();
}

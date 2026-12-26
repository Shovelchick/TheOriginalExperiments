namespace RacingStreet2.Audio;

/// <summary>Synthwave written as data: each song is a tempo, a key and a chord loop.</summary>
public sealed class Music(int rate)
{
    // Chords are semitones above A1; true marks a major chord.
    private sealed record Song(float Tempo, (int root, bool major)[] Chords, int[] Lead, float Drive);

    private static readonly Song[] Songs =
    [
        new(104, [(0, false), (8, true), (3, true), (10, true)], [12, -1, 7, -1, 10, 12, -1, 15, -1, 12, -1, 10, 7, -1, -1, -1], 0.5f),      // title
        new(118, [(3, true), (10, true), (0, false), (8, true)], [7, 12, 16, 12, -1, 19, 16, -1, 12, -1, 7, 12, 16, -1, 14, -1], 0.8f),     // golden hour
        new(112, [(8, true), (10, true), (0, false), (0, false)], [12, -1, -1, 16, -1, -1, 19, -1, 14, -1, -1, 12, -1, -1, 7, -1], 0.55f),   // dawn
        new(124, [(0, false), (0, false), (5, false), (7, false)], [0, 12, 0, 15, 0, 12, 0, 10, 0, 12, 0, 19, 0, 15, 14, 10], 1f),           // rainy night
        new(140, [(5, false), (8, true), (0, false), (7, true)], [12, 15, 19, 24, 19, 15, 12, 15, 19, 22, 24, 22, 19, 15, 14, 10], 1f),      // noon
        new(132, [(0, false), (1, true), (0, false), (10, true)], [24, -1, 19, 22, -1, 19, 15, -1, 24, -1, 27, 24, 22, -1, 19, -1], 1f),     // finale
    ];

    private readonly Random _rng = new(3);
    private Song _song = Songs[0];
    private long _sample;
    private double _bass, _arp, _lead;
    private readonly double[] _pad = new double[9];
    private float _padLeft, _padRight, _bassLow, _arpLow, _hat;
    private readonly float[] _echo = new float[rate];
    private int _echoAt;

    public void SetSong(int index)
    {
        var next = Songs[Math.Clamp(index, 0, Songs.Length - 1)];
        if (next == _song) return;
        _song = next;
        _sample = 0;
    }

    private static double Hz(int semitone) => 55.0 * Math.Pow(2, semitone / 12.0);
    private static float Saw(double phase) => (float)(phase * 2 - 1);

    public void Next(out float left, out float right)
    {
        var song = _song;
        double sixteenth = _sample / (rate * 60.0 / song.Tempo / 4);
        int step = (int)sixteenth;
        float inStep = (float)(sixteenth - step);
        float seconds = inStep * 60f / song.Tempo / 4;
        int bar = step / 16;
        var (root, major) = song.Chords[bar % song.Chords.Length];
        int third = major ? 4 : 3;
        // Sections build up: drums enter after four bars and the lead after eight.
        bool drums = bar >= 2;
        bool melody = bar % 24 >= 8;

        float beat = (step % 4 + inStep) * 60f / song.Tempo / 4;
        float kick = drums ? MathF.Sin(MathF.Tau * (48 * beat + 2.6f * (1 - MathF.Exp(-beat * 38)))) * MathF.Exp(-beat * 11) * 0.5f : 0;
        float duck = drums ? 0.35f + 0.65f * MathF.Min(1, beat * 5) : 1;

        float noise = (float)_rng.NextDouble() * 2 - 1;
        _hat += (noise - _hat) * 0.55f;
        float high = noise - _hat;
        float hat = drums ? high * MathF.Exp(-seconds * (step % 4 == 2 ? 30 : 75)) * (step % 4 == 2 ? 0.13f : 0.06f) * song.Drive : 0;
        float snare = 0;
        if (drums && step % 8 == 4)
            snare = (high * 0.3f * MathF.Exp(-seconds * 16) + MathF.Sin(MathF.Tau * 190 * seconds) * 0.16f * MathF.Exp(-seconds * 30));

        _bass = (_bass + Hz(root + (step % 4 == 2 && song.Drive > 0.7f ? 12 : 0)) / rate) % 1;
        _bassLow += (Saw(_bass) - _bassLow) * (0.02f + 0.11f * MathF.Exp(-seconds * 14));
        float bass = step % 2 == 0 ? _bassLow * MathF.Exp(-seconds * 3) * 0.42f : _bassLow * 0.12f;

        // Three detuned saws per chord note make the pad.
        Span<int> notes = [root + 24, root + 24 + third, root + 31];
        float pl = 0, pr = 0;
        for (int n = 0; n < 3; n++)
            for (int d = 0; d < 3; d++)
            {
                int i = n * 3 + d;
                _pad[i] = (_pad[i] + Hz(notes[n]) * (1 + (d - 1) * 0.0045) / rate) % 1;
                float v = Saw(_pad[i]);
                pl += v * (d == 0 ? 1f : d == 1 ? 0.6f : 0.2f);
                pr += v * (d == 2 ? 1f : d == 1 ? 0.6f : 0.2f);
            }
        _padLeft += (pl - _padLeft) * 0.09f;
        _padRight += (pr - _padRight) * 0.09f;

        int[] arpNotes = [0, third, 7, 12, 7, third];
        _arp = (_arp + Hz(root + 36 + arpNotes[step % arpNotes.Length]) / rate) % 1;
        _arpLow += ((_arp < 0.3 ? 1f : -1f) - _arpLow) * 0.18f;
        float arp = _arpLow * MathF.Exp(-seconds * 18) * 0.07f * song.Drive;

        float lead = 0;
        int note = song.Lead[step % song.Lead.Length];
        if (melody && note >= 0)
        {
            double f = Hz(root + 36 + note) * (1 + 0.004 * Math.Sin(_sample * 6.0 * Math.Tau / rate));
            _lead = (_lead + f / rate) % 1;
            lead = (Saw(_lead) * 0.6f + (_lead < 0.5 ? 0.4f : -0.4f)) * MathF.Exp(-seconds * 5) * 0.09f;
        }

        // Dotted-eighth echo on the lead and arpeggio.
        int delay = (int)(rate * 60 / song.Tempo * 0.75f);
        float echo = _echo[(_echoAt - delay + _echo.Length) % _echo.Length];
        _echo[_echoAt] = lead + arp * 0.6f + echo * 0.42f;
        _echoAt = (_echoAt + 1) % _echo.Length;

        float common = kick + snare + bass * duck;
        left = common + hat * 0.8f + _padLeft * 0.026f * duck + arp * 1.2f + lead + echo * 0.45f;
        right = common + hat + _padRight * 0.026f * duck + arp * 0.7f + lead + echo * 0.7f;
        _sample++;
    }
}

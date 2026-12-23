using static GloomAndGlitter.Audio.Synth;

namespace GloomAndGlitter.Audio;

/// <summary>
/// Composes the gothic soundtrack procedurally: minor-key chord progressions on pipe organ,
/// choir and harpsichord, with seeded melodies so each setting always sounds the same.
/// </summary>
public static class MusicComposer
{
    public static readonly string[] Tracks = ["title", "cathedral", "catacombs", "cemetery", "spire", "boss", "final"];

    private static readonly int[] Minor = [0, 2, 3, 5, 7, 8, 10];

    private sealed record Style(
        int Root, float Bpm, int[] Prog, Inst Pad, Inst? Arp, int ArpDiv, Inst Lead, float LeadDensity,
        bool Drums, bool Bells, bool Sparkles, float ReverbMix, float Room, int Seed, Inst? Pad2 = null);

    private static Style StyleFor(string track) => track switch
    {
        "title" => new(50, 70, [0, 5, 2, 6, 0, 3, 4, 0], Inst.Organ, null, 0, Inst.PipeLead, 0.5f, false, true, true, 0.45f, 0.84f, 1, Inst.Choir),
        "cathedral" => new(50, 64, [0, 5, 2, 6, 0, 3, 4, 0], Inst.Organ, null, 0, Inst.PipeLead, 0.45f, false, true, false, 0.45f, 0.85f, 11),
        "catacombs" => new(45, 56, [0, 3, 0, 4, 5, 3, 4, 0], Inst.Choir, Inst.Chime, 1, Inst.Strings, 0.35f, false, false, false, 0.55f, 0.87f, 23),
        "cemetery" => new(52, 78, [0, 6, 5, 4, 0, 6, 5, 4], Inst.Strings, Inst.Harpsichord, 2, Inst.PipeLead, 0.5f, false, true, false, 0.32f, 0.8f, 37),
        "spire" => new(48, 96, [0, 3, 6, 2, 5, 1, 4, 0], Inst.Organ, Inst.Harpsichord, 4, Inst.PipeLead, 0.6f, false, false, false, 0.3f, 0.8f, 53),
        "boss" => new(50, 132, [0, 0, 5, 4, 0, 0, 5, 4], Inst.Organ, Inst.Harpsichord, 2, Inst.PipeLead, 0.8f, true, false, false, 0.2f, 0.75f, 71),
        _ => new(47, 140, [0, 5, 3, 4, 0, 5, 6, 4], Inst.Organ, Inst.Harpsichord, 4, Inst.PipeLead, 0.85f, true, true, false, 0.22f, 0.78f, 97, Inst.Choir),
    };

    private static int ScaleNote(int root, int degree, bool harmonic)
    {
        int oct = (int)Math.Floor(degree / 7.0);
        int d = ((degree % 7) + 7) % 7;
        int semis = Minor[d];
        if (harmonic && d == 6) semis = 11; // raised leading tone
        return root + oct * 12 + semis;
    }

    private static int[] Chord(int root, int degree)
    {
        bool dominant = degree == 4;
        return [ScaleNote(root, degree, dominant), ScaleNote(root, degree + 2, dominant), ScaleNote(root, degree + 4, dominant)];
    }

    public static float[] Compose(string track) => Compose(track, fancy: false);

    internal static float[] Compose(string track, bool fancy)
    {
        var st = StyleFor(track);
        var rng = new Random(st.Seed);
        double spb = 60.0 / st.Bpm;
        int bars = st.Prog.Length;
        var buf = new float[(int)(bars * 4 * spb * Rate)];
        var acousticRng = new Random(st.Seed * 193 + 59);
        void Note(float[] output, double start, double duration, float pitch, Inst voice, float volume, Random legacyRng)
        {
            if (fancy) FancyAudio.Note(output, start, duration, pitch, voice, volume, acousticRng);
            else Synth.Note(output, start, duration, pitch, voice, volume, legacyRng);
        }

        double[][] rhythms = [[2, 2], [1, 1, 2], [1.5, 0.5, 2], [1, 1, 1, 1], [3, 1], [4], [0.5, 0.5, 1, 2], [2, 1, 1]];
        int leadDegree = 7;

        for (int bar = 0; bar < bars; bar++)
        {
            double t0 = bar * 4 * spb;
            int deg = st.Prog[bar];
            var chord = Chord(st.Root, deg);

            // Pad: sustained chord voiced across the octave.
            foreach (var n in chord) Note(buf, t0, 4 * spb * 0.98, n + 12, st.Pad, 0.16f, rng);
            if (st.Pad2 is { } p2) foreach (var n in chord) Note(buf, t0, 4 * spb, n + 24, p2, 0.1f, rng);

            // Bass.
            if (st.Drums)
                for (int e = 0; e < 8; e++) Note(buf, t0 + e * spb / 2, spb / 2 * 0.9, chord[0] - 12 + (e % 4 == 3 ? 12 : 0), Inst.Bass, 0.28f, rng);
            else
            {
                Note(buf, t0, 2 * spb, chord[0] - 12, st.Pad == Inst.Organ ? Inst.Organ : Inst.Bass, 0.22f, rng);
                Note(buf, t0 + 2 * spb, 2 * spb, (bar % 2 == 0 ? chord[2] : chord[0]) - 12, st.Pad == Inst.Organ ? Inst.Organ : Inst.Bass, 0.18f, rng);
            }

            // Arpeggio: broken chords (the harpsichord makes everything 300 years older).
            if (st.Arp is { } arp)
            {
                int steps = 4 * st.ArpDiv;
                int[] pattern = [0, 1, 2, 1, 0, 2, 1, 2];
                for (int s = 0; s < steps; s++)
                {
                    int note = chord[pattern[s % pattern.Length]] + 12 + (s / 4 % 2 == 1 && st.ArpDiv >= 4 ? 12 : 0);
                    if (arp == Inst.Chime)
                    {
                        if (rng.NextDouble() < 0.35) Note(buf, t0 + s * spb / st.ArpDiv + rng.NextDouble() * 0.1, 0.1, note + 24, Inst.Chime, 0.12f, rng);
                    }
                    else Note(buf, t0 + s * spb / st.ArpDiv, spb / st.ArpDiv, note, arp, 0.16f, rng);
                }
            }

            // Lead melody: a seeded random walk that lands on chord tones.
            if (rng.NextDouble() < st.LeadDensity + (bar % 4 == 3 ? 0.2 : 0))
            {
                var rhythm = rhythms[rng.Next(st.Drums ? rhythms.Length : 6)];
                double beat = 0;
                foreach (var len in rhythm)
                {
                    if (beat == 0 || rng.NextDouble() < 0.4)
                    {
                        // snap to the nearest chord tone on strong beats
                        int target = deg + new[] { 0, 2, 4 }[rng.Next(3)] + 7;
                        leadDegree = Math.Abs(target - leadDegree) < 5 ? target : leadDegree + Math.Sign(target - leadDegree) * 2;
                    }
                    else leadDegree += rng.Next(-2, 3);
                    leadDegree = Math.Clamp(leadDegree, 4, 14);
                    int note = ScaleNote(st.Root, leadDegree, deg == 4) + 12;
                    Note(buf, t0 + beat * spb, len * spb * 0.92, note, st.Lead, 0.2f, rng);
                    beat += len;
                }
            }

            if (st.Bells && bar % 4 == 0)
                Note(buf, t0, 3, chord[0] + 12, Inst.Bell, 0.22f, rng);

            if (st.Sparkles)
                for (int s = 0; s < 6; s++)
                {
                    // major pentatonic glitter over the gloom: Lux has entered the chat
                    int[] penta = [0, 2, 4, 7, 9];
                    int note = st.Root + 36 + 5 + penta[rng.Next(5)];
                    Note(buf, t0 + rng.NextDouble() * 4 * spb, 0.1, note, Inst.Chime, 0.07f, rng);
                }

            if (st.Drums)
                for (int b = 0; b < 4; b++)
                {
                    double tb = t0 + b * spb;
                    Note(buf, tb, 0.2, 36, Inst.Kick, 0.5f, rng);
                    if (b % 2 == 1) Note(buf, tb, 0.2, 50, Inst.Snare, 0.32f, rng);
                    Note(buf, tb + spb / 2, 0.05, 90, Inst.Hat, 0.18f, rng);
                    if (b == 0 && bar % 2 == 0) Note(buf, tb, 1, chord[0] - 12, Inst.Timpani, 0.35f, rng);
                }
        }

        if (fancy) FancyAudio.AddAmbience(buf, track);
        return Reverb(buf, fancy ? st.ReverbMix * 0.72f : st.ReverbMix, st.Room, wrap: true);
    }
}

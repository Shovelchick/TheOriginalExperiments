using static GloomAndGlitter2.Audio.Synth;

namespace GloomAndGlitter2.Audio;

/// <summary>
/// Composes the soundtrack procedurally: gothic minor-key progressions on organ, strings and choir,
/// now with a four-on-the-floor disco rhythm section underneath and a proper chorus hook on top.
/// </summary>
public static class MusicComposer
{
    public static readonly string[] Tracks = ["title", "manor", "neon", "disco", "ballroom", "citadel", "boss", "final"];

    private static readonly int[] Minor = [0, 2, 3, 5, 7, 8, 10];

    /// <param name="Groove">0 none, 1 half-time brush, 2 full disco (kick, clap, open hat, octave bass).</param>
    private sealed record Style(
        int Root, float Bpm, int[] Prog, Inst Pad, Inst? Arp, int ArpDiv, Inst Lead, int Groove,
        bool Sparkles, float ReverbMix, float Room, int Seed);

    private static Style StyleFor(string track) => track switch
    {
        "title" => new(52, 122, [0, 5, 2, 6, 3, 0, 4, 4], Inst.Strings, Inst.DiscoSynth, 4, Inst.PipeLead, 2, true, 0.24f, 0.8f, 5),
        "manor" => new(50, 92, [0, 5, 3, 4, 0, 5, 1, 4], Inst.Organ, Inst.Harpsichord, 2, Inst.PipeLead, 1, false, 0.34f, 0.83f, 11),
        "neon" => new(45, 112, [0, 0, 5, 6, 3, 3, 4, 4], Inst.Choir, Inst.DiscoSynth, 4, Inst.DiscoSynth, 2, false, 0.3f, 0.8f, 23),
        "disco" => new(48, 104, [0, 3, 0, 4, 5, 3, 1, 4], Inst.Strings, Inst.Chime, 2, Inst.Choir, 2, false, 0.45f, 0.86f, 37),
        "ballroom" => new(53, 138, [0, 3, 4, 0, 5, 1, 4, 0], Inst.Strings, Inst.Harpsichord, 3, Inst.Strings, 1, true, 0.4f, 0.85f, 41),
        "citadel" => new(47, 100, [0, 1, 0, 4, 5, 1, 4, 4], Inst.Organ, Inst.Harpsichord, 4, Inst.PipeLead, 1, false, 0.36f, 0.85f, 53),
        "boss" => new(50, 138, [0, 0, 5, 4, 0, 0, 3, 4], Inst.Organ, Inst.DiscoSynth, 4, Inst.PipeLead, 2, false, 0.2f, 0.75f, 71),
        _ => new(47, 146, [0, 5, 3, 4, 0, 5, 6, 4], Inst.Choir, Inst.DiscoSynth, 4, Inst.PipeLead, 2, true, 0.22f, 0.78f, 97),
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

    /// <summary>Renders a seamless loop: two passes of the progression, the second with the full hook.</summary>
    public static float[] Compose(string track)
    {
        var st = StyleFor(track);
        var rng = new Random(st.Seed);
        double spb = 60.0 / st.Bpm;
        int bars = st.Prog.Length * 2;
        var buf = new float[(int)(bars * 4 * spb * Rate)];

        void Note(double start, double duration, float pitch, Inst voice, float volume) =>
            FancyAudio.Note(buf, start, duration, pitch, voice, volume, rng);

        // A two-bar hook, written once and transposed onto each chord so it can be hummed.
        double[] hookRhythm = [0.75, 0.75, 0.5, 1, 1, 1.5, 0.5, 2];
        var hook = new int[hookRhythm.Length];
        for (int i = 0; i < hook.Length; i++) hook[i] = i == 0 ? 0 : Math.Clamp(hook[i - 1] + rng.Next(-2, 3), -2, 5);

        for (int bar = 0; bar < bars; bar++)
        {
            double t0 = bar * 4 * spb;
            int deg = st.Prog[bar % st.Prog.Length];
            var chord = Chord(st.Root, deg);
            bool chorus = bar >= st.Prog.Length;

            foreach (var n in chord) Note(t0, 4 * spb * 0.97, n + 12, st.Pad, 0.11f);
            if (chorus) foreach (var n in chord) Note(t0, 4 * spb * 0.97, n + 24, Inst.Choir, 0.05f);

            if (st.Groove == 2)
                for (int e = 0; e < 8; e++)
                    Note(t0 + e * spb / 2, spb / 2 * 0.7, chord[0] - 12 + (e % 2 == 1 ? 12 : 0), Inst.Bass, e % 2 == 1 ? 0.19f : 0.27f);
            else
            {
                Note(t0, 2 * spb, chord[0] - 12, Inst.Bass, 0.24f);
                Note(t0 + 2 * spb, 2 * spb, chord[2] - 24, Inst.Bass, 0.2f);
            }

            if (st.Arp is { } arp)
            {
                int[] pattern = [0, 1, 2, 1, 0, 2, 1, 2];
                for (int s = 0; s < 4 * st.ArpDiv; s++)
                {
                    int note = chord[pattern[s % pattern.Length]] + 24 - (s / st.ArpDiv % 2 == 0 ? 12 : 0);
                    Note(t0 + s * spb / st.ArpDiv, spb / st.ArpDiv * 0.6, note, arp, chorus ? 0.085f : 0.065f);
                }
            }

            // Lead: the hook answers itself every two bars.
            if (chorus || bar % 4 >= 2)
            {
                double beat = 0;
                for (int i = 0; i < hook.Length; i++)
                {
                    double at = beat - (bar % 2) * 4;
                    if (at >= 0 && at < 4)
                    {
                        int note = ScaleNote(st.Root, deg + 7 + hook[i], deg == 4) + 12;
                        Note(t0 + at * spb, hookRhythm[i] * spb * 0.9, note, st.Lead, chorus ? 0.2f : 0.13f);
                        if (chorus) Note(t0 + at * spb + spb * 0.75, hookRhythm[i] * spb * 0.5, note + 12, Inst.Chime, 0.04f);
                    }
                    beat += hookRhythm[i];
                }
            }

            if (bar % 4 == 0) Note(t0, 3, chord[0] + 12, Inst.Bell, 0.14f);
            if (st.Sparkles)
                for (int s = 0; s < 5; s++)
                {
                    int[] penta = [0, 2, 4, 7, 9];
                    Note(t0 + rng.NextDouble() * 4 * spb, 0.1, st.Root + 41 + penta[rng.Next(5)], Inst.Chime, 0.05f);
                }

            for (int b = 0; b < 4 && st.Groove > 0; b++)
            {
                double tb = t0 + b * spb;
                if (st.Groove == 2 || b % 2 == 0) Note(tb, 0.2, 36, Inst.Kick, st.Groove == 2 ? 0.55f : 0.34f);
                if (b % 2 == 1)
                {
                    Note(tb, 0.16, 50, Inst.Snare, st.Groove == 2 ? 0.27f : 0.14f);
                    if (st.Groove == 2) Note(tb + 0.014, 0.1, 62, Inst.Snare, 0.14f);
                }
                Note(tb + spb / 2, st.Groove == 2 ? 0.14 : 0.04, 90, Inst.Hat, 0.12f);
                if (chorus && st.Groove == 2)
                {
                    Note(tb + spb / 4, 0.03, 90, Inst.Hat, 0.06f);
                    Note(tb + spb * 3 / 4, 0.03, 90, Inst.Hat, 0.06f);
                }
            }
            if (bar % 8 == 7)
                for (int s = 0; s < 8; s++) Note(t0 + 2 * spb + s * spb / 4, 0.1, 50, Inst.Snare, 0.06f + s * 0.022f);
        }

        // Duck everything briefly on each beat: the pump that makes a floor move.
        if (st.Groove == 2)
        {
            int beatLength = (int)(spb * Rate);
            for (int i = 0; i < buf.Length; i++)
            {
                float phase = i % beatLength / (float)beatLength;
                if (phase > 0.07f) buf[i] *= 0.74f + 0.26f * MathF.Min(1, (phase - 0.07f) / 0.4f);
            }
        }

        FancyAudio.AddAmbience(buf, track);
        return Reverb(buf, st.ReverbMix, st.Room, wrap: true);
    }
}

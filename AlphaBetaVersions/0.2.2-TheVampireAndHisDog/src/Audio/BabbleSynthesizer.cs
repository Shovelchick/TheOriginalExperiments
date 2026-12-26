// 261206_code
// 261205_documentation

using static TheVampireAndHisDog.Audio.SynthesisMath;

namespace TheVampireAndHisDog.Audio;

/// <summary>
/// Turns written words into "babble": a stream of short, voice-like sounds in which every letter is one sound, as in
/// the speech of many role-playing games. The sound is made from numbers alone (no recorded speech and no speech
/// library), so it needs no files and is the same every time for the same text and voice.
/// </summary>
/// <remarks>
/// <para>
/// Each letter or digit gets a pitch, a bend and a vowel colour. The pitch strays from the voice's middle pitch by a
/// fixed pseudo-random amount worked out from the voice's seed, the letter and its place in the text, so the same
/// line always babbles the same way. The vowel colour comes from two resonant filters tuned to the formants of the
/// vowels a, e, i, o, u and y; any other letter gets formants worked out from the letter itself and a breath of
/// noise, which is what makes it sound like a consonant. A space is a short silence, and a full stop, comma, colon,
/// semicolon, exclamation or question mark is a longer one. The letter before a question mark bends upward.
/// </para>
/// <para>
/// The work is done in two steps so that the caller can reuse one buffer: <see cref="SampleCount"/> says how many
/// samples a line needs, and <see cref="Render"/> fills a buffer of that size. Neither allocates.
/// </para>
/// </remarks>
internal static class BabbleSynthesizer
{
    // The widths of the two vowel resonances, in hertz. A wider one is a softer, breathier vowel.
    private const float FirstFormantBandwidth = 80;
    private const float SecondFormantBandwidth = 120;

    // The filters are quieter than the wave they shape, so their sum is brought back up to about the wave's level.
    private const float FormantMakeUp = 2.5f;

    // The part of a letter's length that fades in, and the part that fades out, so that a letter never clicks.
    private const float FadeFraction = 0.2f;

    // How far a question mark's rising bend goes at least, as a part of the pitch, so a question lifts even in a flat voice.
    private const float QuestionBend = 0.3f;

    /// <summary>The kinds of character, by how they sound.</summary>
    private enum Kind
    {
        /// <summary>A letter or digit, which sounds.</summary>
        Sound,

        /// <summary>A space or other white space, which is a short silence.</summary>
        WordGap,

        /// <summary>A mark that ends a phrase, which is a longer silence.</summary>
        SentenceGap,

        /// <summary>Anything else, such as a quotation mark, which makes no sound and takes no time.</summary>
        Nothing,
    }

    /// <summary>How many samples the babble of a text takes.</summary>
    /// <param name="text">The words.</param>
    /// <param name="voice">The voice that says them.</param>
    /// <param name="sampleRate">Samples a second.</param>
    /// <returns>The number of samples <see cref="Render"/> writes for the same arguments.</returns>
    public static int SampleCount(ReadOnlySpan<char> text, VoiceProfile voice, int sampleRate)
    {
        int total = 0;
        foreach (char letter in text)
            total += SamplesFor(letter, voice, sampleRate);
        return total;
    }

    /// <summary>Makes the babble of a text as 16-bit samples of one channel.</summary>
    /// <param name="text">The words.</param>
    /// <param name="voice">The voice that says them.</param>
    /// <param name="sampleRate">Samples a second.</param>
    /// <param name="volume">The loudness to scale the voice's own by, from 0 to 1.</param>
    /// <param name="destination">Where the samples go; it must hold at least <see cref="SampleCount"/> of them.</param>
    /// <returns>The number of samples written, from the start of <paramref name="destination"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="destination"/> is too small.</exception>
    public static int Render(ReadOnlySpan<char> text, VoiceProfile voice, int sampleRate, float volume, Span<short> destination)
    {
        int needed = SampleCount(text, voice, sampleRate);
        if (destination.Length < needed)
            throw new ArgumentException($"The babble needs {needed} samples but the buffer holds {destination.Length}.", nameof(destination));

        float level = Math.Clamp(volume, 0, 1) * Math.Clamp(voice.Volume, 0, 1);
        int position = 0;
        for (int index = 0; index < text.Length; index++)
        {
            int length = SamplesFor(text[index], voice, sampleRate);
            Span<short> room = destination.Slice(position, length);
            if (KindOf(text[index]) == Kind.Sound)
            {
                bool question = index + 1 < text.Length && text[index + 1] == '?';
                RenderSound(text[index], Hash(voice.Seed, index, text[index]), question, voice, sampleRate, level, room);
            }
            else
            {
                room.Clear();
            }

            position += length;
        }

        return position;
    }

    /// <summary>Says how a character sounds.</summary>
    /// <param name="letter">The character.</param>
    /// <returns>Its kind.</returns>
    private static Kind KindOf(char letter) => letter switch
    {
        _ when char.IsLetterOrDigit(letter) => Kind.Sound,
        _ when char.IsWhiteSpace(letter) => Kind.WordGap,
        '.' or ',' or ';' or ':' or '!' or '?' => Kind.SentenceGap,
        _ => Kind.Nothing,
    };

    /// <summary>How many samples a character takes.</summary>
    /// <param name="letter">The character.</param>
    /// <param name="voice">The voice that says it.</param>
    /// <param name="sampleRate">Samples a second.</param>
    /// <returns>Its length in samples; 0 for a character that makes no sound and takes no time.</returns>
    private static int SamplesFor(char letter, VoiceProfile voice, int sampleRate) => (int)MathF.Round(sampleRate * KindOf(letter) switch
    {
        Kind.Sound => voice.SyllableSeconds,
        Kind.WordGap => voice.WordGapSeconds,
        Kind.SentenceGap => voice.SentenceGapSeconds,
        _ => 0f,
    });

    /// <summary>Makes the sound of one letter.</summary>
    /// <param name="letter">The letter or digit.</param>
    /// <param name="hash">Pseudo-random bits worked out from the voice, the letter and its place.</param>
    /// <param name="question">True if a question mark follows, so that the pitch bends upward.</param>
    /// <param name="voice">The voice that says it.</param>
    /// <param name="sampleRate">Samples a second.</param>
    /// <param name="level">The loudness, from 0 to 1.</param>
    /// <param name="destination">Where the letter's samples go; its length is the letter's length.</param>
    private static void RenderSound(char letter, uint hash, bool question, VoiceProfile voice, int sampleRate, float level,
        Span<short> destination)
    {
        float pitch = voice.BasePitchHertz * (1 + voice.PitchVariance * UnitFrom(hash & 0xFFFF));
        float bend = question ? MathF.Max(voice.Glide, QuestionBend) : voice.Glide * UnitFrom(hash >> 16);
        (float first, float second, bool breathy) = Formants(letter);
        float noiseAmount = Math.Min(1, voice.NoiseFraction * (breathy ? 3 : 1));
        var one = new Resonator(first, FirstFormantBandwidth, sampleRate);
        var two = new Resonator(second, SecondFormantBandwidth, sampleRate);
        uint noise = hash | 1;
        float phase = 0;
        for (int i = 0; i < destination.Length; i++)
        {
            float t = (i + 0.5f) / destination.Length;
            phase += pitch * (1 + bend * (t - 0.5f)) / sampleRate;
            phase -= MathF.Floor(phase);
            float wave = Wave(voice.Waveform, phase);
            float vowel = FormantMakeUp * (one.Next(wave) + two.Next(wave));
            noise = NextNoise(noise);
            float breath = NoiseFrom(noise);
            float mixed = (1 - voice.VowelStrength) * wave + voice.VowelStrength * vowel;
            float sample = MathF.Tanh(mixed + noiseAmount * breath) * Envelope(t) * level;
            destination[i] = (short)MathF.Round(sample * short.MaxValue);
        }
    }

    /// <summary>The loudness over a letter: it fades in, holds, and fades out.</summary>
    /// <param name="t">How far through the letter, from 0 to 1.</param>
    /// <returns>The loudness, from 0 to 1.</returns>
    private static float Envelope(float t)
    {
        float edge = MathF.Min(t, 1 - t) / FadeFraction;
        if (edge >= 1)
            return 1;
        return edge * edge * (3 - 2 * edge);
    }

    /// <summary>The two main resonances of the sound of a letter.</summary>
    /// <param name="letter">The letter or digit.</param>
    /// <returns>The first and second formant in hertz, and whether the letter is a consonant, which is breathy.</returns>
    private static (float First, float Second, bool Breathy) Formants(char letter)
    {
        char lower = char.ToLowerInvariant(letter);
        return lower switch
        {
            'a' => (800, 1200, false),
            'e' => (500, 1900, false),
            'i' => (300, 2300, false),
            'o' => (500, 900, false),
            'u' => (350, 700, false),
            'y' => (300, 2000, false),
            // A consonant's resonances are worked out from the letter, so each sounds its own way.
            _ => (250 + lower * 37 % 550, 1000 + lower * 53 % 1500, true),
        };
    }

}

// 261206_code
// 261205_documentation

namespace TheVampireAndHisDog.Audio;

/// <summary>The shape of the wave that a babble voice is built from, before the vowel sounds are shaped from it.</summary>
internal enum VoiceWaveform
{
    /// <summary>A pure, soft tone.</summary>
    Sine,

    /// <summary>A gentle tone with a few odd harmonics, like a flute.</summary>
    Triangle,

    /// <summary>A hollow, buzzy tone, like a reed.</summary>
    Square,

    /// <summary>A bright, rough tone with every harmonic, like a growl.</summary>
    Sawtooth,
}

/// <summary>How a voice turns words into sound.</summary>
internal enum VoiceEngine
{
    /// <summary>Babble: each letter is one short sound and the words cannot be made out (see <see cref="BabbleSynthesizer"/>).</summary>
    Babble,

    /// <summary>Robotic formant speech: the words are turned into speech sounds and spoken in a flat, retro synthesizer voice that can be understood (see <see cref="FormantSynthesizer"/>).</summary>
    Formant,
}

/// <summary>
/// How one speaker sounds: the numbers that shape its voice, whichever <see cref="VoiceEngine"/> it speaks with. The
/// profiles are in <c>AppData/Game/Voices.json</c>.
/// </summary>
/// <remarks>
/// Both engines use the pitch, the wave, the timing, the breath, the volume and the seed. Babble also uses the pitch
/// variance (how far each letter's pitch strays), the vowel strength and the glide (how far a letter bends). Formant
/// speech uses the variance as how far each word's pitch differs from the middle, the glide as how far a question
/// rises, <see cref="SyllableSeconds"/> as the length of a speech sound, and ignores the vowel strength and the waveform
/// (a formant voice has a human glottal pulse). It also uses the declination, the accent and the jitter.
/// </remarks>
/// <param name="BasePitchHertz">The middle pitch of the voice, in hertz. A low growl is near 90, a child's voice near 400.</param>
/// <param name="PitchVariance">How far a letter's pitch may stray from the middle, as a part of it (0.25 is a quarter up or down). 0 is a monotone.</param>
/// <param name="Waveform">The wave the voice is built from.</param>
/// <param name="SyllableSeconds">How long each letter sounds, in seconds. Shorter is a faster talker.</param>
/// <param name="WordGapSeconds">The silence for a space, in seconds.</param>
/// <param name="SentenceGapSeconds">The silence for a full stop, comma, colon, semicolon, exclamation or question mark, in seconds.</param>
/// <param name="VowelStrength">How much of the voice is coloured into a vowel, from 0 (the plain wave) to 1 (all vowel). Higher sounds more like speech and less like a beep.</param>
/// <param name="NoiseFraction">How much breath is mixed in, from 0 to 1. Consonants get this much more again, so higher sounds hoarse or whispery.</param>
/// <param name="Glide">How far the pitch bends within a letter, as a part of the pitch. Each letter bends up or down, so higher sounds more sing-song.</param>
/// <param name="Volume">How loud this voice is, from 0 to 1, before the overall volume in <see cref="VoiceSettings"/>.</param>
/// <param name="Seed">Changes which letter (or word) gets which pitch without changing the rest, so two voices with the same numbers do not sound the same.</param>
/// <param name="Engine">How the voice turns words into sound. Babble if left out.</param>
/// <param name="FormantScale">For formant speech, the size of the voice's throat: 1 is average, below 1 is a bigger, deeper robot and above 1 a smaller, squeakier one. Ignored by babble.</param>
/// <param name="Declination">For formant speech, how far the pitch drifts down over a phrase, as a part of the pitch: 0 stays level, 0.2 is a natural fall, more is a weary voice. Ignored by babble.</param>
/// <param name="Accent">For formant speech, how far the pitch lifts on a word's stressed syllable, as a part of the pitch: 0 is a flat monotone, 0.12 is natural, more is excited. Ignored by babble.</param>
/// <param name="Jitter">For formant speech, how unevenly each cycle of the voice is timed, as a part of the cycle: 0 is a machine-perfect buzz, 0.008 is a healthy voice, 0.03 is hoarse. Ignored by babble.</param>
internal sealed record VoiceProfile(
    float BasePitchHertz,
    float PitchVariance,
    VoiceWaveform Waveform,
    float SyllableSeconds,
    float WordGapSeconds,
    float SentenceGapSeconds,
    float VowelStrength,
    float NoiseFraction,
    float Glide,
    float Volume,
    int Seed = 0,
    VoiceEngine Engine = VoiceEngine.Babble,
    float FormantScale = 1,
    float Declination = 0.2f,
    float Accent = 0.12f,
    float Jitter = 0.008f)
{
    /// <summary>Checks that every number is in the range the synthesizer can use.</summary>
    /// <param name="name">The voice's name in the file, used in the error message.</param>
    /// <param name="file">The file the voice came from, used in the error message.</param>
    /// <returns>This profile.</returns>
    /// <exception cref="InvalidDataException">A number is outside its range.</exception>
    public VoiceProfile Validate(string name, string file)
    {
        void Check(bool fine, string setting, string range)
        {
            if (!fine)
                throw new InvalidDataException($"{file}: the voice \"{name}\" has a {setting} outside {range}.");
        }

        Check(BasePitchHertz is >= 40 and <= 2000, nameof(BasePitchHertz), "40 to 2000");
        Check(PitchVariance is >= 0 and <= 1, nameof(PitchVariance), "0 to 1");
        Check(SyllableSeconds is >= 0.02f and <= 1, nameof(SyllableSeconds), "0.02 to 1");
        Check(WordGapSeconds is >= 0 and <= 2, nameof(WordGapSeconds), "0 to 2");
        Check(SentenceGapSeconds is >= 0 and <= 2, nameof(SentenceGapSeconds), "0 to 2");
        Check(VowelStrength is >= 0 and <= 1, nameof(VowelStrength), "0 to 1");
        Check(NoiseFraction is >= 0 and <= 1, nameof(NoiseFraction), "0 to 1");
        Check(Glide is >= 0 and <= 1, nameof(Glide), "0 to 1");
        Check(Volume is >= 0 and <= 1, nameof(Volume), "0 to 1");
        Check(FormantScale is >= 0.5f and <= 2, nameof(FormantScale), "0.5 to 2");
        Check(Declination is >= 0 and <= 0.6f, nameof(Declination), "0 to 0.6");
        Check(Accent is >= 0 and <= 0.5f, nameof(Accent), "0 to 0.5");
        Check(Jitter is >= 0 and <= 0.05f, nameof(Jitter), "0 to 0.05");
        return this;
    }
}

/// <summary>AppData/Game/Voices.json</summary>
/// <param name="SampleRate">How many samples a second the babble is made at. 22050 is plenty for speech and keeps the buffers small.</param>
/// <param name="Volume">The overall volume of all voices, from 0 to 1.</param>
/// <param name="CaptionLingerSeconds">How long a spoken line stays on the board after its sound ends.</param>
/// <param name="Voices">The voice profiles by name. A character names one in its <c>voice</c> setting.</param>
internal sealed record VoiceSettings(int SampleRate, float Volume, float CaptionLingerSeconds, Dictionary<string, VoiceProfile> Voices)
{
    /// <summary>Checks the sample rate and volume, and every voice.</summary>
    /// <param name="file">The file the settings came from, used in the error message.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="InvalidDataException">A number is outside its range.</exception>
    public VoiceSettings Validate(string file)
    {
        if (SampleRate is < 8000 or > 48000)
            throw new InvalidDataException($"{file}: sampleRate must be 8000 to 48000.");
        if (Volume is < 0 or > 1)
            throw new InvalidDataException($"{file}: volume must be 0 to 1.");
        if (CaptionLingerSeconds is < 0 or > 30)
            throw new InvalidDataException($"{file}: captionLingerSeconds must be 0 to 30.");
        foreach ((string name, VoiceProfile voice) in Voices)
            voice.Validate(name, file);
        return this;
    }

    /// <summary>Finds a voice by name.</summary>
    /// <param name="name">The voice's name, as a character's <c>voice</c> setting gives it.</param>
    /// <param name="file">The file the settings came from, used in the error message.</param>
    /// <returns>The voice.</returns>
    /// <exception cref="InvalidDataException">There is no voice with that name.</exception>
    public VoiceProfile Find(string name, string file) => Voices.TryGetValue(name, out VoiceProfile? voice)
        ? voice
        : throw new InvalidDataException(
            $"A character names the voice \"{name}\", which {file} does not have. It has {string.Join(", ", Voices.Keys)}.");
}

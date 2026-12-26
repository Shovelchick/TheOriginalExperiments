// 261206_code
// 261205_documentation

namespace TheVampireAndHisDog.Audio;

/// <summary>Makes the sound of a line in a voice by the voice's own <see cref="VoiceEngine"/>, babble or human-like formant speech.</summary>
internal static class VoiceSynthesizer
{
    /// <summary>How many samples the sound of a text takes.</summary>
    /// <param name="text">The words.</param>
    /// <param name="voice">The voice that says them.</param>
    /// <param name="sampleRate">Samples a second.</param>
    /// <param name="lexicon">The pronunciation dictionary that formant speech uses, or null; babble ignores it.</param>
    /// <returns>The number of samples <see cref="Render"/> writes for the same arguments.</returns>
    public static int SampleCount(ReadOnlySpan<char> text, VoiceProfile voice, int sampleRate, Lexicon? lexicon = null) =>
        voice.Engine == VoiceEngine.Formant
        ? FormantSynthesizer.SampleCount(text, voice, sampleRate, lexicon)
        : BabbleSynthesizer.SampleCount(text, voice, sampleRate);

    /// <summary>Makes the sound of a text as 16-bit samples of one channel.</summary>
    /// <param name="text">The words.</param>
    /// <param name="voice">The voice that says them.</param>
    /// <param name="sampleRate">Samples a second.</param>
    /// <param name="volume">The loudness to scale the voice's own by, from 0 to 1.</param>
    /// <param name="destination">Where the samples go; it must hold at least <see cref="SampleCount"/> of them.</param>
    /// <param name="lexicon">The pronunciation dictionary that formant speech uses, or null; babble ignores it.</param>
    /// <returns>The number of samples written, from the start of <paramref name="destination"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="destination"/> is too small.</exception>
    public static int Render(ReadOnlySpan<char> text, VoiceProfile voice, int sampleRate, float volume, Span<short> destination,
        Lexicon? lexicon = null) =>
        voice.Engine == VoiceEngine.Formant
            ? FormantSynthesizer.Render(text, voice, sampleRate, volume, destination, lexicon)
            : BabbleSynthesizer.Render(text, voice, sampleRate, volume, destination);
}

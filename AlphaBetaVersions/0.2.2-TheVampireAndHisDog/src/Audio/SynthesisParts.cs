// 261206_code
// 261205_documentation

namespace TheVampireAndHisDog.Audio;

/// <summary>The small pieces of sound making that both the babble and the formant synthesizers use.</summary>
internal static class SynthesisMath
{
    /// <summary>One cycle of a wave.</summary>
    /// <param name="waveform">The shape.</param>
    /// <param name="phase">How far through the cycle, from 0 up to but not including 1.</param>
    /// <returns>The wave's height, from -1 to 1 (less for the square wave, which is loud for its height).</returns>
    public static float Wave(VoiceWaveform waveform, float phase) => waveform switch
    {
        VoiceWaveform.Sine => MathF.Sin(2 * MathF.PI * phase),
        VoiceWaveform.Triangle => 4 * MathF.Abs(phase - 0.5f) - 1,
        VoiceWaveform.Square => phase < 0.5f ? 0.6f : -0.6f,
        _ => 2 * phase - 1,
    };

    /// <summary>The rise of the glottal pulse, as a part of the cycle: the vocal folds opening.</summary>
    private const float GlottalOpening = 0.4f;

    /// <summary>The fall of the glottal pulse, as a part of the cycle: the vocal folds snapping shut.</summary>
    private const float GlottalClosing = 0.16f;

    /// <summary>
    /// One cycle of the air that a human voice lets through the vocal folds (a Rosenberg pulse): it opens slowly, shuts
    /// quickly and stays shut for the rest of the cycle. The sharp shut is what gives a voice its buzz and brightness; a
    /// plain sawtooth or square wave is much harsher and more even than that.
    /// </summary>
    /// <param name="phase">How far through the cycle, from 0 up to but not including 1.</param>
    /// <returns>The airflow, from 0 (shut) to 1 (fully open).</returns>
    public static float GlottalFlow(float phase)
    {
        if (phase < GlottalOpening)
            return 0.5f * (1 - MathF.Cos(MathF.PI * phase / GlottalOpening));
        if (phase < GlottalOpening + GlottalClosing)
            return MathF.Cos(MathF.PI * 0.5f * (phase - GlottalOpening) / GlottalClosing);
        return 0;
    }

    /// <summary>Turns 16 pseudo-random bits into a number from -1 to 1.</summary>
    /// <param name="bits">The bits, 0 to 65535.</param>
    /// <returns>The number.</returns>
    public static float UnitFrom(uint bits) => bits / 32767.5f - 1;

    /// <summary>Mixes a voice's seed, a thing's place and the thing itself into pseudo-random bits.</summary>
    /// <param name="seed">The voice's seed.</param>
    /// <param name="index">The place, such as a letter's place in the text.</param>
    /// <param name="value">The thing, such as the letter.</param>
    /// <returns>32 bits that look random but are always the same for the same arguments.</returns>
    public static uint Hash(int seed, int index, int value)
    {
        uint x = (uint)seed * 0x9E3779B1u ^ (uint)index * 0x85EBCA6Bu ^ (uint)value * 0xC2B2AE35u;
        x ^= x >> 15;
        x *= 0x2C1B3C6Du;
        x ^= x >> 12;
        x *= 0x297A2D39u;
        x ^= x >> 15;
        return x;
    }

    /// <summary>Steps a xorshift random sequence.</summary>
    /// <param name="state">The sequence's state, which is never 0.</param>
    /// <returns>The next state.</returns>
    public static uint NextNoise(uint state)
    {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
        return state;
    }

    /// <summary>Turns a random state into noise from -1 to 1.</summary>
    /// <param name="state">The state from <see cref="NextNoise"/>.</param>
    /// <returns>The noise.</returns>
    public static float NoiseFrom(uint state) => (state >> 8) / 8388608f - 1;
}

/// <summary>A filter that rings at one pitch, so that a wave through it takes on a vowel's colour.</summary>
internal struct Resonator
{
    private float _gain;
    private float _first;
    private float _second;
    private float _previous;
    private float _beforePrevious;

    /// <summary>Tunes the filter.</summary>
    /// <param name="hertz">The pitch it rings at.</param>
    /// <param name="bandwidth">How wide the pitches are that it lets through, in hertz.</param>
    /// <param name="sampleRate">Samples a second.</param>
    public Resonator(float hertz, float bandwidth, int sampleRate) => Tune(hertz, bandwidth, sampleRate);

    /// <summary>Changes the pitch the filter rings at, keeping what is still ringing, so a vowel can glide into the next.</summary>
    /// <param name="hertz">The pitch it rings at.</param>
    /// <param name="bandwidth">How wide the pitches are that it lets through, in hertz.</param>
    /// <param name="sampleRate">Samples a second.</param>
    public void Tune(float hertz, float bandwidth, int sampleRate)
    {
        // Kept below the highest pitch the sample rate can hold.
        hertz = MathF.Min(hertz, sampleRate * 0.45f);
        float radius = MathF.Exp(-MathF.PI * bandwidth / sampleRate);
        _gain = 1 - radius;
        _first = 2 * radius * MathF.Cos(2 * MathF.PI * hertz / sampleRate);
        _second = -radius * radius;
    }

    /// <summary>Passes one sample through the filter.</summary>
    /// <param name="input">The sample.</param>
    /// <returns>The filtered sample.</returns>
    public float Next(float input)
    {
        float output = _gain * input + _first * _previous + _second * _beforePrevious;
        _beforePrevious = _previous;
        _previous = output;
        return output;
    }
}

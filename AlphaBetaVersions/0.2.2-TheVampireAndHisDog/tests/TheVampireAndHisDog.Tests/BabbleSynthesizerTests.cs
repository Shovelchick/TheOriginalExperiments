// 261206_code
// 261205_documentation

using TheVampireAndHisDog.Audio;
using TheVampireAndHisDog.Data;
using Xunit;

namespace TheVampireAndHisDog.Tests;

/// <summary>Tests of the babble voices: the synthesizer, which is made from numbers alone, and the voice data.</summary>
public class BabbleSynthesizerTests
{
    private const int Rate = 22050;

    private static readonly VoiceProfile Plain = new(220, 0.2f, VoiceWaveform.Sawtooth, 0.05f, 0.04f, 0.1f, 0.6f, 0.05f, 0.1f, 1, Seed: 3);

    /// <summary>Renders a text into a fresh buffer, for the tests that look at the samples.</summary>
    /// <param name="text">The words.</param>
    /// <param name="voice">The voice, or the plain test voice.</param>
    /// <param name="volume">The overall volume.</param>
    /// <returns>The samples.</returns>
    private static short[] Say(string text, VoiceProfile? voice = null, float volume = 1)
    {
        voice ??= Plain;
        var samples = new short[BabbleSynthesizer.SampleCount(text, voice, Rate)];
        Assert.Equal(samples.Length, BabbleSynthesizer.Render(text, voice, Rate, volume, samples));
        return samples;
    }

    /// <summary>The loudest sample, ignoring its sign.</summary>
    /// <param name="samples">The samples.</param>
    /// <returns>The largest absolute value.</returns>
    private static int Peak(short[] samples) => samples.Length == 0 ? 0 : samples.Max(sample => Math.Abs((int)sample));

    /// <summary>The same words in the same voice always make the same sound.</summary>
    [Fact]
    public void ReproducibleForTheSameTextAndVoice() => Assert.Equal(Say("Hello there"), Say("Hello there"));

    /// <summary>The length is the letters' time plus the gaps' time, counted by <see cref="BabbleSynthesizer.SampleCount"/>.</summary>
    [Fact]
    public void LengthIsLettersPlusGaps()
    {
        // Two letters, a space, one letter and a full stop; the apostrophe takes no time.
        int expected = 3 * (int)MathF.Round(Rate * Plain.SyllableSeconds) + (int)MathF.Round(Rate * Plain.WordGapSeconds)
            + (int)MathF.Round(Rate * Plain.SentenceGapSeconds);
        Assert.Equal(expected, BabbleSynthesizer.SampleCount("ab c.'", Plain, Rate));
        Assert.Equal(0, BabbleSynthesizer.SampleCount("", Plain, Rate));
    }

    /// <summary>Letters sound, and spaces and stops are silent.</summary>
    [Fact]
    public void LettersSoundAndGapsAreSilent()
    {
        Assert.True(Peak(Say("a")) > 0);
        Assert.Equal(0, Peak(Say(" ")));
        Assert.Equal(0, Peak(Say(".")));
        Assert.Equal(0, Peak(Say("?!")));
    }

    /// <summary>Every letter fades in and out, so a line has no clicks at its letter joins.</summary>
    [Fact]
    public void EveryLetterFadesInAndOut()
    {
        short[] samples = Say("a");
        Assert.Equal(0, samples[0]);
        Assert.True(Math.Abs((int)samples[^1]) < 300);
    }

    /// <summary>A voice never goes past its own volume, however strange the settings.</summary>
    [Fact]
    public void NeverLouderThanTheVolume()
    {
        VoiceProfile loud = Plain with { VowelStrength = 1, NoiseFraction = 1, Volume = 0.5f };
        Assert.True(Peak(Say("Brains, brains, brains!", loud)) <= 0.5f * short.MaxValue + 1);
        Assert.True(Peak(Say("Brains", loud, volume: 0.25f)) <= 0.125f * short.MaxValue + 1);
        Assert.Equal(0, Peak(Say("Brains", loud, volume: 0)));
    }

    /// <summary>The seed, the text and the question mark each change the sound.</summary>
    [Fact]
    public void SeedTextAndQuestionChangeTheSound()
    {
        Assert.NotEqual(Say("Hello"), Say("Hello", Plain with { Seed = 4 }));
        Assert.NotEqual(Say("Hello"), Say("Hallo"));
        // The question's last letter bends upward, so the letter before the mark differs from the one before a stop.
        short[] question = Say("Hello?");
        short[] statement = Say("Hello.");
        int letters = 5 * (int)MathF.Round(Rate * Plain.SyllableSeconds);
        Assert.NotEqual(question[..letters], statement[..letters]);
    }

    /// <summary>A bigger buffer than needed is fine, and one too small is refused.</summary>
    [Fact]
    public void BufferSizeIsChecked()
    {
        int needed = BabbleSynthesizer.SampleCount("Hi", Plain, Rate);
        Assert.Equal(needed, BabbleSynthesizer.Render("Hi", Plain, Rate, 1, new short[needed + 100]));
        Assert.Throws<ArgumentException>(() => BabbleSynthesizer.Render("Hi", Plain, Rate, 1, new short[needed - 1]));
    }

    /// <summary>Each wave makes sound with the formants on or off.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void EveryWaveformSounds(int waveformNumber)
    {
        var waveform = (VoiceWaveform)waveformNumber;
        Assert.True(Peak(Say("ba", Plain with { Waveform = waveform, VowelStrength = 0 })) > 1000);
        Assert.True(Peak(Say("ba", Plain with { Waveform = waveform, VowelStrength = 1 })) > 1000);
    }

    /// <summary>A profile with a number out of range is refused, naming the file and the voice.</summary>
    [Fact]
    public void OutOfRangeProfileIsRefused()
    {
        InvalidDataException error = Assert.Throws<InvalidDataException>(() => (Plain with { Volume = 2 }).Validate("Mumbler", "Voices.json"));
        Assert.Contains("Voices.json", error.Message);
        Assert.Contains("Mumbler", error.Message);
        Assert.Contains("Volume", error.Message);
        Assert.Same(Plain, Plain.Validate("Mumbler", "Voices.json"));
    }

    /// <summary>The game's voices load, are all valid, and every character that speaks names one of them and has lines.</summary>
    [Fact]
    public void GameVoicesAndTheirSpeakersAreValid()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        VoiceSettings voices = data.Load<VoiceSettings>("Game/Voices.json").Validate("Game/Voices.json");
        Assert.NotEmpty(voices.Voices);
        string[] files = ["Actor/Everwoven/LadyLight/LadyLight.json", "Actor/Mob/Zombies/Zombies.json", "Actor/Mob/Rats/Rats.json", "Actor/Mob/Bats/Bats.json"];
        foreach (string file in files)
        {
            CharacterData character = data.Load<CharacterData>(file);
            VoiceProfile voice = voices.Find(character.Voice!, "Game/Voices.json");
            Assert.NotEmpty(character.Lines!);
            Assert.All(character.Lines!, line => Assert.True(Peak(Say(line, voice)) > 0));
        }

        Assert.Throws<InvalidDataException>(() => voices.Find("Nobody", "Game/Voices.json"));
    }
}

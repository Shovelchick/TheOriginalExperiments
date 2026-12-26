// 261206_code
// 261205_documentation

using TheVampireAndHisDog.Audio;
using TheVampireAndHisDog.Data;
using Xunit;

namespace TheVampireAndHisDog.Tests;

/// <summary>Tests of the robotic formant speech: the spelling rules, the sound, and the choice of engine by voice.</summary>
public class FormantSpeechTests
{
    private const int Rate = 22050;

    private static readonly VoiceProfile Robot = new(110, 0.1f, VoiceWaveform.Sawtooth, 0.08f, 0.07f, 0.2f, 0, 0.05f, 0.25f, 1,
        Seed: 2, Engine: VoiceEngine.Formant);

    /// <summary>Spells out the sounds of a text, with a hyphen for each pause between words and a bar for each mark.</summary>
    /// <param name="text">The words.</param>
    /// <returns>The sounds, such as "K AE T".</returns>
    private static string Sounds(string text)
    {
        var units = new SpeechUnit[LetterToSound.MostUnits(text.Length)];
        int count = LetterToSound.Translate(text, units);
        return string.Join(' ', units.Take(count).Select(unit => unit.Kind switch
        {
            UnitKind.WordGap => "-",
            UnitKind.SentenceGap => "|",
            _ => unit.Phoneme.ToString(),
        }));
    }

    /// <summary>Renders a text into a fresh buffer.</summary>
    /// <param name="text">The words.</param>
    /// <param name="voice">The voice, or the test robot.</param>
    /// <param name="volume">The overall volume.</param>
    /// <param name="lexicon">The pronunciation dictionary, or null.</param>
    /// <returns>The samples.</returns>
    private static short[] Say(string text, VoiceProfile? voice = null, float volume = 1, Lexicon? lexicon = null)
    {
        voice ??= Robot;
        var samples = new short[VoiceSynthesizer.SampleCount(text, voice, Rate, lexicon)];
        Assert.Equal(samples.Length, VoiceSynthesizer.Render(text, voice, Rate, volume, samples, lexicon));
        return samples;
    }

    /// <summary>The loudest sample, ignoring its sign.</summary>
    /// <param name="samples">The samples.</param>
    /// <returns>The largest absolute value.</returns>
    private static int Peak(short[] samples) => samples.Length == 0 ? 0 : samples.Max(sample => Math.Abs((int)sample));

    /// <summary>Plain spellings give their sounds.</summary>
    [Theory]
    [InlineData("cat", "K AE T")]
    [InlineData("ship", "SH IH P")]
    [InlineData("chin", "T SH IH N")]
    [InlineData("phone", "F OW N")]
    [InlineData("sing", "S IH NG")]
    [InlineData("night", "N AA IY T")]
    [InlineData("knight", "N AA IY T")]
    [InlineData("rock", "R AA K")]
    [InlineData("moon", "M UW N")]
    [InlineData("gem", "D ZH EH M")]
    [InlineData("hello", "H EH L OW")]
    public void SpellingRules(string text, string expected) => Assert.Equal(expected, Sounds(text));

    /// <summary>A silent final e makes the vowel before it say its name.</summary>
    [Theory]
    [InlineData("make", "M EH IY K")]
    [InlineData("bite", "B AA IY T")]
    [InlineData("hope", "H OW P")]
    [InlineData("cute", "K Y UW T")]
    public void MagicE(string text, string expected) => Assert.Equal(expected, Sounds(text));

    /// <summary>Common words that spelling gets wrong are spoken from a small list, in any case.</summary>
    [Fact]
    public void CommonWordsAreSpecial()
    {
        Assert.Equal("DH AH", Sounds("the"));
        Assert.Equal("DH AH", Sounds("THE"));
        Assert.Equal("Y UW", Sounds("You"));
    }

    /// <summary>Words are separated by a gap, marks are a longer one, and digits and quotation marks are silent.</summary>
    [Fact]
    public void PausesAndSilentMarks()
    {
        Assert.Equal("N OW - G OW |", Sounds("no go."));
        Assert.Equal("", Sounds("42 \"\"").Replace("-", "").Trim());
        Assert.Equal("", Sounds(""));
    }

    /// <summary>The word before a question mark is marked as rising, with its progress from 0 to 1.</summary>
    [Fact]
    public void QuestionRises()
    {
        var units = new SpeechUnit[LetterToSound.MostUnits(10)];
        int count = LetterToSound.Translate("go home?", units);
        Assert.False(units[0].Question);
        SpeechUnit last = units[count - 2];
        Assert.True(last.Question);
        Assert.Equal(1, last.WordProgress);
        Assert.Equal(0, units.First(unit => unit.Question).WordProgress);
        Assert.Equal(1, units[count - 2].Word - units[0].Word);
    }

    /// <summary>The longest text a letter can make never needs more room than <see cref="LetterToSound.MostUnits"/> gives.</summary>
    [Fact]
    public void RoomIsEnough()
    {
        string text = "Xxqq ox, qu! phight wrong thigh? " + new string('x', 60);
        var units = new SpeechUnit[LetterToSound.MostUnits(text.Length)];
        Assert.InRange(LetterToSound.Translate(text, units), 1, units.Length);
    }

    /// <summary>The same words in the same voice always make the same sound.</summary>
    [Fact]
    public void Reproducible() => Assert.Equal(Say("Brains. We want brains."), Say("Brains. We want brains."));

    /// <summary>Speech sounds, and pauses are silent once their glide has died away.</summary>
    [Fact]
    public void SpeechSoundsAndPausesAreQuiet()
    {
        Assert.True(Peak(Say("hello there")) > 2000);
        short[] pause = Say("a.");
        int speech = (int)MathF.Round(Rate * Robot.SyllableSeconds * Lengthened("a.")[0]);
        Assert.True(Peak(pause[(speech + 3000)..]) < 50, "the pause is not quiet");
    }

    /// <summary>The length is the sounds' times plus the gaps' times.</summary>
    [Fact]
    public void LengthIsSoundsPlusGaps()
    {
        float[] sounds = Lengthened("at .");
        int expected = sounds.Sum(length => (int)MathF.Round(Rate * Robot.SyllableSeconds * length))
            + (int)MathF.Round(Rate * Robot.WordGapSeconds) + (int)MathF.Round(Rate * Robot.SentenceGapSeconds);
        Assert.Equal(2, sounds.Length);
        Assert.Equal(expected, VoiceSynthesizer.SampleCount("at .", Robot, Rate));
    }

    /// <summary>The length multiples of the speech sounds of a text, in order, leaving out the pauses.</summary>
    /// <param name="text">The words.</param>
    /// <param name="lexicon">The pronunciation dictionary, or null.</param>
    /// <returns>One multiple for each speech sound.</returns>
    private static float[] Lengthened(string text, Lexicon? lexicon = null)
    {
        var units = new SpeechUnit[LetterToSound.MostUnits(text.Length)];
        Span<SpeechUnit> line = units.AsSpan(0, LetterToSound.Translate(text, units, lexicon));
        var lengths = new List<float>();
        for (int i = 0; i < line.Length; i++)
        {
            if (line[i].Kind == UnitKind.Sound)
                lengths.Add(FormantSynthesizer.Lengthening(line, i));
        }

        return [.. lengths];
    }

    /// <summary>Speech never goes past the voice's volume and ends quietly.</summary>
    [Fact]
    public void NeverLouderThanTheVolumeAndEndsQuietly()
    {
        VoiceProfile quiet = Robot with { Volume = 0.5f, NoiseFraction = 1 };
        short[] samples = Say("She sells sea shells by the sea shore", quiet);
        Assert.True(Peak(samples) <= 0.5f * short.MaxValue + 1);
        Assert.Equal(0, samples[^1]);
        Assert.Equal(0, Peak(Say("Hello", quiet, volume: 0)));
    }

    /// <summary>The words, the seed, the throat size and the question mark each change the sound.</summary>
    [Fact]
    public void WordsSeedThroatAndQuestionChangeTheSound()
    {
        Assert.NotEqual(Say("hello"), Say("hollow"));
        Assert.NotEqual(Say("hello"), Say("hello", Robot with { Seed = 9 }));
        Assert.NotEqual(Say("hello"), Say("hello", Robot with { FormantScale = 0.7f }));
        Assert.NotEqual(Say("hello?")[..4000], Say("hello.")[..4000]);
    }

    /// <summary>A very long text is also handled, and a buffer too small is refused.</summary>
    [Fact]
    public void LongTextsAndSmallBuffers()
    {
        string long300 = string.Join(' ', Enumerable.Repeat("robots speak", 40));
        Assert.True(long300.Length > 256);
        Assert.True(Peak(Say(long300)) > 0);
        Assert.Throws<ArgumentException>(() => VoiceSynthesizer.Render("hello", Robot, Rate, 1, new short[10]));
    }

    /// <summary>The engine a voice names decides which synthesizer makes its sound.</summary>
    [Fact]
    public void EngineChoosesTheSynthesizer()
    {
        VoiceProfile babble = Robot with { Engine = VoiceEngine.Babble };
        Assert.Equal(BabbleSynthesizer.SampleCount("hello", babble, Rate), VoiceSynthesizer.SampleCount("hello", babble, Rate));
        Assert.Equal(FormantSynthesizer.SampleCount("hello", Robot, Rate), VoiceSynthesizer.SampleCount("hello", Robot, Rate));
        Assert.NotEqual(Say("hello", babble), Say("hello"));
    }

    /// <summary>The throat size must be in range, and the game has a voice that speaks with formants.</summary>
    [Fact]
    public void ProfileAndDataAreValid()
    {
        Assert.Throws<InvalidDataException>(() => (Robot with { FormantScale = 3 }).Validate("Robot", "Voices.json"));
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        VoiceSettings voices = data.Load<VoiceSettings>("Game/Voices.json").Validate("Game/Voices.json");
        Assert.Contains(voices.Voices.Values, voice => voice.Engine == VoiceEngine.Formant);
        Assert.Contains(voices.Voices.Values, voice => voice.Engine == VoiceEngine.Babble);
    }

    /// <summary>The "s" and "t" that start "Stay" are a soft hiss, not harsh static: they are no louder than the vowel after them and never clip.</summary>
    [Fact]
    public void StartOfStayIsNotHarsh()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        VoiceProfile voice = data.Load<VoiceSettings>("Game/Voices.json").Validate("Game/Voices.json").Find("LadyLight", "Game/Voices.json");
        short[] samples = Say("Stay", voice);
        int window = Rate / 20;
        double hiss = Rms(samples[..window]);
        double vowel = Rms(samples[(samples.Length / 2)..(samples.Length / 2 + window)]);
        Assert.True(hiss < vowel * 0.6, $"the hiss ({hiss:F0}) is too loud against the vowel ({vowel:F0})");
        Assert.True(Peak(samples[..window]) < 0.6f * short.MaxValue, "the start of the word is clipped");
    }

    /// <summary>The root-mean-square loudness of some samples.</summary>
    /// <param name="samples">The samples.</param>
    /// <returns>The loudness.</returns>
    private static double Rms(short[] samples) => Math.Sqrt(samples.Sum(sample => (double)sample * sample) / samples.Length);

    private static readonly Lexicon Words = Lexicon.From(new Dictionary<string, string>
    {
        ["zombie"] = "Z AA1 M B IY0",
        ["the"] = "DH AH0",
        ["a"] = "AH0",
    }, "test");

    /// <summary>The dictionary's words are spoken as spelled, with their stress, in any case, and other words follow the rules.</summary>
    [Fact]
    public void DictionaryWordsAreSpokenAsSpelled()
    {
        var units = new SpeechUnit[LetterToSound.MostUnits(12)];
        int count = LetterToSound.Translate("Zombie cat", units, Words);
        Assert.Equal("Z AA M B IY - K AE T", string.Join(' ', units.Take(count).Select(unit => unit.Kind == UnitKind.Sound ? unit.Phoneme.ToString() : "-")));
        Assert.Equal(SpeechStress.Primary, units[1].Stress);
        Assert.Equal(SpeechStress.Reduced, units[4].Stress);
        Assert.NotEqual(Say("zombie"), Say("zombie", Robot with { Seed = 2 }, lexicon: Words));
    }

    /// <summary>Bad pronunciations are refused with the file and the word named.</summary>
    [Fact]
    public void BadPronunciationsAreRefused()
    {
        InvalidDataException unknown = Assert.Throws<InvalidDataException>(() => Lexicon.From(new Dictionary<string, string> { ["cat"] = "K QQ T" }, "Pronunciations.json"));
        Assert.Contains("Pronunciations.json", unknown.Message);
        Assert.Contains("cat", unknown.Message);
        Assert.Throws<InvalidDataException>(() => Lexicon.From(new Dictionary<string, string> { ["cat"] = "  " }, "x"));
        Assert.Throws<InvalidDataException>(() => Lexicon.From(new Dictionary<string, string> { ["a"] = "K AE T S" }, "x"));
    }

    /// <summary>The first vowel of a word is stressed, weak vowels in later syllables are reduced, and a long word never needs more room than promised.</summary>
    [Fact]
    public void RulesGiveStress()
    {
        var units = new SpeechUnit[LetterToSound.MostUnits(7)];
        int count = LetterToSound.Translate("shallow", units);
        SpeechUnit[] vowels = [.. units.Take(count).Where(unit => LetterToSound.IsVowel(unit.Phoneme))];
        Assert.Equal(SpeechStress.Primary, vowels[0].Stress);
        Assert.All(vowels.Skip(1), unit => Assert.NotEqual(SpeechStress.Primary, unit.Stress));
    }

    /// <summary>Phrases are marked with how they end, which of their sounds are in the last word, and how far through them each unit is.</summary>
    [Fact]
    public void PhrasesAreShaped()
    {
        var units = new SpeechUnit[LetterToSound.MostUnits(20)];
        int count = LetterToSound.Translate("go on, stop it?", units);
        SpeechUnit first = units[0];
        SpeechUnit lastOfFirstPhrase = units.Take(count).Last(unit => unit.Kind == UnitKind.Sound && unit.Ending == PhraseEnding.Continue);
        SpeechUnit lastOfSecond = units.Take(count).Last(unit => unit.Kind == UnitKind.Sound);
        Assert.Equal(PhraseEnding.Continue, first.Ending);
        Assert.False(first.PhraseFinal);
        Assert.True(lastOfFirstPhrase.PhraseFinal);
        Assert.Equal(PhraseEnding.Question, lastOfSecond.Ending);
        Assert.True(lastOfSecond.PhraseFinal);
        Assert.Equal(0, first.PhraseProgress);
        Assert.True(units.Take(count).All(unit => unit.PhraseProgress is >= 0 and <= 1));
    }

    /// <summary>A stressed vowel is longer than a weak one, and the last word of a phrase is longer than the same word in the middle.</summary>
    [Fact]
    public void StressAndPhraseEndsLengthenSounds()
    {
        float[] zombie = Lengthened("zombie", Words);
        Assert.True(zombie[1] > zombie[4], "the stressed vowel is not longer than the weak one");
        Assert.True(Lengthened("stop")[2] > Lengthened("stop now")[2], "the phrase's last word is not drawn out");
    }

    /// <summary>A vowel is longer before a voiced consonant than before an unvoiced one ("bad" and "bat").</summary>
    [Fact]
    public void VowelsAreLongerBeforeVoicedConsonants() =>
        Assert.True(Lengthened("bad now")[1] > Lengthened("bat now")[1]);

    /// <summary>A stressed syllable is higher than an unstressed one, a statement falls at its end, a question rises, and a comma stays up.</summary>
    [Fact]
    public void PitchFollowsStressAndEnding()
    {
        SpeechUnit Unit(SpeechStress stress, PhraseEnding ending, bool final, float wordProgress) =>
            new(UnitKind.Sound, Phoneme.AE, 0, ending == PhraseEnding.Question && final, wordProgress, stress, 0.5f, ending, final);

        float stressed = FormantSynthesizer.PitchFor(Unit(SpeechStress.Primary, PhraseEnding.Statement, false, 0), Robot);
        float weak = FormantSynthesizer.PitchFor(Unit(SpeechStress.Reduced, PhraseEnding.Statement, false, 0), Robot);
        float plain = FormantSynthesizer.PitchFor(Unit(SpeechStress.Normal, PhraseEnding.Statement, false, 0), Robot);
        Assert.True(stressed > plain && plain > weak);

        float fall = FormantSynthesizer.PitchFor(Unit(SpeechStress.Normal, PhraseEnding.Statement, true, 1), Robot);
        float rise = FormantSynthesizer.PitchFor(Unit(SpeechStress.Normal, PhraseEnding.Question, true, 1), Robot);
        float comma = FormantSynthesizer.PitchFor(Unit(SpeechStress.Normal, PhraseEnding.Continue, true, 1), Robot);
        Assert.True(fall < plain && comma > plain && rise > comma);

        // A phrase drifts down: its start is higher than its end.
        SpeechUnit early = Unit(SpeechStress.Normal, PhraseEnding.Statement, false, 0) with { PhraseProgress = 0 };
        SpeechUnit late = early with { PhraseProgress = 1 };
        Assert.True(FormantSynthesizer.PitchFor(early, Robot) > FormantSynthesizer.PitchFor(late, Robot));
    }

    /// <summary>The glottal pulse opens smoothly, shuts, and rests shut for the rest of the cycle.</summary>
    [Fact]
    public void GlottalPulseHasTheShapeOfAVoice()
    {
        Assert.Equal(0, SynthesisMath.GlottalFlow(0), 3);
        Assert.Equal(1, SynthesisMath.GlottalFlow(0.4f), 3);
        Assert.Equal(0, SynthesisMath.GlottalFlow(0.9f));
        for (float phase = 0; phase < 1; phase += 0.01f)
            Assert.InRange(SynthesisMath.GlottalFlow(phase), 0, 1);
    }

    /// <summary>Jitter, accent and declination change the sound, and each must be in its range.</summary>
    [Fact]
    public void HumanSettingsChangeTheSoundAndAreChecked()
    {
        Assert.NotEqual(Say("hello there"), Say("hello there", Robot with { Jitter = 0 }));
        Assert.NotEqual(Say("hello there"), Say("hello there", Robot with { Accent = 0 }));
        Assert.NotEqual(Say("hello there"), Say("hello there", Robot with { Declination = 0 }));
        Assert.Throws<InvalidDataException>(() => (Robot with { Jitter = 0.5f }).Validate("Robot", "Voices.json"));
        Assert.Throws<InvalidDataException>(() => (Robot with { Accent = -1 }).Validate("Robot", "Voices.json"));
        Assert.Throws<InvalidDataException>(() => (Robot with { Declination = 1 }).Validate("Robot", "Voices.json"));
    }

    /// <summary>Speech with a dictionary is sized the same as it is rendered, makes no NaN or silence, and the game's own dictionary loads.</summary>
    [Fact]
    public void GameDictionaryLoadsAndSpeaksEveryCharacterLine()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        Lexicon lexicon = data.Load<PronunciationSettings>("Game/Pronunciations.json").Build("Game/Pronunciations.json");
        Assert.True(lexicon.Count > 20);
        foreach (string line in new[] { "Brains. We want brains.", "Hungry. So very hungry.", "Are you coming with us?", "Hello, there! Stay behind me." })
        {
            var samples = new short[VoiceSynthesizer.SampleCount(line, Robot, Rate, lexicon)];
            Assert.Equal(samples.Length, VoiceSynthesizer.Render(line, Robot, Rate, 1, samples, lexicon));
            Assert.True(Peak(samples) > 2000);
            Assert.NotEqual(samples, Say(line));
        }
    }
}

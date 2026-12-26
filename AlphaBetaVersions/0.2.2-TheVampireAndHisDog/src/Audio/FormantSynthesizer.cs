// 261206_code
// 261205_documentation

using static TheVampireAndHisDog.Audio.SynthesisMath;

namespace TheVampireAndHisDog.Audio;

/// <summary>
/// Formant speech: the words are turned into speech sounds by <see cref="LetterToSound"/> and spoken by a small
/// source-and-filter synthesizer, shaped to sound as much like a person as a few hundred lines of code can.
/// </summary>
/// <remarks>
/// <para>
/// <b>The voice.</b> A voiced sound starts as a glottal pulse (see <see cref="SynthesisMath.GlottalFlow"/>): the burst of air
/// a person's vocal folds let through, which opens slowly and shuts fast. Every cycle is a hair off in its timing and
/// its loudness (jitter and shimmer), and a little breath leaks through while the folds are open, which is what keeps a
/// human voice from sounding like a buzzer. The pulse then passes through five resonant filters, tuned to the sound's
/// first three formants (the resonances that make an "ee" differ from an "oo") and to two fixed higher ones that give the
/// voice its size and clarity. A rushing sound (such as "s" or "sh") is noise through a filter tuned to where that sound's
/// hiss sits. A stop (such as "p" or "t") is a silence followed by a short burst of noise.
/// </para>
/// <para>
/// <b>Between sounds.</b> Every setting glides from one sound to the next, and in the last part of a sound it already
/// leans towards the next one (coarticulation), as a mouth does when it gets ready for what it says next.
/// </para>
/// <para>
/// <b>Rhythm.</b> A stressed vowel is longer, a weak one is short and pulled towards "uh", a vowel is shorter before an
/// unvoiced consonant and longer before a voiced one, and the last word of a phrase is drawn out.
/// </para>
/// <para>
/// <b>Melody.</b> The pitch is the voice's middle pitch, moved a little for each word by the voice's variance, drifting
/// down over each phrase (declination), lifted on stressed syllables (accent), falling at the end of a statement, rising
/// through a question and staying up a little at a comma. The pitch is smoothed, so it glides and never steps.
/// </para>
/// <para>
/// Like <see cref="BabbleSynthesizer"/>, it is the same every time for the same text, voice and dictionary, writes into a
/// span the caller supplies, and does not allocate for a line of up to 256 characters.
/// </para>
/// </remarks>
internal static class FormantSynthesizer
{
    // Every this many samples, the filters are tuned to where the glide has reached. Tuning is the costly part of a sample.
    private const int ControlInterval = 8;

    // The voice fades out over this long at the end of a line, so that it never ends on a click.
    private const float FadeOutSeconds = 0.01f;

    // The widths of the five vowel resonances and the hiss, in hertz.
    private const float FirstBandwidth = 60;
    private const float SecondBandwidth = 90;
    private const float ThirdBandwidth = 150;
    private const float FourthBandwidth = 200;
    private const float FifthBandwidth = 300;
    private const float HissBandwidth = 1000;

    // The fixed fourth and fifth formants, in hertz at a throat scale of 1. They hardly change from one vowel to another
    // but give a voice its brightness and size.
    private const float FourthHertz = 3300;
    private const float FifthHertz = 3750;

    // How much of each vowel resonance is heard, and how much louder than the plain filter output the sum and the hiss are made.
    private const float SecondWeight = 0.7f;
    private const float ThirdWeight = 0.4f;
    private const float FourthWeight = 0.2f;
    private const float FifthWeight = 0.1f;
    private const float VowelMakeUp = 0.5f;
    private const float HissMakeUp = 1.5f;

    // How much of the breath setting is let into the voiced sound, and how much of it is there while the vocal folds are shut.
    private const float BreathShare = 0.5f;
    private const float BreathWhileShut = 0.4f;

    // The glottal pulse is a change of airflow, whose size depends on how fast the cycle is; dividing by the cycle's step and this makes its peaks about 1.
    private const float PulseNormaliser = 10;

    // How much of each new pulse is let in by the soft low-pass that takes the edge off it, from 0 (silence) to 1 (none).
    private const float PulseWarmth = 0.6f;

    // Each cycle's loudness strays this many times as far as its timing does.
    private const float ShimmerPerJitter = 3;

    // How fast the pitch follows its target, as the time it takes to cover most of the way, in seconds.
    private const float PitchSmoothingSeconds = 0.03f;

    // A sound leans toward the next one over its last part: from this far through it, up to this share of the way.
    private const float AnticipationStart = 0.55f;
    private const float AnticipationShare = 0.35f;

    // A weak vowel is pulled this far toward the neutral "uh" (a share from 0 to 1), and made this loud (a multiple); a stressed one is louder.
    private const float WeakVowelPull = 0.45f;
    private const float WeakVowelLoudness = 0.75f;
    private const float StressedVowelLoudness = 1.1f;
    private const float NeutralFirst = 500;
    private const float NeutralSecond = 1500;
    private const float NeutralThird = 2500;

    // How long the sounds are made, as multiples of their plain length.
    private const float StressedVowelLength = 1.25f;
    private const float WeakVowelLength = 0.6f;
    private const float VowelBeforeVoicedLength = 1.12f;
    private const float VowelBeforeUnvoicedLength = 0.88f;
    private const float FinalVowelLength = 1.3f;
    private const float FinalSoundLength = 1.1f;

    // How a phrase's final fall and its comma lift relate to the voice's declination, and a weak vowel's lowering to its accent.
    private const float FinalFallShare = 0.8f;
    private const float CommaLiftShare = 0.4f;
    private const float WeakVowelAccentShare = 0.3f;

    // The most characters that are translated on the stack instead of in a new array.
    private const int StackLimit = 256;

    /// <summary>One speech sound's targets: where its formants sit, how much of it is voiced and hissed, and how long it takes.</summary>
    /// <param name="First">The first formant, in hertz.</param>
    /// <param name="Second">The second formant, in hertz.</param>
    /// <param name="Third">The third formant, in hertz.</param>
    /// <param name="Voicing">How much of the voice's wave is heard, from 0 to 1.</param>
    /// <param name="Hiss">How much noise is heard, from 0 to 1.</param>
    /// <param name="HissHertz">Where the noise's resonance sits, in hertz.</param>
    /// <param name="Loudness">How loud the voiced part is, from 0 to 1.</param>
    /// <param name="Length">How long it is, as a multiple of the voice's <see cref="VoiceProfile.SyllableSeconds"/>.</param>
    /// <param name="Glide">How long the settings take to reach these targets, in seconds. Short for the sounds that are sudden.</param>
    /// <param name="Closed">For a stop, the first part of it that is silent (a part of 1); 0 for any other sound.</param>
    internal readonly record struct Phone(float First, float Second, float Third, float Voicing, float Hiss, float HissHertz,
        float Loudness, float Length, float Glide, float Closed);

    /// <summary>The targets of a speech sound.</summary>
    /// <param name="sound">The sound.</param>
    /// <returns>Its targets.</returns>
    internal static Phone PhoneOf(Phoneme sound)
    {
        static Phone Vowel(float first, float second, float third, float length = 1.6f) =>
            new(first, second, third, 1, 0, 3000, 1, length, 0.03f, 0);
        static Phone Hum(float first, float second, float third, float loudness, float length = 1) =>
            new(first, second, third, 1, 0, 3000, loudness, length, 0.03f, 0);
        static Phone Rush(float voicing, float hiss, float hertz, float length = 1.1f) =>
            new(300, 1500, 2500, voicing, hiss, hertz, voicing > 0 ? 0.6f : 0.1f, length, 0.02f, 0);
        static Phone Stop(float second, float voicing, float hertz) =>
            new(250, second, 2500, voicing, 0.35f, hertz, voicing > 0 ? 0.5f : 0.1f, 0.8f, 0.012f, 0.6f);

        return sound switch
        {
            Phoneme.AA => Vowel(730, 1090, 2440),
            Phoneme.AE => Vowel(660, 1720, 2410),
            Phoneme.AH => Vowel(640, 1190, 2390, 1.2f),
            Phoneme.EH => Vowel(530, 1840, 2480),
            Phoneme.IH => Vowel(390, 1990, 2550, 1.2f),
            Phoneme.IY => Vowel(270, 2290, 3010),
            Phoneme.OW => Vowel(570, 840, 2410),
            Phoneme.UH => Vowel(440, 1020, 2240, 1.2f),
            Phoneme.UW => Vowel(300, 870, 2240),
            Phoneme.ER => Vowel(490, 1350, 1690),
            Phoneme.M => Hum(250, 1100, 2200, 0.5f),
            Phoneme.N => Hum(250, 1700, 2600, 0.5f),
            Phoneme.NG => Hum(250, 2000, 2700, 0.5f),
            Phoneme.L => Hum(360, 1300, 2700, 0.8f, 0.9f),
            Phoneme.R => Hum(310, 1060, 1380, 0.8f, 0.9f),
            Phoneme.W => Hum(290, 610, 2150, 0.7f, 0.8f),
            Phoneme.Y => Hum(260, 2070, 3020, 0.7f, 0.7f),
            Phoneme.V => Rush(0.6f, 0.25f, 2500),
            Phoneme.Z => Rush(0.6f, 0.4f, 5500),
            Phoneme.ZH => Rush(0.6f, 0.35f, 3000),
            Phoneme.DH => Rush(0.5f, 0.2f, 3500, 0.8f),
            Phoneme.F => Rush(0, 0.35f, 4000),
            Phoneme.S => Rush(0, 0.45f, 6000),
            Phoneme.SH => Rush(0, 0.6f, 3000),
            Phoneme.TH => Rush(0, 0.2f, 4500),
            Phoneme.H => Rush(0, 0.3f, 1500, 0.8f),
            Phoneme.P => Stop(900, 0, 1500),
            Phoneme.B => Stop(900, 0.5f, 1500),
            Phoneme.T => Stop(1700, 0, 5000),
            Phoneme.D => Stop(1700, 0.5f, 5000),
            Phoneme.K => Stop(1800, 0, 2000),
            _ => Stop(1800, 0.5f, 2000),
        };
    }

    /// <summary>How many samples the speech of a text takes.</summary>
    /// <param name="text">The words.</param>
    /// <param name="voice">The voice that says them.</param>
    /// <param name="sampleRate">Samples a second.</param>
    /// <param name="lexicon">The pronunciation dictionary, or null for the spelling rules alone.</param>
    /// <returns>The number of samples <see cref="Render"/> writes for the same arguments.</returns>
    public static int SampleCount(ReadOnlySpan<char> text, VoiceProfile voice, int sampleRate, Lexicon? lexicon = null)
    {
        Span<SpeechUnit> units = Room(text.Length, stackalloc SpeechUnit[LetterToSound.MostUnits(StackLimit)]);
        units = units[..LetterToSound.Translate(text, units, lexicon)];
        int total = 0;
        for (int i = 0; i < units.Length; i++)
            total += SamplesFor(units, i, voice, sampleRate);
        return total;
    }

    /// <summary>Makes the speech of a text as 16-bit samples of one channel.</summary>
    /// <param name="text">The words.</param>
    /// <param name="voice">The voice that says them.</param>
    /// <param name="sampleRate">Samples a second.</param>
    /// <param name="volume">The loudness to scale the voice's own by, from 0 to 1.</param>
    /// <param name="destination">Where the samples go; it must hold at least <see cref="SampleCount"/> of them.</param>
    /// <param name="lexicon">The pronunciation dictionary, or null for the spelling rules alone.</param>
    /// <returns>The number of samples written, from the start of <paramref name="destination"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="destination"/> is too small.</exception>
    public static int Render(ReadOnlySpan<char> text, VoiceProfile voice, int sampleRate, float volume, Span<short> destination,
        Lexicon? lexicon = null)
    {
        Span<SpeechUnit> units = Room(text.Length, stackalloc SpeechUnit[LetterToSound.MostUnits(StackLimit)]);
        units = units[..LetterToSound.Translate(text, units, lexicon)];
        int needed = 0;
        for (int i = 0; i < units.Length; i++)
            needed += SamplesFor(units, i, voice, sampleRate);
        if (destination.Length < needed)
            throw new ArgumentException($"The speech needs {needed} samples but the buffer holds {destination.Length}.", nameof(destination));

        float level = Math.Clamp(volume, 0, 1) * Math.Clamp(voice.Volume, 0, 1);
        var state = new Voicing(sampleRate, voice);
        int position = 0;
        for (int i = 0; i < units.Length; i++)
        {
            int length = SamplesFor(units, i, voice, sampleRate);
            state.Say(units, i, voice, sampleRate, level, destination.Slice(position, length), position);
            position += length;
        }

        // The last moments fade away.
        int fade = Math.Min(position, (int)(sampleRate * FadeOutSeconds));
        for (int i = 0; i < fade; i++)
            destination[position - fade + i] = (short)(destination[position - fade + i] * ((fade - i - 1f) / fade));
        return position;
    }

    /// <summary>
    /// How long a sound is, as a multiple of the voice's <see cref="VoiceProfile.SyllableSeconds"/>: the sound's own length,
    /// longer for a stressed vowel, shorter for a weak one, shorter before an unvoiced consonant, longer before a voiced one,
    /// and longer through the last word of a phrase.
    /// </summary>
    /// <param name="units">All the units of the line.</param>
    /// <param name="index">Which of them to measure; it must be a speech sound.</param>
    /// <returns>The length as a multiple.</returns>
    internal static float Lengthening(ReadOnlySpan<SpeechUnit> units, int index)
    {
        SpeechUnit unit = units[index];
        float length = PhoneOf(unit.Phoneme).Length;
        bool vowel = LetterToSound.IsVowel(unit.Phoneme);
        if (vowel)
        {
            length *= unit.Stress switch
            {
                SpeechStress.Primary => StressedVowelLength,
                SpeechStress.Reduced => WeakVowelLength,
                _ => 1,
            };
            if (index + 1 < units.Length && units[index + 1] is { Kind: UnitKind.Sound } next && !LetterToSound.IsVowel(next.Phoneme))
                length *= PhoneOf(next.Phoneme).Voicing > 0 ? VowelBeforeVoicedLength : VowelBeforeUnvoicedLength;
        }

        if (unit.PhraseFinal)
            length *= vowel ? FinalVowelLength : FinalSoundLength;
        return length;
    }

    /// <summary>The pitch a sound is spoken at, before it is smoothed: the word's own pitch, the phrase's drift, the stress and the phrase's ending.</summary>
    /// <param name="unit">The speech sound.</param>
    /// <param name="voice">The voice that says it.</param>
    /// <returns>The pitch in hertz.</returns>
    internal static float PitchFor(SpeechUnit unit, VoiceProfile voice)
    {
        float pitch = voice.BasePitchHertz * (1 + voice.PitchVariance * UnitFrom(Hash(voice.Seed, unit.Word, 7) & 0xFFFF));
        pitch *= 1 + voice.Declination * (0.5f - unit.PhraseProgress);
        if (LetterToSound.IsVowel(unit.Phoneme))
        {
            pitch *= unit.Stress switch
            {
                SpeechStress.Primary => 1 + voice.Accent,
                SpeechStress.Reduced => 1 - voice.Accent * WeakVowelAccentShare,
                _ => 1,
            };
        }

        if (unit.Question)
            return pitch * (1 + voice.Glide * unit.WordProgress);
        if (!unit.PhraseFinal)
            return pitch;
        return unit.Ending switch
        {
            PhraseEnding.Statement => pitch * (1 - voice.Declination * FinalFallShare * unit.WordProgress),
            PhraseEnding.Continue => pitch * (1 + voice.Declination * CommaLiftShare * unit.WordProgress),
            _ => pitch,
        };
    }

    /// <summary>Picks the stack room if the text fits it, or makes a new array.</summary>
    /// <param name="length">The text's length.</param>
    /// <param name="stack">Room on the stack for a text of up to <see cref="StackLimit"/> characters.</param>
    /// <returns>Room for the units of the text.</returns>
    private static Span<SpeechUnit> Room(int length, Span<SpeechUnit> stack) =>
        length <= StackLimit ? stack : new SpeechUnit[LetterToSound.MostUnits(length)];

    /// <summary>How many samples a unit takes.</summary>
    /// <param name="units">All the units of the line.</param>
    /// <param name="index">The unit.</param>
    /// <param name="voice">The voice that says it.</param>
    /// <param name="sampleRate">Samples a second.</param>
    /// <returns>Its length in samples.</returns>
    private static int SamplesFor(ReadOnlySpan<SpeechUnit> units, int index, VoiceProfile voice, int sampleRate) => (int)MathF.Round(sampleRate * units[index].Kind switch
    {
        UnitKind.Sound => voice.SyllableSeconds * Lengthening(units, index),
        UnitKind.WordGap => voice.WordGapSeconds,
        _ => voice.SentenceGapSeconds,
    });

    /// <summary>Moves a number a share of the way to another.</summary>
    /// <param name="from">The number at share 0.</param>
    /// <param name="to">The number at share 1.</param>
    /// <param name="share">How far to go.</param>
    /// <returns>The number between.</returns>
    private static float Mix(float from, float to, float share) => from + (to - from) * share;

    /// <summary>The synthesizer's moving parts: the filters, the wave's place, the noise, and where every setting has glided to.</summary>
    private struct Voicing
    {
        private Resonator _first, _second, _third, _fourth, _fifth, _hiss;
        private float _firstHertz = 500, _secondHertz = 1500, _thirdHertz = 2500, _hissHertz = 3000;
        private float _voicing, _hissAmount, _loudness, _phase;
        private float _pitch, _pitchTarget, _cycleSpeed = 1, _cycleGain = 1, _flow, _warm;
        private readonly float _pitchSmoothing;
        private uint _noise;

        /// <summary>Starts silent.</summary>
        /// <param name="sampleRate">Samples a second.</param>
        /// <param name="voice">The voice, whose seed starts the noise.</param>
        public Voicing(int sampleRate, VoiceProfile voice)
        {
            _noise = Hash(voice.Seed, 0, 0) | 1;
            _pitch = _pitchTarget = voice.BasePitchHertz;
            _pitchSmoothing = 1 - MathF.Exp(-1 / (PitchSmoothingSeconds * sampleRate));
            _first = new Resonator(_firstHertz, FirstBandwidth, sampleRate);
            _second = new Resonator(_secondHertz, SecondBandwidth, sampleRate);
            _third = new Resonator(_thirdHertz, ThirdBandwidth, sampleRate);
            _fourth = new Resonator(FourthHertz * voice.FormantScale, FourthBandwidth, sampleRate);
            _fifth = new Resonator(FifthHertz * voice.FormantScale, FifthBandwidth, sampleRate);
            _hiss = new Resonator(_hissHertz, HissBandwidth, sampleRate);
        }

        /// <summary>Speaks one unit.</summary>
        /// <param name="units">All the units of the line, to look ahead to the next sound.</param>
        /// <param name="index">The unit to speak: a sound or a pause.</param>
        /// <param name="voice">The voice.</param>
        /// <param name="sampleRate">Samples a second.</param>
        /// <param name="level">The loudness, from 0 to 1.</param>
        /// <param name="destination">Where the unit's samples go; its length is the unit's length.</param>
        /// <param name="start">The place of the unit's first sample in the whole line, to time the filter tuning.</param>
        public void Say(ReadOnlySpan<SpeechUnit> units, int index, VoiceProfile voice, int sampleRate, float level, Span<short> destination, int start)
        {
            SpeechUnit unit = units[index];
            bool sound = unit.Kind == UnitKind.Sound;
            bool vowel = sound && LetterToSound.IsVowel(unit.Phoneme);

            // A pause keeps the formants where they were and lets everything fall silent.
            Phone target = sound ? PhoneOf(unit.Phoneme) : new Phone(_firstHertz, _secondHertz, _thirdHertz, 0, 0, _hissHertz, 0, 0, 0.01f, 0);
            float loudness = target.Loudness;
            if (vowel && unit.Stress == SpeechStress.Reduced)
            {
                target = target with
                {
                    First = Mix(target.First, NeutralFirst, WeakVowelPull),
                    Second = Mix(target.Second, NeutralSecond, WeakVowelPull),
                    Third = Mix(target.Third, NeutralThird, WeakVowelPull),
                };
                loudness *= WeakVowelLoudness;
            }
            else if (vowel && unit.Stress == SpeechStress.Primary)
            {
                loudness *= StressedVowelLoudness;
            }

            // The sound that follows, if one does directly, which this one leans towards as it ends.
            bool leaning = sound && index + 1 < units.Length && units[index + 1].Kind == UnitKind.Sound;
            Phone next = leaning ? PhoneOf(units[index + 1].Phoneme) : target;

            if (sound)
                _pitchTarget = PitchFor(unit, voice);
            float step = 1 - MathF.Exp(-1 / (MathF.Max(target.Glide, 0.001f) * sampleRate));
            float scale = voice.FormantScale;
            float breathLevel = voice.NoiseFraction * BreathShare;
            float jitter = voice.Jitter;
            int closed = (int)(target.Closed * destination.Length);
            float progressStep = 1f / destination.Length;
            for (int i = 0; i < destination.Length; i++)
            {
                bool silent = i < closed;
                float lean = leaning ? AnticipationShare * Math.Clamp((i * progressStep - AnticipationStart) / (1 - AnticipationStart), 0, 1) : 0;
                _firstHertz += (Mix(target.First, next.First, lean) - _firstHertz) * step;
                _secondHertz += (Mix(target.Second, next.Second, lean) - _secondHertz) * step;
                _thirdHertz += (Mix(target.Third, next.Third, lean) - _thirdHertz) * step;
                _hissHertz += (target.HissHertz - _hissHertz) * step;
                _voicing += ((silent ? 0 : target.Voicing) - _voicing) * step;
                _hissAmount += ((silent ? 0 : target.Hiss) - _hissAmount) * step;
                _loudness += ((silent ? 0 : loudness) - _loudness) * step;
                if ((start + i) % ControlInterval == 0)
                {
                    _first.Tune(_firstHertz * scale, FirstBandwidth, sampleRate);
                    _second.Tune(_secondHertz * scale, SecondBandwidth, sampleRate);
                    _third.Tune(_thirdHertz * scale, ThirdBandwidth, sampleRate);
                    _hiss.Tune(_hissHertz, HissBandwidth, sampleRate);
                }

                // The glottal pulse: each cycle is a little off in its timing and its loudness, as a person's is.
                _pitch += (_pitchTarget - _pitch) * _pitchSmoothing;
                float cycleStep = _pitch * _cycleSpeed / sampleRate;
                _phase += cycleStep;
                if (_phase >= 1)
                {
                    _phase -= MathF.Floor(_phase);
                    _noise = NextNoise(_noise);
                    _cycleSpeed = 1 + jitter * NoiseFrom(_noise);
                    _noise = NextNoise(_noise);
                    _cycleGain = 1 + ShimmerPerJitter * jitter * NoiseFrom(_noise);
                }

                float flow = GlottalFlow(_phase);
                float pulse = (flow - _flow) / (cycleStep * PulseNormaliser) * _cycleGain;
                _flow = flow;
                _warm += (pulse - _warm) * PulseWarmth;

                // Breath leaks through more while the folds are open.
                _noise = NextNoise(_noise);
                float breath = NoiseFrom(_noise) * breathLevel * (BreathWhileShut + (1 - BreathWhileShut) * flow);
                float source = (_warm * _voicing + breath) * _loudness;
                float vowelSound = VowelMakeUp * (_first.Next(source) + SecondWeight * _second.Next(source) + ThirdWeight * _third.Next(source)
                    + FourthWeight * _fourth.Next(source) + FifthWeight * _fifth.Next(source));
                _noise = NextNoise(_noise);
                float hiss = HissMakeUp * _hissAmount * _hiss.Next(NoiseFrom(_noise));
                destination[i] = (short)MathF.Round(MathF.Tanh(vowelSound + hiss) * level * short.MaxValue);
            }
        }
    }
}

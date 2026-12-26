<!-- 261205_code -->
<!-- 261205_documentation -->

# 011: A more human formant voice

- **Date:** 2026-12-05
- **Status:** Built and tested (`dotnet build`: 0 warnings, 0 errors; `dotnet test`: 182 passed). Not listened to by the author of the code; see Verification.
- **Area:** audio

## The goal

Chapter 010's formant voice was understandable but flat and mechanical. This chapter makes it sound more like a person, using only code and AppData: no recordings, no speech library.

## What we did

- **A human voice source.** The sawtooth is replaced by a glottal pulse (`SynthesisMath.GlottalFlow`, a Rosenberg pulse: opens slowly, shuts fast). Each cycle has jitter (timing) and shimmer (loudness), breath leaks in while the folds are open, and a soft low-pass takes the edge off.
- **Five formants.** Two fixed higher formants (3300 and 3750 Hz, scaled by `formantScale`) were added to the three that move.
- **Rhythm.** `FormantSynthesizer.Lengthening` sets each sound's length: stressed vowels longer, weak vowels short, vowels longer before voiced consonants and shorter before unvoiced ones, and the last word of a phrase drawn out.
- **Stress.** `LetterToSound` now marks each vowel `Reduced`, `Normal` or `Primary` (first vowel of a word is primary; weak "uh"/"ih" later in a word are reduced). Weak vowels are also pulled toward "uh" and made quieter.
- **Melody.** Phrases (the words between marks) are marked with how they end. `FormantSynthesizer.PitchFor` gives declination over the phrase, an accent lift on stressed syllables, a final fall for statements, a rise for questions and a small lift at commas. The pitch is smoothed so it glides.
- **Coarticulation.** In the last part of each sound the formants already lean toward the next one.
- **Pronunciation dictionary.** `src/Audio/Lexicon.cs` and `AppData/Game/Pronunciations.json` give hand-spelled words with stress (about 70 to start: function words, and the words the characters say). Words not listed still use the spelling rules. The scene loads it and passes it to the voice player.
- **Voice settings.** `VoiceProfile` gained `declination`, `accent` and `jitter` (documented in `src/AppData/README.md`; the defaults suit any formant voice, so `Voices.json` is unchanged).
- **A fix on the way.** `LetterToSound` had two literal NUL bytes in its source (for the null character); they are now `'\0'`.

## Decisions and trade-offs

- **Decision:** a formant voice always uses the glottal pulse and ignores `waveform`. A robotic option was not kept, since the goal is to sound human.
- **Decision:** the dictionary is data in AppData, the phoneme table stays in code.
- **Not done:** nasal antiformants, a cascade filter layout, dictionary of full English, diphthongs as single gliding sounds. The ceiling of this approach is still a synthesized voice, not a real person.
- Output level was calibrated by measurement (`VowelMakeUp`), not by ear.

## Verification

`dotnet build` and `dotnet test` (182 passed; 10 new tests for the dictionary, stress, phrases, lengths, pitch, the pulse and the new settings). Rendered samples of the character lines were written before and after as WAV files for comparison. Nothing was listened to by the code's author: expect to tune `Declination`, `Accent`, `Jitter`, the lengths and `PhoneOf` by ear.

## What's next

Listen and tune; add words to `Pronunciations.json` as odd ones turn up.

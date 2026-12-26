<!-- 261205_code -->
<!-- 261205_documentation -->

# 010: Robotic formant speech

- **Date:** 2026-12-05
- **Status:** Built and tested (`dotnet build`: 0 warnings, 0 errors; `dotnet test`: 172 passed). Not run on screen and not listened to.
- **Area:** audio

## The goal

Babble (chapter 009) gives a character a voice but not words. This chapter adds speech that can be understood, in the manner of the retro speech chips: text turned into speech sounds (phonemes), and those sounds spoken by a formant synthesizer, all in code, with no recordings, no speech library and no dictionary file. Every voice chooses babble or formant, so both can be used side by side.

## What we did

- **Spelling to sounds (`src/Audio/LetterToSound.cs`).** A small set of English spelling rules: the letter pairs sh, ch, th, ph, wh, ck, ng, kn, wr, gh, qu; the vowel pairs ee, ea, ai, ay, au, aw, oo, ou, ow, oi, oy, oa, ie, igh; r-coloured vowels (ar, er, ir, or, ur); a silent final e that lets the vowel before it say its name ("make", "bite", "cute"); a soft c and g before e, i or y; s as z between vowels; a doubled consonant as one sound; and a list of 27 very common words that spelling gets wrong ("the", "you", "of", "was"). It is rules, not a dictionary, so odd words come out odd. It writes into a span the caller supplies.
- **The synthesizer (`src/Audio/FormantSynthesizer.cs`).** A voiced sound is the voice's wave at its pitch through three resonant filters tuned to the sound's first three formants; a rushing sound (s, sh, f, th, h) is noise through a filter at that sound's hiss; a stop (p, t, k, b, d, g) is a silence and then a burst. Every setting glides toward the next sound's target, which is what carries a vowel into its neighbours. The pitch is the voice's middle pitch moved a little per word (so there is a lilt but no melody) and raised through the last word before a question mark. The filters are retuned every eight samples, the output goes through `tanh` and the line fades out over 10 ms, so it never clicks or passes its volume. For a line of up to 256 characters nothing is allocated (the units are on the stack).
- **Shared parts.** The resonant filter, the waves, the hash and the noise moved from the babble code into `SynthesisParts.cs` so both engines use them. `VoiceSynthesizer` picks the engine from the voice, and `BabbleVoicePlayer` plays either through the same streaming sound.
- **Data.** `VoiceProfile` gained `engine` (`Babble`, the default, or `Formant`) and `formantScale` (the throat size: below 1 is a bigger, deeper robot). Existing voices are unchanged. The Zombie voice now speaks with formants (slower, lower, a throat scale of 0.85) and its lines were written to be easy to read by ear ("Brains. We want brains."). `Game/Voices.json` and `src/AppData/README.md` describe the new settings.
- **Tests (145 to 172).** `FormantSpeechTests`: the spelling rules (a dozen words), the magic e, the special words, pauses and silent marks, the rising question, the room the translator needs; the sound is the same each time, sounds and pauses, the length, the volume limit and the quiet ending, which settings change the sound, texts over 256 characters, a buffer too small, and the engine choice.

## Decisions and trade-offs

- **Decision:** spelling rules and a hand-made table of sounds instead of a pronouncing dictionary. A dictionary would say "enough" correctly, but it is a large data file and, for this sound, correctness is not the aim: a retro synthesizer mispronounces too.
- **Decision:** one engine choice per voice, and shared profile fields, so a character can be switched between babble and speech by changing one word in `Voices.json`.
- **Not done:** numbers and abbreviations are silent; stress and sentence melody are not modelled (only a rise at a question); diphthongs are two short sounds, not a glide of one.
- The formant frequencies are standard textbook values for English vowels, but the mix levels, bandwidths and glide times were set by reasoning, not by ear. Expect to tune them.

## Verification

`dotnet build` (0 warnings, 0 errors) and `dotnet test` (172 passed). Nothing has been listened to: whether the words can actually be made out is not yet known, and the game was not started. To try it, click the zombie opponent's portrait on the board (the first opponent). To hear it in the other voices, change `engine` in `Game/Voices.json`.

## What's next

Listen, then tune the sounds in `FormantSynthesizer.PhoneOf` and the voice numbers. Then decide where characters should speak on their own, and whether odd words need more entries in the special list.

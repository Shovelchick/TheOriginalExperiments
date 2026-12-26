<!-- 261205_code -->
<!-- 261205_documentation -->

# 009: Babble voices

- **Date:** 2026-12-05
- **Status:** Built and tested (`dotnet build`: 0 warnings, 0 errors; `dotnet test`: 145 passed). Not run on screen and not listened to.
- **Area:** audio

## The goal

Find out whether the game can have characters that talk, without recording or licensing any speech and without a text-to-speech library. The answer is the "babble" of many role-playing games: each letter of a line becomes a short voice-like sound, and each speaker has a voice that makes their babble their own.

## What we did

- **The synthesizer (engine, in `src/Audio/`).** `BabbleSynthesizer` turns a line into 16-bit samples from numbers alone. Each letter or digit is one sound with a pitch, a bend and a vowel colour. The pitch strays from the voice's middle pitch by an amount worked out from a hash of the voice's seed, the letter and its place in the line, so the same line always babbles the same way (and tests can compare it). The vowel colour comes from two resonant filters tuned to the formants of a, e, i, o, u and y; any other letter gets formants worked out from the letter and a breath of noise, which is what makes it sound like a consonant. A space is a short silence; a full stop, comma, colon, semicolon, exclamation or question mark is a longer one; the letter before a question mark bends upward. Every sound fades in and out, and the output goes through `tanh`, so it can never click or pass its volume.
- **No allocation in the loop.** `SampleCount` and `Render` work on spans, and neither allocates. `BabbleVoicePlayer` streams the result through one `DynamicSoundEffectInstance` and reuses a buffer that only grows, so after the longest line has been said once, saying more allocates nothing. All the work is done when a line starts, never in a frame. A new line cuts off the old one. With no audio device it stays quiet, as the other sounds do.
- **The voices (game data, in `AppData`).** `Game/Voices.json` holds the sample rate, the overall volume, how long a caption stays after its sound, and four voices: LadyLight (a bright triangle wave), Zombie (a low, slow, hoarse sawtooth), Rat (a quick, squeaky square wave) and Bat (a very high, bending sine). A character or mob names its voice and gives its `lines` in its own file (`Everwoven/LadyLight/LadyLight.json`, `Mob/Zombies`, `Mob/Rats`, `Mob/Bats`). Numbers out of range, a voice that does not exist and a voice with no lines are errors that name the file.
- **A way to hear it.** Clicking a portrait on the board makes that character say one of its lines, chosen at random, and shows it in a caption beside the portrait for as long as it sounds plus a moment. The caption reuses the tip's box (`DrawNote`, which `DrawTip` now also uses), and `GameBoardScene.Speech.cs` holds the rest.
- **Tests (132 to 145 in total with this chapter).** `BabbleSynthesizerTests`: the same line gives the same samples; the length is the letters plus the gaps; letters sound and gaps are silent; letters fade in and out; the volume is never exceeded; the seed, the text and a question mark change the sound; buffers too small are refused; every waveform sounds; out-of-range profiles are refused; and every voice in the game's data loads, is valid and babbles every line of its speakers.

## Decisions and trade-offs

- **Decision:** a formant-shaped blip per letter rather than anything that tries to be real speech. It is cheap (about 22,000 samples a second, a few multiplications each, only while a line starts), has no files or licences, and is the sound players of this kind of game expect. A real text-to-speech library would sound like speech but would add a dependency, platform differences and a large download.
- **Decision:** the engine stays free of game content. Pitches, speeds and lines are in `AppData`; the source holds only how letters become sound (the vowel table and the mixing constants are the synthesizer's own, not a character's).
- **Not done:** speech on its own (without a click): an opponent greeting at the start of a match, or a line when a card is cast. The caption reuses the tip's look, so it has no speech-bubble tail. The settings were chosen by reading the numbers, not by ear: expect to retune them.

## Verification

`dotnet build` (0 warnings, 0 errors) and `dotnet test` (145 passed). The game was not started: nobody has heard the voices or seen the caption on the board yet. Run it, click each portrait, and then adjust `Game/Voices.json` (no rebuild needed beyond copying it beside the game).

## What's next

Listen and tune. Then decide where else the characters should speak on their own (the start of a match, a win or a loss, a spell), which needs only more `lines` groups in the characters' data and a call to `Speak`.

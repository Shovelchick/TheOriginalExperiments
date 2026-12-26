<!-- 261206_code -->
<!-- 261206_documentation -->

# 063. What carries forward

- **Date** 2026-12-06
- **Status** Done
- **Area** Documentation

## The goal

Close TheLight's first iteration (version 0.1.0.0, chapters 001 to 062). The next iteration is *The Vampire and his Dog*. Bring every document up to date, and say what the next game should take and what it should leave.

## What we did

Rewrote the root `README.md`, `docs/CHANGELOG.md`, the manual (`docs/man/README.md`), the 0.1 release notes (`docs/rn/rn0.1.md`), the roadmap, known issues, FAQ, troubleshooting and notices. Added `docs/lore/README.md`, `Town.md` and `Voices.md`, and updated `Carried-Over.md`. No code or data changed. The facts come from chapters 001 to 062, the code and `AppData`; the version stays 0.1.0.0.

## What carries forward

**Take:**

- **The voice engines** (`src/Audio`: `BabbleSynthesizer`, `FormantSynthesizer`, `LetterToSound`, `Lexicon`, `SynthesisParts`, `BabbleVoicePlayer`) with `Game/Voices.json` and `Game/Pronunciations.json`. Voices are data; the engine has no game content.
- **The title screen's button row** (`menuButtons`, `TitleButtonRow`) and the question dialogs (`Game/Dialog.json`, `Game/Flow.json`): Esc and Close ask the screen's own question.
- **The town scene** as a pattern: one painted backdrop, lit and unlit art, time-of-day states, weather and season overlays, all positioned in source-image pixels in `Game/Town/Town.json`, and a `debug.mode` marker for development controls.
- **Shards** and the Shard phase (`Rules/Rules.json`), the board's partial-class layout, `BoardGeometry` for testable layout arithmetic, and the colour circles.
- **The conventions**: AppData-first design, header stamps, a making-of chapter for each step, and the review checklist.

**Leave behind or decide again:**

- The town's art, people and buildings are TheLight's; whether *The Vampire and his Dog* is set in Vielloom or in this town is Open (see `docs/lore/Carried-Over.md`).
- The placeholder Deckbuilder and Settings buttons, and the card game's route from the town, were never finished.
- The unused Shovelchick intro and Dungine splash code, and `PlayButton.png`, which the game no longer uses.
- The chapter numbering restarts in a new repository; chapter numbers before 001 here mean *Queen of the Darkness*'s.

**Lessons:**

- Several chapters were checked only by data and tests because the graphics device was unavailable; look at the running game before trusting rendering work.
- A first version of the title buttons hid Play behind the new row: make every button of one kind part of one list.
- Build output folders each read their own `AppData/`, so a marker or edit made in one is missing in the other.

## Decisions and trade-offs

- **Decision:** one closing chapter for the whole documentation pass, not one per file.
- **Decision:** the version stays 0.1.0.0. Whether to close the game at 1.0.0.0, as earlier games did, is the owner's call, and would change `src/TheLight.csproj`, `src/app.manifest` and `src/ProjectInfo.cs` together.
- **Decision:** the town and voices are recorded as Proposed in the lore, since the owner has not called them canon.

## Verification

`dotnet build TheLight.slnx` (0 warnings, 0 errors) and `dotnet test TheLight.slnx` (188 passed) were run before writing. Documents were checked against the code, `AppData` and earlier chapters. Not run: the game, so every description of how it looks or sounds comes from the chapters, not from watching it. Nothing was committed.

## What's next

*The Vampire and his Dog*.

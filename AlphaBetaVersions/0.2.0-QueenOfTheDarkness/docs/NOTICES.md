<!-- 261205_documentation -->

# Queen of the Darkness: Notices

*Queen of the Darkness* is licensed under the Apache License, Version 2.0 (see `LICENSE`). It uses the following third-party material. This list was written from the repository's files and has not been audited.

## Fonts (in `src/AppData/Game/Fonts/`)

- **Emberkeep Sans** (`EmberkeepSans-Regular.ttf`, `EmberkeepSans-Bold.ttf`, `EmberkeepSans-OFL.txt`): under the SIL Open Font License, Version 1.1; the licence text is beside the fonts. It is used for the board, the Mana numbers and the cards.

## Code libraries (NuGet)

- **MonoGame.Framework.DesktopGL** (3.8.6.1): the game framework.
- **StbTrueTypeSharp** (1.26.13): turns TrueType fonts into the text the game draws.

MonoGame brings in further packages (among them SDL and OpenAL bindings) that are not listed here. See each package for its licence.

## Names from Magic: The Gathering

The keyword names and the card matches in the Unlimited, Alpha and Beta sets refer to *Magic: The Gathering*, which is a trademark of Wizards of the Coast. *Queen of the Darkness* is not affiliated with or endorsed by Wizards of the Coast.

## Art and sound

- The card frames, set icons, card art, portraits and the card rarity icons are in `src/AppData/`. They are the owner's files; their sources were not checked for this list.
- The studio logo and the "Powered by Dungine" image are in `src/AppData/Game/StudioLogo/`.
- The Shovelchick Games intro (`src/AppData/Game/SGIntro/`) and the Dungine splash (`src/AppData/Dungine/`, its frames and sound) came from *The Dragon* and *The Lich King*; their sources were not checked for this list.

## Licence notices beside the executable

The licence texts of the fonts ship inside `AppData.pak`, not beside the executable. Licence notices are not yet shipped beside the executable.

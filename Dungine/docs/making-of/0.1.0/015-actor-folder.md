# 015: A home for characters

- **Date:** 2026-11-30
- **Status:** Done
- **Area:** content

## The goal

Give characters a place in [`AppData/`](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.1.0-TheKnight/src/AppData/README.md) before the first one is defined.

## What we did

Added `src/AppData/Actor/` for heroes, villains, mobs and every other character. It holds only a placeholder file so git keeps the folder.

## Decisions and trade-offs

- **No character data yet.** What a character's file contains is still to be designed. The [character lore](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.1.0-TheKnight/docs/lore/characters.md) is a likely starting point.

## Pictures and attachments

None.

## Verification

The solution built on Windows with zero warnings or errors. The game does not read the folder yet.

## What's next

Decide what describes a character, then add the first one.

## Update: Sir Roderick arrives

The owner added front, side and portrait art and a data file to `Actor/SirRoderick/`, and the placeholder file was removed. The game does not load actors yet.

The owner then confirmed the spelling "Roderick". The folder, the data file and the lore were changed to match, and a punctuation typo in `SirRoderick.json` was fixed.

## Update: mobs get their own folder

The owner added `AppData/Mob/` beside `Actor/`. Mobs go there, and `Actor/` holds the other characters.

## Update: the first mobs

The owner added `Mob/Rats/` and `Mob/Zombies/`, each with a portrait and a short data file, as monsters the player will fight. The placeholder file was removed. The game does not load them yet.

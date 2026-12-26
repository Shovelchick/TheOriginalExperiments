# 037: The Alpha One set

- **Date:** 2026-12-02
- **Status:** Done
- **Area:** data

## The goal

Make a set, "Alpha One" (`ALP1`), with a card for every card in `tmp/LEA.json` (Magic's Alpha): a new name, the same color, type, cost and attack/defense, and no abilities, keywords or flavor text.

## What we did

- `Set/AlphaOne.json` holds 276 cards. LEA has 295 entries; the 19 lands (5 basic, 14 others) are left out.
- Colors: White, Blue, Green and Red carry over, Black becomes Purple, and colorless artifacts are Colorless (47 cards).
- Types: creatures (including the 4 artifact creatures) stay creatures; Instants stay instants; Sorceries, Enchantments and Artifacts become sorceries (`"Spell"`).
- Cost is the card's single mana value, a plain number with no colors.
- Power and toughness carry over. Creatures with `*` become 2/2 and those with 0 toughness become 1/1, since this game needs a creature to have 1 or more defense.
- The game requires a spell to have exactly one effect, so each spell has one, chosen by color and scaled to its cost the way the other sets do (White heals or shields, Blue draws or damages, Purple damages, Red damages or adds Mana, Green shields or adds Mana, Colorless shields or adds Mana). These effects are an addition of ours, not from the original.
- Names are original and were checked against every name in LEA and in every other set; none matches. Ids are `ALP1-Card_Name`.
- Set codes may now hold digits as well as capitals, because `ALP1` has one. The conventions file, the README and the loader's message say so.
- `tmp/LEA.json` is a scratch file and is not part of the game or its tests.

## Decisions and trade-offs

- **Names were written from word lists,** so some read oddly; a pass for taste is open.
- **No deck uses these cards yet.**

## Verification

On macOS (arm64): 56 of 56 tests passed, including one that checks the set's count, code and ids and that no name matches another set's. Not checked: playing a match with these cards, and Windows.

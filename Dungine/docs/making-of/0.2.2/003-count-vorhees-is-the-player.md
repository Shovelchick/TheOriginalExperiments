<!-- 261206_code -->
<!-- 261206_documentation -->

# 003: Count Vorhees is the player

- **Date:** 2026-12-06
- **Status:** Done, except the checks listed under Verification
- **Area:** content

## The goal

The owner asked for the player to change from Lady Light to Count Vorhees, who is purple and white, with a deck of purple and white cards.

## What we did

- `Match.json`: the player is `Everwoven/CountVorhees/CountVorhees.json`, with his existing portrait.
- `Everwoven/CountVorhees/CountVorhees.json`: `colors` is now Purple and White (it was Purple), and his empty `deck` is now 40 cards from the Unlimited set, 20 Purple and 20 White, no more than three of one card:
  - White creatures (13): Lantern Templar ×3, Radiant Chorister ×2, Ivory Sentry ×3, Ivory Marshal ×2, Bannered Sentry ×2, Warded Steward ×1.
  - Purple creatures (13): Barrow Cultist ×3, Midnight Carrion ×2, Wretched Vampire ×3, Nether Phantom ×2, Murk Gravedigger ×1, Nether Warlock ×1, Rotbound Cultist ×1.
  - White spells (7): Restore the Candle ×2 and Kindle Trumpet ×2 (interrupts), Uplift the Chalice ×2 and Rally the Halo ×1 (rituals).
  - Purple spells (7): Curse Thorn ×2 and Hex the Grave ×2 (interrupts), Wither the Crow ×2 and Drain the Ash ×1 (rituals).
- Lady Light's file and deck stay in the data, but she is not in a match.
- Tests: the player test now checks Count Vorhees, his two colours and a 40-card deck of 20 Purple and 20 White; the shipped-decks test also checks his deck; the computer-against-computer test expects "Count Vorhees".
- Docs: `Mob-Colors.md` gives him Purple and White, and the AppData guide, manual, changelog, release notes, known issues, roadmap, voices and carried-over lore now name him as the player.

## Decisions and trade-offs

- **Decision:** the deck comes from Unlimited, as Lady Light's did, so the existing sets cover both colours and no new cards were needed. It has the same shape as hers (about two thirds creatures, a low curve, a few interrupts): the purple half adds damage spells and Revive creatures, the white half healing, defence and Aerial Guardian creatures. Wretched Vampire is in for the theme.
- **Decision:** the Count gets no voice or lines, because the owner did not give any. Clicking his portrait on the board says nothing until he has them. Lady Light's voice stays in `Game/Voices.json`.
- **Noted, not changed:** his data file (from earlier games) says he defends Gracklecote with his golden retriever, Jeffery. Whether Jeffery is the dog of the title is the owner's call.

## Verification

Checked in a shell without the .NET SDK: every card id in the deck exists in Unlimited, the deck adds up to 40 (20 Purple, 20 White, 26 creatures, 14 spells), and the JSON parses. **Not run:** `dotnet build` and `dotnet test`. **Not seen on screen:** the Count's portrait on the board, his deck in a match, and the colour circles beside his counters. The board is only reached by pointing `Game/Flow.json` at it, because New Game opens the town.

## What's next

The owner's next item.

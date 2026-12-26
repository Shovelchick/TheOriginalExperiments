<!-- 261204_code -->
<!-- 261204_documentation -->

# 027: Keyword text without Magic's names

- **Date:** 2026-12-04
- **Status:** Done in data; not yet checked on screen
- **Area:** data

## The goal

The owner pointed out that a card's keyword text also shows Magic's keyword name, as in "Overrun (Trample: ...)", and asked for the Magic name to be removed everywhere.

## What we did

- In `Card/Keywords.json` every `reminder` began with Magic's name ("Trample: ", "First strike: ", "Flying: ", "Banding: ", "Protection: ", "Regenerate: ", "Vigilance: ", "Defender: ", "Reach: ", "Haste: ", "Lifelink: "). Those prefixes are gone and each reminder now starts with a capital, so a card reads, for example, "Overrun (Damage beyond what its blocker can take goes to the other side.)".
- The text is built in one place (`KeywordSettings.TextFor`), so hand, hover and full cards all change. Nothing else in the game shows Magic's names; they remain only in the code comments and the AppData README, where the mapping is explained.
- `%Definition%`: nothing in the game writes that word. The only placeholders are `{color}` and `{cost}`, which are filled in for Ward and Revive, so it was a stand-in in the request, not a bug.

## Verification

Build clean, 115 tests pass. **Not verified:** on screen, that long reminders still fit on the cards.

## What's next

The owner's check.

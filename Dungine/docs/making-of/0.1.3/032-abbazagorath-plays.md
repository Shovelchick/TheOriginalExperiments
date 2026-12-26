# 032: Abbazagorath on the board

- **Date:** 2026-12-02
- **Status:** Done
- **Area:** content

> Ids and set names changed in [chapter 033](033-set-codes-and-ids.md); the deck then used `DRGN-` ids from The Dragon, and now uses Alpha One's Red cards ([chapter 039](039-hover-zoom-bands-deck.md)).

## The goal

Make Abbazagorath the player on the board in place of Mordenhalden, with a deck of the new D004 Red cards.

## What we did

- `Actor/Abbazagorath/Abbazagorath.json` gets a 40-card Red deck from D004: 26 creatures (costs 1 to 6, up to 3 copies of the cheap ones) and 14 spells and instants (damage, plus one Kindle for Mana), with no card over 3 copies.
- `Match.json` names Abbazagorath and his portrait as the player. Mordenhalden keeps his Blue deck and his actor file, but is not in a match now.
- The shipped-data tests expect Abbazagorath as the player and check his deck is 40 Red cards.
- While checking the board I found that the ring colors for the actors, which csb gave in this session, were not in the actor files (an earlier script had silently done nothing). All eleven are now in, and Mordenhalden's was already.

## Decisions and trade-offs

- **A deck built to the same shape as the other decks:** mostly cheap creatures, a few big ones, a handful of damage spells.
- **No behavior file:** he plays as the human on the board, like Mordenhalden did.

## Verification

On macOS (arm64): 55 of 55 tests passed. A Release publish from a fresh copy unpacked both sets and drew the board with Abbazagorath and his Red hand at 1200×700 and 1448×900. Not checked: playing a match as him by hand, and Windows.

## What's next

Rebalancing his deck once it has been played.

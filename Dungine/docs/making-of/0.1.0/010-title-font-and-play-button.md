# 010: A heavier title and a Play button

- **Date:** 2026-11-30
- **Status:** Done
- **Area:** gameplay, rendering

## The goal

Give the title a heavy, blocky look, and offer a way into the game.

## What we did

- The title changed from Georgia to Arial Black. "KNIGHT" is still 90% of the window width and "THE" is still 30% of its size.
- Three seconds after the title appears, a "Play" button appears: white lettering on a black block, centred between the bottom of "KNIGHT" and the bottom of the screen.
- The button image comes from the same script as the title words, [make-title-art.ps1](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.1.0-TheKnight/tools/make-title-art.ps1).

## Decisions and trade-offs

- **Arial Black** over Impact. Impact is condensed, so at 90% width it would be much taller and crowd out the button.
- **No click action yet.** There is no screen for Play to open, so the button is only shown.

## Pictures and attachments

![THE KNIGHT in heavy black lettering with a black Play button beneath it.](assets/010-title-font-and-play-button/title-with-play.png)

## Verification

- A temporary harness rendered the scenes at 1280x720: no button just before the three seconds were up, and the button centred in the space below "KNIGHT" just after.
- Not verified: watching it in the running game, or macOS.

## What's next

Decide what Play does.

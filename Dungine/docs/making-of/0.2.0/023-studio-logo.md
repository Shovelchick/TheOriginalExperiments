<!-- 261204_code -->
<!-- 261204_documentation -->

# 023: A still Shovelchick Games logo replaces the animated intro

- **Date:** 2026-12-04
- **Status:** Done; not yet checked on screen
- **Area:** code and data

## The goal

The owner asked to replace the animated studio intro with a simple Shovelchick Games logo image, shown for 3 seconds with no background music, while keeping the animated intro for possible future use.

## What we did

- New `StudioLogo` screen (`src/Scenes/StudioLogoScene.cs`), data in `Game/StudioLogo/StudioLogo.json` and `ShovelchickGames-Logo.png`. The image is drawn as large as fits, centred, and the rest of the screen is filled with the image's own cream corner colour (or `backgroundColor` if set). It plays no sound and moves on after `holdSeconds` (3); a key or click skips it like the other intros.
- `Game/Flow.json` now starts with `StudioLogo` instead of `StudioIntro`.
- The animated intro is untouched: `StudioIntroScene`, `ShovelchickIntro`, `Game/SGIntro/*` and the `StudioIntro` flow name all remain, so putting `StudioIntro` back in `Flow.json` restores it.

## Verification

Build and tests: see the run for this chapter. **Not verified:** on screen, at several window shapes (including full screen).

## What's next

The owner's check.

## Follow-up: the push to "Powered by Dungine"

The owner asked that when the logo ends it slide off to the left while a "Powered by Dungine" image slides in. `StudioLogo.json` now lists `images` (logo, then `PoweredByDungine.png`); each is held `holdSeconds` (3), then a smooth push of `slideSeconds` (1) moves it off to the left as the next comes in from the right (my reading of the direction). The last image is held 3 seconds and then the flow continues. Each image is drawn on its own cream fill so the push is seamless at any window shape. `Flow.json` is otherwise unchanged, so the animated Dungine splash still plays after it; whether it should is a question for the owner. **Not verified:** on screen.

## Follow-up: Dungine video out of the flow, one background

The owner asked to drop the animated Dungine splash from the intro (code and files stay) and to give the Dungine image the same background as the Shovelchick Games screen. `Flow.json` is now `StudioLogo`, `Title`, `Board`; `DungineIntro` is still a valid flow name, so adding it back restores the video. Every image now sits on the first image's corner colour (or `backgroundColor` if set) instead of its own, so both screens match exactly. **Not verified:** on screen.

## Follow-up: Dungine image recoloured

The owner supplied a "Powered by Dungine" image and asked for its cream background to match the Shovelchick Games image, replacing the one in the source. The paper was measured at about (253, 225, 185) against the logo's (252, 239, 217), and every paper-like pixel was scaled toward the logo's tone, weighted by how paper-coloured and bright it is, so the black ink, the flames and the red eyes keep their colours. Edge pixels now read within a few levels of the logo's (each image has its own paper grain of about ±3). The result replaces `Game/StudioLogo/PoweredByDungine.png`. **Not verified:** on screen, for a visible seam at the picture's edge during the push.

# 036: Buttons in the standard font

- **Date:** 2026-12-07
- **Status:** Done
- **Area:** content

## The goal

The title had gone to the standard font; the owner asked for the menu buttons under it to match.

## What we did

One line of data: `menuButtons.font` in `Game/TitleScreen/TitleScreen.json` now names `Game/Fonts/UiFont.json`. A test holds it there.

## Decisions and trade-offs

- **Decision:** the display font stays in the repository, as other things still name it.

## Verification

The build had no warnings and the tests passed. A captured frame of the running game showed the four buttons in the standard font.

## What's next

The floor list (chapter 037).

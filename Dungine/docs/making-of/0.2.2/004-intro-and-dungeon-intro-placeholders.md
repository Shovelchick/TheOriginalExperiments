<!-- 261206_code -->
<!-- 261206_documentation -->

# 004: Intro and dungeon intro placeholders

- **Date:** 2026-12-06
- **Status:** Done, except the checks listed under Verification
- **Area:** flow

## The goal

The owner asked for New Game to show an "INTRO PLACEHOLDER" screen, and the town's well to show a "DUNGEON INTRO PLACEHOLDER" screen, each with a "[CONTINUE]" button at the bottom centre. They will become the game intro and the dungeon intro.

## What we did

- `PlaceholderScene` (`src/Scenes/`): words in the middle and a button at the bottom centre; a click on the button makes the next screen. Its words, colours and sizes are in `Game/Intro/Intro.json` and `Game/DungeonIntro/DungeonIntro.json` (`PlaceholderSettings`).
- `Game/Flow.json` is now `StudioLogo`, `Title`, `Intro`, `Town`, and Esc on the intro asks the `exit` question. New SceneIds: `Intro` and `DungeonIntro` (the second is not in the flow).
- `Game/Town/Town.json` has a `well` area (x 795, y 375, 110×130 in artwork pixels, found by eye on `Town.png`). Clicking it calls `SceneFlow.EnterDungeon`, which makes the dungeon intro; its Esc asks the town's `leaveTown` question.
- Tests: `PlaceholderScreenTests` (data, flow order, well); the flow test in `BoardDataTests` now expects the intro between the title and the town.

## Decisions and trade-offs

- **Decision:** [CONTINUE] on the dungeon intro goes to the match (`GameBoardScene`), since the owner did not say. This is the first way into the board from New Game. It is one line in `SceneFlow.EnterDungeon` if they want the town instead.
- **Decision:** one scene class for both screens, so the real intros can replace each one on its own.

## Verification

`dotnet build` succeeds with no warnings. `dotnet test`: 187 of 190 pass; the 3 failures are `TitleMenuTests.EveryButtonIsLaidOutInOneRowInsideTheWindow`, which still expects five title buttons where chapter 002 left four (not caused by this chapter, not fixed). **Not seen on screen:** the two screens, the button's look and click area, and whether the well's area fits the well.

## What's next

The owner's next item.

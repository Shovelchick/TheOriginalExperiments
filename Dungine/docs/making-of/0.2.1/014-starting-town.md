<!-- 261205_code -->
<!-- 261205_documentation -->

# 014. The starting town

- **Date** 2026-12-05
- **Status** Done
- **Area** Gameplay and rendering

## The goal

Open the starting town when the player clicks Play.

## What we did

The title screen now leads to the eight-building town. The artwork ships in `AppData/Game/Town/Town.png`. Esc and the window Close button ask whether to return to the title screen.

## Decisions and trade-offs

The town uses the resizable window and centers the full painting as the viewport changes. Black bars fill any space left over when the window and image have different proportions.

## Verification

The solution built with .NET 11. The test runner could not bind its local socket in the sandbox. The artwork and scene configuration were checked directly. Live window resizing still needs a visual check.

## What's next

Add town animations.

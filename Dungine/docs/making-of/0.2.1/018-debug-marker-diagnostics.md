<!-- 261205_code -->
<!-- 261205_documentation -->

# 018. Debug marker diagnostics

- **Date** 2026-12-05
- **Status** Done
- **Area** Debugging

## The goal

Find out why debug mode was off when opening the game from a local build.

## What we did

The published build and each local build read their own runtime AppData folder. The marker was present in the published copy and missing from both local build folders. We restored it in the current Debug and Release outputs. With `QOTD_DIAGNOSTICS=1`, startup now logs the marker path and whether debug mode is enabled.

## Verification

The solution built successfully. Startup reported debug mode disabled before restoring the local marker and enabled afterwards. The sandbox could not initialize the graphics device, so the town controls were not exercised in a live window.

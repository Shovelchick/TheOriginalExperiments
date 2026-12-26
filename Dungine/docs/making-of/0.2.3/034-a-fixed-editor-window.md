# 034: A fixed editor window

- **Date:** 2026-12-07
- **Status:** Done, except the check on screen
- **Area:** UI

## The goal

The map editor's window cannot be resized from 1440×920.

## What we did

- While the editor is open the window is not resizable, and the full-screen key does nothing. Closing the editor gives back resizing, the earlier size and full screen.

## Decisions and trade-offs

- **Decision:** the owner's sentence was read as a requirement, not as a complaint that resizing did not work.
- A player already in the macOS green-button full screen stays in it.

## Verification

Build and tests are in the report. No test drives a real window, and the lock was not checked on screen.

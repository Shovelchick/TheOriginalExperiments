# 037: A scrolling floor list

- **Date:** 2026-12-07
- **Status:** Done
- **Area:** tooling

## The goal

The map editor left out any floor that did not fit in its list, so a tall dungeon could not be edited.

## What we did

The list now scrolls a line (two floors) at a time, with the mouse wheel over it or with a scroll bar at its right, which can be clicked or dragged. The layout is worked out in `MapEditorLayout.FloorList`; the wheel reaches the screens as `SceneInput.ScrollDelta`. Inserting or removing a floor keeps the floor on the grid in view if it was. The captured screen showed the floor names far too small to read, so "+" and "-" were made narrower to give the names room.

## Decisions and trade-offs

- **Decision:** two columns stay, as before.
- **Decision:** scrolling away from the floor on the grid is allowed; only changes to the floors move the list back to it.

## Verification

The build had no warnings and the tests passed. The editor was run with 45 and more temporary floors in a scratch copy of AppData, driven by a small harness, and its frames were looked at: the list at the top, after the wheel, at the bottom, after an insert and after a click on the bar. The temporary floors were deleted. The wheel and dragging were not tried by hand with a real mouse or trackpad.

## What's next

An on-screen pass over the unchecked 0.2.3 work.

# 039: Real doors

- **Date:** 2026-12-07
- **Status:** Done; the owner's eyes are still to come
- **Area:** dungeon view

## The goal

After the on-screen pass the owner asked for three changes: no plank seams through a sign's words, side-wall torches that face the viewer more, and doors that look real.

## What we did

- **Doors.** They were a flat brown panel the size of the wall. `DoorArt` now paints a doorway pixel by pixel, as the signs and torches are painted: an arch of dressed stone, five upright planks made with `WornWood`, two iron strap hinges with rivets and an iron ring. The view draws the stone wall and then the doorway over it, with the wall's own tint and torchlight, so a lit door no longer turns bright orange.
- **Side torches.** Flat on the wall they were seen edge on. Their picture is now turned 60 degrees out from the wall. Turned like that, a torch at the near end of a wall stood in front of the sign there, so beside a sign it now takes the far end.
- **Signs.** A gap between planks moves to the nearest rows clear of the words, or is left out; the crack and scratches stop short of them.

## Decisions and trade-offs

- **Decision:** one picture for every door. In the view, one-way and hidden doors looked like any other before, and still do.

## Verification

The build had no warnings and the tests passed. Frames captured from the running game on a scratch floor showed doors ahead and to the side, lit and unlit, side torches on both walls and signs with torches. They were not walked through by hand.

## What's next

An editor that saves floors to `src/AppData/`.

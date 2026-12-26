# The Rogue: Troubleshooting

**The game shows an error box naming a file and a line.** A data file in `AppData/` is broken. Fix the line it names, or delete the `AppData/` folder beside the executable so the game unpacks a fresh copy from `AppData.pak`.

**I updated the game, but nothing changed.** `AppData/` is only unpacked the first time the game runs and is never updated after that. Delete the `AppData/` folder and run the game again.

**The game does not start.** Keep `AppData.pak` beside the executable. The first run needs it to make the `AppData/` folder.

**A card has no color.** Its JSON has no `color`, so it is drawn plain. Add `"color": "White"` (or another color in `AppData/Card/Frames.json`).

**An instant does nothing.** It fizzles if its creature has gone by the time it resolves.

# 009: Data you can edit

- **Date:** 2026-12-01
- **Status:** Done
- **Area:** publishing, data

## The goal

Let the published game's data be seen and changed, even though it all ships inside one file.

## What we did

The first time it runs, a published game now writes `AppData/` beside the executable, and it reads everything from there. `src/Data/AppDataFolder.cs` does this. A normal build is unaffected, since it already has the folder beside it.

## Decisions and trade-offs

- **Only the first run writes.** If the folder exists, nothing in it is touched, as the owner asked, so edits are safe. The other side of this is that a newer game keeps an older folder: delete it after updating.
- **A deleted or newly needed file is not added back.** The game stops, naming the file, until the folder is deleted.
- **The folder is built under a temporary name,** so an interrupted first run tries again.
- **If the folder cannot be written,** the game plays from its built-in copy.

## Pictures and attachments

None.

## Verification

On Windows, the build had no warnings or errors and all 32 tests passed. The published exe was copied to an empty folder and run twice. The first run created `AppData/` with all its files. A changed window title showed on the second run, and a file deleted in between was not put back. The folder that cannot be written was not tried.

## What's next

A mistake in an edited file stops the game without saying anything on screen. Showing the error would help.

## Update: an error box

The owner asked for it. When something fails to load, the game now shows an error box instead of closing silently. For a data file it names the file and, when the file is badly written JSON or has a wrong setting, the line. Problems found after reading, such as a deck of the wrong size, name the file without a line. The words in the box are in the code, because the data may be what is broken. The build had no warnings or errors and all 33 tests passed. The published exe was run with badly written JSON, a misspelled setting and a broken title image; each showed the box, and the first two gave the line.
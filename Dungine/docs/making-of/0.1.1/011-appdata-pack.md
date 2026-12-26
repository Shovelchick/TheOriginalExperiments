# 011: The data moves out of the executable

- **Date:** 2026-12-01
- **Status:** Done
- **Area:** publishing, data

## The goal

With the data embedded, the executable grew with every piece of art, and once the data had been written out beside it, that part of the executable was dead weight.

## What we did

Publishing now makes `TheWizard.exe` without the data, and `AppData.pak`, a zip of `AppData/`, beside it. The first run unpacks the pack to `AppData/`, and the game reads that folder as before. This replaces the export described in chapter 009.

## Decisions and trade-offs

- **The owner chose the pack** over a loose folder beside the executable, keeping it embedded but compressed, or downloading it on first run.
- **It is no longer a single file.** The two have to travel together. The series convention in `AGENT.md` changed to match.
- **A folder that cannot be written** now stops the game with a message, since there is no built-in copy to fall back on.
- **The pack saves little room overall,** because most of the data is PNG art, which is already compressed.

## Pictures and attachments

None.

## Verification

On Windows, the build had no warnings or errors and all 34 tests passed. The published `TheWizard.exe` was 40.5 MB, down from 112.7 MB, and `AppData.pak` 71.9 MB for 72 MB of data. From an empty folder the first run unpacked the pack and opened the game. With neither folder nor pack, an error box appeared. That test found that the box failed to show when the data was looked up before SDL had started, which was fixed.

## What's next

If the art keeps growing, smaller or resized images would help more than packaging.
# 002: Smaller portraits in the pack

- **Date:** 2026-12-01
- **Status:** Done
- **Area:** content, tooling

## The goal

Make the published game smaller. Nearly all of `AppData.pak` was actor and mob art, and the portraits were far larger than the game draws them. The repository should keep the art at full quality.

## What we did

Publishing now shrinks images in the staged copy of `AppData/` before zipping it. `AppData/Pak.json` says which images and to what size: the portraits in `Actor/` and `Mob/`, at 512 pixels. A small C# program, `tools/PakImages/`, does the work and runs the same way on Windows and macOS.

The 26 portraits go from 54.0 MB to 8.2 MB in the pack, and `AppData.pak` from 144.6 MB to 98.9 MB. The files in `src/AppData/` are unchanged, so ordinary builds still use the full-size art.

We first resized the files in `AppData/` themselves, then restored the originals when the owner chose to resize only while publishing.

## Decisions and trade-offs

- **Resize while publishing,** not in the repository. Repository size is not a concern.
- **512 pixels.** The board draws a portrait in a 170-pixel box on a 1280×720 design, which is about 510 pixels in a 4K window. A larger window would soften it slightly.
- **Our own PNG code,** not an image library, so no new package is needed. It reads only what the art uses: 8-bit RGB or RGBA without interlacing. Anything else stops the publish with an error naming the file.
- **PNG, not JPEG.** JPEG cannot hold the transparency.
- **A mistake is an error.** An unknown setting, or a rule matching no files, stops the publish.
- **Front and side views are packed at full size.** The game does not draw them yet, and what to do with them is still open.
- **The portrait in `Boss/` is packed at full size.** Only actors and mobs were in scope.

## Pictures and attachments

![Mordenhalden and the Rats at 340 pixels, originals on the left and packed portraits on the right](assets/002-smaller-portraits/before-and-after.png)

## Verification

- The solution built with no warnings or errors, and all 37 tests passed, three of them new ones for the resizing.
- Publishing on macOS worked for `osx-arm64` and `win-x64`, each with warning NETSDK1244 as before.
- A new folder holding only the macOS executable and `AppData.pak` unpacked 136 files. Only the 26 portraits differed from the source, and the game was still running 25 seconds later.
- MonoGame's image loader read all 26 unpacked portraits at 512×512.
- The three portraits the game uses were compared by eye with the originals at 510 pixels, with no visible loss. The other 23 were not compared.
- Not checked: the portraits on the board in the running game, publishing on a Windows machine, and running the Windows build.

## What's next

Deciding what to do with the front and side views.

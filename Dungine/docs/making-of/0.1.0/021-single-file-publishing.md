# 021: One file to ship

- **Date:** 2026-11-30
- **Status:** Done
- **Area:** tooling

## The goal

Publishing the game should give a single file a player can run, with nothing else to install.

## What we did

- `src/TheKnight.csproj` gained settings that apply only to `dotnet publish`: self-contained, single file, with native libraries, `AppData/` and content inside, compressed.
- Windows (`win-x64`) and macOS (`osx-arm64`, `osx-x64`) each produce one file of about 50 MB.

## Decisions and trade-offs

- **Unpack at start-up, not embedded resources.** .NET puts everything in the file and unpacks it to a temporary folder when the game starts, so the code that reads `AppData/` did not change. The cost is that .NET calls this a legacy mode and warns (`NETSDK1244`) on each publish. The alternative is to embed `AppData/` in the program and teach the loader to read it from there.
- **Publish only.** Ordinary builds and tests are unaffected, and `AppData/` stays editable as files during development.
- **No publish profiles.** The `.gitignore` excludes them, so the settings live in the project file.

## Pictures and attachments

None.

## Verification

- The Windows file was copied alone into an empty folder and run. It opened a window titled from `Game.json`, loaded SDL from its unpacked folder, and was still running after 20 seconds, twice.
- Two earlier launches ended within 20 seconds because they were closed by hand during the test.
- All 28 `AppData/` files unpacked identical to the sources, and the scripted harness played a match from that unpacked data.
- The build had no warnings or errors and 17 tests passed.
- Not verified: playing the published file by hand, running on a computer without .NET, and either macOS file.

## What's next

Try a macOS build on a Mac, and package it as an app if it is to be handed out.

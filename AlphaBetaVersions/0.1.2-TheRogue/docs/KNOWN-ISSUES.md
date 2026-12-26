# The Rogue: Known issues

- **Not tested on Windows.** This release was built and published for macOS (`osx-arm64`). The Windows build (`win-x64`) published in earlier chapters, but this release has not been run on Windows.
- **The computer never casts instants,** so instants are only useful to you.
- **The numbers on the Alpha00 cards are untuned.** They were set by a simple rule and have not been played.
- **Card art is missing.** The picture window of every card is empty.
- **A card's text is small at slot size,** and the type line is the smallest.
- **Tamora has no deck,** so she cannot play yet. The player is the Wizard.
- **The light round the END TURN button and the hover shrink were seen only as still pictures.**
- **`AppData/` is never updated once unpacked.** After a new release, delete the `AppData/` folder beside the executable so the new `AppData.pak` unpacks again.
- **License notices do not ship beside the executable yet.**
- **The build gives warning NETSDK1244** about `IncludeAllContentForSelfExtract`, a setting that came from *The Wizard*.

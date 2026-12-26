<!-- 261207_code -->
<!-- 261207_documentation -->

# 023: Worn wood signs with the real words

- **Date:** 2026-12-07
- **Status:** Done, except the checks listed under Verification
- **Area:** UI

## The goal

The owner asked that the message signs in the dungeon crawler's view look like real, worn wood, and carry the message's actual words, with the sign resized to fit them.

## What we did

- **Size from the words** (`DungeonSign`, `Rules/DungeonSign.cs`): the message is split at spaces into lines of at most 14 letters (a longer word is broken), at most 5 lines, ending in three dots if cut. The board is half-width 0.1 cell plus 0.024 per letter of the longest line (0.2 to 0.46) and 0.1 cell plus 0.075 per line high (0.2 to 0.5), its top fixed a little above the middle of the wall. The geometry uses the same sizes, so the board in the view and its picture agree.
- **Worn wood** (`WornWood`, `Scenes/WornWood.cs`): the picture is painted pixel by pixel from numbers alone: grain streaks and faint rings along the board; one to three planks with a dark gap and a lit lip between them; a few knots; grey weathered patches; a dark rim with a chipped, worn band inside it; dirt gathered at the corners; speckle; pale scratches along the grain; and sometimes a jagged crack. The same seed (the cell and floor) paints the same board. It needs no graphics device, so it is tested.
- **The picture** (`DungeonScene.PrepareSigns`): when a floor loads, each message gets a render target the size of its board (256 pixels to a cell): the wood, the words in `signWritingColor`, each line as large as fits, and a bolt in each corner. Floors without messages make nothing.
- **In the view:** the board is one four-cornered face (`SignBoard` on a wall ahead or a signpost, `SignBoardSide` on a side wall) drawn with its own picture, in perspective with the same fog as the stone walls. The face now carries which cell's message it shows and how tall it is, so the picture is mapped correctly though it is shorter than a wall. On a wall to the party's right or left the picture is turned so the words read left to right as the party looks at that wall. The three-part flat board (edge, wood, writing) of chapter 022 is gone.
- **Data:** `view.signColor` (the wood), `signBorderColor` (its darkest grain and edges), `signWritingColor` (the ink) and `postColor` in `DungeonCrawlerUI.json`.

## Decisions and trade-offs

- **Decision:** the sign is resized, as asked, up to five lines of fourteen letters; a longer message is cut with "..." on the sign, and the whole message is still put in the log when the party steps into the cell.
- **Decision:** the wear is painted in the picture rather than with a photograph, so there is no new art file; the browns are the ones the editor already used.
- **Left out:** the editor's own sign tile is still the small flat one, since it is 22 pixels wide.

## Verification

See the report at the end of this task for whether `dotnet build` and `dotnet test` were run. **Not seen on screen:** how the wood looks (its grain, wear and colours against the stone), whether the words are readable at each distance, and the sign on side walls. The board's picture is made when a floor loads, so a long message costs a moment then, not while walking.

## What's next

The owner's next item.

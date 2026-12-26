<!-- 261206_code -->
<!-- 261207_documentation -->

# Dungine: Frequently Asked Questions

## What is Dungine?

A game from Shovelchick Games, grown from *The Vampire and his Dog*, game 8 in its series, and built on the engine and content of *TheLight* 0.1.0.0. Its first iteration closed at version 0.2.3.0; the current one is Dungine 0.3.0. See the [README](../README.md).

## Who are the vampire and his dog?

Not decided yet. See the [lore](lore/README.md).

## Can I play a match?

The card game works as it did in *TheLight*, but New Game opens *TheLight*'s town, which does not lead to a match. The [manual](man/README.md#the-card-game) shows how to point the game at the board.

## Where is the game's data?

In `src/AppData/`. It defines the game; the source is the engine. See the [AppData guide](../src/AppData/README.md).

## What can I do in the dungeon?

Walk its floors (a blank first floor is made if there is none), and take the stairs and read the signs you add in the map editor. There is nothing to find or fight yet. The [manual](man/README.md#the-dungeon) has the keys.

## How do I edit the dungeon's floors?

Turn on Design Mode (an empty `design.mode` file in the runtime `AppData/` folder), start the dungeon from the town's well and click the upper-left corner of the view. The [manual](man/README.md#design-mode-and-the-map-editor) explains the editor.

## Where did my edited floor go?

When the game runs from a build or a publish inside the source tree, the editor saves to `src/AppData/DungeonCrawler/DungeonMap/` and the game plays those same files. A copy of the game with no source around it saves in its own `AppData/` folder, and the editor says so.

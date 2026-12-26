# TheLight: Frequently Asked Questions

## What is TheLight?

Game 7 in the Dungine series from Shovelchick Games, built on the engine and content of *Queen of the Darkness* 1.0.0.0. See the [README](../README.md).

## Can I play a match?

The card game works, but in version 0.1.0.0 Play opens the town and the town does not yet lead to a match. The [manual](man/README.md#the-card-game) shows how to point the game at the board.

## What happened to mana?

Mana is now Shards. Each side puts a card from its hand into its Shardwell in the Shard phase, which raises its shards by 1. See the [manual](man/README.md#the-card-game).

## Do the characters have recorded voices?

No. Speech is made by code, either as babble (a blip per letter) or by a formant synthesizer that turns spelling into speech. See [Voices](man/README.md#voices).

## How do I change the time of day, weather or season in the town?

Turn on [debug mode](man/README.md#debug-mode) and click a chimney.

## Why does the town show no birdsong in Winter?

Winter turns the bird and cricket loops off on purpose.

## Where is the game's data?

In `src/AppData/`. It defines the game; the source is the engine. See the [AppData guide](../src/AppData/README.md).

## What is next?

*The Vampire and his Dog*. See the [roadmap](ROADMAP.md).

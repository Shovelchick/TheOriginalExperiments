❰ [Back to repository main page](../../README.md) ❬ Release 0.0.1

<div align="center">

  <h1>Release 0.0.1 release notes</h1>

</div>

## About this release

This is the initial release of Gloom &amp; Glitter.

## Source code

### Added

* MonoGame DesktopGL game in `src/GloomAndGlitter`, targeting .NET 11 / C# 15
  (`src/Directory.Build.props`, overridable with `-p:GgTargetFramework=net10.0`).
* Four areas and 12 levels, ability gates (double jump, dash veils, cracked walls), save
  mirrors, chests, shop, map.
* Eight bosses with phase-two enrage and pre/post-fight dialog; ten enemy types.
* Inventory ("The Wardrobe"): 12 weapons, 5 head, 6 body, 5 feet, 8 accessories,
  4 consumables, 5 key items. Gear changes the hero's sprite and portraits.
* Procedural pixel art, portraits, particles, lighting, and a synthesized soundtrack and SFX.
* Title, settings, pause, game over and credits scenes; JSON save/settings.
* xUnit tests (78), including a reachability test that drives the real player physics
  through every level, plus `--capture` and `--bossrush` autopilot modes.

### Changed

None.

### Fixed

None.

### Removed

None.

## Known issues

See [Known issues](../KNOWN-ISSUES.md).

***

❰ [Back to repository main page](../../README.md) ❬ Release 0.0.1

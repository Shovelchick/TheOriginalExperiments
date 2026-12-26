# 007: Zap and Lightning Bolt

- **Date:** 2026-11-30
- **Status:** Done
- **Area:** Rendering

## The goal

Give Mordenhalden's two electrical spells distinct animations that make the caster and target easy to follow.

## What we did

Zap sends a short blue charge across the board and ends in a small crackle. Lightning Bolt draws a wider, branching strike from the hand to the target and keeps the full path visible as the light fades. Both reuse Fireball's spell timing so the board shows damage when the effect arrives.

## Verification

The Windows test run passed all 31 tests, including checks that both cards load their effect settings. The animations were not playtested in the live game.

## Update: version 1.0

On 2026-12-01 the owner set the version to 1.0.0.0. It is set in `src/TheWizard.csproj`, and the README, changelog and release notes (now `docs/rn/rn1.0.md`) follow it. This replaces the 0.1 those documents first used.

## Update

Zap now crackles when it hits. Lightning Bolt lands with a sharp thunderclap and a fading rumble. The bolt's path bends more sharply, and its longer forks split into thinner offshoots as it flickers.

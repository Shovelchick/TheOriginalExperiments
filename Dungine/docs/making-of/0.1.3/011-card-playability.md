# 011: Card playability

- **Date:** 2026-12-01
- **Status:** Done
- **Area:** Board

## The goal

Make it clear which cards can be played while keeping all cards readable on hover.

## What we did

Cards in hand share the same playability check as the drag interaction. A card that cannot be played is drawn at 75% brightness and still enlarges on hover. A playable card stays at full brightness and takes on a glow in its own color while hovered, raised, or dragged. Colorless cards use silver.

## Verification

All 52 project tests passed, including the existing checks for mana and instant casting. The visual change was compiled and reviewed in code.

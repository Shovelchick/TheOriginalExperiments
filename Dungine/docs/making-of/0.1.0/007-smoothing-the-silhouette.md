# 007 — Smoothing the silhouette

- **Date** — 2026-11-30
- **Status** — Done
- **Area** — Animation and rendering

## The revision

The legs now begin higher inside the torso and overlap the hips as the figure walks and turns. Her left arm comes into view during the turn. In the forward pose, the outlines of both elbows are visible. The crown is narrower and sits lower.

The game renders the intro to a target with four-sample anti-aliasing, and the [reusable GIF](assets/004-studio-intro/shovelchick-intro.gif) runs at 30 frames per second.

## Verification

The Windows build passed. The capture confirmed four samples on the render target and checked that the visible silhouette stayed connected from the walk through the turn, lift, and swing. The GIF contains 246 frames.

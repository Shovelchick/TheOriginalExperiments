# 004: The stopping step

- **Date:** 2026-12-01
- **Status:** Done
- **Area:** Animation

## The goal

Make the performer walk and come to a stop naturally, with smoother leg and foot outlines.

## What we did

Each swing now lands at a fixed contact point, including the final steps into the shorter stance. We reshaped the foot lift so the swing rises and lands gently, and let the hips sit a little lower during the walk. Rounded contours carry the silhouette through the knee, calf, ankle, and top of the foot. The sole stays straight between its contact points.

## Verification

All 52 project tests passed. At 985 sampled times, at least one foot touched the ground, both ankles stayed connected, and the feet stayed above the ground line. The upper body and shovel matched the previous geometry. We rendered 95 paired frames for comparison and visually inspected representative poses outside the game window.

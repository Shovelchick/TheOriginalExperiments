# 002: The Shovelchick silhouette

- **Date:** 2026-12-01
- **Status:** Done
- **Area:** Animation

## The goal

Make the legs and feet in the studio intro read more naturally in silhouette.

## What we did

We drew the thigh and shin as one contour at the knee, gave the calf a fuller back edge, and narrowed the leg at the ankle. The feet have a deeper heel, a defined instep, and a rounded toe.

## Decisions and trade-offs

The outline narrows as the performer faces the viewer. The original heel and toe contact points still drive the foot roll, so the new contour follows the existing walk and strike.

## Verification

All 52 project tests passed. A check of 985 sampled times confirmed that the feet stay connected to the legs and above the ground line, and that the geometry outside the legs matches the original. Nine rendered pairs were inspected across the walk, turn, lift, strike, and recovery. The comparison used the renderer's geometry outside the game window.

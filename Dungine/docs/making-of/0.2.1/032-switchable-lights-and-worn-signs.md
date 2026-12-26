<!-- 261205_code -->
<!-- 261205_documentation -->

# 032. Switchable lights and worn signs

- **Date** 2026-12-05
- **Status** Done
- **Area** Town rendering

## What we did

Daytime uses the town painting with every lantern, window and hearth dark. Dawn and Twilight turn on randomly selected light areas and hold the selection until the time of day changes. Dusk and Night use the fully lit artwork.

The wooden signboards now have worn grain, chipped edges and faded coloring. Their boards and straps swing from the fixed iron arms in wind and thunderstorms.

## Verification

Checked the two artwork versions, light settings, and bounds of the configured patches. Published the macOS arm64 build and checked the assets in its pack and unpacked AppData. Live rendering was not checked.

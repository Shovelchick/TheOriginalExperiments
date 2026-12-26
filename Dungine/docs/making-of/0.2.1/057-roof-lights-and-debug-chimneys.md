<!-- 261206_code -->
<!-- 261206_documentation -->

# 057. Roof lights and debug chimneys

- **Date** 2026-12-06
- **Status** Done
- **Area** Town rendering

Christmas light strands follow the visible roof edges in the winter artwork. The bulbs and their halos are 25% larger, and each bulb briefly dims every 20 to 26 seconds. In Debug Mode, a white glow pulses above the time, weather, and season chimneys about every four seconds. Both effects scale with the town artwork.

The macOS arm64 Release build succeeded and all 188 tests passed. Roof points were checked against the winter artwork. Live rendering was not checked.

<!-- 261205_code -->
<!-- 261205_documentation -->

# 037. Temple bell strikes

- **Date** 2026-12-05
- **Status** Done
- **Area** Town audio and animation

The temple bell strikes three times every 30 seconds during Dawn and Twilight. It also strikes the local hour while the town is active, with twelve strikes at noon and midnight. The hourly count takes precedence if the schedules overlap. Each strike swings the bell.

Published the macOS arm64 build and exercised the scheduler with simulated local times, including noon, midnight and overlapping schedules. Live rendering and playback were not checked.

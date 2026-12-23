❰ [Back to repository main page](../README.md)

<div align="center">

  <h1>Known Issues</h1>

</div>

* **Not yet built on .NET 11.** The project targets `net11.0` / C# 15, but it was developed
  and tested with the .NET 10 SDK (`-p:GgTargetFramework=net10.0`), because a .NET 11 SDK
  wasn't available in the build environment. The code uses no C# 15-only features.
* **Audio not heard by a human yet.** Music and SFX were generated and the audio code paths
  ran, but the development machine had no sound device. Levels and mix may need tuning.
* **Balance is bot-tested only.** An autopilot defeats every boss; nobody has played it start
  to finish by hand yet. Expect difficulty spikes (Selenne is the longest fight).
* Flying bosses can clip into the ceiling in tight arenas for a frame or two.
* No key rebinding yet.

***

❰ [Back to repository main page](../README.md)

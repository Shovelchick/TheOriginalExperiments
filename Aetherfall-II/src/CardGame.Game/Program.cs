using Aetherfall.Client;

// Usage:  AetherfallII                     start the game
//         AetherfallII --shots <folder>     visit every screen, save PNG screenshots, and exit (smoke test)
string? shots = null;
for (int i = 0; i < args.Length; i++)
    if (args[i] == "--shots" && i + 1 < args.Length) shots = args[++i];

using var app = new App(shots);
app.Run();

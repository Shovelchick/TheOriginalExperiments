namespace BrinewickLamp;

/// <summary>Entry point. `--selftest [--shots dir]` runs the headless walkthrough, `--genfancy [dir]` writes the Fancy images; otherwise the game window opens.</summary>
public static class Program
{
    public static int Main(string[] args)
    {
        if (args.Contains("--selftest"))
        {
            int i = Array.IndexOf(args, "--shots");
            return Playthrough.Run(i >= 0 && i + 1 < args.Length ? args[i + 1] : null);
        }
        int g = Array.IndexOf(args, "--genfancy");
        if (g >= 0) return Fancy.FancyGen.Run(g + 1 < args.Length ? args[g + 1] : Path.Combine("assets", "fancy"));
        using var game = new GameApp();
        game.Run();
        return 0;
    }
}

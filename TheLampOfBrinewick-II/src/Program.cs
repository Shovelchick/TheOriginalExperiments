namespace BrinewickLamp2;

/// <summary>Entry point. `--selftest [--shots dir]` runs the headless walkthrough; otherwise the game window opens.</summary>
public static class Program
{
    public static int Main(string[] args)
    {
        if (args.Contains("--selftest"))
        {
            int i = Array.IndexOf(args, "--shots");
            return Playthrough.Run(i >= 0 && i + 1 < args.Length ? args[i + 1] : null);
        }
        using var game = new GameApp();
        game.Run();
        return 0;
    }
}

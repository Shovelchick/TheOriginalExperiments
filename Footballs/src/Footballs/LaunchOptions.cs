using Footballs.Sim;

namespace Footballs;

/// <summary>
/// Command line switches, mostly for checking the game without playing it:
/// --demo (CPU plays both), --team american|soccer, --capture DIR (save screenshots and exit).
/// </summary>
internal sealed record LaunchOptions(bool Demo, Side? Team, string? CaptureDirectory, int Seed)
{
    public static LaunchOptions Parse(string[] args)
    {
        string? Value(string name)
        {
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        return new LaunchOptions(
            args.Contains("--demo"),
            Enum.TryParse<Side>(Value("--team"), ignoreCase: true, out var side) ? side : null,
            Value("--capture"),
            int.TryParse(Value("--seed"), out int seed) ? seed : Random.Shared.Next());
    }
}

// 261206_code
// 261203_documentation

namespace TheVampireAndHisDog;

/// <summary>
/// Says what the window and the board are doing on the error stream, when the environment variable
/// <c>QOTD_DIAGNOSTICS</c> is set to anything; if it is a file path, the lines are also added to that file. For finding out why a board does not fit a window; off by default.
/// </summary>
internal static class BoardDiagnostics
{
    private static readonly bool Enabled = Environment.GetEnvironmentVariable("QOTD_DIAGNOSTICS") is { Length: > 0 };

    /// <summary>Writes a line, if diagnostics are on.</summary>
    /// <param name="message">What to say.</param>
    public static void Say(string message)
    {
        if (!Enabled)
            return;

        string line = $"[{DateTime.Now:HH:mm:ss.fff}] {message}";
        Console.Error.WriteLine(line);
        // A value that is a path is also a file to append to, for a run nobody watches.
        string setting = Environment.GetEnvironmentVariable("QOTD_DIAGNOSTICS")!;
        if (setting.Contains('/') || setting.Contains('\\'))
            File.AppendAllText(setting, line + Environment.NewLine);
    }
}

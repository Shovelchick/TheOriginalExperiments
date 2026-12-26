namespace SurviveThis;

/// <summary>
/// Command line options. <c>--smoke [seconds]</c> runs an unattended bot-played session (used for verification),
/// <c>--timescale N</c> steps the simulation N times per frame, <c>--shots DIR</c> saves screenshots there.
/// </summary>
public sealed record LaunchOptions(bool Smoke, float SmokeSeconds, int TimeScale, string? ShotsDir, bool God = false, bool Fancy = false, bool Toggle = false)
{
    public static LaunchOptions Parse(string[] args)
    {
        bool smoke = false;
        float seconds = 600f;
        int scale = 8;
        string? shots = null;
        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--smoke":
                    smoke = true;
                    if (i + 1 < args.Length && float.TryParse(args[i + 1], out float s)) { seconds = s; i++; }
                    break;
                case "--timescale" when i + 1 < args.Length && int.TryParse(args[i + 1], out int ts):
                    scale = Math.Max(1, ts); i++;
                    break;
                case "--shots" when i + 1 < args.Length:
                    shots = args[++i];
                    break;
            }
        }
        return new LaunchOptions(smoke, seconds, scale, shots, args.Contains("--god"), args.Contains("--fancy"), args.Contains("--toggle"));
    }
}

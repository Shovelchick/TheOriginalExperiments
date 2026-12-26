using System.Globalization;

namespace RacingStreet2;

/// <summary>
/// Options for automated captures and timing runs:
/// --stage N, --shot file.png, --seconds S, --at metres, --title, --look x,y,z,distance,azimuth,pitch,
/// --size WxH, --bench, --mute, --windowed.
/// </summary>
public sealed class LaunchOptions
{
    public int Stage;
    public string? Shot;
    public float Seconds = 5;
    public float At;
    public bool Title, Bench, Mute, Windowed;
    public float[]? Look;
    public int Width = 1600, Height = 900;

    public bool Automated => Shot != null || Bench;

    public static LaunchOptions Parse(string[] args)
    {
        var o = new LaunchOptions();
        float Number(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        for (int i = 0; i < args.Length; i++)
        {
            string Next() => ++i < args.Length ? args[i] : throw new ArgumentException($"{args[i - 1]} needs a value.");
            switch (args[i])
            {
                case "--stage": o.Stage = (int)Number(Next()) - 1; break;
                case "--shot": o.Shot = Next(); break;
                case "--seconds": o.Seconds = Number(Next()); break;
                case "--at": o.At = Number(Next()); break;
                case "--title": o.Title = true; break;
                case "--bench": o.Bench = true; break;
                case "--mute": o.Mute = true; break;
                case "--windowed": o.Windowed = true; break;
                case "--look": o.Look = Next().Split(',').Select(Number).ToArray(); break;
                case "--size":
                    var size = Next().Split('x');
                    o.Width = (int)Number(size[0]);
                    o.Height = (int)Number(size[1]);
                    break;
                default: throw new ArgumentException($"Unknown option '{args[i]}'.");
            }
        }
        return o;
    }
}

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            using var game = new RacingGame(LaunchOptions.Parse(args));
            game.Run();
            return 0;
        }
        catch (Exception ex)
        {
            // A windowed game has no console, so leave a trace the player can send.
            var folder = SaveData.Folder;
            Directory.CreateDirectory(folder);
            var log = Path.Combine(folder, "crash.log");
            File.WriteAllText(log, ex.ToString());
            Console.Error.WriteLine(ex);
            if (args.Length == 0)   // never block a scripted run with a dialog
                System.Windows.Forms.MessageBox.Show($"{GameInfo.WindowTitle} stopped: {ex.Message}\n\nDetails: {log}", GameInfo.WindowTitle);
            return 1;
        }
    }
}

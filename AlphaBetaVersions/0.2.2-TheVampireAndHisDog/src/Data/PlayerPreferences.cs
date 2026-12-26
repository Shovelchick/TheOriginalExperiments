// 261206_code
// 261205_documentation

using System.Text.Json;

namespace TheVampireAndHisDog.Data;

/// <summary>
/// The choices a player makes while playing, kept in a small config file so they are remembered the next time
/// the game starts. The file lives in the player's own application-data folder, not beside the game, so it
/// survives updates and works the same on Windows and macOS.
/// </summary>
internal sealed class PlayerPreferences
{
    private const string FileName = "preferences.json";
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    private readonly string _path;

    private PlayerPreferences(string path) => _path = path;

    /// <summary>
    /// For each triangle in the phase strip, whether the game moves on by itself when the player has nothing
    /// left to do in that phase. Every triangle is off until the player turns it on.
    /// </summary>
    public bool[] AutoAdvancePhase { get; private set; } = [];

    /// <summary>Finds the config file in the player's application-data folder.</summary>
    /// <param name="folder">The folder the game keeps its preferences in, from <c>Game/Game.json</c>.</param>
    /// <returns>The file's path.</returns>
    public static string PathIn(string folder) => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), folder, FileName);

    /// <summary>Reads the preferences, or starts from the defaults when the file is missing or unreadable.</summary>
    /// <param name="path">The config file, such as from <see cref="PathIn"/>.</param>
    /// <param name="triangles">How many triangles the phase strip has.</param>
    /// <returns>The preferences, with exactly <paramref name="triangles"/> triangle settings.</returns>
    public static PlayerPreferences Load(string path, int triangles)
    {
        var preferences = new PlayerPreferences(path);
        bool[] stored = [];
        try
        {
            if (File.Exists(preferences._path))
                stored = JsonSerializer.Deserialize<Stored>(File.ReadAllText(preferences._path))?.AutoAdvancePhase ?? [];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            stored = [];
        }

        preferences.AutoAdvancePhase = new bool[Math.Max(0, triangles)];
        Array.Copy(stored, preferences.AutoAdvancePhase, Math.Min(stored.Length, preferences.AutoAdvancePhase.Length));
        return preferences;
    }

    /// <summary>Writes the preferences to the config file. A file that cannot be written is ignored, because losing a preference must never stop a game.</summary>
    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(_path, JsonSerializer.Serialize(new Stored(AutoAdvancePhase), Options));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }

    private sealed record Stored(bool[] AutoAdvancePhase);
}

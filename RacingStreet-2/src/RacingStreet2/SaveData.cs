using System.Text.Json;

namespace RacingStreet2;

/// <summary>Best score per stage, kept in the user's local application data.</summary>
public static class SaveData
{
    public static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), GameInfo.SaveFolder);
    private static string File_ => Path.Combine(Folder, "best.json");

    public static int[] Load(int stages)
    {
        var best = new int[stages];
        try
        {
            if (File.Exists(File_))
            {
                var saved = JsonSerializer.Deserialize<int[]>(File.ReadAllText(File_)) ?? [];
                Array.Copy(saved, best, Math.Min(saved.Length, stages));
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Could not read best scores: {ex.Message}");
        }
        return best;
    }

    public static void Save(int[] best)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(File_, JsonSerializer.Serialize(best));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Could not save best scores: {ex.Message}");
        }
    }
}

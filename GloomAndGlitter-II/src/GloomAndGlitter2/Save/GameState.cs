using System.Text.Json;
using GloomAndGlitter2.Items;

namespace GloomAndGlitter2.Save;

/// <summary>Everything that persists between rooms and into save files.</summary>
public sealed class GameState
{
    public Inventory Inventory { get; private set; } = new();
    public int Glitter { get; set; }
    public HashSet<string> Flags { get; private set; } = new();
    public string SaveLevel { get; set; } = World.WorldData.StartLevel;
    public char SaveMarker { get; set; } = 'P';
    public double PlayTime { get; set; }
    public int Deaths { get; set; }

    public int HeartBonus => Inventory.Count("heart") * 3;

    public bool Has(string itemId) => Inventory.Has(itemId);

    public bool Flag(string f) => Flags.Contains(f);

    public static GameState NewGame()
    {
        var s = new GameState();
        foreach (var id in new[] { "crop", "jacket", "platforms" })
        {
            s.Inventory.Add(id);
            s.Inventory.Equip(id);
        }
        s.Inventory.Add("rose", 2);
        return s;
    }

    public SaveData ToSaveData() => new()
    {
        Version = 1,
        Items = Inventory.Counts.ToDictionary(kv => kv.Key, kv => kv.Value),
        Equipped = Inventory.Equipped.Where(kv => kv.Value != null).ToDictionary(kv => kv.Key.ToString(), kv => kv.Value!),
        Glitter = Glitter,
        Flags = Flags.OrderBy(f => f).ToList(),
        SaveLevel = SaveLevel,
        SaveMarker = SaveMarker.ToString(),
        PlayTime = PlayTime,
        Deaths = Deaths,
    };

    public static GameState FromSaveData(SaveData d)
    {
        var s = new GameState { Glitter = d.Glitter, PlayTime = d.PlayTime, Deaths = d.Deaths };
        foreach (var (id, n) in d.Items)
            if (ItemDatabase.TryGet(id, out _) && n > 0) s.Inventory.Add(id, n);
        foreach (var (slot, id) in d.Equipped)
            if (Enum.TryParse<EquipSlot>(slot, out var es) && s.Inventory.Has(id)) s.Inventory.SetEquipped(es, id);
        s.Flags = new HashSet<string>(d.Flags);
        if (World.WorldData.Levels.Any(l => l.Id == d.SaveLevel)) s.SaveLevel = d.SaveLevel;
        if (!string.IsNullOrEmpty(d.SaveMarker)) s.SaveMarker = d.SaveMarker[0];
        return s;
    }
}

/// <summary>Serialised form of <see cref="GameState"/>.</summary>
public sealed class SaveData
{
    public int Version { get; set; }
    public Dictionary<string, int> Items { get; set; } = new();
    public Dictionary<string, string> Equipped { get; set; } = new();
    public int Glitter { get; set; }
    public List<string> Flags { get; set; } = new();
    public string SaveLevel { get; set; } = "cath1";
    public string SaveMarker { get; set; } = "P";
    public double PlayTime { get; set; }
    public int Deaths { get; set; }
}

/// <summary>Player preferences.</summary>
public sealed class SettingsData
{
    public float MusicVolume { get; set; } = 0.7f;
    public float SfxVolume { get; set; } = 0.8f;
    public bool Fullscreen { get; set; }
    public bool ScreenShake { get; set; } = true;
    public bool Lighting { get; set; } = true;
    public int WindowScale { get; set; } = 3;
}

/// <summary>Reads and writes JSON files under the user's application-data folder.</summary>
public static class SaveSystem
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static string Directory =>
        Environment.GetEnvironmentVariable("GG_SAVE_DIR") is { Length: > 0 } d
            ? d
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GloomAndGlitter2");

    private static string SavePath => Path.Combine(Directory, "save.json");
    private static string SettingsPath => Path.Combine(Directory, "settings.json");

    public static bool HasSave => File.Exists(SavePath);

    public static void Save(GameState state)
    {
        System.IO.Directory.CreateDirectory(Directory);
        var tmp = SavePath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(state.ToSaveData(), Options));
        File.Move(tmp, SavePath, overwrite: true);
    }

    public static GameState? Load()
    {
        try
        {
            if (!HasSave) return null;
            var d = JsonSerializer.Deserialize<SaveData>(File.ReadAllText(SavePath));
            return d == null ? null : GameState.FromSaveData(d);
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            Console.WriteLine($"Could not load save: {e.Message}");
            return null;
        }
    }

    public static SettingsData LoadSettings()
    {
        try
        {
            if (File.Exists(SettingsPath))
                return JsonSerializer.Deserialize<SettingsData>(File.ReadAllText(SettingsPath)) ?? new SettingsData();
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            Console.WriteLine($"Could not load settings: {e.Message}");
        }
        return new SettingsData();
    }

    public static void SaveSettings(SettingsData s)
    {
        try
        {
            System.IO.Directory.CreateDirectory(Directory);
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(s, Options));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"Could not save settings: {e.Message}");
        }
    }
}

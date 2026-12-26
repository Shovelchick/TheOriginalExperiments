using System.Text.Json;

namespace SanctumOfAshesII.Core;

public enum GraphicsStyleOption
{
    Procedural,
    Fancy
}

public enum DisplayModeOption
{
    Windowed,
    Borderless,
    Fullscreen
}

public enum EnemyHealthBarMode
{
    Damaged,
    Always,
    Off
}

public enum SettingsTab
{
    Graphics,
    Gameplay
}

/// <summary>
/// Persistent user preferences for Graphics/Display and Game Options, stored as JSON
/// in the user's application data folder so settings survive restarts.
/// </summary>
public sealed class GameSettings
{
    public static readonly (int Width, int Height)[] ResolutionPresets =
    [
        (1280, 720),
        (1440, 900),
        (1600, 900),
        (1920, 1080)
    ];

    public static readonly float[] ZoomSpeedPresets = [0.65f, 1.0f, 1.5f];

    // Section 1: Graphics / Display
    public GraphicsStyleOption GraphicsStyle { get; set; } = GraphicsStyleOption.Fancy;
    public DisplayModeOption DisplayMode { get; set; } = DisplayModeOption.Windowed;
    public int ResolutionIndex { get; set; } = 1; // 1440 x 900
    public bool VSync { get; set; } = true;
    public bool AntiAliasing { get; set; } = true;
    public float Brightness { get; set; } = 1.0f; // 0.70 .. 1.40
    public bool AtmosphericFog { get; set; } = true;
    public bool ShowFps { get; set; } = false;
    public bool Shadows { get; set; } = true;
    public bool Bloom { get; set; } = true;

    // Section 2: Game Options
    public float MasterVolume { get; set; } = 0.8f; // 0.0 .. 1.0
    public float MusicVolume { get; set; } = 0.6f; // 0.0 .. 1.0
    public bool ScreenShake { get; set; } = true;
    public int CameraZoomSpeedIndex { get; set; } = 1; // 0 = Slow, 1 = Normal, 2 = Fast
    public bool ShowDamageNumbers { get; set; } = true;
    public EnemyHealthBarMode EnemyHealthBars { get; set; } = EnemyHealthBarMode.Damaged;
    public bool AlwaysShowLoot { get; set; } = false;
    public bool ShowMinimap { get; set; } = true;

    public (int Width, int Height) CurrentResolution
        => ResolutionPresets[Math.Clamp(ResolutionIndex, 0, ResolutionPresets.Length - 1)];

    public float ZoomSpeedMultiplier
        => ZoomSpeedPresets[Math.Clamp(CameraZoomSpeedIndex, 0, ZoomSpeedPresets.Length - 1)];

    public string GraphicsStyleLabel => GraphicsStyle == GraphicsStyleOption.Fancy ? "FANCY" : "PROCEDURAL";

    public string DisplayModeLabel => DisplayMode switch
    {
        DisplayModeOption.Windowed => "WINDOWED",
        DisplayModeOption.Borderless => "BORDERLESS",
        DisplayModeOption.Fullscreen => "FULLSCREEN",
        _ => "WINDOWED"
    };

    public string ResolutionLabel
    {
        get
        {
            var (w, h) = CurrentResolution;
            return $"{w} X {h}";
        }
    }

    public string ZoomSpeedLabel => CameraZoomSpeedIndex switch
    {
        0 => "SLOW",
        2 => "FAST",
        _ => "NORMAL"
    };

    public string EnemyHealthBarLabel => EnemyHealthBars switch
    {
        EnemyHealthBarMode.Always => "ALWAYS",
        EnemyHealthBarMode.Off => "OFF",
        _ => "DAMAGED"
    };

    public void ClampValues()
    {
        ResolutionIndex = Math.Clamp(ResolutionIndex, 0, ResolutionPresets.Length - 1);
        Brightness = MathF.Round(Math.Clamp(Brightness, 0.7f, 1.4f) * 10f) / 10f;
        MasterVolume = MathF.Round(Math.Clamp(MasterVolume, 0f, 1f) * 10f) / 10f;
        MusicVolume = MathF.Round(Math.Clamp(MusicVolume, 0f, 1f) * 10f) / 10f;
        CameraZoomSpeedIndex = Math.Clamp(CameraZoomSpeedIndex, 0, ZoomSpeedPresets.Length - 1);
        if (!Enum.IsDefined(GraphicsStyle)) GraphicsStyle = GraphicsStyleOption.Procedural;
        if (!Enum.IsDefined(DisplayMode)) DisplayMode = DisplayModeOption.Windowed;
        if (!Enum.IsDefined(EnemyHealthBars)) EnemyHealthBars = EnemyHealthBarMode.Damaged;
    }

    public void ResetToDefaults()
    {
        GraphicsStyle = GraphicsStyleOption.Fancy;
        DisplayMode = DisplayModeOption.Windowed;
        ResolutionIndex = 1;
        VSync = true;
        AntiAliasing = true;
        Brightness = 1.0f;
        AtmosphericFog = true;
        ShowFps = false;
        Shadows = true;
        Bloom = true;
        MusicVolume = 0.6f;

        MasterVolume = 0.8f;
        ScreenShake = true;
        CameraZoomSpeedIndex = 1;
        ShowDamageNumbers = true;
        EnemyHealthBars = EnemyHealthBarMode.Damaged;
        AlwaysShowLoot = false;
        ShowMinimap = true;
    }

    private static string GetSettingsFilePath()
    {
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        if (string.IsNullOrWhiteSpace(appData))
        {
            appData = AppContext.BaseDirectory;
        }
        return Path.Combine(appData, "SanctumOfAshesII", "settings.json");
    }

    public static GameSettings Load()
    {
        try
        {
            string path = GetSettingsFilePath();
            if (File.Exists(path))
            {
                string json = File.ReadAllText(path);
                var loaded = JsonSerializer.Deserialize<GameSettings>(json);
                if (loaded is not null)
                {
                    loaded.ClampValues();
                    return loaded;
                }
            }
        }
        catch
        {
            // Fall back cleanly to defaults if settings file is unreadable
        }

        return new GameSettings();
    }

    public void Save()
    {
        try
        {
            ClampValues();
            string path = GetSettingsFilePath();
            string? dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }
            string json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path, json);
        }
        catch
        {
            // Ignore write errors in restricted environments
        }
    }
}

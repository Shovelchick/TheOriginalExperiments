using BrinewickLamp.Engine;

namespace BrinewickLamp.Fancy;

/// <summary>
/// Loads the pre-rendered "Fancy" images (rooms, characters, items, title card) from the <c>fancy</c> folder next to the
/// game. Everything is optional: when the folder is missing Fancy mode simply can't be switched on.
/// </summary>
public static class FancyAssets
{
    private static readonly Dictionary<string, Canvas?> Cache = [];
    private static string? _dir;
    private static bool _probed;

    /// <summary>The folder the images are loaded from; null when none was found.</summary>
    public static string? Directory
    {
        get
        {
            if (_probed) return _dir;
            _probed = true;
            var near = Path.Combine(AppContext.BaseDirectory, "fancy");
            if (File.Exists(Path.Combine(near, "title.png"))) return _dir = near;
            for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
            {
                var p = Path.Combine(d.FullName, "assets", "fancy");
                if (File.Exists(Path.Combine(p, "title.png"))) return _dir = p;
            }
            return _dir = null;
        }
    }

    /// <summary>True when the Fancy images were found.</summary>
    public static bool Available => Directory is not null;

    /// <summary>Loads (once) the image called <paramref name="name"/> (without extension), or null when missing.</summary>
    public static Canvas? Get(string name)
    {
        if (Cache.TryGetValue(name, out var c)) return c;
        try
        {
            var path = Directory is { } d ? Path.Combine(d, name + ".png") : null;
            c = path is not null && File.Exists(path) ? Canvas.LoadPng(path) : null;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or NotSupportedException)
        {
            c = null;
        }
        return Cache[name] = c;
    }

    /// <summary>Full-resolution room background.</summary>
    public static Canvas? Room(string id) => Get("room-" + id);

    /// <summary>Full-resolution title/ending backdrop.</summary>
    public static Canvas? Title() => Get("title");

    /// <summary>Full-resolution inventory icon.</summary>
    public static Canvas? Item(string id) => Get("item-" + id);

    /// <summary>One frame of a character's sprite sheet.</summary>
    public static Canvas? Sprite(string actorId, int frame) => Get($"sprite-{actorId}-{frame}");
}

using Microsoft.Xna.Framework.Graphics;

namespace SanctumOfAshesII.Graphics;

/// <summary>
/// Loads optional realistic PNG/JPG textures for "Fancy" graphics mode from Assets/Fancy/.
/// Missing or unreadable files cleanly return null so the renderer falls back to
/// its built-in procedural textures without crashing.
/// </summary>
public static class FancyAssetLoader
{
    private static string? _resolvedDirectory;

    public static string? ResolveFancyDirectory()
    {
        if (_resolvedDirectory is not null)
        {
            return Directory.Exists(_resolvedDirectory) ? _resolvedDirectory : null;
        }

        string[] candidates =
        [
            Path.Combine(AppContext.BaseDirectory, "Assets", "Fancy"),
            Path.Combine(Directory.GetCurrentDirectory(), "Assets", "Fancy"),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Assets", "Fancy")),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Assets", "Fancy"))
        ];

        foreach (string dir in candidates)
        {
            if (Directory.Exists(dir))
            {
                _resolvedDirectory = dir;
                return dir;
            }
        }

        return null;
    }

    public static Texture2D? TryLoadTexture(GraphicsDevice device, string fileName)
    {
        string? dir = ResolveFancyDirectory();
        if (dir is null)
        {
            return null;
        }

        string baseName = Path.GetFileNameWithoutExtension(fileName);
        string[] candidateNames =
        [
            $"{baseName}.jpg",
            $"{baseName}.jpeg",
            fileName,
            $"{baseName}.png"
        ];

        foreach (string candidate in candidateNames)
        {
            string path = Path.Combine(dir, candidate);
            if (!File.Exists(path))
            {
                continue;
            }

            try
            {
                return Texture2D.FromFile(device, path);
            }
            catch
            {
                // Try next candidate or fall back to procedural texture
            }
        }

        return null;
    }
}

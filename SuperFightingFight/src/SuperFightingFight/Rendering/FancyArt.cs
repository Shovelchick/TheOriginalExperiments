using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SuperFightingFight.Core;

namespace SuperFightingFight.Rendering;

/// <summary>Stage-matched lighting and atmosphere settings applied in Fancy mode.</summary>
public readonly record struct StageLighting(
    Color FighterTint,
    Color RimColor,
    Vector2 ShadowDirection,
    float ShadowOpacity);

/// <summary>
/// File-based art for Fancy mode, read from <c>Assets/Fancy</c> beside the game.
/// Anything missing falls back to the procedural version.
/// </summary>
public sealed class FancyArt(GraphicsDevice device) : IDisposable
{
    // Wider than the screen so that the camera has room to pan.
    public const int BackdropWidth = 1600;
    public const int BackdropHeight = 720;

    private readonly Dictionary<StageTheme, Texture2D?> _backdrops = [];

    private readonly Dictionary<string, SpriteSet?> _fighters = [];

    private static string Folder => Path.Combine(AppContext.BaseDirectory, "Assets", "Fancy");

    /// <summary>Returns stage-matched lighting parameters so pre-rendered fighters sit naturally in the photograph.</summary>
    public static StageLighting Lighting(StageTheme theme) => theme switch
    {
        StageTheme.NeonHarbor => new(new(186, 178, 224), new(255, 92, 195), new(0.35f, 0.25f), 0.50f),
        StageTheme.MapleTemple => new(new(252, 228, 206), new(255, 176, 102), new(-0.45f, 0.28f), 0.42f),
        StageTheme.FrozenShrine => new(new(212, 228, 248), new(165, 220, 255), new(0.28f, 0.22f), 0.36f),
        StageTheme.MoonCathedral => new(new(138, 148, 196), new(190, 185, 240), new(-0.52f, 0.26f), 0.56f),
        _ => new(new(255, 238, 210), new(255, 220, 150), new(-0.40f, 0.30f), 0.46f),
    };

    /// <summary>The photographic backdrop for a stage, or null when there is no file for it.</summary>
    public Texture2D? Backdrop(StageTheme theme)
    {
        if (!_backdrops.TryGetValue(theme, out var texture))
        {
            var path = new[] { ".jpg", ".png" }
                .Select(extension => Path.Combine(Folder, "backgrounds", theme + extension))
                .FirstOrDefault(File.Exists);
            _backdrops[theme] = texture = path is null ? null : Project(path, theme);
        }

        return texture;
    }

    /// <summary>The rendered pictures of a fighter, or null when there are none.</summary>
    public SpriteSet? Fighter(string id)
    {
        if (!_fighters.TryGetValue(id, out var set))
        {
            _fighters[id] = set = SpriteSet.Load(device, Path.Combine(Folder, "sprites", id));
        }

        return set;
    }

    // Turns a 360-degree equirectangular panorama into a flat camera view with photographic grading.
    private Texture2D Project(string path, StageTheme theme)
    {
        using var stream = File.OpenRead(path);
        using var panorama = Texture2D.FromStream(device, stream);
        var width = panorama.Width;
        var height = panorama.Height;
        var source = new Color[width * height];
        panorama.GetData(source);

        const float HorizonY = 430;
        var focal = BackdropWidth / 2f / MathF.Tan(MathHelper.ToRadians(50));
        var pixels = new Color[BackdropWidth * BackdropHeight];
        Parallel.For(0, BackdropHeight, y =>
        {
            for (var x = 0; x < BackdropWidth; x++)
            {
                var dx = x + 0.5f - (BackdropWidth / 2f);
                var dy = HorizonY - (y + 0.5f);
                var longitude = MathF.Atan2(dx, focal);
                var latitude = MathF.Atan2(dy, MathF.Sqrt((dx * dx) + (focal * focal)));
                var u = ((longitude / MathF.Tau) + 0.5f) * width;
                var v = (0.5f - (latitude / MathF.PI)) * height;
                pixels[(y * BackdropWidth) + x] = Sample(source, width, height, u - 0.5f, v - 0.5f);
            }
        });

        // Subtle lens bokeh on the background so the fighters separate cleanly like a shallow-DoF photograph.
        SoftenDepth(pixels);

        if (theme == StageTheme.MoonCathedral)
        {
            Moonlight(pixels);
        }

        Grade(pixels, theme);

        var texture = new Texture2D(device, BackdropWidth, BackdropHeight);
        texture.SetData(pixels);
        return texture;
    }

    // Applies a gentle two-pass separable blur weighted toward the upper background, preserving foreground detail.
    private static void SoftenDepth(Color[] pixels)
    {
        var temp = new Vector3[pixels.Length];
        Parallel.For(0, BackdropHeight, y =>
        {
            var amount = MathHelper.Clamp((560f - y) / 420f, 0.1f, 0.72f);
            var row = y * BackdropWidth;
            for (var x = 0; x < BackdropWidth; x++)
            {
                var left = pixels[row + Math.Max(0, x - 2)].ToVector3();
                var mid = pixels[row + x].ToVector3();
                var right = pixels[row + Math.Min(BackdropWidth - 1, x + 2)].ToVector3();
                var blurred = (left * 0.25f) + (mid * 0.5f) + (right * 0.25f);
                temp[row + x] = Vector3.Lerp(mid, blurred, amount);
            }
        });

        Parallel.For(0, BackdropHeight, y =>
        {
            var amount = MathHelper.Clamp((560f - y) / 420f, 0.1f, 0.72f);
            var y0 = Math.Max(0, y - 2) * BackdropWidth;
            var y1 = y * BackdropWidth;
            var y2 = Math.Min(BackdropHeight - 1, y + 2) * BackdropWidth;
            for (var x = 0; x < BackdropWidth; x++)
            {
                var blurred = (temp[y0 + x] * 0.25f) + (temp[y1 + x] * 0.5f) + (temp[y2 + x] * 0.25f);
                pixels[y1 + x] = new Color(Vector3.Lerp(temp[y1 + x], blurred, amount));
            }
        });
    }

    // Regrades a daytime photograph as a moonlit night with a soft atmospheric moon glow.
    private static void Moonlight(Color[] pixels)
    {
        var moon = new Vector2(1180, 128);
        Parallel.For(0, BackdropHeight, y =>
        {
            var height = MathHelper.Clamp((440f - y) / 440f, 0, 1);
            var skyFade = 1f - (0.58f * height);
            for (var x = 0; x < BackdropWidth; x++)
            {
                var i = (y * BackdropWidth) + x;
                var c = pixels[i].ToVector3();
                var luma = Vector3.Dot(c, new Vector3(0.2126f, 0.7152f, 0.0722f));
                var night = Vector3.Lerp(c, new Vector3(luma), 0.65f) * new Vector3(0.28f, 0.34f, 0.62f) * skyFade;
                // Cool fog lift near the horizon so silhouettes stay readable.
                var mist = MathF.Pow(1f - MathF.Abs((y - 430f) / 430f), 3f) * 0.08f;
                night += new Vector3(0.18f, 0.22f, 0.38f) * mist;

                var dist = Vector2.Distance(new Vector2(x, y), moon);
                var wideGlow = MathF.Pow(MathHelper.Clamp(1f - (dist / 320f), 0, 1), 2.8f) * 0.36f;
                var innerGlow = MathF.Pow(MathHelper.Clamp(1f - (dist / 95f), 0, 1), 2.2f) * 0.48f;
                night += new Vector3(0.56f, 0.64f, 0.88f) * (wideGlow + innerGlow);

                // Soft-edged moon disc with subtle surface mottling.
                var edge = MathHelper.Clamp((40f - dist) / 4.5f, 0, 1);
                if (edge > 0)
                {
                    var mottle = 0.88f + (0.12f * MathF.Sin(x * 0.17f) * MathF.Cos(y * 0.13f));
                    var moonColor = new Vector3(0.92f, 0.94f, 1.0f) * mottle;
                    night = Vector3.Lerp(night, moonColor, edge * 0.92f);
                }

                pixels[i] = new Color(night);
            }
        });
    }

    // Applies per-stage filmic exposure, gentle S-curve contrast, aerial perspective, and lens vignette.
    private static void Grade(Color[] pixels, StageTheme theme)
    {
        var (tint, exposure, saturation, contrast, vignette) = theme switch
        {
            StageTheme.NeonHarbor => (new Vector3(0.94f, 0.90f, 1.08f), 0.90f, 1.12f, 1.10f, 0.36f),
            StageTheme.MapleTemple => (new Vector3(1.06f, 0.98f, 0.90f), 0.96f, 1.08f, 1.06f, 0.28f),
            StageTheme.FrozenShrine => (new Vector3(0.93f, 0.99f, 1.08f), 0.96f, 0.94f, 1.05f, 0.26f),
            StageTheme.MoonCathedral => (new Vector3(0.96f, 0.98f, 1.06f), 1.00f, 0.96f, 1.12f, 0.42f),
            _ => (new Vector3(1.06f, 1.00f, 0.90f), 0.94f, 1.05f, 1.06f, 0.26f),
        };

        var halfW = BackdropWidth * 0.5f;
        var halfH = BackdropHeight * 0.5f;
        Parallel.For(0, BackdropHeight, y =>
        {
            var ny = (y - halfH) / halfH;
            for (var x = 0; x < BackdropWidth; x++)
            {
                var i = (y * BackdropWidth) + x;
                var c = pixels[i].ToVector3() * exposure;
                var luma = Vector3.Dot(c, new Vector3(0.2126f, 0.7152f, 0.0722f));
                c = Vector3.Lerp(new Vector3(luma), c, saturation) * tint;

                // Soft filmic contrast curve around mid-grey.
                c = new Vector3(
                    MathHelper.Clamp(((c.X - 0.5f) * contrast) + 0.5f, 0, 1),
                    MathHelper.Clamp(((c.Y - 0.5f) * contrast) + 0.5f, 0, 1),
                    MathHelper.Clamp(((c.Z - 0.5f) * contrast) + 0.5f, 0, 1));

                // Gentle optical vignette to anchor the fighters toward the frame centre.
                var nx = (x - halfW) / halfW;
                var radial = MathHelper.Clamp((nx * nx * 0.75f) + (ny * ny * 0.65f), 0, 1.5f);
                var vFactor = 1f - (vignette * MathF.Pow(radial, 1.8f) * 0.65f);
                pixels[i] = new Color(c * Math.Max(0.45f, vFactor));
            }
        });
    }

    private static Color Sample(Color[] source, int width, int height, float u, float v)
    {
        var x = (int)MathF.Floor(u);
        var y = (int)MathF.Floor(v);
        Color At(int px, int py) => source[(Math.Clamp(py, 0, height - 1) * width) + (((px % width) + width) % width)];
        var top = Color.Lerp(At(x, y), At(x + 1, y), u - x);
        var bottom = Color.Lerp(At(x, y + 1), At(x + 1, y + 1), u - x);
        return Color.Lerp(top, bottom, v - y);
    }

    public void Dispose()
    {
        foreach (var texture in _backdrops.Values)
        {
            texture?.Dispose();
        }

        foreach (var set in _fighters.Values)
        {
            set?.Dispose();
        }
    }
}

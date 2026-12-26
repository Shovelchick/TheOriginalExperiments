// 261206_code
// 261206_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheVampireAndHisDog.Data;

namespace TheVampireAndHisDog.Scenes;

/// <summary>Composites a stable subset of lit windows and lanterns onto the unlit town.</summary>
internal sealed class TownLights : IDisposable
{
    private readonly Texture2D _unlit;
    private readonly Texture2D _lit;
    private readonly Texture2D _glow;
    private readonly Texture2D _flame;
    private readonly Texture2D _roofPixel;
    private readonly (ButtonBox Bounds, Texture2D Texture)[] _snowPatches;
    private static readonly Color[] RoofBulbColors =
        [new(255, 91, 79), new(110, 251, 139), new(255, 212, 104), new(114, 193, 255)];
    private readonly TownLantern[] _lanterns;
    private readonly (Rectangle Area, Texture2D Texture)[] _lights;
    private readonly int[] _order;
    private readonly int[] _circuits;
    private readonly TownLanternArt? _lanternArt;
    private readonly Texture2D? _unlitHearth;
    private readonly int? _hearthArea;
    private int _activeCount;

    /// <summary>Prepares feathered patches from the lit artwork.</summary>
    /// <param name="unlit">The unlit background.</param>
    /// <param name="lit">The lit background with matching dimensions.</param>
    /// <param name="areas">The light bounds in artwork pixels.</param>
    /// <param name="lanterns">Door lantern centers tied to their light areas.</param>
    /// <param name="hearthArea">The area reserved for the chimney-controlled hearth.</param>
    /// <param name="snowPatches">The positions and sizes of winter snow on the cobblestones.</param>
    public TownLights(Texture2D unlit, Texture2D lit, ButtonBox[] areas, TownLantern[] lanterns, int? hearthArea,
        ButtonBox[] snowPatches)
    {
        _unlit = unlit;
        _lit = lit;
        _lanterns = lanterns;
        _hearthArea = hearthArea;
        if (unlit.Bounds != lit.Bounds)
            throw new InvalidDataException("Game/Town/Town.json: lit and unlit artwork must have the same dimensions.");

        Rectangle[] bounds = [.. areas.Select(area => area.Bounds)];
        if (bounds.Any(area => area.Width <= 0 || area.Height <= 0 || !lit.Bounds.Contains(area)))
            throw new InvalidDataException("Game/Town/Town.json: every light area must fit within the artwork.");

        var pixels = new Color[lit.Width * lit.Height];
        lit.GetData(pixels);
        _glow = CreateGlow(unlit, pixels);
        const int flameSize = 32;
        _flame = new Texture2D(lit.GraphicsDevice, flameSize, flameSize);
        var flame = new Color[flameSize * flameSize];
        for (int i = 0; i < flame.Length; i++)
        {
            float x = (i % flameSize + 0.5f) * 2 / flameSize - 1;
            float y = (i / flameSize + 0.5f) * 2 / flameSize - 1;
            float haze = MathF.Max(0, 1 - MathF.Sqrt(x * x + y * y));
            flame[i] = new Color(255, 167, 66) * (haze * haze);
        }
        _flame.SetData(flame);
        _roofPixel = new Texture2D(lit.GraphicsDevice, 1, 1);
        _roofPixel.SetData([Color.White]);
        _snowPatches = new (ButtonBox, Texture2D)[snowPatches.Length];
        for (int i = 0; i < snowPatches.Length; i++)
            _snowPatches[i] = (snowPatches[i], CreateSnowPatch(lit.GraphicsDevice, i));
        _lights = new (Rectangle, Texture2D)[bounds.Length];
        for (int i = 0; i < bounds.Length; i++)
            _lights[i] = (bounds[i], CreateLightPatch(lit, pixels, bounds[i]));

        if (_hearthArea is int hearth)
        {
            unlit.GetData(pixels);
            _unlitHearth = CreateLightPatch(unlit, pixels, bounds[hearth]);
        }

        _circuits = Enumerable.Range(0, _lights.Length).ToArray();
        foreach (TownLantern lantern in lanterns)
        {
            if (lantern.LightArea < 0 || lantern.LightArea >= _circuits.Length ||
                lantern.LinkedLightArea is int linked && (linked < 0 || linked >= _circuits.Length || linked == _hearthArea))
                throw new InvalidDataException("Game/Town/Town.json: lanterns must reference valid light areas.");

            _circuits[lantern.LightArea] = lantern.LinkedLightArea ?? lantern.LightArea;
        }

        if (lanterns.Any(lantern => lantern.ChangesStyle))
            _lanternArt = new TownLanternArt(lit.GraphicsDevice);

        _order = [.. Enumerable.Range(0, _lights.Length)
            .Where(index => index != _hearthArea && _circuits[index] == index)];
        Reselect();
    }

    /// <summary>Creates a light region with soft edges for compositing over the alternate artwork.</summary>
    /// <param name="art">The source texture.</param>
    /// <param name="pixels">All source pixels in row order.</param>
    /// <param name="area">The area to extract.</param>
    /// <returns>The feathered patch.</returns>
    private static Texture2D CreateLightPatch(Texture2D art, Color[] pixels, Rectangle area)
    {
        var patch = new Color[area.Width * area.Height];
        for (int y = 0; y < area.Height; y++)
        {
            for (int x = 0; x < area.Width; x++)
            {
                float dx = MathF.Abs((x + 0.5f) * 2 / area.Width - 1);
                float dy = MathF.Abs((y + 0.5f) * 2 / area.Height - 1);
                float edge = MathHelper.Clamp((1 - MathF.Max(dx, dy)) * 4, 0, 1);
                patch[y * area.Width + x] = pixels[(area.Y + y) * art.Width + area.X + x] *
                    MathHelper.SmoothStep(0, 1, edge);
            }
        }

        var texture = new Texture2D(art.GraphicsDevice, area.Width, area.Height);
        texture.SetData(patch);
        return texture;
    }

    /// <summary>Isolates the warm light and spill added in the lit version of the painting.</summary>
    /// <param name="unlit">The unlit artwork.</param>
    /// <param name="litPixels">The matching lit artwork pixels.</param>
    /// <returns>The additive light texture.</returns>
    private static Texture2D CreateGlow(Texture2D unlit, Color[] litPixels)
    {
        var glow = new Color[litPixels.Length];
        unlit.GetData(glow);
        for (int i = 0; i < glow.Length; i++)
        {
            Color on = litPixels[i];
            Color off = glow[i];
            float addedRed = on.R - off.R;
            float addedGreen = on.G - off.G;
            // Require a warmer pixel as well as a brighter one, so repainting differences stay dark.
            float warmth = (on.R - on.B) - (off.R - off.B);
            float filter = MathHelper.Clamp((warmth - 12) / 44, 0, 1) *
                MathHelper.Clamp((addedRed - 12) / 32, 0, 1);
            glow[i] = new Color(MathHelper.Clamp(addedRed * 1.45f * filter / 255, 0, 1),
                MathHelper.Clamp(Math.Max(addedGreen, addedRed * 0.52f) * 1.34f * filter / 255, 0, 1),
                MathHelper.Clamp(addedRed * 0.28f * filter / 255, 0, 1));
        }

        var texture = new Texture2D(unlit.GraphicsDevice, unlit.Width, unlit.Height);
        texture.SetData(glow);
        return texture;
    }

    /// <summary>Draws the night glow and animated light from active door lanterns.</summary>
    /// <param name="sprites">The town sprite batch, closed on entry.</param>
    /// <param name="destination">The displayed bounds of the full town.</param>
    /// <param name="lighting">The current time-of-day settings.</param>
    /// <param name="seconds">Elapsed animation time.</param>
    /// <param name="hearthBurning">Whether to include the hearth's glow.</param>
    /// <param name="alternateSeason">Whether the backdrop has no baked-in light.</param>
    public void DrawGlow(SpriteBatch sprites, Rectangle destination, TownLighting lighting, double seconds, bool hearthBurning,
        bool alternateSeason = false)
    {
        if (lighting.Lights == TownLightMode.Off)
            return;

        sprites.Begin(blendState: BlendState.Additive, samplerState: SamplerState.LinearClamp);
        var scale = new Vector2(destination.Width / (float)_lit.Width, destination.Height / (float)_lit.Height);
        if (alternateSeason)
        {
            for (int i = 0; i < _lights.Length; i++)
            {
                if (i == _hearthArea ? hearthBurning : IsOn(i, lighting.Lights))
                    DrawGlowRegion(_lights[i].Area);
            }
        }
        else if (lighting.BoostLights && lighting.Lights == TownLightMode.All)
        {
            if (!hearthBurning && _hearthArea is int hearth)
            {
                Rectangle blocked = _lights[hearth].Area;
                DrawGlowRegion(new Rectangle(0, 0, _lit.Width, blocked.Top));
                DrawGlowRegion(new Rectangle(0, blocked.Bottom, _lit.Width, _lit.Height - blocked.Bottom));
                DrawGlowRegion(new Rectangle(0, blocked.Top, blocked.Left, blocked.Height));
                DrawGlowRegion(new Rectangle(blocked.Right, blocked.Top, _lit.Width - blocked.Right, blocked.Height));
            }
            else
            {
                sprites.Draw(_glow, destination, Color.White);
            }
        }
        var center = new Vector2(_flame.Width / 2f);
        foreach (TownLantern lantern in _lanterns)
        {
            if (!IsOn(lantern.LightArea, lighting.Lights))
                continue;

            double phase = seconds + lantern.X * 0.19;
            float flicker = (float)(0.62 + 0.23 * Math.Sin(phase * 8) + 0.13 * Math.Sin(phase * 15.3));
            Vector2 point = destination.Location.ToVector2() + new Vector2(lantern.X, lantern.Y) * scale;
            sprites.Draw(_flame, point, null, new Color(1f, 1f, 1f, flicker), 0, center,
                scale * 1.60f, SpriteEffects.None, 0);
        }
        sprites.End();

        void DrawGlowRegion(Rectangle region)
        {
            if (region.Width > 0 && region.Height > 0)
                sprites.Draw(_glow, destination.Location.ToVector2() + region.Location.ToVector2() * scale,
                    region, Color.White, 0, Vector2.Zero, scale, SpriteEffects.None, 0);
        }
    }

    /// <summary>Creates a broken-edged dusting of snow with gaps for the cobblestone underneath.</summary>
    /// <param name="device">The graphics device that owns the texture.</param>
    /// <param name="index">The patch index, which keeps the shape stable across visits.</param>
    /// <returns>The snow texture for this location.</returns>
    private static Texture2D CreateSnowPatch(GraphicsDevice device, int index)
    {
        const int width = 96;
        const int height = 40;
        var pixels = new Color[width * height];
        var random = new Random(871 + index);
        var banks = new (Vector2 Center, Vector2 Radius)[2 + index % 4];
        for (int i = 0; i < banks.Length; i++)
        {
            float x = MathHelper.Lerp(25, 71, i / (float)(banks.Length - 1));
            var center = new Vector2(x, random.Next(13, 28));
            var radius = new Vector2(random.Next(11, 25), random.Next(6, 13));
            banks[i] = (center, radius);
        }

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                var point = new Vector2(x, y);
                float coverage = 0;
                foreach (var (center, radius) in banks)
                    coverage = MathF.Max(coverage, 1 - ((point - center) / radius).Length());

                float grain = random.NextSingle();
                float edge = MathF.Sin(x * 0.47f + y * 0.31f + index) * 0.065f +
                    MathF.Sin(y * 1.12f - x * 0.24f - index * 2) * 0.055f;
                float opacity = Math.Clamp((coverage + edge + grain * 0.12f - 0.11f) * 2.1f, 0, 0.92f);
                Color snow = Color.Lerp(new Color(170, 185, 193), new Color(241, 244, 240), grain);
                pixels[y * width + x] = snow * opacity;
            }
        }

        var texture = new Texture2D(device, width, height);
        texture.SetData(pixels);
        return texture;
    }

    /// <summary>Draws stationary winter snow patches over the cobblestones.</summary>
    /// <param name="sprites">The open town sprite batch.</param>
    /// <param name="destination">The fitted backdrop bounds.</param>
    /// <param name="tint">The current town lighting tint.</param>
    public void DrawSnowPatches(SpriteBatch sprites, Rectangle destination, Color tint)
    {
        var scale = new Vector2(destination.Width / (float)_lit.Width, destination.Height / (float)_lit.Height);
        Vector2 origin = destination.Location.ToVector2();
        foreach (var (bounds, texture) in _snowPatches)
        {
            var size = new Vector2(bounds.Width / (float)texture.Width, bounds.Height / (float)texture.Height);
            sprites.Draw(texture, origin + bounds.Bounds.Location.ToVector2() * scale, null, tint, 0,
                Vector2.Zero, size * scale, SpriteEffects.None, 0);
        }
    }

    /// <summary>Draws colored winter bulbs below the eaves.</summary>
    /// <param name="sprites">The open town sprite batch.</param>
    /// <param name="destination">The fitted backdrop bounds.</param>
    /// <param name="paths">The eave paths in artwork pixels.</param>
    /// <param name="seconds">The elapsed animation time.</param>
    /// <param name="tint">The current scene tint for the cables.</param>
    /// <param name="bulbScale">Multiplier for the bulb and its glow.</param>
    /// <param name="flickerSeconds">Base interval between flickers.</param>
    public void DrawRoofLights(SpriteBatch sprites, Rectangle destination, TownRoofPoint[][] paths, double seconds,
        Color tint, float bulbScale, double flickerSeconds)
    {
        var scale = new Vector2(destination.Width / (float)_lit.Width, destination.Height / (float)_lit.Height);
        Vector2 origin = destination.Location.ToVector2();
        int bulb = 0;
        foreach (TownRoofPoint[] path in paths)
        {
            for (int edge = 1; edge < path.Length; edge++)
            {
                var start = new Vector2(path[edge - 1].X, path[edge - 1].Y);
                var end = new Vector2(path[edge].X, path[edge].Y);
                Vector2 delta = (end - start) * scale;
                sprites.Draw(_roofPixel, origin + start * scale, null, Color.Lerp(Color.Black, tint, 0.17f),
                    MathF.Atan2(delta.Y, delta.X), Vector2.Zero, new Vector2(delta.Length(), Math.Max(0.7f, scale.Y)),
                    SpriteEffects.None, 0);

                int count = Math.Max(1, (int)(Vector2.Distance(start, end) / 11));
                for (int i = 0; i < count; i++, bulb++)
                {
                    Vector2 point = origin + (Vector2.Lerp(start, end, (i + 0.5f) / count) + new Vector2(0, 4)) * scale;
                    double interval = Math.Max(1, flickerSeconds) + bulb % 7;
                    double phase = (seconds + bulb * 2.39) % interval;
                    float flicker = 1f - 0.55f * MathF.Sin(MathHelper.Pi * (float)Math.Min(1, phase / 0.32));
                    Color color = RoofBulbColors[bulb % RoofBulbColors.Length];
                    sprites.Draw(_roofPixel, point, null, color * (flicker * 0.22f), 0, new Vector2(0.5f),
                        scale * bulbScale * new Vector2(6, 7), SpriteEffects.None, 0);
                    sprites.Draw(_roofPixel, point, null, Color.Lerp(color, Color.White, 0.35f) * flicker,
                        0, new Vector2(0.5f), scale * bulbScale * new Vector2(2.8f, 4), SpriteEffects.None, 0);
                }
            }
        }
    }

    /// <summary>Picks a new set of lights when Dawn or Twilight begins.</summary>
    public void Reselect()
    {
        Random.Shared.Shuffle(_order);
        int minimum = _order.Length > 0 ? Math.Max(1, _order.Length / 3) : 0;
        int maximum = Math.Max(minimum, Math.Min(_order.Length - 1, _order.Length * 2 / 3));
        _activeCount = Random.Shared.Next(minimum, maximum + 1);
    }

    /// <summary>Draws the town background and the lights selected for the current time.</summary>
    /// <param name="sprites">The active town sprite batch.</param>
    /// <param name="destination">The displayed bounds of the full town.</param>
    /// <param name="lighting">The current time-of-day settings.</param>
    /// <param name="hearthBurning">Whether the hearth's chimney is smoking.</param>
    /// <param name="seasonArt">An alternate backdrop without baked-in lighting.</param>
    public void Draw(SpriteBatch sprites, Rectangle destination, TownLighting lighting, bool hearthBurning,
        Texture2D? seasonArt = null)
    {
        bool all = lighting.Lights == TownLightMode.All;
        sprites.Draw(seasonArt ?? (all ? _lit : _unlit), destination, lighting.Tint);
        var scale = new Vector2(destination.Width / (float)_lit.Width, destination.Height / (float)_lit.Height);
        Vector2 origin = destination.Location.ToVector2();
        if (seasonArt is null && lighting.Lights == TownLightMode.Some)
        {
            for (int i = 0; i < _lights.Length; i++)
            {
                if (IsOn(i, lighting.Lights))
                {
                    var (area, texture) = _lights[i];
                    Patch(area, texture);
                }
            }
        }

        if (_lanternArt is { } art)
        {
            foreach (TownLantern lantern in _lanterns)
            {
                if (lantern.ChangesStyle)
                {
                    Vector2 position = origin + new Vector2(lantern.X, lantern.Y) * scale;
                    art.Draw(sprites, position, scale, lighting, IsOn(lantern.LightArea, lighting.Lights));
                }
            }
        }

        if (seasonArt is null && _hearthArea is int hearth && hearthBurning != all)
        {
            var (area, lit) = _lights[hearth];
            Patch(area, hearthBurning ? lit : _unlitHearth!);
        }

        void Patch(Rectangle area, Texture2D texture) =>
            sprites.Draw(texture, origin + area.Location.ToVector2() * scale, null, lighting.Tint, 0,
                Vector2.Zero, scale, SpriteEffects.None, 0);
    }

    /// <summary>Checks the shared circuit so linked door lanterns always switch together.</summary>
    /// <param name="area">The light area index.</param>
    /// <param name="mode">The current town light mode.</param>
    /// <returns>Whether the light is on.</returns>
    private bool IsOn(int area, TownLightMode mode) => mode == TownLightMode.All ||
        mode == TownLightMode.Some && _order.AsSpan(0, _activeCount).Contains(_circuits[area]);

    /// <inheritdoc/>
    public void Dispose()
    {
        _lanternArt?.Dispose();
        _unlitHearth?.Dispose();
        foreach (var (_, texture) in _snowPatches)
            texture.Dispose();
        _roofPixel.Dispose();
        _flame.Dispose();
        _glow.Dispose();
        foreach (var (_, texture) in _lights)
            texture.Dispose();
    }
}

// 261206_code
// 261206_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using TheVampireAndHisDog.Data;

namespace TheVampireAndHisDog.Scenes;

/// <summary>Shows the starting town with its artwork fitted to the current window.</summary>
internal sealed class TownScene : IScene
{
    private readonly GraphicsDevice _device;
    private readonly Texture2D _art;
    private readonly GameData _data;
    private readonly Func<IScene> _enterDungeon;
    private Texture2D? _seasonArt;
    private int _seasonIndex = -1;
    private TownSeason _season = TownSeason.Summer;
    private readonly SpriteBatch _sprites;
    private readonly TownSettings _settings;
    private readonly UiFont _font;
    private readonly RoundedShapes _tooltipShapes;
    private Point _pointer;
    private readonly Texture2D? _debugChimneyGlow;
    private readonly WeatherOverlay _weatherOverlay;
    private TownFoliage? _foliage;
    private readonly TownSigns? _signs;
    private readonly TownLights? _lights;
    private readonly TownAtmosphere _atmosphere;
    private readonly TownBell _bell = new(DateTimeOffset.Now);
    private readonly SoundEffectInstance?[] _chimes;
    private int _chimeVoice;
    private readonly SoundEffectInstance? _wind;
    private readonly SoundEffectInstance? _rain;
    private readonly SoundEffectInstance? _thunder;
    private readonly SoundEffectInstance?[] _timeAmbience;
    private WeatherKind _weather;
    private int _sceneIndex;

    /// <summary>Loads the town artwork from AppData.</summary>
    /// <param name="device">The graphics device used to draw the town.</param>
    /// <param name="data">The loader that owns the town texture.</param>
    /// <param name="enterDungeon">Makes the screen that clicking the well leads to.</param>
    public TownScene(GraphicsDevice device, GameData data, Func<IScene> enterDungeon)
    {
        _device = device;
        _data = data;
        _enterDungeon = enterDungeon;
        const string settingsFile = "Game/Town/Town.json";
        _settings = data.Load<TownSettings>(settingsFile).Validate(settingsFile);
        _art = data.LoadTexture(device, _settings.Art);
        if (_settings.LitArt is { } litArt && _settings.LightAreas is { Length: > 1 } lightAreas)
            _lights = new TownLights(_art, data.LoadTexture(device, litArt), lightAreas,
                _settings.Lanterns ?? [], _settings.Hearth?.LightArea, _settings.WinterSnowPatches ?? []);
        _font = new UiFont(device, data, "Game/Fonts/UiFont.json");
        _tooltipShapes = new RoundedShapes(device);
        if (data.DebugMode)
            _debugChimneyGlow = CreateChimneyGlow(device);
        _sprites = new SpriteBatch(device);
        _weatherOverlay = new WeatherOverlay(device);
        _atmosphere = new TownAtmosphere(_art, _settings.Chimneys ?? [], _settings.Bell, _settings.WellMist);
        _atmosphere.Enter(_settings.Scenes[_sceneIndex], _season);
        _chimes = [CreateAmbience(data, _settings.BellSound, 0.74f, looped: false),
            CreateAmbience(data, _settings.BellSound, 0.74f, looped: false)];
        if (_settings.WindTrees is { Length: > 0 } trees)
            _foliage = new TownFoliage(_art, trees);
        if (_settings.Signs is { Length: > 0 } signs)
            _signs = new TownSigns(device, signs);
        _wind = CreateAmbience(data, _settings.WindSound, 0.64f);
        _rain = CreateAmbience(data, _settings.RainSound, 0.72f);
        _thunder = CreateAmbience(data, _settings.ThunderSound, 0.82f, looped: false);
        _timeAmbience = [.. _settings.Scenes.Select(scene => CreateAmbience(data, scene.Ambience, 0.55f))];
    }

    /// <summary>Creates a scene-owned playback instance for an optional weather asset.</summary>
    /// <param name="data">The sound asset loader.</param>
    /// <param name="path">The optional AppData path.</param>
    /// <param name="volume">The loop volume.</param>
    /// <param name="looped">Whether the sound repeats.</param>
    /// <returns>The playback instance, if audio is available.</returns>
    private static SoundEffectInstance? CreateAmbience(GameData data, string? path, float volume, bool looped = true)
    {
        if (path is null || data.LoadSound(path) is not { } sound)
            return null;

        SoundEffectInstance loop = sound.CreateInstance();
        loop.IsLooped = looped;
        loop.Volume = volume;
        return loop;
    }

    /// <inheritdoc/>
    public bool ResizableWindow => true;

    /// <inheritdoc/>
    public bool FreeWindow => true;

    /// <inheritdoc/>
    public IScene Update(TimeSpan elapsed, SceneInput input)
    {
        _pointer = input.Pointer;
        if (input.Clicked && _settings.Well is { } well && ArtworkPoint(_pointer) is { } clicked
            && well.Bounds.Contains(clicked))
            return _enterDungeon();

        if (_debugChimneyGlow is not null && input.Clicked && ArtworkPoint(_pointer) is { } point)
        {
            if (_settings.DebugChimney.Bounds.Contains(point))
            {
                _sceneIndex = (_sceneIndex + 1) % _settings.Scenes.Length;
                _atmosphere.Enter(_settings.Scenes[_sceneIndex], _season);
                _bell.ResetPeriod();
                if (_settings.Scenes[_sceneIndex].Lights == TownLightMode.Some)
                    _lights?.Reselect();
            }
            else if (_settings.DebugSeasonChimney?.Bounds.Contains(point) == true &&
                _settings.Seasons is { Length: > 0 } seasons)
            {
                CycleSeason(seasons);
            }
            else if (_settings.DebugWeatherChimney?.Bounds.Contains(point) == true)
            {
                _weather = _weather switch
                {
                    WeatherKind.Sunny => WeatherKind.Windy,
                    WeatherKind.Windy => _season == TownSeason.Winter ? WeatherKind.Snow : WeatherKind.Rainy,
                    WeatherKind.Rainy => WeatherKind.Thunderstorm,
                    WeatherKind.Snow => WeatherKind.Blizzard,
                    WeatherKind.Thunderstorm or WeatherKind.Blizzard => WeatherKind.None,
                    _ => WeatherKind.Sunny
                };
            }
        }

        _atmosphere.Update(elapsed);
        foreach (SoundEffectInstance? chime in _chimes)
        {
            if (chime?.State == SoundState.Paused)
                chime.Resume();
        }
        if (_bell.Update(elapsed, periodicEnabled: _settings.Scenes[_sceneIndex].Chimes, localNow: DateTimeOffset.Now))
        {
            SoundEffectInstance? chime = _chimes[_chimeVoice];
            _chimeVoice = (_chimeVoice + 1) % _chimes.Length;
            if (chime?.State != SoundState.Stopped)
                chime?.Stop();
            chime?.Play();
        }

        bool storm = _weather == WeatherKind.Thunderstorm;
        bool thunderDue = _weatherOverlay.Update(elapsed, _weather);
        UpdateAmbience(_wind, _weather is WeatherKind.Windy or WeatherKind.Blizzard || storm);
        UpdateAmbience(_rain, _weather == WeatherKind.Rainy || storm);
        for (int i = 0; i < _timeAmbience.Length; i++)
            UpdateAmbience(_timeAmbience[i], i == _sceneIndex && _season != TownSeason.Winter);
        if (_thunder is { } thunder)
        {
            if (!storm && thunder.State != SoundState.Stopped)
                thunder.Stop();
            else if (thunderDue)
                thunder.Play();
            else if (storm && thunder.State == SoundState.Paused)
                thunder.Resume();
        }
        return this;
    }

    /// <summary>Moves to the next backdrop and translates precipitation to the new season.</summary>
    /// <param name="seasons">Configured seasonal backdrops after Summer.</param>
    private void CycleSeason(TownSeasonArt[] seasons)
    {
        int next = _seasonIndex + 1 == seasons.Length ? -1 : _seasonIndex + 1;
        TownSeasonArt? season = next < 0 ? null : seasons[next];
        Texture2D? art = season is null ? null : _data.LoadTexture(_device, season.Art);
        if (art is not null && art.Bounds != _art.Bounds)
            throw new InvalidDataException($"{season!.Art} must match the dimensions of {_settings.Art}.");

        TownFoliage? foliage = _settings.WindTrees is { Length: > 0 } trees
            ? new TownFoliage(art ?? _art, trees) : null;
        _foliage?.Dispose();
        _foliage = foliage;
        _seasonIndex = next;
        _season = season?.Season ?? TownSeason.Summer;
        _seasonArt = art;
        _atmosphere.Enter(_settings.Scenes[_sceneIndex], _season);
        _weather = (_season == TownSeason.Winter, _weather) switch
        {
            (true, WeatherKind.Rainy) => WeatherKind.Snow,
            (true, WeatherKind.Thunderstorm) => WeatherKind.Blizzard,
            (false, WeatherKind.Snow) => WeatherKind.Rainy,
            (false, WeatherKind.Blizzard) => WeatherKind.Thunderstorm,
            _ => _weather
        };
    }

    /// <summary>Plays or stops an ambience loop according to the current weather.</summary>
    /// <param name="loop">The optional loop to update.</param>
    /// <param name="active">Whether its weather is active.</param>
    private static void UpdateAmbience(SoundEffectInstance? loop, bool active)
    {
        if (loop is null)
            return;

        if (!active && loop.State != SoundState.Stopped)
            loop.Stop();
        else if (active && loop.State == SoundState.Paused)
            loop.Resume();
        else if (active && loop.State == SoundState.Stopped)
            loop.Play();
    }

    /// <inheritdoc/>
    public void Pause()
    {
        if (_wind?.State == SoundState.Playing)
            _wind.Pause();
        if (_rain?.State == SoundState.Playing)
            _rain.Pause();
        foreach (SoundEffectInstance? chime in _chimes)
        {
            if (chime?.State == SoundState.Playing)
                chime.Pause();
        }
        if (_thunder?.State == SoundState.Playing)
            _thunder.Pause();
        if (_timeAmbience[_sceneIndex] is { State: SoundState.Playing } ambience)
            ambience.Pause();
    }

    /// <summary>Maps the pointer into artwork pixels using the same fit as the drawing pass.</summary>
    /// <param name="pointer">The mouse position in the window.</param>
    /// <returns>The artwork pixel, or no point when the pointer is outside the image.</returns>
    private Point? ArtworkPoint(Point pointer)
    {
        Viewport view = _device.Viewport;
        Rectangle image = ImageBounds(view);
        Point local = pointer - new Point(view.X, view.Y);
        if (!image.Contains(local))
            return null;

        int x = (int)((long)(local.X - image.X) * _art.Width / image.Width);
        int y = (int)((long)(local.Y - image.Y) * _art.Height / image.Height);
        return new Point(x, y);
    }

    /// <summary>Fits the town image inside the viewport at its original aspect ratio.</summary>
    /// <param name="view">The current viewport.</param>
    /// <returns>The centered image rectangle relative to the viewport.</returns>
    private Rectangle ImageBounds(Viewport view)
    {
        Point size = WindowShape.LargestFit(view.Width, view.Height, (double)_art.Width / _art.Height);
        return new Rectangle((view.Width - size.X) / 2, (view.Height - size.Y) / 2, size.X, size.Y);
    }

    /// <inheritdoc/>
    public void Draw()
    {
        Viewport view = _device.Viewport;
        if (view.Width <= 0 || view.Height <= 0)
            return;

        _device.Clear(Color.Black);
        _sprites.Begin(samplerState: SamplerState.LinearClamp);
        TownLighting lighting = _settings.Scenes[_sceneIndex];
        Rectangle area = ImageBounds(view);
        bool hearthBurning = _settings.Hearth is { } hearth && _atmosphere.IsSmoking(hearth.Chimney);
        if (_lights is { } lights)
            lights.Draw(_sprites, area, lighting, hearthBurning, _seasonArt);
        else
            _sprites.Draw(_seasonArt ?? _art, area, lighting.Tint);
        if (_weather is WeatherKind.Windy or WeatherKind.Thunderstorm or WeatherKind.Blizzard)
            _foliage?.Draw(_sprites, area, _art.Bounds.Size, _weatherOverlay.Seconds, lighting.Tint);
        _sprites.End();

        _signs?.Draw(_sprites, area, _art.Bounds.Size);
        if (_season == TownSeason.Winter)
        {
            _sprites.Begin(samplerState: SamplerState.LinearClamp);
            _lights?.DrawSnowPatches(_sprites, area, lighting.Tint);
            if (_settings.WinterRoofLights is { } roofLights)
                _lights?.DrawRoofLights(_sprites, area, roofLights, _weatherOverlay.Seconds, lighting.Tint,
                    _settings.WinterBulbScale, _settings.WinterBulbFlickerSeconds);
            _sprites.End();
        }

        _lights?.DrawGlow(_sprites, area, lighting, _weatherOverlay.Seconds, hearthBurning, _seasonArt is not null);
        float wind = _weather switch { WeatherKind.Windy => 0.8f, WeatherKind.Thunderstorm or WeatherKind.Blizzard => 1f, _ => 0f };
        _atmosphere.Draw(_sprites, area, _art.Bounds.Size, lighting, wind, _bell.StrikeAge);
        _weatherOverlay.Draw(_sprites, area, _weather, _season == TownSeason.Winter);
        _sprites.Begin(samplerState: SamplerState.LinearClamp);
        if (_debugChimneyGlow is not null)
        {
            DrawDebugChimneys(area);
            string label = $"Debug · {_season} · {lighting.Name} · {_weather}";
            var position = new Vector2(12, 12);
            _font.DrawLeft(_sprites, label, position + Vector2.One, 20, Color.Black);
            _font.DrawLeft(_sprites, label, position, 20, Color.White);
        }

        DrawBuildingTooltip(view);
        _sprites.End();
    }

    /// <summary>Shows the name of the building under the cursor.</summary>
    /// <param name="view">The viewport used to keep the tooltip on screen.</param>
    private void DrawBuildingTooltip(Viewport view)
    {
        if (_settings.Signs is not { } buildings || ArtworkPoint(_pointer) is not { } point)
            return;

        TownSign? building = Array.Find(buildings, building => building.HoverArea?.Bounds.Contains(point) == true);
        if (building is null)
            return;

        string name = string.IsNullOrWhiteSpace(building.Building)
            ? building.Name : $"{building.Name} {building.Building}";
        const int padding = 8;
        const int gap = 16;
        float size = 18;
        float textWidth = _font.Width(name, size);
        if (textWidth > view.Width - 2 * padding)
            size *= Math.Max(1, view.Width - 2 * padding) / textWidth;

        int width = (int)MathF.Ceiling(_font.Width(name, size)) + 2 * padding;
        int height = (int)MathF.Ceiling(_font.LineHeightFraction * size) + 2 * padding;
        Point cursor = _pointer - view.Bounds.Location;
        int x = Math.Clamp(cursor.X + gap, 0, Math.Max(0, view.Width - width));
        int y = cursor.Y + gap + height <= view.Height
            ? cursor.Y + gap : Math.Max(0, cursor.Y - gap - height);
        var box = new Rectangle(x, y, width, height);
        _tooltipShapes.Fill(_sprites, box, 5, Color.Black * 0.92f);
        _tooltipShapes.Outline(_sprites, box, 5, 1, Color.White * 0.45f);
        _font.DrawLeft(_sprites, name, new Vector2(x + padding, y + padding), size, Color.White);
    }

    /// <summary>Draws a white pulse over the full extent of each enabled chimney hotspot.</summary>
    /// <param name="area">The fitted town artwork bounds.</param>
    private void DrawDebugChimneys(Rectangle area)
    {
        if (_debugChimneyGlow is not { } glow)
            return;

        var scale = new Vector2(area.Width / (float)_art.Width, area.Height / (float)_art.Height);
        double period = Math.Max(1, _settings.DebugChimneyPulseSeconds);
        float pulse = 0.5f + 0.5f * (float)Math.Cos(_weatherOverlay.Seconds * Math.Tau / period);
        DrawChimney(_settings.DebugChimney);
        if (_settings.Seasons is { Length: > 0 })
            DrawChimney(_settings.DebugSeasonChimney);
        DrawChimney(_settings.DebugWeatherChimney);

        void DrawChimney(ButtonBox? hotspot)
        {
            if (hotspot is not { } box)
                return;

            Vector2 position = area.Location.ToVector2() + box.Bounds.Center.ToVector2() * scale;
            var glowSize = new Vector2(box.Width * 1.55f, box.Height * 1.35f);
            Vector2 textureScale = glowSize / glow.Bounds.Size.ToVector2() * scale;
            _sprites.Draw(glow, position, null, Color.White * (0.16f + pulse * 0.64f), 0,
                glow.Bounds.Center.ToVector2(), textureScale, SpriteEffects.None, 0);
        }
    }

    /// <summary>Creates a soft white glow with a bright center that spans the chimney.</summary>
    /// <param name="device">The device that owns the glow texture.</param>
    /// <returns>The scene-owned glow texture.</returns>
    private static Texture2D CreateChimneyGlow(GraphicsDevice device)
    {
        const int size = 64;
        var pixels = new Color[size * size];
        var center = new Vector2((size - 1) / 2f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                var distance = new Vector2(MathF.Abs(x - center.X), MathF.Abs(y - center.Y)) / center.X;
                float horizontal = 1 - MathHelper.SmoothStep(0, 1, (distance.X - 0.42f) / 0.58f);
                float vertical = 1 - MathHelper.SmoothStep(0, 1, (distance.Y - 0.55f) / 0.45f);
                pixels[y * size + x] = Color.White * (horizontal * vertical);
            }
        }

        var glow = new Texture2D(device, size, size);
        glow.SetData(pixels);
        return glow;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (SoundEffectInstance? ambience in _timeAmbience)
            ambience?.Dispose();
        foreach (SoundEffectInstance? chime in _chimes)
            chime?.Dispose();
        _atmosphere.Dispose();
        _thunder?.Dispose();
        _rain?.Dispose();
        _wind?.Dispose();
        _signs?.Dispose();
        _lights?.Dispose();
        _foliage?.Dispose();
        _weatherOverlay.Dispose();
        _debugChimneyGlow?.Dispose();
        _tooltipShapes.Dispose();
        _font.Dispose();
        _sprites.Dispose();
    }
}

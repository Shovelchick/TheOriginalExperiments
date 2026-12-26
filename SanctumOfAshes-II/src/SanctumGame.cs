using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SanctumOfAshesII.Core;
using SanctumOfAshesII.Gameplay;
using SanctumOfAshesII.Graphics;
using SanctumOfAshesII.World;

namespace SanctumOfAshesII;

public sealed partial class SanctumGame : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private readonly InputState _input = new();
    private readonly GameSettings _settings;

    private AudioSynth? _audio;
    private ArenaMap? _map;
    private IsometricCamera? _camera;
    private CombatSystem? _combat;
    private WorldRenderer? _worldRenderer;
    private HudRenderer? _hudRenderer;

    private GameScreenState _screenState = GameScreenState.Title;
    private bool _inventoryOpen;
    private bool _settingsOpen;
    private SettingsTab _activeSettingsTab = SettingsTab.Graphics;
    private float _totalTime;
    private float _smoothedFps = 60f;

    private MusicDirector? _music;
    private float _boonDelay;
    private float _victoryDelay;
    private bool _victoryShown;

    public SanctumGame(string[] args)
    {
        int capture = Array.IndexOf(args, "--capture");
        if (capture >= 0 && capture + 1 < args.Length) _captureDirectory = Path.GetFullPath(args[capture + 1]);

        _settings = GameSettings.Load();
        var (width, height) = _settings.CurrentResolution;

        _graphics = new GraphicsDeviceManager(this)
        {
            GraphicsProfile = GraphicsProfile.HiDef,
            PreferredBackBufferWidth = width,
            PreferredBackBufferHeight = height,
            PreferMultiSampling = _settings.AntiAliasing,
            SynchronizeWithVerticalRetrace = _settings.VSync,
            IsFullScreen = _settings.DisplayMode != DisplayModeOption.Windowed,
            HardwareModeSwitch = _settings.DisplayMode == DisplayModeOption.Fullscreen
        };

        IsFixedTimeStep = _settings.VSync;
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
        Window.Title = GameConfig.WindowTitle;
    }

    protected override void Initialize()
    {
        _audio = new AudioSynth();
        _music = new MusicDirector();
        _map = new ArenaMap();
        _camera = new IsometricCamera(GraphicsDevice.Viewport);
        _combat = new CombatSystem(_map, _audio);
        _camera.SnapTo(_combat.Player.Position);

        ApplyGameplaySettings();

        base.Initialize();
    }

    protected override void LoadContent()
    {
        _worldRenderer = new WorldRenderer(GraphicsDevice);
        _hudRenderer = new HudRenderer(GraphicsDevice);
    }

    private void ApplyDisplaySettings()
    {
        _settings.ClampValues();
        var (width, height) = _settings.CurrentResolution;
        _graphics.PreferredBackBufferWidth = width;
        _graphics.PreferredBackBufferHeight = height;
        _graphics.IsFullScreen = _settings.DisplayMode != DisplayModeOption.Windowed;
        _graphics.HardwareModeSwitch = _settings.DisplayMode == DisplayModeOption.Fullscreen;
        _graphics.SynchronizeWithVerticalRetrace = _settings.VSync;
        _graphics.PreferMultiSampling = _settings.AntiAliasing;
        IsFixedTimeStep = _settings.VSync;
        _graphics.ApplyChanges();

        ApplyGameplaySettings();
        SaveSettings();
    }

    private void SaveSettings()
    {
        if (_captureDirectory is null) _settings.Save();
    }

    private void ApplyGameplaySettings()
    {
        _settings.ClampValues();
        if (_audio is not null)
        {
            _audio.MasterVolume = _settings.MasterVolume;
        }
        if (_camera is not null)
        {
            _camera.ScreenShakeEnabled = _settings.ScreenShake;
            _camera.ZoomSpeedMultiplier = _settings.ZoomSpeedMultiplier;
        }
    }

    protected override void Update(GameTime gameTime)
    {
        float rawDt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (rawDt > 0.0001f)
        {
            float instantFps = 1f / rawDt;
            _smoothedFps = MathHelper.Lerp(_smoothedFps, instantFps, 0.12f);
        }

        float dt = MathF.Min(rawDt, 0.05f);
        _totalTime += dt;

        if (_camera is null || _combat is null || _map is null || _hudRenderer is null)
        {
            base.Update(gameTime);
            return;
        }

        UpdateCapture();
        UpdateAudio(dt);

        float groundY = _map.GetGroundHeight(_combat.Player.Position.X, _combat.Player.Position.Z);
        _input.Update(_camera, GraphicsDevice.Viewport, groundY);

        // If the Settings overlay is open, route all input to it first
        if (_settingsOpen)
        {
            if (_screenState == GameScreenState.Title)
            {
                _camera.Update(dt, new Vector3(MathF.Sin(_totalTime * 0.35f) * 3.5f, 0f, MathF.Cos(_totalTime * 0.35f) * 3.5f), GraphicsDevice.Viewport);
            }

            if (_input.IsKeyPressed(Keys.Escape) || _input.IsKeyPressed(Keys.O))
            {
                _settingsOpen = false;
                SaveSettings();
            }
            else if (_input.IsLeftMousePressed)
            {
                var action = _hudRenderer.TryHandleSettingsClick(_input.MousePosition, _settings, ref _activeSettingsTab);
                if (action == HudMenuAction.CloseSettings)
                {
                    _settingsOpen = false;
                    SaveSettings();
                }
                else if (action == HudMenuAction.DisplaySettingsChanged)
                {
                    ApplyDisplaySettings();
                }
                else if (action == HudMenuAction.SettingsChanged)
                {
                    ApplyGameplaySettings();
                    SaveSettings();
                }
            }

            base.Update(gameTime);
            return;
        }

        switch (_screenState)
        {
            case GameScreenState.Title:
                // Slowly orbit/breathe camera over the flaming sanctuary on the title screen
                _camera.Update(dt, new Vector3(MathF.Sin(_totalTime * 0.35f) * 3.5f, 0f, MathF.Cos(_totalTime * 0.35f) * 3.5f), GraphicsDevice.Viewport);
                if (_input.IsKeyPressed(Keys.O))
                {
                    _settingsOpen = true;
                }
                else if (_input.IsKeyPressed(Keys.Enter) || _input.IsKeyPressed(Keys.Space))
                {
                    _screenState = GameScreenState.Playing;
                }
                else if (_input.IsLeftMousePressed)
                {
                    var action = _hudRenderer.TryHandleTitleClick(_input.MousePosition);
                    if (action == HudMenuAction.OpenSettings)
                    {
                        _settingsOpen = true;
                    }
                    else if (action == HudMenuAction.StartGame)
                    {
                        _screenState = GameScreenState.Playing;
                    }
                }
                break;

            case GameScreenState.Playing:
                if (_input.IsKeyPressed(Keys.Escape))
                {
                    _screenState = GameScreenState.Paused;
                    break;
                }

                if (_input.IsKeyPressed(Keys.O))
                {
                    _settingsOpen = true;
                    break;
                }

                if (_input.IsKeyPressed(Keys.Tab) || _input.IsKeyPressed(Keys.I))
                {
                    _inventoryOpen = !_inventoryOpen;
                }

                if (_input.ScrollDelta != 0)
                {
                    _camera.AdjustZoom(_input.ScrollDelta / 120f);
                }

                if (_input.IsKeyPressed(Keys.M))
                {
                    _screenState = GameScreenState.Map;
                    break;
                }

                // Level-up boons freeze the fight until one is chosen.
                if (_combat.PendingBoons.Count > 0)
                {
                    _boonDelay += dt;
                    int choice = _input.IsKeyPressed(Keys.D1) ? 0
                        : _input.IsKeyPressed(Keys.D2) ? 1
                        : _input.IsKeyPressed(Keys.D3) ? 2
                        : _input.IsLeftMousePressed ? _hudRenderer.HitTestBoon(_input.MousePosition)
                        : -1;
                    if (choice >= 0 && _boonDelay > 0.4f)
                    {
                        _combat.ChooseBoon(choice);
                        _boonDelay = 0f;
                    }
                    _camera.Update(dt, _combat.Player.Position, GraphicsDevice.Viewport);
                    break;
                }
                _boonDelay = 0f;

                if (_combat.Victory && !_victoryShown)
                {
                    _victoryDelay += dt;
                    if (_victoryDelay > 4f)
                    {
                        _victoryShown = true;
                        _screenState = GameScreenState.Victory;
                        break;
                    }
                }

                bool uiConsumedMouse = false;
                if (_inventoryOpen && _input.IsLeftMousePressed)
                {
                    uiConsumedMouse = _hudRenderer.TryHandleInventoryClick(_input.MousePosition, _combat);
                }

                bool alive = _combat.Update(dt, _input, _camera, uiConsumedMouse);
                _camera.Update(dt, _combat.Player.Position, GraphicsDevice.Viewport);

                if (!alive)
                {
                    _screenState = GameScreenState.Dead;
                }
                break;

            case GameScreenState.Paused:
                if (_input.IsKeyPressed(Keys.Escape))
                {
                    _screenState = GameScreenState.Playing;
                }
                else if (_input.IsKeyPressed(Keys.O))
                {
                    _settingsOpen = true;
                }
                else if (_input.IsKeyPressed(Keys.R))
                {
                    RestartRun();
                    _camera.SnapTo(_combat.Player.Position);
                    _screenState = GameScreenState.Playing;
                }
                else if (_input.IsLeftMousePressed)
                {
                    var action = _hudRenderer.TryHandlePauseClick(_input.MousePosition);
                    if (action == HudMenuAction.ResumeGame)
                    {
                        _screenState = GameScreenState.Playing;
                    }
                    else if (action == HudMenuAction.OpenSettings)
                    {
                        _settingsOpen = true;
                    }
                    else if (action == HudMenuAction.RestartRun)
                    {
                        RestartRun();
                        _camera.SnapTo(_combat.Player.Position);
                        _screenState = GameScreenState.Playing;
                    }
                    else if (action == HudMenuAction.ExitGame)
                    {
                        SaveSettings();
                        Exit();
                    }
                }
                break;

            case GameScreenState.Map:
                if (_input.IsKeyPressed(Keys.M) || _input.IsKeyPressed(Keys.Escape))
                {
                    _screenState = GameScreenState.Playing;
                }
                else if (_input.IsLeftMousePressed
                    && _hudRenderer.HitTestMap(_input.MousePosition) is WorldRegion region
                    && _combat.TryTravel(region, _camera))
                {
                    _screenState = GameScreenState.Playing;
                }
                break;

            case GameScreenState.Victory:
                _camera.Update(dt, _combat.Player.Position, GraphicsDevice.Viewport);
                if (_input.IsKeyPressed(Keys.Enter) || _input.IsKeyPressed(Keys.Escape))
                {
                    _screenState = GameScreenState.Playing;
                }
                break;

            case GameScreenState.Dead:
                _camera.Update(dt, _combat.Player.Position, GraphicsDevice.Viewport);
                if (_input.IsKeyPressed(Keys.Enter) || _input.IsKeyPressed(Keys.R) || _input.IsKeyPressed(Keys.Space))
                {
                    _combat.Respawn(_camera);
                    _screenState = GameScreenState.Playing;
                }
                break;
        }

        base.Update(gameTime);
    }

    private void RestartRun()
    {
        _combat!.ResetRun();
        _victoryShown = false;
        _victoryDelay = 0f;
    }

    private void UpdateAudio(float dt)
    {
        if (_audio is null || _music is null || _combat is null || _camera is null || _map is null) return;

        var player = _combat.Player;
        _audio.Listener = player.Position;
        _audio.ListenerRight = _camera.RightFlat;

        bool title = _screenState == GameScreenState.Title;
        bool inCombat = !title && _combat.Enemies.Any(e => !e.IsDead && e.IsAggroed && Vector3.DistanceSquared(e.Position, player.Position) < 22f * 22f);
        MusicMood mood = !title && _combat.ActiveBoss is { IsDead: false, IsAggroed: true }
            ? MusicMood.Boss
            : (title ? WorldRegion.Ashehaven : _combat.CurrentRegion) switch
            {
                WorldRegion.Ashehaven => MusicMood.Town,
                WorldRegion.FrostfellReach => MusicMood.Frost,
                WorldRegion.CinderWastes or WorldRegion.CinderThrone => MusicMood.Cinder,
                WorldRegion.DrownedFen => MusicMood.Fen,
                _ => MusicMood.Wilds
            };

        _music.Volume = _captureDirectory is null ? _settings.MusicVolume * _settings.MasterVolume : 0f;
        if (_captureDirectory is not null) _audio.MasterVolume = 0f;
        _music.Update(dt, mood, inCombat);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, GameConfig.FogColor, 1f, 0);

        if (_worldRenderer is not null && _hudRenderer is not null && _camera is not null && _map is not null && _combat is not null)
        {
            _worldRenderer.DrawWorld(_camera, _map, _combat, _settings, _totalTime);
            _hudRenderer.Draw(
                _screenState,
                _combat,
                _map,
                _camera,
                _settings,
                _inventoryOpen,
                _settingsOpen,
                _activeSettingsTab,
                _smoothedFps,
                _totalTime);
        }

        SaveCapture();
        base.Draw(gameTime);
    }

    protected override void UnloadContent()
    {
        _worldRenderer?.Dispose();
        _hudRenderer?.Dispose();
        _music?.Dispose();
        _audio?.Dispose();
        base.UnloadContent();
    }
}

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SanctumOfAshes.Core;
using SanctumOfAshes.Gameplay;
using SanctumOfAshes.Graphics;
using SanctumOfAshes.World;

namespace SanctumOfAshes;

public sealed class ArpgGame : Game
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

    public ArpgGame()
    {
        _settings = GameSettings.Load();
        var (width, height) = _settings.CurrentResolution;

        _graphics = new GraphicsDeviceManager(this)
        {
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
        _settings.Save();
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
                _settings.Save();
            }
            else if (_input.IsLeftMousePressed)
            {
                var action = _hudRenderer.TryHandleSettingsClick(_input.MousePosition, _settings, ref _activeSettingsTab);
                if (action == HudMenuAction.CloseSettings)
                {
                    _settingsOpen = false;
                    _settings.Save();
                }
                else if (action == HudMenuAction.DisplaySettingsChanged)
                {
                    ApplyDisplaySettings();
                }
                else if (action == HudMenuAction.SettingsChanged)
                {
                    ApplyGameplaySettings();
                    _settings.Save();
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
                    _combat.ResetRun();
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
                        _combat.ResetRun();
                        _camera.SnapTo(_combat.Player.Position);
                        _screenState = GameScreenState.Playing;
                    }
                    else if (action == HudMenuAction.ExitGame)
                    {
                        _settings.Save();
                        Exit();
                    }
                }
                break;

            case GameScreenState.Dead:
                _camera.Update(dt, _combat.Player.Position, GraphicsDevice.Viewport);
                if (_input.IsKeyPressed(Keys.Enter) || _input.IsKeyPressed(Keys.R) || _input.IsKeyPressed(Keys.Space))
                {
                    _combat.ResetRun();
                    _camera.SnapTo(_combat.Player.Position);
                    _screenState = GameScreenState.Playing;
                }
                break;
        }

        base.Update(gameTime);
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

        base.Draw(gameTime);
    }

    protected override void UnloadContent()
    {
        _worldRenderer?.Dispose();
        _hudRenderer?.Dispose();
        _audio?.Dispose();
        base.UnloadContent();
    }
}

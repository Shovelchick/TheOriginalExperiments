using Footballs.Audio;
using Footballs.Input;
using Footballs.Rendering;
using Footballs.Sim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Footballs;

internal sealed class FootballsGame : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private readonly LaunchOptions _options;
    private readonly InputReader _input = new();
    private SceneRenderer _scene = null!;
    private Hud _hud = null!;
    private SoundBank _sound = null!;
    private Match _match = null!;
    private Side _selected = Side.American;
    private bool _inMenu = true;
    private bool _paused;
    private Announcement? _banner;
    private float _bannerAge;
    private float _time;
    private int _frame;
    private bool _capturePending;

    public FootballsGame(LaunchOptions options)
    {
        _options = options;
        _graphics = new GraphicsDeviceManager(this)
        {
            GraphicsProfile = GraphicsProfile.HiDef,
            PreferredBackBufferWidth = 1600,
            PreferredBackBufferHeight = 900,
            PreferredDepthStencilFormat = DepthFormat.Depth24Stencil8,
            PreferMultiSampling = true,
            SynchronizeWithVerticalRetrace = true,
            HardwareModeSwitch = false,
        };
        _graphics.PreparingDeviceSettings += (_, e) => e.GraphicsDeviceInformation.PresentationParameters.MultiSampleCount = 4;
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
    }

    protected override void Initialize()
    {
        Window.Title = "Footballs";
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _scene = new SceneRenderer(GraphicsDevice);
        _hud = new Hud(GraphicsDevice);
        _sound = new SoundBank();
        if (_options.Demo || _options.Team is not null)
        {
            StartMatch(_options.Demo ? null : _options.Team);
        }
        else
        {
            // A CPU match plays behind the menu.
            _match = new Match(null, _options.Seed);
        }
    }

    private void StartMatch(Side? human)
    {
        _match = new Match(human, _options.Seed);
        _inMenu = false;
        _paused = false;
        _banner = null;
    }

    private void OpenMenu()
    {
        _match = new Match(null, _options.Seed);
        _inMenu = true;
        _paused = false;
        _banner = null;
    }

    protected override void Update(GameTime gameTime)
    {
        float dt = (float)TargetElapsedTime.TotalSeconds;
        _input.Poll();

        if (_input.Pressed(Keys.C))
        {
            _scene.Overview = !_scene.Overview;
        }

        if (_input.Pressed(Keys.M))
        {
            _sound.Muted = !_sound.Muted;
        }

        if (_input.Pressed(Keys.F11))
        {
            _graphics.ToggleFullScreen();
        }

        if (_inMenu)
        {
            if (_input.Left)
            {
                _selected = Side.American;
            }

            if (_input.Right)
            {
                _selected = Side.Soccer;
            }

            if (_input.Confirm)
            {
                StartMatch(_selected);
                return;
            }

            if (_input.Pressed(Keys.Escape))
            {
                Exit();
            }
        }
        else if (_match.Phase == Phase.FullTime && _input.Confirm)
        {
            OpenMenu();
        }
        else if (_input.Pause)
        {
            _paused = !_paused;
        }
        else if (_paused && _input.Pressed(Keys.Q))
        {
            OpenMenu();
        }

        if (!_paused)
        {
            _time += dt;
            _bannerAge += dt;
            _match.Update(dt, _inMenu ? default : _input.Command());
            while (_match.TryDequeue(out var e))
            {
                if (!_inMenu)
                {
                    _sound.Play(e);
                }

                if (e is Announcement announcement)
                {
                    (_banner, _bannerAge) = (announcement, 0f);
                }
            }

            _scene.Update(_match, dt, _time);
            if (_inMenu && _match.Phase == Phase.FullTime)
            {
                OpenMenu();
            }
        }

        if (_options.CaptureDirectory is not null)
        {
            _frame++;
            _capturePending |= _frame % 150 == 0;
            if (_frame > 150 * 16)
            {
                Exit();
            }
        }

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        _scene.Draw(_match, _time);
        if (_inMenu)
        {
            _hud.DrawMenu(_selected);
        }
        else
        {
            _hud.Draw(_match, _scene, _banner, _bannerAge, _paused);
        }

        if (_capturePending)
        {
            _capturePending = false;
            Capture();
        }

        base.Draw(gameTime);
    }

    private void Capture()
    {
        var size = GraphicsDevice.PresentationParameters;
        var pixels = new Color[size.BackBufferWidth * size.BackBufferHeight];
        GraphicsDevice.GetBackBufferData(pixels);
        using var texture = new Texture2D(GraphicsDevice, size.BackBufferWidth, size.BackBufferHeight);
        texture.SetData(pixels);
        Directory.CreateDirectory(_options.CaptureDirectory!);
        using var file = File.Create(Path.Combine(_options.CaptureDirectory!, $"frame{_frame:0000}.png"));
        texture.SaveAsPng(file, size.BackBufferWidth, size.BackBufferHeight);
    }

    protected override void UnloadContent()
    {
        _scene.Dispose();
        _hud.Dispose();
        _sound.Dispose();
        base.UnloadContent();
    }
}

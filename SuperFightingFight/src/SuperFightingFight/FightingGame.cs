using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SuperFightingFight.Rendering;
using SuperFightingFight.Scenes;

namespace SuperFightingFight;

/// <summary>Hosts the current screen and scales its 1280x720 picture to the window.</summary>
public sealed class FightingGame : Game
{
    public const int Width = 1280;
    public const int Height = 720;

    private readonly GraphicsDeviceManager _graphics;
    private readonly string? _captureFolder;
    private Canvas _canvas = null!;
    private SpriteBatch _batch = null!;
    private RenderTarget2D _target = null!;
    private Scene _scene = null!;
    private Scene? _next;

    public FightingGame(string? captureFolder = null)
    {
        _captureFolder = captureFolder;
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = Width,
            PreferredBackBufferHeight = Height,
            GraphicsProfile = GraphicsProfile.HiDef,
            SynchronizeWithVerticalRetrace = true,
        };
        Window.Title = "Super Fighting Fight";
        Window.AllowUserResizing = true;
        IsMouseVisible = true;
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 60);
    }

    public Controls Controls { get; } = new();

    public Audio Audio { get; private set; } = null!;

    public FighterRenderer Fighters { get; private set; } = null!;

    public FancyArt Art { get; private set; } = null!;

    /// <summary>Whether file-based art is preferred over the procedural art; F10 switches.</summary>
    public bool Fancy { get; private set; }

    /// <summary>Switches between the procedural and the file-based art and music.</summary>
    public void SetFancy(bool fancy)
    {
        Fancy = fancy;
        Fighters.Fancy = fancy;
        Audio.Fancy = fancy;
    }

    private int _noticeFrames;

    /// <summary>Switches screen at the start of the next update.</summary>
    public void Show(Scene scene) => _next = scene;

    protected override void LoadContent()
    {
        _canvas = new Canvas(GraphicsDevice);
        _batch = new SpriteBatch(GraphicsDevice);
        _target = new RenderTarget2D(GraphicsDevice, Width, Height, false, SurfaceFormat.Color, DepthFormat.None, 4, RenderTargetUsage.DiscardContents);
        Audio = new Audio();
        Art = new FancyArt(GraphicsDevice);
        Fighters = new FighterRenderer(GraphicsDevice, Art);
        _scene = new TitleScene(this);
    }

    protected override void Update(GameTime gameTime)
    {
        if (_captureFolder is not null)
        {
            Capture.Run(this, _captureFolder, (scene, path) =>
            {
                Render(scene);
                using var file = File.Create(path);
                _target.SaveAsPng(file, Width, Height);
            });

            // Never present a frame: the window may be hidden, where a buffer swap can stall.
            SuppressDraw();
            Exit();
            return;
        }

        // Ignore input while another window has focus.
        if (IsActive)
        {
            Controls.Update();
            if (Controls.KeyTapped(Keys.M))
            {
                Audio.ToggleMute();
            }

            if (Controls.KeyTapped(Keys.F10))
            {
                SetFancy(!Fancy);
                _noticeFrames = 120;
            }

            _noticeFrames--;
            if (Controls.KeyTapped(Keys.F11))
            {
                _graphics.ToggleFullScreen();
            }

            if (_next is { } next)
            {
                _scene = next;
                _next = null;
            }

            _scene.Update();
        }

        base.Update(gameTime);
    }

    private void Render(Scene scene)
    {
        GraphicsDevice.SetRenderTarget(_target);
        GraphicsDevice.Clear(Color.Black);
        _canvas.Begin();
        scene.Draw(_canvas);
        if (_noticeFrames > 0)
        {
            _canvas.ResetCamera();
            _canvas.Centered(Fancy ? "FANCY MODE" : "PROCEDURAL MODE", Width / 2f, 130, 3, Color.White);
        }
        _canvas.End();
        GraphicsDevice.SetRenderTarget(null);
    }

    protected override void Draw(GameTime gameTime)
    {
        Render(_scene);
        GraphicsDevice.Clear(Color.Black);
        var bounds = GraphicsDevice.PresentationParameters.Bounds;
        var scale = Math.Min(bounds.Width / (float)Width, bounds.Height / (float)Height);
        var size = new Point((int)(Width * scale), (int)(Height * scale));
        _batch.Begin(samplerState: SamplerState.LinearClamp);
        _batch.Draw(_target, new Rectangle((bounds.Width - size.X) / 2, (bounds.Height - size.Y) / 2, size.X, size.Y), Color.White);
        _batch.End();
        base.Draw(gameTime);
    }

    protected override void UnloadContent()
    {
        Audio.Dispose();
        Fighters.Dispose();
        Art.Dispose();
        _target.Dispose();
        _batch.Dispose();
        _canvas.Dispose();
    }
}

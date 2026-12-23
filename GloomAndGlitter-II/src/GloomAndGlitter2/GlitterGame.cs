using GloomAndGlitter2.Art;
using GloomAndGlitter2.Audio;
using GloomAndGlitter2.Core;
using GloomAndGlitter2.Save;
using GloomAndGlitter2.Scenes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace GloomAndGlitter2;

/// <summary>
/// Game host: owns the device, the 480x270 virtual screen, input, audio and the active scene.
/// Command line: <c>--capture &lt;dir&gt;</c> plays a scripted tour and saves screenshots;
/// <c>--frames &lt;n&gt;</c> exits after n frames (smoke testing).
/// </summary>
public sealed class GlitterGame : Game
{
    public const int VirtualWidth = 480, VirtualHeight = 270;

    private readonly GraphicsDeviceManager _gdm;
    private SpriteBatch _sb = null!;
    private Scene _scene = null!;
    private Scene? _next;
    private readonly string[] _args;
    private int _frame, _maxFrames = -1;
    private AutoPilot? _autopilot;
    private RenderTarget2D _final = null!;

    public GlitterGame(string[] args)
    {
        _args = args;
        Settings = SaveSystem.LoadSettings();
        _gdm = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = VirtualWidth * Math.Clamp(Settings.WindowScale, 1, 6),
            PreferredBackBufferHeight = VirtualHeight * Math.Clamp(Settings.WindowScale, 1, 6),
            SynchronizeWithVerticalRetrace = true,
            IsFullScreen = Settings.Fullscreen,
            HardwareModeSwitch = false,
        };
        Window.AllowUserResizing = true;
        Window.Title = GameInfo.Title;
        IsMouseVisible = false;
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1 / 60.0);
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == "--frames" && int.TryParse(args[i + 1], out var n)) _maxFrames = n;
    }

    public Assets Assets { get; private set; } = null!;
    public AudioManager Audio { get; } = new();
    public Input Input { get; } = new();
    public SettingsData Settings { get; }
    public RenderTarget2D Final => _final;
    public PostFx Post { get; private set; } = null!;
    internal Matrix RenderTransform => Matrix.CreateScale(Final.Width / (float)VirtualWidth, Final.Height / (float)VirtualHeight, 1);
    public float TotalTime { get; private set; }

    protected override void LoadContent()
    {
        _sb = new SpriteBatch(GraphicsDevice);
        _final = new RenderTarget2D(GraphicsDevice, VirtualWidth, VirtualHeight);
        Post = new PostFx(GraphicsDevice);
        Assets = new Assets(GraphicsDevice);
        Audio.Initialize();
        ApplySettings();
        var captureIdx = Array.IndexOf(_args, "--capture");
        var rushIdx = Array.IndexOf(_args, "--bossrush");
        if (captureIdx >= 0 && captureIdx + 1 < _args.Length)
            _autopilot = new AutoPilot(this, _args[captureIdx + 1], bossRush: false);
        else if (rushIdx >= 0 && rushIdx + 1 < _args.Length)
        {
            _autopilot = new AutoPilot(this, _args[rushIdx + 1], bossRush: true);
            IsFixedTimeStep = false; // simulate as fast as the machine allows
            _gdm.SynchronizeWithVerticalRetrace = false;
            _gdm.ApplyChanges();
        }
        if (_autopilot != null) Input.Override = _autopilot.Held;
        _scene = new TitleScene(this);
    }

    public void ApplySettings()
    {
        Audio.MusicVolume = Settings.MusicVolume;
        Audio.SfxVolume = Settings.SfxVolume;
        if (_gdm.IsFullScreen != Settings.Fullscreen)
        {
            _gdm.IsFullScreen = Settings.Fullscreen;
            if (!Settings.Fullscreen)
            {
                _gdm.PreferredBackBufferWidth = VirtualWidth * Settings.WindowScale;
                _gdm.PreferredBackBufferHeight = VirtualHeight * Settings.WindowScale;
            }
            else
            {
                _gdm.PreferredBackBufferWidth = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Width;
                _gdm.PreferredBackBufferHeight = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Height;
            }
            _gdm.ApplyChanges();
        }
    }

    public void SetWindowScale(int scale)
    {
        Settings.WindowScale = Math.Clamp(scale, 1, 6);
        if (_gdm.IsFullScreen) return;
        _gdm.PreferredBackBufferWidth = VirtualWidth * Settings.WindowScale;
        _gdm.PreferredBackBufferHeight = VirtualHeight * Settings.WindowScale;
        _gdm.ApplyChanges();
    }

    public void ChangeScene(Scene next) => _next = next;

    protected override void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        dt = MathF.Min(dt, 1 / 20f);
        if (_autopilot is { BossRush: true }) dt = 1 / 60f;
        TotalTime += dt;
        _autopilot?.Update(dt, _scene);
        Input.Update(IsActive || _autopilot != null);
        if (Input.KeyPressed(Keys.F11) || (Input.KeyHeld(Keys.LeftAlt) && Input.KeyPressed(Keys.Enter)))
        {
            Settings.Fullscreen = !Settings.Fullscreen;
            ApplySettings();
            SaveSystem.SaveSettings(Settings);
        }
        Post.Update(dt);
        _scene.Update(dt);
        if (_next != null)
        {
            (_scene as IDisposable)?.Dispose();
            _scene = _next;
            _next = null;
            Input.Consume();
        }
        Audio.Update(dt);
        _frame++;
        if (_maxFrames > 0 && _frame >= _maxFrames) Exit();
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        if (_autopilot is { BossRush: true, WantsFrame: false }) return;
        var pp = GraphicsDevice.PresentationParameters;
        var destination = PresentationBounds(pp.BackBufferWidth, pp.BackBufferHeight);
        if (destination.IsEmpty) return;

        // Draw at the size of the viewport: painted art stays sharp at any window size.
        if (_final.Width != destination.Width || _final.Height != destination.Height)
        {
            var target = new RenderTarget2D(GraphicsDevice, destination.Width, destination.Height);
            _final.Dispose();
            _final = target;
        }

        GraphicsDevice.SetRenderTarget(Final);
        GraphicsDevice.Clear(Color.Black);
        _scene.Draw(_sb);
        Post.Bloom = Settings.Lighting;
        Post.Prepare(_sb, Final, Assets.Pixel);
        _autopilot?.AfterDraw(_sb);

        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(Color.Black);
        Post.Present(_sb, Final, Assets.Pixel, destination);
        base.Draw(gameTime);
    }

    /// <summary>The largest 16:9 rectangle that fits the backbuffer, centred.</summary>
    internal static Rectangle PresentationBounds(int backWidth, int backHeight)
    {
        if (backWidth <= 0 || backHeight <= 0) return Rectangle.Empty;

        int units = Math.Min(backWidth / 16, backHeight / 9);
        // Very small backbuffers may not fit even one 16:9 unit.
        int width = units > 0 ? units * 16 : Math.Min(backWidth, Math.Max(1, backHeight * 16 / 9));
        int height = units > 0 ? units * 9 : Math.Min(backHeight, Math.Max(1, backWidth * 9 / 16));
        return new Rectangle((backWidth - width) / 2, (backHeight - height) / 2, width, height);
    }

    /// <summary>Renders the finished frame, effects included, into a <see cref="Canvas"/> (for screenshots).</summary>
    public Canvas GrabFrame(SpriteBatch sb)
    {
        using var shot = new RenderTarget2D(GraphicsDevice, Final.Width, Final.Height);
        GraphicsDevice.SetRenderTarget(shot);
        GraphicsDevice.Clear(Color.Black);
        Post.Present(sb, Final, Assets.Pixel, shot.Bounds);
        GraphicsDevice.SetRenderTarget(null);
        var c = new Canvas(shot.Width, shot.Height);
        shot.GetData(c.Pixels);
        for (int i = 0; i < c.Pixels.Length; i++) c.Pixels[i].A = 255;
        return c;
    }

    protected override void UnloadContent()
    {
        (_scene as IDisposable)?.Dispose();
        Audio.Dispose();
        Assets.Dispose();
        Post.Dispose();
        _final.Dispose();
        _sb.Dispose();
        base.UnloadContent();
    }
}

using GloomAndGlitter.Art;
using GloomAndGlitter.Audio;
using GloomAndGlitter.Core;
using GloomAndGlitter.Save;
using GloomAndGlitter.Scenes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace GloomAndGlitter;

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
    private RenderTarget2D _proceduralFinal = null!;
    private RenderTarget2D? _fancyFinal;
    private bool _graphicsHeld, _graphicsPending;
    private float _graphicsToast;
    private string _graphicsLabel = "";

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
        Window.Title = "Gloom & Glitter";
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
    public RenderTarget2D Final => IsFancy ? _fancyFinal ?? _proceduralFinal : _proceduralFinal;
    internal bool IsFancy => Assets.Fancy is not null;
    internal Matrix RenderTransform => Matrix.CreateScale(Final.Width / (float)VirtualWidth, Final.Height / (float)VirtualHeight, 1);
    public float TotalTime { get; private set; }

    protected override void LoadContent()
    {
        _sb = new SpriteBatch(GraphicsDevice);
        _proceduralFinal = new RenderTarget2D(GraphicsDevice, VirtualWidth, VirtualHeight);
        Assets = new Assets(GraphicsDevice);
        Audio.Initialize();
        Window.KeyDown += OnGraphicsKeyDown;
        Window.KeyUp += OnGraphicsKeyUp;
        if (_args.Contains("--fancy")) ToggleGraphics(showToast: false);
        ApplySettings();
        var captureIdx = Array.IndexOf(_args, "--capture");
        var rushIdx = Array.IndexOf(_args, "--bossrush");
        if (captureIdx >= 0 && captureIdx + 1 < _args.Length)
            _autopilot = new AutoPilot(this, _args[captureIdx + 1], bossRush: false);
        else if (rushIdx >= 0 && rushIdx + 1 < _args.Length)
        {
            _autopilot = new AutoPilot(this, _args[rushIdx + 1], bossRush: true);
            IsFixedTimeStep = false; // simulate as fast as the machine allows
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
        _graphicsToast = Math.Max(0, _graphicsToast - dt);
        if (_graphicsPending)
        {
            _graphicsPending = false;
            if (IsActive) ToggleGraphics();
        }
        if (Input.KeyPressed(Keys.F11) || (Input.KeyHeld(Keys.LeftAlt) && Input.KeyPressed(Keys.Enter)))
        {
            Settings.Fullscreen = !Settings.Fullscreen;
            ApplySettings();
            SaveSystem.SaveSettings(Settings);
        }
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
        var destination = PresentationBounds(pp.BackBufferWidth, pp.BackBufferHeight, IsFancy);
        if (destination.IsEmpty) return;

        if (IsFancy && (_fancyFinal == null || _fancyFinal.Width != destination.Width || _fancyFinal.Height != destination.Height))
        {
            var target = new RenderTarget2D(GraphicsDevice, destination.Width, destination.Height);
            _fancyFinal?.Dispose();
            _fancyFinal = target;
        }

        GraphicsDevice.SetRenderTarget(Final);
        GraphicsDevice.Clear(Color.Black);
        _scene.Draw(_sb);
        if (_graphicsToast > 0)
        {
            _sb.Begin(samplerState: SamplerState.PointClamp, transformMatrix: RenderTransform);
            float opacity = Math.Min(1, _graphicsToast * 3);
            int labelWidth = (int)Assets.Font.Measure(_graphicsLabel).X;
            var labelBox = new Rectangle((VirtualWidth - labelWidth) / 2 - 6, 5, labelWidth + 12, 16);
            Ui.Rect(_sb, Assets, labelBox, new Color(19, 13, 28) * (0.91f * opacity));
            Assets.Font.DrawCentered(_sb, _graphicsLabel, labelBox.Center.X, labelBox.Y + 4, Color.White * opacity);
            _sb.End();
        }
        _autopilot?.AfterDraw(_scene);

        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(Color.Black);
        _sb.Begin(samplerState: SamplerState.PointClamp);
        _sb.Draw(Final, destination, Color.White);
        _sb.End();
        base.Draw(gameTime);
    }

    internal static Rectangle PresentationBounds(int backWidth, int backHeight, bool fancy)
    {
        if (backWidth <= 0 || backHeight <= 0) return Rectangle.Empty;

        const int aspectWidth = 16, aspectHeight = 9;
        int units = Math.Min(backWidth / aspectWidth, backHeight / aspectHeight);
        if (!fancy && units >= VirtualWidth / aspectWidth)
        {
            // Keep whole source pixels evenly sized when the original canvas fits.
            int integerScale = Math.Min(backWidth / VirtualWidth, backHeight / VirtualHeight);
            units = integerScale * (VirtualWidth / aspectWidth);
        }

        // Very small backbuffers may not fit even one 16:9 unit.
        int width = units > 0 ? units * aspectWidth : Math.Min(backWidth, Math.Max(1, backHeight * aspectWidth / aspectHeight));
        int height = units > 0 ? units * aspectHeight : Math.Min(backHeight, Math.Max(1, backWidth * aspectHeight / aspectWidth));
        return new Rectangle((backWidth - width) / 2, (backHeight - height) / 2, width, height);
    }

    private void OnGraphicsKeyDown(object? sender, InputKeyEventArgs e)
    {
        if (e.Key != Keys.F10 || !IsActive || _graphicsHeld) return;
        _graphicsHeld = true;
        _graphicsPending = !_graphicsPending;
    }

    private void OnGraphicsKeyUp(object? sender, InputKeyEventArgs e)
    {
        if (e.Key == Keys.F10) _graphicsHeld = false;
    }

    protected override void OnDeactivated(object sender, EventArgs args)
    {
        _graphicsHeld = _graphicsPending = false;
        base.OnDeactivated(sender, args);
    }

    private void ToggleGraphics(bool showToast = true)
    {
        bool selectFancy = !IsFancy;
        try
        {
            Assets.SetFancy(selectFancy);
            Audio.SetFancy(selectFancy);
            if (!selectFancy)
            {
                _fancyFinal?.Dispose();
                _fancyFinal = null;
            }
            _graphicsLabel = selectFancy ? "Fancy graphics and audio" : "Procedural graphics and audio";
        }
        catch (Exception e) when (e is IOException or InvalidDataException or NotSupportedException)
        {
            Console.Error.WriteLine($"Fancy graphics could not load. {e.Message}");
            if (!showToast) throw;
            _graphicsLabel = "Fancy assets unavailable";
        }
        _graphicsToast = showToast ? 2.2f : 0;
    }

    /// <summary>Copies the current screen into a <see cref="Canvas"/> (for screenshots).</summary>
    public Canvas GrabFrame()
    {
        var c = new Canvas(Final.Width, Final.Height);
        Final.GetData(c.Pixels);
        for (int i = 0; i < c.Pixels.Length; i++) c.Pixels[i].A = 255;
        return c;
    }

    protected override void UnloadContent()
    {
        Window.KeyDown -= OnGraphicsKeyDown;
        Window.KeyUp -= OnGraphicsKeyUp;
        (_scene as IDisposable)?.Dispose();
        Audio.Dispose();
        Assets.Dispose();
        _fancyFinal?.Dispose();
        _proceduralFinal.Dispose();
        _sb.Dispose();
        base.UnloadContent();
    }
}

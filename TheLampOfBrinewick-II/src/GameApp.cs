using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using BrinewickLamp2.Engine;

namespace BrinewickLamp2;

/// <summary>The MonoGame host: window, input mapping, and presenting the software-rendered frame.</summary>
public sealed class GameApp : Microsoft.Xna.Framework.Game
{
    private readonly GraphicsDeviceManager _gdm;
    private readonly World _world = new();
    private readonly Canvas _frame = new(World.W, World.H);
    private SpriteBatch _batch = null!;
    private Texture2D _screen = null!;
    private Texture2D? _fancyScreen;
    private Canvas? _fancyFrame;
    private FancyArt? _fancyArt;
    private bool _fancy;
    private bool _graphicsKeyDown;
    private bool _toggleGraphicsPending;
    private Sfx? _sfx;
    private MouseState _prevMouse;
    private KeyboardState _prevKeys;
    private Rectangle _dest;
    private float _scale = 1;

    public GameApp()
    {
        _gdm = new GraphicsDeviceManager(this) { PreferredBackBufferWidth = 1280, PreferredBackBufferHeight = 800 };
        Window.Title = "The Lamp of Brinewick II: The Wrecker's Tide";
        Window.AllowUserResizing = true;
        IsMouseVisible = false;
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1 / 60.0);
    }

    protected override void LoadContent()
    {
        _batch = new SpriteBatch(GraphicsDevice);
        _screen = new Texture2D(GraphicsDevice, World.W, World.H, false, SurfaceFormat.Color);
        _sfx = new Sfx();
        _world.SoundRequested += _sfx.Play;
        Window.KeyDown += OnKeyDown;
        Window.KeyUp += OnKeyUp;
    }

    private void Layout()
    {
        var vp = GraphicsDevice.Viewport;
        float s = MathF.Min(vp.Width / (float)World.W, vp.Height / (float)World.H);
        _scale = s >= 1 ? MathF.Floor(s) : s;
        int w = (int)(World.W * _scale), h = (int)(World.H * _scale);
        _dest = new Rectangle((vp.Width - w) / 2, (vp.Height - h) / 2, w, h);
    }

    protected override void Update(GameTime gameTime)
    {
        Layout();
        var m = Mouse.GetState();
        var k = Keyboard.GetState();
        int vx = (int)((m.X - _dest.X) / _scale), vy = (int)((m.Y - _dest.Y) / _scale);
        bool focused = IsActive;
        bool Pressed(Keys key) => focused && k.IsKeyDown(key) && !_prevKeys.IsKeyDown(key);

        if (_toggleGraphicsPending)
        {
            _toggleGraphicsPending = false;
            if (focused) ToggleGraphics();
        }
        _world.MouseMove(vx, vy);
        if (focused)
        {
            if (m.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released) _world.Click(vx, vy, false);
            if (m.RightButton == ButtonState.Pressed && _prevMouse.RightButton == ButtonState.Released) _world.Click(vx, vy, true);
        }

        if (_world.ConfirmQuit)
        {
            if (Pressed(Keys.Y)) _world.Quit = true;
            if (Pressed(Keys.N) || Pressed(Keys.Escape)) _world.ConfirmQuit = false;
        }
        else
        {
            if (Pressed(Keys.Escape))
            {
                if (_world.SelVerb is not null || _world.SelItem is not null) _world.CancelSelection();
                else _world.ConfirmQuit = true;
            }
            if (Pressed(Keys.Space) || Pressed(Keys.Enter))
            {
                if (_world.Mode == Mode.Title) _world.Click(0, 0, false);
                else _world.Skip();
            }
            for (int i = 0; i < 6; i++)
                if (Pressed(Keys.D1 + i)) _world.SelectVerb((Verb)i);
            if (Pressed(Keys.F1)) _world.ShowHelp();
            if (Pressed(Keys.F2)) _world.ShowHint();
            if (Pressed(Keys.F3)) _world.ShowJournal();
            if (Pressed(Keys.F5)) SaveGame();
            if (Pressed(Keys.F9)) LoadGame();
            if (Pressed(Keys.F11) || (Pressed(Keys.Enter) && (k.IsKeyDown(Keys.LeftAlt) || k.IsKeyDown(Keys.RightAlt)))) _gdm.ToggleFullScreen();
        }

        _prevMouse = m;
        _prevKeys = k;
        _world.Tick(MathF.Min((float)gameTime.ElapsedGameTime.TotalSeconds, 0.1f));
        if (_world.Quit) Exit();
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        var frame = _fancy ? _fancyFrame! : _frame;
        var screen = _fancy ? _fancyScreen! : _screen;
        Renderer.Compose(_world, frame, _fancy ? _fancyArt : null);
        screen.SetData(frame.Px);
        GraphicsDevice.Clear(Color.Black);
        _batch.Begin(samplerState: _fancy ? SamplerState.LinearClamp : SamplerState.PointClamp);
        _batch.Draw(screen, _dest, Color.White);
        _batch.End();
        base.Draw(gameTime);
    }

    private void OnKeyDown(object? sender, InputKeyEventArgs args)
    {
        if (args.Key != Keys.F10 || _graphicsKeyDown || !IsActive) return;
        _graphicsKeyDown = true;
        _toggleGraphicsPending = !_toggleGraphicsPending;
    }

    private void OnKeyUp(object? sender, InputKeyEventArgs args)
    {
        if (args.Key == Keys.F10) _graphicsKeyDown = false;
    }

    protected override void OnDeactivated(object sender, EventArgs args)
    {
        _graphicsKeyDown = false;
        _toggleGraphicsPending = false;
        base.OnDeactivated(sender, args);
    }

    private void ToggleGraphics()
    {
        if (!_fancy && _fancyArt is null)
        {
            try
            {
                var art = new FancyArt();
                var frame = new Canvas(World.W, World.H, FancyArt.Scale);
                _fancyScreen = new Texture2D(GraphicsDevice, frame.PixelWidth, frame.PixelHeight, false, SurfaceFormat.Color);
                _fancyFrame = frame;
                _fancyArt = art;
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or NotSupportedException)
            {
                Console.Error.WriteLine($"Could not load Fancy graphics. {ex.Message}");
                _world.ShowToast("Fancy graphics unavailable");
                return;
            }
        }

        _fancy = !_fancy;
        _world.ShowToast(_fancy ? "Fancy mode" : "Procedural mode");
    }

    protected override void UnloadContent()
    {
        Window.KeyDown -= OnKeyDown;
        Window.KeyUp -= OnKeyUp;
        _fancyScreen?.Dispose();
        _screen.Dispose();
        _batch.Dispose();
        base.UnloadContent();
    }

    private static string SavePath
    {
        get
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TheLampOfBrinewickII");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "save.txt");
        }
    }

    private void SaveGame()
    {
        if (_world.Mode != Mode.Playing || _world.Busy) { _world.ShowToast("Can't save right now"); return; }
        try { File.WriteAllText(SavePath, _world.Serialize()); _world.ShowToast("Game saved (F9 loads)"); }
        catch (Exception) { _world.ShowToast("Couldn't write the save file"); }
    }

    private void LoadGame()
    {
        try
        {
            if (!File.Exists(SavePath)) { _world.ShowToast("No saved game yet (F5 saves)"); return; }
            _world.ShowToast(_world.Deserialize(File.ReadAllText(SavePath)) ? "Game loaded" : "That save file isn't readable");
        }
        catch (Exception) { _world.ShowToast("Couldn't read the save file"); }
    }
}

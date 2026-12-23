using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using BrinewickLamp.Engine;
using BrinewickLamp.Fancy;

namespace BrinewickLamp;

/// <summary>The MonoGame host: window, input mapping, and presenting the software-rendered frame.</summary>
public sealed class GameApp : Microsoft.Xna.Framework.Game
{
    private readonly GraphicsDeviceManager _gdm;
    private readonly World _world = new();
    private readonly Canvas _frame = new(World.W, World.H);
    private SpriteBatch _batch = null!;
    private readonly Canvas _frameHi = new(World.W * Stylizer.K, World.H * Stylizer.K);
    private Texture2D _screen = null!;
    private Texture2D _screenHi = null!;
    private Sfx? _sfx;
    private MouseState _prevMouse;
    private KeyboardState _prevKeys;
    private Rectangle _dest;
    private float _scale = 1;

    public GameApp()
    {
        _gdm = new GraphicsDeviceManager(this) { PreferredBackBufferWidth = 1280, PreferredBackBufferHeight = 800 };
        Window.Title = "The Lamp of Brinewick";
        Window.AllowUserResizing = true;
        IsMouseVisible = false;
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1 / 60.0);
    }

    protected override void LoadContent()
    {
        _batch = new SpriteBatch(GraphicsDevice);
        _screen = new Texture2D(GraphicsDevice, World.W, World.H, false, SurfaceFormat.Color);
        _screenHi = new Texture2D(GraphicsDevice, _frameHi.W, _frameHi.H, false, SurfaceFormat.Color);
        _sfx = new Sfx();
        _world.SoundRequested += _sfx.Play;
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
            if (Pressed(Keys.F10)) _world.ToggleFancy();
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
        bool fancy = _world.Fancy;
        if (fancy)
        {
            Renderer.ComposeFancy(_world, _frameHi);
            _screenHi.SetData(_frameHi.Px);
        }
        else
        {
            Renderer.Compose(_world, _frame);
            _screen.SetData(_frame.Px);
        }
        GraphicsDevice.Clear(Color.Black);
        _batch.Begin(samplerState: fancy ? SamplerState.LinearClamp : SamplerState.PointClamp);
        _batch.Draw(fancy ? _screenHi : _screen, _dest, Color.White);
        _batch.End();
        base.Draw(gameTime);
    }
}

using Aetherfall.Client.Audio;
using Aetherfall.Client.Gfx;
using Aetherfall.Client.Screens;
using Aetherfall.Client.Ui;
using CardGame.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Aetherfall.Client;

/// <summary>The MonoGame application: owns the virtual 1600x900 canvas, input, and the active screen.</summary>
public sealed class App : Microsoft.Xna.Framework.Game
{
    public const int VW = 1600, VH = 900;

    private readonly GraphicsDeviceManager _gdm;
    private RenderTarget2D _canvas = null!;
    private Gx _draw = null!;
    private readonly InputState _input = new();
    private readonly AudioDirector _audio = new();
    private readonly Vfx _vfx = new();
    private bool _fancy = true;
    private Screen _screen = null!;
    private Rectangle _viewport;
    private readonly string? _shotDir;
    private int _shotStage, _frames, _shotFrame;
    private float _shotTimer;

    public CardDatabase Db { get; } = CardDatabase.Default;
    public Gx Painter => _draw;
    public InputState Input => _input;
    public bool QuitRequested { get; set; }
    public Random Random { get; } = new();

    public App(string? screenshotDir = null)
    {
        _shotDir = screenshotDir;
        _gdm = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 1440,
            PreferredBackBufferHeight = 810,
            SynchronizeWithVerticalRetrace = true,
        };
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
        Window.Title = GameInfo.FullTitle;
        Window.TextInput += (_, e) => _input.Typed.Add(e.Character);
    }

    protected override void Initialize()
    {
        var mode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
        if (mode.Width < 1500 || mode.Height < 880)
        {
            _gdm.PreferredBackBufferWidth = (int)(mode.Width * 0.92);
            _gdm.PreferredBackBufferHeight = (int)(_gdm.PreferredBackBufferWidth * 9 / 16.0);
            _gdm.ApplyChanges();
        }
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _draw = new Gx(GraphicsDevice) { IsFancy = _fancy };
        _canvas = new RenderTarget2D(GraphicsDevice, VW, VH, false, SurfaceFormat.Color, DepthFormat.None);
        _screen = new MainMenuScreen(this);
        _screen.OnEnter();
    }

    public void Go(Screen s)
    {
        _vfx.Clear();
        Cue(Audio.Cue.Navigate);
        _screen = s;
        _audio.Track = s is MatchScreen ? MusicTrack.Battle : MusicTrack.Title;
        s.OnEnter();
    }

    internal void Cue(Cue cue) => _audio.Play(cue);

    internal Vfx Vfx => _vfx;

    internal void Burst(Vector2 position, Color color) => _vfx.Burst(position, color);

    private Point ToVirtual(Point p) =>
        new((int)((p.X - _viewport.X) * (float)VW / Math.Max(1, _viewport.Width)),
            (int)((p.Y - _viewport.Y) * (float)VH / Math.Max(1, _viewport.Height)));

    protected override void Update(GameTime gameTime)
    {
        if (QuitRequested) { Exit(); return; }
        ComputeViewport();
        _input.Active = IsActive || _shotDir is not null;
        _input.Update(Mouse.GetState(), Keyboard.GetState(), ToVirtual);
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (_input.KeyPressed(Keys.F10))
        {
            _fancy = !_fancy;
            _draw.IsFancy = _fancy;
        }
        if (_input.KeyPressed(Keys.M) && !(_screen is DeckBuilderScreen { EditingName: true })) _audio.Muted = !_audio.Muted;
        _audio.Update(dt, _fancy, IsActive && _shotDir is null);
        _draw.Advance(dt);
        _draw.Art.NewFrame();
        _vfx.Update(dt);
        _screen.Update(dt, _input);
        _input.EndFrame();
        if (_shotDir is not null) RunShotScript(dt);
        base.Update(gameTime);
    }

    private void ComputeViewport()
    {
        int w = GraphicsDevice.PresentationParameters.BackBufferWidth, h = GraphicsDevice.PresentationParameters.BackBufferHeight;
        float s = MathF.Min(w / (float)VW, h / (float)VH);
        int vw = (int)(VW * s), vh = (int)(VH * s);
        _viewport = new Rectangle((w - vw) / 2, (h - vh) / 2, vw, vh);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.SetRenderTarget(_canvas);
        GraphicsDevice.Clear(Gfx.Gx.Bg);
        _draw.Sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        _screen.Draw(_draw);
        var mode = new Rectangle(1440, 844, 146, 29);
        if (_fancy) _draw.Fancy.Panel(mode);
        else _draw.Panel(mode, Gx.Bg, Gx.Dim);
        if (_audio.Muted) _draw.Text("Muted (M)", new Vector2(1352, 852), Gx.Dim, 1);
        _draw.TextC(_fancy ? "F10  Fancy" : "F10  Procedural", mode, _fancy ? FancyVisual.Brass : Gx.Ink, _fancy ? 2 : 1);
        _draw.Sb.End();
        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(Color.Black);
        _draw.Sb.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.LinearClamp);
        var shaken = _viewport;
        var shake = _vfx.Shake * (_viewport.Width / (float)VW);
        shaken.Offset((int)shake.X, (int)shake.Y);
        _draw.Sb.Draw(_canvas, shaken, Color.White);
        _draw.Sb.End();
        _frames++;
        base.Draw(gameTime);
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _audio.Dispose();
            _canvas?.Dispose();
            ((IDisposable?)_draw)?.Dispose();
        }
        base.Dispose(disposing);
    }

    // ---------------------------------------------------------------- screenshot / smoke script

    public void SaveCanvas(string path)
    {
        using var fs = File.Create(path);
        _canvas.SaveAsPng(fs, VW, VH);
    }

    /// <summary>Unattended smoke run: visits each screen in both modes, saves a PNG of each, then exits.</summary>
    private void RunShotScript(float dt)
    {
        _shotTimer += dt;
        if (_shotTimer < 0.5f || _frames == _shotFrame) return;
        _shotTimer = 0;
        _shotFrame = _frames;
        Directory.CreateDirectory(_shotDir!);
        void Save(string n) => SaveCanvas(Path.Combine(_shotDir!, n + ".png"));
        MatchScreen Demo(int mine, int theirs, ulong seed) => new(this, PremadeDecks.All[mine], PremadeDecks.All[theirs], seed, demo: true);
        void Mode(bool fancy) { _fancy = fancy; _draw.IsFancy = fancy; }
        int stage = _shotStage++;
        switch (stage)
        {
            case 13: Save("01-title"); break;
            case 14: Save("02-title-later"); Go(new DeckSelectScreen(this)); break;
            case 16: Save("03-deck-select"); Go(new DeckBuilderScreen(this, PremadeDecks.All[5].Clone(), set: 2)); break;
            case 24: Save("04-builder-sequel"); Go(new DeckBuilderScreen(this, PremadeDecks.All[0].Clone())); break;
            case 27: Save("05-builder-original"); Go(new HowToPlayScreen(this)); break;
            case 29: Save("06-how-to-play"); Go(Demo(5, 10, 12345)); break;
            case 45: Save("07-match"); break;
            case 55: Save("08-match-later"); break;
            case 61: Save("09-match-late"); Go(new MatchScreen(this, PremadeDecks.All[5], PremadeDecks.All[0], 7, demo: true, showcase: "RIF-018")); break;
            case 63: Save("10-champion"); Go(new MatchScreen(this, PremadeDecks.All[0], PremadeDecks.All[5], 9, demo: true, showcase: "CIN-110")); break;
            case 64: Save("11-area-spell"); Mode(false); Go(new MainMenuScreen(this)); break;
            case 66: Save("12-procedural-title"); Go(new DeckBuilderScreen(this, PremadeDecks.All[5].Clone(), set: 2)); break;
            case 68: Save("13-procedural-builder"); Go(Demo(5, 10, 12345)); break;
            case 90: Save("14-procedural-match"); Exit(); break;
        }
    }
}

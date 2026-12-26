using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RacingStreet.Audio;
using RacingStreet.Gfx;
using RacingStreet.Sim;
using RacingStreet.World;

namespace RacingStreet;

public enum GameState { Title, Playing, Paused, StageClear, GameOver, Victory }

/// <summary>Main game: owns state flow (title, play, pause, results) and wires input, sim and rendering.</summary>
public sealed class RacingGame : Game
{
    private static readonly Color Gold = new(255, 214, 80);

    private readonly GraphicsDeviceManager _gdm;
    private FancyScene? _art;
    private bool _fancy;
    private Canvas _canvas = null!;
    private readonly SceneRenderer _scene = new();
    private Sfx _sfx = null!;
    private readonly List<Track> _tracks = new();
    private bool _usingFallback;

    private GameState _state = GameState.Title;
    private Session _session = null!;
    private int _stageSel;
    private int _stageIndex;
    private int _score;
    private int _seedCounter = 100;
    private float _clock;

    private KeyboardState _prevKb;
    private GamePadState _prevPad;

    public RacingGame()
    {
        _gdm = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = Cfg.W,
            PreferredBackBufferHeight = Cfg.H,
            SynchronizeWithVerticalRetrace = true,
        };
        IsMouseVisible = false;
        Window.AllowUserResizing = true;
        Window.Title = "Racing Street - Providence, RI V0.0.2";
    }

    protected override void LoadContent()
    {
        _canvas = new Canvas(GraphicsDevice);
        _sfx = new Sfx();

        var file = StageLoader.TryLoad();
        if (file != null)
        {
            foreach (var stage in file.Stages)
            {
                try { _tracks.Add(TrackBuilder.Build(stage)); }
                catch (InvalidDataException ex) { Console.Error.WriteLine(ex.Message); }
            }
        }
        if (_tracks.Count == 0)
        {
            _usingFallback = true;
            _tracks.Add(TrackBuilder.Build(StageLoader.CreateFallback()));
        }
        StartDemo();
    }

    protected override void UnloadContent()
    {
        _art?.Dispose();
        _sfx.Dispose();
    }

    private Session NewSession(Track track, int score, float time, bool demo)
    {
        var s = new Session(track, score, time, demo, _seedCounter++);
        s.OnSfx = id => { if (!demo) _sfx.Play(id); };
        return s;
    }

    private void StartDemo() => _session = NewSession(_tracks[_stageSel], 0, 99f, demo: true);

    private void StartStage(int index, int score, float carriedTime)
    {
        _stageIndex = index;
        _score = score;
        var track = _tracks[index];
        _session = NewSession(track, score, track.StartTime + carriedTime, demo: false);
        _state = GameState.Playing;
    }

    // ------------------------------------------------------------------ input
    private InputState ReadInput()
    {
        var kb = Keyboard.GetState();
        var pad = GamePad.GetState(PlayerIndex.One);
        bool Pressed(Keys k) => kb.IsKeyDown(k) && !_prevKb.IsKeyDown(k);

        if (Pressed(Keys.F10))
        {
            _art ??= new FancyScene(GraphicsDevice);
            _fancy = !_fancy;
            Window.Title = "Racing Street - Providence, RI V0.0.2 - " + (_fancy ? "Fancy" : "Procedural");
        }

        float steer = 0f;
        if (kb.IsKeyDown(Keys.Left) || kb.IsKeyDown(Keys.A)) steer -= 1f;
        if (kb.IsKeyDown(Keys.Right) || kb.IsKeyDown(Keys.D)) steer += 1f;
        if (pad.IsConnected && Math.Abs(pad.ThumbSticks.Left.X) > 0.15f) steer = pad.ThumbSticks.Left.X;
        if (pad.IsConnected && pad.DPad.Left == ButtonState.Pressed) steer = -1f;
        if (pad.IsConnected && pad.DPad.Right == ButtonState.Pressed) steer = 1f;

        var inp = new InputState
        {
            Steer = Math.Clamp(steer, -1f, 1f),
            Throttle = kb.IsKeyDown(Keys.Up) || kb.IsKeyDown(Keys.W) || pad.Buttons.A == ButtonState.Pressed || pad.Triggers.Right > 0.2f,
            Brake = kb.IsKeyDown(Keys.Down) || kb.IsKeyDown(Keys.S) || pad.Buttons.B == ButtonState.Pressed || pad.Triggers.Left > 0.2f,
            Fire = kb.IsKeyDown(Keys.Space) || kb.IsKeyDown(Keys.LeftControl) || pad.Buttons.X == ButtonState.Pressed,
            Confirm = Pressed(Keys.Enter) || (pad.Buttons.Start == ButtonState.Pressed && _prevPad.Buttons.Start == ButtonState.Released),
            Pause = Pressed(Keys.Escape) || Pressed(Keys.P) || (pad.Buttons.Start == ButtonState.Pressed && _prevPad.Buttons.Start == ButtonState.Released),
            Left = Pressed(Keys.Left) || Pressed(Keys.A),
            Right = Pressed(Keys.Right) || Pressed(Keys.D),
            Mute = Pressed(Keys.M),
            Fullscreen = Pressed(Keys.F11),
        };
        _prevKb = kb;
        _prevPad = pad;
        return inp;
    }

    // ------------------------------------------------------------------ update
    protected override void Update(GameTime gameTime)
    {
        float dt = Math.Min((float)gameTime.ElapsedGameTime.TotalSeconds, 1f / 20f);
        _clock += dt;
        var inp = ReadInput();

        if (inp.Mute) _sfx.Muted = !_sfx.Muted;
        if (inp.Fullscreen) _gdm.ToggleFullScreen();

        switch (_state)
        {
            case GameState.Title:
                if (inp.Left && _stageSel > 0) { _stageSel--; StartDemo(); }
                if (inp.Right && _stageSel < _tracks.Count - 1) { _stageSel++; StartDemo(); }
                if (inp.Confirm) { StartStage(_stageSel, 0, 0f); break; }
                _session.Update(dt, _session.AutoDrive());
                if (_session.Ended || _session.Progress > 0.97f) StartDemo();
                if (inp.Pause) Exit();
                break;

            case GameState.Playing:
                if (inp.Pause) { _state = GameState.Paused; break; }
                _session.Update(dt, inp);
                if (_session.StageComplete && _session.EndTimer > 2.5f)
                    _state = GameState.StageClear;
                else if (_session.Failed && _session.EndTimer > 2.5f)
                    _state = GameState.GameOver;
                break;

            case GameState.Paused:
                if (inp.Pause || inp.Confirm) _state = GameState.Playing;
                break;

            case GameState.StageClear:
                _session.Update(dt, default);
                if (inp.Confirm)
                {
                    int next = _stageIndex + 1;
                    if (next < _tracks.Count) StartStage(next, _session.Score, _session.TimeLeft * 0.5f);
                    else { _score = _session.Score; _state = GameState.Victory; }
                }
                break;

            case GameState.GameOver:
            case GameState.Victory:
                _session.Update(dt, default);
                if (inp.Confirm) { _state = GameState.Title; StartDemo(); }
                break;
        }

        _scene.Advance(_session, dt);
        bool engine = _state == GameState.Playing && !_session.Ended;
        _sfx.UpdateEngine(_session.SpeedPercent, engine);

        base.Update(gameTime);
    }

    // ------------------------------------------------------------------ draw
    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.Black);
        _canvas.Begin();
        _scene.Draw(_canvas, _session, _fancy ? _art : null);

        switch (_state)
        {
            case GameState.Title: DrawTitle(); break;
            case GameState.Playing: Hud.Draw(_canvas, _session, _stageIndex + 1, _tracks.Count); break;
            case GameState.Paused:
                Hud.Draw(_canvas, _session, _stageIndex + 1, _tracks.Count);
                Overlay("PAUSED", "ESC OR ENTER TO RESUME");
                break;
            case GameState.StageClear:
                Hud.Draw(_canvas, _session, _stageIndex + 1, _tracks.Count);
                Overlay("STAGE COMPLETE", $"SCORE {_session.Score}   KILLS {_session.Kills}   ENTER FOR NEXT STAGE");
                break;
            case GameState.GameOver:
                Hud.Draw(_canvas, _session, _stageIndex + 1, _tracks.Count);
                Overlay("GAME OVER", $"{_session.FailReason}   SCORE {_session.Score}   ENTER FOR TITLE");
                break;
            case GameState.Victory:
                Overlay("YOU CLEARED PROVIDENCE", $"FINAL SCORE {_score}   ENTER FOR TITLE");
                break;
        }

        _canvas.End();
        base.Draw(gameTime);
    }

    private void Overlay(string title, string sub)
    {
        _canvas.Rect(0, 190, Cfg.W, 190, new Color(0, 0, 0, 150));
        _canvas.TextCentered(title, Cfg.W / 2f, 225, 8, Gold);
        _canvas.TextCentered(sub, Cfg.W / 2f, 320, 2.5f, Color.White);
    }

    private void DrawTitle()
    {
        var c = _canvas;
        c.Rect(0, 0, Cfg.W, Cfg.H, new Color(0, 0, 0, 70));
        c.TextCentered("RACING STREET", Cfg.W / 2f, 70, 12, new Color(255, 80, 90));
        c.TextCentered("RACING STREET", Cfg.W / 2f - 4, 66, 12, Gold, shadow: false);
        c.TextCentered("PROVIDENCE, RHODE ISLAND", Cfg.W / 2f, 176, 4, Color.White);

        var t = _tracks[_stageSel];
        c.Rect(Cfg.W / 2f - 380, 270, 760, 150, new Color(0, 0, 0, 150));
        c.TextCentered($"< STAGE {_stageSel + 1}/{_tracks.Count} >", Cfg.W / 2f, 284, 3, Gold);
        c.TextCentered(t.Name.ToUpperInvariant(), Cfg.W / 2f, 322, 4, Color.White);
        c.TextCentered(Truncate(t.Description.ToUpperInvariant(), 70), Cfg.W / 2f, 366, 1.8f, new Color(200, 210, 230));
        c.TextCentered($"{t.LengthMeters / 1000f:F1} KM  -  {t.Palette.Name}", Cfg.W / 2f, 390, 2, new Color(200, 210, 230));

        if (((int)(_clock * 2f) & 1) == 0)
            c.TextCentered("PRESS ENTER TO START", Cfg.W / 2f, 470, 4, Color.White);

        c.TextCentered("UP/W GAS   DOWN/S BRAKE   LEFT-RIGHT STEER   SPACE FIRE   M MUTE   F10 GRAPHICS   F11 FULLSCREEN", Cfg.W / 2f, 560, 1.8f, new Color(220, 220, 230));
        c.TextCentered("SHOOT HOSTILES, HIT CHECKPOINTS BEFORE TIME RUNS OUT", Cfg.W / 2f, 590, 1.8f, new Color(220, 220, 230));

        if (_usingFallback)
            c.TextCentered("NO OSM DATA FOUND - RUN TOOLS/OSMSTAGETOOL FOR REAL PROVIDENCE STREETS", Cfg.W / 2f, 630, 1.8f, new Color(255, 120, 100));

        c.TextCentered(Cfg.Attribution, Cfg.W / 2f, Cfg.H - 28, 1.8f, new Color(255, 255, 255, 220));
        c.Text("V0.0.2", 12, Cfg.H - 28, 1.8f, new Color(255, 255, 255, 220));
    }

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + ".";
}

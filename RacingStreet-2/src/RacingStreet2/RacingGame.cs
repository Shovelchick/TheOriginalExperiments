using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RacingStreet2.Audio;
using RacingStreet2.Render;
using RacingStreet2.Sim;
using RacingStreet2.UI;
using RacingStreet2.World;

namespace RacingStreet2;

public sealed class RacingGame : Game
{
    private enum Screen { Title, Race, Paused, Photo }

    private readonly GraphicsDeviceManager _graphics;
    private readonly LaunchOptions _options;
    private readonly FrameInfo _frame = new();

    private Renderer _renderer = null!;
    private Hud _hud = null!;
    private Synth _synth = null!;
    private Scene _scene = null!;
    private Kit _kit = null!;
    private CityData _city = null!;
    private Terrain _terrain = null!;
    private Route[] _routes = [];
    private Level? _level;
    private Session? _session;
    private int[] _best = [];

    private Screen _screen = Screen.Title;
    private int _selected, _stage;
    private int? _loading;
    private bool _loadingDrawn, _loadingAsTitle, _help, _record, _scored;
    private int _carried;
    private float _time;
    private KeyboardState _keys, _lastKeys;
    private GamePadState _pad, _lastPad;
    private Vector3 _photoPosition;
    private float _photoYaw, _photoPitch;
    private CameraState _camera;
    private float _noticeTime;
    private int _shotFrames;
    private readonly List<double> _times = [];
    private readonly Stopwatch _clock = new();

    public RacingGame(LaunchOptions options)
    {
        _options = options;
        _graphics = new GraphicsDeviceManager(this)
        {
            GraphicsProfile = GraphicsProfile.HiDef,
            PreferredBackBufferWidth = options.Width,
            PreferredBackBufferHeight = options.Height,
            SynchronizeWithVerticalRetrace = !options.Automated,
        };
        Content.RootDirectory = "Content";
        IsMouseVisible = false;
        IsFixedTimeStep = false;
        Window.AllowUserResizing = true;
        Window.Title = GameInfo.WindowTitle;
        InactiveSleepTime = TimeSpan.Zero;
    }

    protected override void LoadContent()
    {
        _renderer = new Renderer(GraphicsDevice, Content);
        _hud = new Hud(GraphicsDevice, Content);
        _synth = new Synth { Muted = _options.Mute || _options.Automated };
        _kit = new Kit(GraphicsDevice);
        _scene = new Scene(GraphicsDevice, _kit, _synth);
        _city = CityData.Load();
        _terrain = new Terrain(_city);
        _routes = [.. _city.Stages.Select(s => new Route(s, _city.Streets, _terrain))];
        _best = SaveData.Load(_routes.Length);
        _selected = Math.Clamp(_options.Stage, 0, _routes.Length - 1);
        Load(_selected, !_options.Automated || _options.Title);
    }

    private void Load(int stage, bool asTitle)
    {
        _loading = stage;
        _loadingAsTitle = asTitle;
        _loadingDrawn = false;
    }

    private void FinishLoading()
    {
        int stage = _loading!.Value;
        _loading = null;
        var route = _routes[stage];
        if (_level?.Route != route)
        {
            _level?.Dispose();
            _level = CityBuilder.Build(GraphicsDevice, _city, _terrain, _kit, route);
        }
        _stage = stage;
        _renderer.SetAtmosphere(Atmosphere.For(route.Theme));
        _scene.Reset();
        if (_loadingAsTitle)
        {
            _screen = Screen.Title;
            _session = new Session(route, demo: true, seed: stage + 5) { Distance = 160 };
            _synth.SetSong(0);
        }
        else
        {
            _screen = Screen.Race;
            _session = new Session(route, seed: Environment.TickCount, score: _carried);
            if (_options.Automated) _session = new Session(route, seed: 4);
            _synth.SetSong(route.Theme + 1);
        }
        _record = _scored = false;
        // Draw can run before the first Update step, so the camera has to be valid now.
        _camera = _scene.Camera(_session, _loadingAsTitle, _time);

        if (_options.Automated)
        {
            if (_options.At > 0) { _session.Distance = _options.At; _session.Actors.Clear(); }
            // Run the race forward without drawing, then let the renderer settle.
            for (float t = 0; t < _options.Seconds; t += 1f / 60)
            {
                _session.Armor = 100;
                _session.TimeLeft = MathF.Max(_session.TimeLeft, 30);
                Step(1f / 60, AutomatedInput());
            }
            _shotFrames = 0;
        }
    }

    private DriveInput AutomatedInput()
    {
        var input = _session!.AutoDrive();
        input.Boost = _session.Elapsed % 9 > 7;
        return input;
    }

    private bool Pressed(Keys key) => _keys.IsKeyDown(key) && _lastKeys.IsKeyUp(key);
    private bool Pressed(Buttons button) => _pad.IsButtonDown(button) && _lastPad.IsButtonUp(button);
    private bool Down(params Keys[] keys) => keys.Any(_keys.IsKeyDown);

    private DriveInput ReadInput()
    {
        float steer = _pad.ThumbSticks.Left.X;
        if (Down(Keys.A, Keys.Left) || _pad.IsButtonDown(Buttons.DPadLeft)) steer -= 1;
        if (Down(Keys.D, Keys.Right) || _pad.IsButtonDown(Buttons.DPadRight)) steer += 1;
        return new DriveInput
        {
            Steer = Math.Clamp(steer, -1, 1),
            Throttle = Down(Keys.W, Keys.Up) ? 1 : _pad.Triggers.Right,
            Brake = Down(Keys.S, Keys.Down) ? 1 : _pad.Triggers.Left,
            Fire = Down(Keys.Space, Keys.LeftControl, Keys.RightControl) || _pad.IsButtonDown(Buttons.X),
            Boost = Down(Keys.LeftShift, Keys.RightShift) || _pad.IsButtonDown(Buttons.A),
        };
    }

    protected override void Update(GameTime gameTime)
    {
        float dt = MathF.Min(0.05f, (float)gameTime.ElapsedGameTime.TotalSeconds);
        _lastKeys = _keys;
        _lastPad = _pad;
        _keys = IsActive && !_options.Automated ? Keyboard.GetState() : default;
        _pad = IsActive && !_options.Automated ? GamePad.GetState(PlayerIndex.One) : default;

        if (_loading.HasValue)
        {
            // Draw the loading card once before the slow build.
            if (_loadingDrawn) FinishLoading();
            return;
        }
        if (_session == null) return;

        if (Pressed(Keys.F11)) _graphics.ToggleFullScreen();
        if (Pressed(Keys.M)) _synth.Muted = !_synth.Muted;
        if (Pressed(Keys.F9))
        {
            _renderer.Quality = _renderer.Quality == Quality.High ? Quality.Medium : Quality.High;
            _noticeTime = 2.5f;
        }
        _noticeTime -= dt;
        if (Pressed(Keys.H)) _help = !_help;
        bool confirm = Pressed(Keys.Enter) || Pressed(Buttons.Start);

        switch (_screen)
        {
            case Screen.Title:
                int move = (Pressed(Keys.D) || Pressed(Keys.Right) || Pressed(Buttons.DPadRight) || Pressed(Buttons.LeftThumbstickRight) ? 1 : 0)
                           - (Pressed(Keys.A) || Pressed(Keys.Left) || Pressed(Buttons.DPadLeft) || Pressed(Buttons.LeftThumbstickLeft) ? 1 : 0);
                if (Pressed(Keys.Escape)) { if (_help) _help = false; else Exit(); }
                if (move != 0)
                {
                    _synth.Play(Cue.Select);
                    _selected = (_selected + move + _routes.Length) % _routes.Length;
                    Load(_selected, true);
                    return;
                }
                if (confirm && !_help)
                {
                    _synth.Play(Cue.Confirm);
                    _carried = 0;
                    Load(_selected, false);
                    return;
                }
                if (!_options.Automated) Step(dt, _session.AutoDrive());
                break;

            case Screen.Race:
                if (Pressed(Keys.C) || Pressed(Buttons.Y)) _scene.CameraMode = (_scene.CameraMode + 1) % 3;
                if (_session.Ended && _session.EndTimer > 1.2f)
                {
                    if (Pressed(Keys.R)) { _carried = 0; Load(_stage, false); return; }
                    if (Pressed(Keys.Q) || (confirm && (_session.Failed || _stage == _routes.Length - 1))) { Load(_stage, true); return; }
                    if (confirm) { _carried = _session.Score; _selected = _stage + 1; Load(_stage + 1, false); return; }
                }
                else if (Pressed(Keys.Escape) || Pressed(Keys.P) || Pressed(Buttons.Start) || (!IsActive && !_options.Automated))
                {
                    _screen = Screen.Paused;
                    break;
                }
                if (!_options.Automated) Step(dt, ReadInput());
                break;

            case Screen.Paused:
                if (confirm || Pressed(Keys.Escape) || Pressed(Keys.P)) { _screen = Screen.Race; _help = false; }
                else if (Pressed(Keys.R)) { _carried = 0; Load(_stage, false); }
                else if (Pressed(Keys.Q)) Load(_stage, true);
                else if (Pressed(Keys.F))
                {
                    var forward = Vector3.Normalize(_camera.Target - _camera.Position);
                    _photoPosition = _camera.Position;
                    _photoYaw = MathF.Atan2(forward.X, -forward.Z);
                    _photoPitch = MathF.Asin(forward.Y);
                    _screen = Screen.Photo;
                    _help = false;
                }
                break;

            case Screen.Photo:
                Fly(dt);
                if (Pressed(Keys.Escape) || Pressed(Keys.F)) _screen = Screen.Paused;
                break;
        }
        Sound();
    }

    private void Fly(float dt)
    {
        _photoYaw += ((Down(Keys.Right) ? 1 : 0) - (Down(Keys.Left) ? 1 : 0) + _pad.ThumbSticks.Right.X) * dt * 1.4f;
        _photoPitch = Math.Clamp(_photoPitch + ((Down(Keys.Up) ? 1 : 0) - (Down(Keys.Down) ? 1 : 0) + _pad.ThumbSticks.Right.Y) * dt, -1.4f, 1.4f);
        var forward = Look(_photoYaw, _photoPitch);
        var right = Vector3.Normalize(Vector3.Cross(forward, Vector3.Up));
        var move = forward * ((Down(Keys.W) ? 1 : 0) - (Down(Keys.S) ? 1 : 0) + _pad.ThumbSticks.Left.Y)
                   + right * ((Down(Keys.D) ? 1 : 0) - (Down(Keys.A) ? 1 : 0) + _pad.ThumbSticks.Left.X)
                   + Vector3.Up * ((Down(Keys.E) ? 1 : 0) - (Down(Keys.Q) ? 1 : 0));
        _photoPosition += move * dt * (Down(Keys.LeftShift) ? 90 : 25);
    }

    private static Vector3 Look(float yaw, float pitch) => new(MathF.Sin(yaw) * MathF.Cos(pitch), MathF.Sin(pitch), -MathF.Cos(yaw) * MathF.Cos(pitch));

    private void Step(float dt, DriveInput input)
    {
        var s = _session!;
        _time += dt;
        s.Update(dt, input);
        _scene.Consume(s);
        var air = Atmosphere.For(s.Route.Theme);
        _camera = _scene.Camera(s, _screen == Screen.Title, _time);
        _scene.Update(dt, _level!, s, air, _camera.Position);

        if (s.Ended && !_scored && !s.Demo)
        {
            _scored = true;
            if (!_options.Automated && s.Score > _best[_stage])
            {
                _best[_stage] = s.Score;
                _record = true;
                SaveData.Save(_best);
            }
        }
    }

    private void Sound()
    {
        var s = _session!;
        var air = Atmosphere.For(s.Route.Theme);
        bool racing = _screen == Screen.Race;
        float siren = 0;
        if (racing)
            foreach (var a in s.Actors)
                if (a.Kind == ActorKind.Interceptor) siren = MathF.Max(siren, 1 - MathF.Abs(a.Distance - s.Distance) / 90f);
        _synth.Update(new SoundState
        {
            Engine = racing,
            Speed = racing ? s.Speed / Session.BoostSpeed : 0,
            Throttle = racing && (Down(Keys.W, Keys.Up) || _pad.Triggers.Right > 0.1f) ? 1 : 0,
            Skid = racing && (s.Drifting || (s.Braking && s.Speed > 40)) ? 1 : 0,
            Rain = air.Rain ? (racing ? 1 : 0.5f) : 0,
            Siren = siren,
            MusicVolume = _screen == Screen.Title ? 0.85f : racing ? 0.55f : 0.2f,
        });
    }

    protected override void Draw(GameTime gameTime)
    {
        var parameters = GraphicsDevice.PresentationParameters;
        if (_loading.HasValue || _session == null || _level == null)
        {
            GraphicsDevice.SetRenderTarget(null);
            GraphicsDevice.Clear(new Color(6, 7, 12));
            _hud.Begin();
            _hud.Loading(_loading is int n && n < _routes.Length ? $"BUILDING {_routes[n].Name.ToUpperInvariant()}" : "LOADING");
            _hud.End();
            _loadingDrawn = true;
            return;
        }

        _clock.Restart();
        var s = _session;
        var air = Atmosphere.For(s.Route.Theme);
        _renderer.Resize(parameters.BackBufferWidth, parameters.BackBufferHeight);

        var camera = _camera;
        if (_screen == Screen.Photo)
            camera = new CameraState(_photoPosition, _photoPosition + Look(_photoYaw, _photoPitch), Vector3.Up, 55, camera.Focus);
        if (_options.Look is { Length: >= 6 } look)
        {
            // A fixed survey camera for checking landmarks.
            var target = new Vector3(look[0], look[1], look[2]);
            var from = target - Look(MathHelper.ToRadians(look[4]), MathHelper.ToRadians(-look[5])) * look[3];
            camera = new CameraState(from, target, Vector3.Up, 55, camera.Focus);
        }

        _frame.Clear();
        _frame.Camera = camera;
        _scene.Compose(_frame, s, air, _time);

        RenderTarget2D? capture = null;
        if (_options.Shot != null)
            capture = new RenderTarget2D(GraphicsDevice, parameters.BackBufferWidth, parameters.BackBufferHeight, false, SurfaceFormat.Color,
                DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        _renderer.Draw(_level, _frame, capture);

        if (_screen != Screen.Photo && _options.Look == null)
        {
            _hud.Begin();
            if (_screen == Screen.Title) _hud.Title(_routes, _selected, _best, _time);
            else
            {
                _hud.Race(s, _stage, _routes.Length, _time);
                if (s.Ended) _hud.Results(s, _stage == _routes.Length - 1, _best[_stage], _record);
                if (_screen == Screen.Paused) _hud.Paused();
            }
            if (_help) _hud.Help();
            _hud.End();
        }

        if (_noticeTime > 0)
        {
            _hud.Begin();
            _hud.Notice($"GRAPHICS: {_renderer.Quality.ToString().ToUpperInvariant()}");
            _hud.End();
        }
        if (capture != null) GraphicsDevice.SetRenderTarget(null);
        if (_options.Automated) Automate(capture);
        base.Draw(gameTime);
    }

    private void Automate(RenderTarget2D? capture)
    {
        // Forcing a read-back makes the frame time include the GPU's work.
        var pixel = new Color[1];
        if (capture == null) GraphicsDevice.GetBackBufferData(new Rectangle(0, 0, 1, 1), pixel, 0, 1);
        double ms = _clock.Elapsed.TotalMilliseconds;
        _shotFrames++;
        if (_options.Bench)
        {
            Step(1f / 60, AutomatedInput());
            _session!.Armor = 100;
            _session.TimeLeft = 60;
            if (_shotFrames > 30) _times.Add(ms);
            if (_shotFrames < 630) { capture?.Dispose(); return; }
            _times.Sort();
            Console.WriteLine($"Stage {_stage + 1}: median {_times[_times.Count / 2]:0.0} ms, 99th percentile {_times[_times.Count * 99 / 100]:0.0} ms, " +
                              $"{_renderer.DrawCalls} draw calls, {_level!.BuildingCount} buildings.");
            Exit();
        }
        else if (_shotFrames < 24)
        {
            Step(1f / 60, AutomatedInput());
        }
        else
        {
            using var stream = File.Create(_options.Shot!);
            capture!.SaveAsPng(stream, capture.Width, capture.Height);
            Console.WriteLine($"Saved {_options.Shot} (buildings {_level!.BuildingCount}, draw calls {_renderer.DrawCalls}, distance {_session!.Distance:0} of {_session.Route.Length:0} m).");
            Exit();
        }
        capture?.Dispose();
    }

    protected override void UnloadContent()
    {
        _level?.Dispose();
        _scene.Dispose();
        _renderer.Dispose();
        _hud.Dispose();
        _synth.Dispose();
    }
}

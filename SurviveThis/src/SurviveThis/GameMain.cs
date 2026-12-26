using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace SurviveThis;

public enum GameState { Title, Playing, LevelUp, Paused, GameOver, Victory }

/// <summary>Per-tick player intent, produced from real input or by the smoke-test bot.</summary>
public readonly record struct Intent(Vector2 Move, bool Confirm, bool Back, int Pick, bool Quit);

public sealed class GameMain : Game
{
    private readonly LaunchOptions _opts;
    private readonly GraphicsDeviceManager _gfx;
    private readonly InputState _input = new();
    private SpriteBatch _sb = null!;
    private PixelFont _font = null!;
    private World _world = new();
    private GameState _state = GameState.Title;
    private List<Choice> _choices = [];
    private bool _startPick;
    private int _sel;
    private float _titleTime, _toast;
    private int _bestKills;
    private float _bestTime;

    // Smoke-test bookkeeping.
    private readonly List<string> _log = [];
    private readonly HashSet<int> _shotsTaken = [];
    private string? _pendingShot;
    private int _levelUpsTaken;
    private bool _menuShot, _endShot;
    private int _lastToggle;

    public GameMain(LaunchOptions opts)
    {
        _opts = opts;
        _gfx = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = World.ViewW,
            PreferredBackBufferHeight = World.ViewH,
            SynchronizeWithVerticalRetrace = !opts.Smoke,
        };
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.Title = "Survive This!";
        if (opts.Smoke)
        {
            IsFixedTimeStep = false;
        }
    }

    protected override void LoadContent()
    {
        Art.Load(GraphicsDevice);
        FancyArt.Load(GraphicsDevice);
        _font = new PixelFont(GraphicsDevice);
        _sb = new SpriteBatch(GraphicsDevice);
        Sfx.Init(!_opts.Smoke);
        if (_opts.Fancy) SetFancy(true);
    }

    // ------------------------------------------------------------- update

    protected override void Update(GameTime gameTime)
    {
        _input.Update();
        if (_input.Pressed(Keys.F10)) SetFancy(!Settings.Fancy);
        if (_toast > 0f) _toast -= (float)gameTime.ElapsedGameTime.TotalSeconds;
        UpdateAudio();
        float frameDt = Math.Min((float)gameTime.ElapsedGameTime.TotalSeconds, 1f / 15f);

        if (_opts.Smoke)
        {
            for (int i = 0; i < _opts.TimeScale && Running; i++) Tick(1f / 60f, BotIntent());
        }
        else if (IsActive)
        {
            Tick(frameDt, new Intent(_input.Move, _input.Confirm, _input.Back, _input.NumberPressed(), _input.Pressed(Keys.Q)));
        }
        base.Update(gameTime);
    }

    private bool Running = true;

    private void Tick(float dt, Intent it)
    {
        _titleTime += dt;
        switch (_state)
        {
            case GameState.Title:
                if (it.Confirm) StartRun();
                break;

            case GameState.Playing:
                if (it.Back) { _state = GameState.Paused; break; }
                _world.Update(dt, it.Move);
                AfterWorldUpdate();
                break;

            case GameState.LevelUp:
                UpdateChoiceMenu(it);
                break;

            case GameState.Paused:
                if (it.Back) _state = GameState.Playing;
                else if (it.Quit) { _state = GameState.Title; }
                break;

            case GameState.GameOver:
                if (it.Confirm) StartRun();
                else if (it.Quit) _state = GameState.Title;
                break;

            case GameState.Victory:
                _world.Update(dt, Vector2.Zero);
                if (it.Confirm) StartRun();
                else if (it.Quit) _state = GameState.Title;
                break;
        }
    }

    private void StartRun()
    {
        _world = new World();
        _choices = Upgrades.StartingChoices();
        _startPick = true;
        _sel = 1;
        _state = GameState.LevelUp;
    }

    private void AfterWorldUpdate()
    {
        if (_world.PlayerDead)
        {
            RecordBest();
            _state = GameState.GameOver;
        }
        else if (_world.Won)
        {
            RecordBest();
            _state = GameState.Victory;
        }
        else if (_world.PendingLevelUps > 0)
        {
            _world.PendingLevelUps--;
            _choices = Upgrades.Roll(_world, 3);
            _startPick = false;
            _sel = 1;
            _state = GameState.LevelUp;
            Sfx.LevelUp();
            if (Settings.Fancy) Voice.Say("levelup", 0);
        }
    }

    // ------------------------------------------------------- fancy mode / audio

    private void SetFancy(bool on)
    {
        Settings.Fancy = on;
        _toast = 2.2f;
        if (on && !_opts.Smoke)
        {
            Music.StartRendering();
            Voice.StartRendering();
        }
    }

    private void UpdateAudio()
    {
        if (_opts.Smoke) return;
        Voice.Update();
        float vol = _state switch { GameState.Paused => 0.15f, GameState.LevelUp => 0.3f, GameState.GameOver => 0.25f, _ => 0.5f };
        Music.Update(Settings.Fancy, vol);

        // Hand queued announcements to the voice (a banner was already shown by the world).
        while (_world.Announcements.TryDequeue(out var a))
            if (Settings.Fancy) Voice.Say(a.Key, a.Priority);
    }

    private void RecordBest()
    {
        _bestKills = Math.Max(_bestKills, _world.Kills);
        _bestTime = Math.Max(_bestTime, _world.Time);
    }

    private static Rectangle CardRect(int i, int count)
    {
        const int w = 330, h = 330, gap = 28;
        int total = count * w + (count - 1) * gap;
        return new Rectangle((World.ViewW - total) / 2 + i * (w + gap), 230, w, h);
    }

    private void UpdateChoiceMenu(Intent it)
    {
        int n = _choices.Count;
        int pick = -1;

        if (_input.NavLeft && !_opts.Smoke) _sel = (_sel + n - 1) % n;
        if (_input.NavRight && !_opts.Smoke) _sel = (_sel + 1) % n;
        if (_input.MouseMoved && !_opts.Smoke)
            for (int i = 0; i < n; i++)
                if (CardRect(i, n).Contains(_input.MousePos)) _sel = i;

        if (it.Pick >= 0 && it.Pick < n) pick = it.Pick;
        else if (it.Confirm) pick = _sel;
        else if (_input.Clicked && !_opts.Smoke)
            for (int i = 0; i < n; i++)
                if (CardRect(i, n).Contains(_input.MousePos)) pick = i;

        if (pick < 0) return;
        _choices[pick].Apply(_world);
        _levelUpsTaken++;
        Sfx.Gem();
        _state = GameState.Playing;
        if (_world.PendingLevelUps > 0) AfterWorldUpdate();
    }

    // ----------------------------------------------------------- smoke bot

    private Intent BotIntent()
    {
        switch (_state)
        {
            case GameState.Title:
                return new Intent(Vector2.Zero, true, false, -1, false);
            case GameState.LevelUp:
                if (_opts.ShotsDir != null && !_menuShot && _levelUpsTaken >= 3)
                {
                    _menuShot = true;
                    _pendingShot = Path.Combine(_opts.ShotsDir, "levelup-menu.png");
                }
                if (_pendingShot != null) return new Intent(Vector2.Zero, false, false, -1, false);
                int best = 0;
                for (int i = 0; i < _choices.Count; i++)
                    if (_choices[i].Tag.StartsWith("LEVEL")) { best = i; break; }
                return new Intent(Vector2.Zero, false, false, best, false);
            case GameState.GameOver:
            case GameState.Victory:
                if (_opts.ShotsDir != null && !_endShot)
                {
                    _endShot = true;
                    _pendingShot = Path.Combine(_opts.ShotsDir, _state == GameState.Victory ? "victory.png" : "gameover.png");
                    return default;
                }
                if (_pendingShot != null) return default;
                FinishSmoke();
                return default;
        }

        MaybeShot();
        if (_opts.God) _world.P.Hp = _world.P.MaxHp;
        if (_opts.Toggle && (int)(_world.Time / 15f) != _lastToggle) { _lastToggle = (int)(_world.Time / 15f); SetFancy(!Settings.Fancy); _log.Add($"toggled at {_world.Time:F0}s -> fancy={Settings.Fancy}"); }

        // Flee from nearby enemies, drift towards gems, otherwise orbit.
        Vector2 steer = Vector2.Zero;
        foreach (var e in _world.Enemies)
        {
            Vector2 d = _world.P.Pos - e.Pos;
            float l = d.Length();
            if (l < 110f && l > 0.1f) steer += d / l * (110f - l) / 110f * 2f;
        }
        var gem = _world.Gems.OrderBy(g => Vector2.DistanceSquared(g.Pos, _world.P.Pos)).FirstOrDefault();
        if (gem != null) steer += Vec.Dir(gem.Pos - _world.P.Pos) * 0.9f;
        steer += new Vector2(-MathF.Sin(_world.Time * 0.4f), MathF.Cos(_world.Time * 0.4f)) * 0.3f;
        if (steer.LengthSquared() > 1f) steer.Normalize();

        if (_world.Time >= _opts.SmokeSeconds) FinishSmoke();
        return new Intent(steer, false, false, -1, false);
    }

    private void MaybeShot()
    {
        if (_opts.ShotsDir == null) return;
        int mark = (int)(_world.Time / 60f);
        if (mark > 0 && _shotsTaken.Add(mark) && (mark is 1 or 3 or 6 or 9))
            _pendingShot = Path.Combine(_opts.ShotsDir, $"t{mark:00}min.png");
    }

    private void FinishSmoke()
    {
        if (!Running) return;
        Running = false;
        _log.Add($"state={_state} time={_world.Time:F1}s level={_world.P.Level} kills={_world.Kills} hp={_world.P.Hp:F0}/{_world.P.MaxHp:F0} " +
                 $"enemies={_world.Enemies.Count} gems={_world.Gems.Count} weapons={string.Join(",", _world.P.Weapons.Select(w => $"{w.Name}L{w.Level}"))} " +
                 $"levelUpsTaken={_levelUpsTaken} lastHitBy={_world.LastHitBy} boss={(_world.ActiveBoss != null)}");
        File.WriteAllLines(Path.Combine(_opts.ShotsDir ?? AppContext.BaseDirectory, "smoke-report.txt"), _log);
        Exit();
    }

    // --------------------------------------------------------------- draw

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(14, 20, 24));

        if (_state == GameState.Title)
        {
            DrawTitle();
        }
        else
        {
            _world.Draw(_sb, _font);
            _world.DrawVignette(_sb);
            _sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
            DrawHud();
            switch (_state)
            {
                case GameState.LevelUp: DrawChoiceMenu(); break;
                case GameState.Paused: DrawPaused(); break;
                case GameState.GameOver: DrawEnd(false); break;
                case GameState.Victory: DrawEnd(true); break;
            }
            _sb.End();
        }

        if (_toast > 0f)
        {
            _sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
            string msg = Settings.Fancy ? "FANCY MODE" : "PROCEDURAL MODE";
            float a = Math.Min(1f, _toast * 2f);
            _sb.Rect(new Rectangle(0, 676, World.ViewW, 44), Color.Black * (0.55f * a));
            _font.DrawCentered(_sb, $"{msg} - F10 TO SWITCH", new Vector2(World.ViewW / 2f, 688), 3, new Color(120, 220, 255) * a);
            _sb.End();
        }

        base.Draw(gameTime);

        if (_pendingShot != null)
        {
            var px = new Color[World.ViewW * World.ViewH];
            GraphicsDevice.GetBackBufferData(px);
            using var tex = new Texture2D(GraphicsDevice, World.ViewW, World.ViewH);
            tex.SetData(px);
            Directory.CreateDirectory(Path.GetDirectoryName(_pendingShot)!);
            using var fs = File.Create(_pendingShot);
            tex.SaveAsPng(fs, World.ViewW, World.ViewH);
            _pendingShot = null;
        }
    }

    private void DrawTitle()
    {
        _sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        _sb.Draw(Art.Vignette, new Rectangle(0, 0, World.ViewW, World.ViewH), Color.White);
        _sb.End();
        _sb.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp);
        float flick = 0.85f + 0.15f * MathF.Sin(_titleTime * 7f) * MathF.Sin(_titleTime * 3.1f);
        _sb.Glow(new Vector2(640, 250), 330f * flick, new Color(150, 80, 20) * 0.7f);
        _sb.Glow(new Vector2(640, 250), 120f * flick, new Color(255, 180, 80) * 0.6f);
        _sb.End();
        _sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        _font.DrawCentered(_sb, "SURVIVE THIS!", new Vector2(640, 190), 14, new Color(255, 205, 120));
        _font.DrawCentered(_sb, "SURVIVE THE LONG NIGHT", new Vector2(640, 310), 4, new Color(160, 210, 230));
        _font.DrawCentered(_sb, "HOLD OUT UNTIL DAWN - 10 MINUTES", new Vector2(640, 370), 3, new Color(200, 200, 210));
        if ((int)(_titleTime * 2f) % 2 == 0)
            _font.DrawCentered(_sb, "PRESS ENTER TO BEGIN", new Vector2(640, 460), 4, Color.White);
        _font.DrawCentered(_sb, "WASD OR ARROWS TO MOVE - WEAPONS FIRE AUTOMATICALLY", new Vector2(640, 560), 2, new Color(170, 170, 180));
        _font.DrawCentered(_sb, "COLLECT GEMS TO LEVEL UP - ESC TO PAUSE", new Vector2(640, 590), 2, new Color(170, 170, 180));
        _font.DrawCentered(_sb, $"F10: GRAPHICS MODE - {(Settings.Fancy ? "FANCY" : "PROCEDURAL")}", new Vector2(640, 620), 2, new Color(120, 220, 255));
        if (_bestTime > 0)
            _font.DrawCentered(_sb, $"BEST: {FormatTime(_bestTime)} - {_bestKills} KILLS", new Vector2(640, 650), 2, new Color(255, 205, 120));
        _sb.End();
    }

    private static string FormatTime(float t) => $"{(int)t / 60:00}:{(int)t % 60:00}";

    private void DrawHud()
    {
        var p = _world.P;
        // XP bar across the top.
        _sb.Rect(new Rectangle(0, 0, World.ViewW, 18), Color.Black * 0.6f);
        _sb.Rect(new Rectangle(0, 0, (int)(World.ViewW * Math.Clamp(p.Xp / p.XpNext, 0f, 1f)), 18), new Color(90, 220, 170));
        _font.DrawCentered(_sb, $"LV {p.Level}", new Vector2(World.ViewW / 2f - 200, 2), 2, Color.White);

        _font.DrawCentered(_sb, FormatTime(_world.Time), new Vector2(World.ViewW / 2f, 26), 4, Color.White);
        string left = FormatTime(Math.Max(0, World.DawnTime - _world.Time));
        _font.DrawCentered(_sb, $"DAWN IN {left}", new Vector2(World.ViewW / 2f, 62), 2, new Color(255, 205, 120));

        // Health bar.
        const int bx = 16, by = 30, bw = 260, bh = 22;
        _sb.Rect(new Rectangle(bx - 2, by - 2, bw + 4, bh + 4), Color.Black * 0.7f);
        _sb.Rect(new Rectangle(bx, by, (int)(bw * Math.Clamp(p.Hp / p.MaxHp, 0f, 1f)), bh), new Color(210, 60, 70));
        _font.Draw(_sb, $"{(int)MathF.Ceiling(p.Hp)}/{(int)p.MaxHp}", new Vector2(bx + 8, by + 4), 2, Color.White);

        _font.Draw(_sb, $"KILLS {_world.Kills}", new Vector2(World.ViewW - 16 - _font.Measure($"KILLS {_world.Kills}", 3), 28), 3, Color.White);

        // Weapons and charms.
        int y = World.ViewH - 24;
        foreach (var w in _world.P.Weapons.AsEnumerable().Reverse())
        {
            _sb.Circle(new Vector2(28, y + 7), 9f, w.Accent);
            _font.Draw(_sb, $"{w.Name} LV{w.Level}{(w.Level >= Weapon.MaxLevel ? " MAX" : "")}", new Vector2(46, y), 2, Color.White);
            y -= 26;
        }
        y = World.ViewH - 24;
        foreach (var kv in _world.P.Passives.Reverse())
        {
            string t = $"{kv.Key.Name} {kv.Value}";
            _font.Draw(_sb, t, new Vector2(World.ViewW - 46 - _font.Measure(t, 2), y), 2, new Color(220, 220, 230));
            _sb.Circle(new Vector2(World.ViewW - 28, y + 7), 7f, kv.Key.Color);
            y -= 24;
        }

        // Boss bar and banners.
        if (_world.ActiveBoss is { } boss && !boss.Dead)
        {
            int w = 560, x = (World.ViewW - w) / 2;
            _sb.Rect(new Rectangle(x - 2, 96, w + 4, 20), Color.Black * 0.7f);
            _sb.Rect(new Rectangle(x, 98, (int)(w * Math.Clamp(boss.Hp / boss.MaxHp, 0f, 1f)), 16), new Color(190, 40, 90));
            _font.DrawCentered(_sb, boss.Def.Name.ToUpperInvariant(), new Vector2(World.ViewW / 2f, 120), 2, new Color(255, 200, 120));
        }
        if (_world.BannerTime > 0f && _world.Banner != null)
            _font.DrawCentered(_sb, _world.Banner, new Vector2(World.ViewW / 2f, 170), 5, new Color(255, 220, 140) * Math.Min(1f, _world.BannerTime));
    }

    private void DrawChoiceMenu()
    {
        _sb.Rect(new Rectangle(0, 0, World.ViewW, World.ViewH), Color.Black * 0.7f);
        string title = _startPick ? "CHOOSE YOUR FIRST GIFT" : "LEVEL UP!";
        _font.DrawCentered(_sb, title, new Vector2(World.ViewW / 2f, 120), 7, new Color(255, 215, 120));
        if (!_startPick) _font.DrawCentered(_sb, $"YOU REACHED LEVEL {_world.P.Level}", new Vector2(World.ViewW / 2f, 185), 2, new Color(190, 190, 200));

        int n = _choices.Count;
        for (int i = 0; i < n; i++)
        {
            var c = _choices[i];
            Rectangle r = CardRect(i, n);
            bool sel = i == _sel;
            if (sel) r.Inflate(8, 8);
            _sb.Rect(new Rectangle(r.X - 3, r.Y - 3, r.Width + 6, r.Height + 6), sel ? c.Color : c.Color * 0.45f);
            _sb.Rect(r, new Color(22, 28, 36));
            _sb.Rect(new Rectangle(r.X, r.Y, r.Width, 8), c.Color);

            _sb.Circle(new Vector2(r.Center.X, r.Y + 78), 34f, c.Color * 0.35f);
            _sb.Circle(new Vector2(r.Center.X, r.Y + 78), 22f, c.Color);
            _sb.Circle(new Vector2(r.Center.X, r.Y + 78), 9f, Color.White * 0.9f);

            int ty = r.Y + 128;
            foreach (string line in _font.Wrap(c.Title.ToUpperInvariant(), r.Width - 30, 3))
            {
                _font.DrawCentered(_sb, line, new Vector2(r.Center.X, ty), 3, Color.White);
                ty += 28;
            }
            _font.DrawCentered(_sb, c.Tag, new Vector2(r.Center.X, ty + 2), 2, c.Color);
            ty += 30;
            foreach (string line in _font.Wrap(c.Desc.ToUpperInvariant(), r.Width - 40, 2))
            {
                _font.DrawCentered(_sb, line, new Vector2(r.Center.X, ty), 2, new Color(200, 205, 215));
                ty += 22;
            }
            _font.DrawCentered(_sb, (i + 1).ToString(), new Vector2(r.Center.X, r.Bottom - 30), 3, new Color(150, 150, 165));
        }
        _font.DrawCentered(_sb, "CLICK, PRESS 1-3, OR USE ARROWS AND ENTER", new Vector2(World.ViewW / 2f, 640), 2, new Color(170, 170, 185));
    }

    private void DrawPaused()
    {
        _sb.Rect(new Rectangle(0, 0, World.ViewW, World.ViewH), Color.Black * 0.6f);
        _font.DrawCentered(_sb, "PAUSED", new Vector2(World.ViewW / 2f, 270), 10, Color.White);
        _font.DrawCentered(_sb, "ESC OR P TO RESUME", new Vector2(World.ViewW / 2f, 390), 3, new Color(200, 200, 210));
        _font.DrawCentered(_sb, "Q TO ABANDON THE RUN", new Vector2(World.ViewW / 2f, 430), 3, new Color(200, 200, 210));
    }

    private void DrawEnd(bool won)
    {
        _sb.Rect(new Rectangle(0, 0, World.ViewW, World.ViewH), (won ? new Color(60, 40, 10) : new Color(30, 0, 0)) * 0.7f);
        _font.DrawCentered(_sb, won ? "YOU SURVIVED THE NIGHT" : "THE LANTERN GOES OUT", new Vector2(World.ViewW / 2f, 200), won ? 7 : 8,
            won ? new Color(255, 225, 140) : new Color(230, 90, 90));
        _font.DrawCentered(_sb, $"SURVIVED {FormatTime(_world.Time)}", new Vector2(World.ViewW / 2f, 320), 4, Color.White);
        _font.DrawCentered(_sb, $"LEVEL {_world.P.Level} - {_world.Kills} FOES VANQUISHED", new Vector2(World.ViewW / 2f, 370), 3, new Color(200, 205, 215));
        _font.DrawCentered(_sb, "ENTER TO TRY AGAIN - Q FOR TITLE", new Vector2(World.ViewW / 2f, 470), 3, new Color(200, 200, 210));
    }
}

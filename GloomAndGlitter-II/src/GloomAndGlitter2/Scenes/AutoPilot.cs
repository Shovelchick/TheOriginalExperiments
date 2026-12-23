using GloomAndGlitter2.Core;
using GloomAndGlitter2.Entities;
using GloomAndGlitter2.Save;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GloomAndGlitter2.Scenes;

/// <summary>
/// Scripted tour used with <c>--capture &lt;dir&gt;</c>: drives input, warps between rooms and
/// saves PNG screenshots. Handy for README images and for smoke-testing rendering headlessly.
/// </summary>
internal sealed class AutoPilot
{
    private readonly GlitterGame _g;
    private readonly string _dir;
    private readonly List<(float at, Action act)> _steps = new();
    private readonly HashSet<GameAction> _held = new();
    private float _t;
    private int _next;
    private string? _shot;

    public AutoPilot(GlitterGame g, string dir, bool bossRush)
    {
        _g = g;
        _dir = dir;
        BossRush = bossRush;
        Directory.CreateDirectory(dir);
        Environment.SetEnvironmentVariable("GG_SAVE_DIR", Path.Combine(dir, "save"));
        if (!bossRush) Build();
        else g.Exiting += (_, _) => { if (!_finished) File.WriteAllLines(Path.Combine(_dir, "bossrush.txt"), _report.Append($"ABORTED during {Rush[Math.Max(0, _rushIndex)].boss}: the window was closed")); };
    }

    public bool BossRush { get; }
    public bool WantsFrame => _shot != null;

    // ------------------------------------------------------------ boss rush (automated balance/soft-lock check)

    private static readonly (string level, string boss)[] Rush =
    [
        ("manor2", "swatch"), ("manor4", "eggshell"), ("neon2", "bouncer"), ("neon4", "dirge"), ("disco2", "chrome"),
        ("disco3", "tidepool"), ("ball2", "critic"), ("ball3", "beigelux"), ("cit2", "chancellor"), ("cit3", "baroness"),
    ];
    private int _rushIndex = -1;
    private float _rushTime, _tapTimer;
    private readonly List<string> _report = new();
    private GameState? _rushState;

    private void UpdateRush(float dt, Scene scene)
    {
        _held.Clear();
        if (_rushIndex < 0 || (scene is GameplayScene gs0 && gs0.State.Flag($"boss:{Rush[_rushIndex].boss}") && _rushIndex < Rush.Length - 1 && _rushTime > 0.5f))
        {
            if (_rushIndex >= 0) { _report.Add($"PASS {Rush[_rushIndex].boss} in {_rushTime:0.0}s"); _shot = $"rush_{_rushIndex}_{Rush[_rushIndex].boss}_defeated"; }
            _rushIndex++;
            _rushTime = 0;
            _rushState ??= MakeRushState();
            var (lvl, _) = Rush[_rushIndex];
            var entry = new World.Level(World.WorldData.Level(lvl)).FindMarker('S') != null ? 'S' : 'W';
            _g.ChangeScene(new GameplayScene(_g, _rushState, lvl, entry));
            return;
        }
        if (scene is CreditsScene)
        {
            _report.Add($"PASS baroness in {_rushTime:0.0}s (credits reached)");
            Finish();
            return;
        }
        if (scene is not GameplayScene s) return;
        _rushTime += dt;
        if (_rushTime > 400) { _report.Add($"FAIL {Rush[_rushIndex].boss}: not defeated after 400s, {s.Boss?.Hp} HP left"); Finish(); return; }
        if (s.Overlay is DialogBox d) { _tapTimer -= dt; if (_tapTimer <= 0) { _held.Add(GameAction.Confirm); _tapTimer = 0.05f; } return; }
        if (s.Overlay != null) { s.Overlay = null; return; }
        s.Player.Invuln = 0.5f; // god mode: we are testing the bosses, not the bot
        s.Player.Hp = s.Player.MaxHp(s);
        var target = s.Boss?.Center ?? s.Level.FindMarker('B')?.Feet ?? s.Player.Center;
        var dx = target.X - s.Player.Center.X;
        var dy = target.Y - s.Player.Center.Y;
        if (MathF.Abs(dx) > 50) _held.Add(dx > 0 ? GameAction.Right : GameAction.Left);
        else if (MathF.Abs(dx) < 20) _held.Add(dx > 0 ? GameAction.Left : GameAction.Right);
        if (dy < -40 && MathF.Abs(dx) < 60) _held.Add(GameAction.Up);
        if ((int)(_rushTime * 10) % 2 == 0) _held.Add(GameAction.Attack);
        if ((int)(_rushTime * 2) % 7 == 0) _held.Add(GameAction.Jump);
    }

    private static GameState MakeRushState()
    {
        var s = GameState.NewGame();
        foreach (var id in new[] { "strut", "bomb", "deathdrop", "lipstick", "corset", "heels" }) s.Inventory.Add(id);
        foreach (var id in new[] { "lipstick", "corset", "heels" }) s.Inventory.Equip(id);
        return s;
    }

    private bool _finished;

    private void Finish()
    {
        _finished = true;
        File.WriteAllLines(Path.Combine(_dir, "bossrush.txt"), _report);
        foreach (var r in _report) Console.WriteLine(r);
        _g.Exit();
    }

    public bool Held(GameAction a) => _held.Contains(a);

    private GameplayScene? Play => _g.GetType().GetField("_scene", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(_g) as GameplayScene;

    private void At(float t, Action a) => _steps.Add((t, a));

    private void Tap(float t, GameAction a) { At(t, () => _held.Add(a)); At(t + 0.05f, () => _held.Remove(a)); }

    private void Warp(float t, string level, char marker, GameState? state = null) => At(t, () =>
    {
        var s = state ?? Play?.State ?? GameState.NewGame();
        _g.ChangeScene(new GameplayScene(_g, s, level, marker));
    });

    private void Shot(float t, string name) => At(t, () => _shot = name);

    private static GameState Loaded(params string[] extra)
    {
        var s = GameState.NewGame();
        foreach (var id in extra) s.Inventory.Add(id);
        return s;
    }

    private void Build()
    {
        Shot(0.9f, "00_title_entrance");
        Shot(4.3f, "01_title");
        Shot(5.6f, "01_title_b");
        Tap(6.0f, GameAction.Confirm);                  // New Game
        Shot(7.4f, "02_intro_dialog");
        At(7.6f, () => { if (Play?.Overlay is DialogBox d) d.Skip(); if (Play != null) Play.Overlay = null; });
        At(7.8f, () => _held.Add(GameAction.Right));
        Shot(9.2f, "03_foyer_run");
        At(9.4f, () => _held.Remove(GameAction.Right));
        Tap(9.5f, GameAction.Pose);
        Shot(9.8f, "04_pose");

        var dressed = Loaded("strut", "bomb", "deathdrop", "tiara", "corset", "heels", "boa", "sabre", "rapier", "cape", "rose", "tonic");
        foreach (var id in new[] { "tiara", "corset", "heels", "cape", "sabre" }) dressed.Inventory.Equip(id);
        dressed.Glitter = 420;

        float t = 11;
        foreach (var (level, entry, dir, name) in new[]
                 {
                     ("neon1", '1', GameAction.Right, "05_neon"),
                     ("disco1", '2', GameAction.Right, "06_disco"),
                     ("ball1", '3', GameAction.Right, "07_ballroom"),
                     ("cit1", 'W', GameAction.Right, "08_citadel"),
                 })
        {
            Warp(t, level, entry, dressed);
            At(t + 0.3f, () => _held.Add(dir));
            At(t + 2.2f, () => _held.Remove(dir));
            Tap(t + 1.9f, GameAction.Attack);
            Shot(t + 2.0f, name);
            t += 3f;
        }
        // Death Drop: jump, then down + attack at the top of the arc.
        Warp(t, "manor1", 'S', dressed);
        Tap(t + 0.5f, GameAction.Jump);
        At(t + 0.75f, () => _held.Add(GameAction.Down));
        Tap(t + 0.8f, GameAction.Attack);
        Shot(t + 0.95f, "09_death_drop");
        At(t + 1.1f, () => _held.Remove(GameAction.Down));
        t += 2.5f;

        foreach (var (level, entry, dir, name) in new[]
                 {
                     ("manor4", 'S', GameAction.Right, "10_boss_eggshell"),
                     ("neon4", 'S', GameAction.Right, "11_boss_dirge"),
                     ("ball3", 'S', GameAction.Right, "12_boss_beige_lux"),
                     ("cit3", 'S', GameAction.Right, "13_boss_baroness"),
                 })
        {
            Warp(t, level, entry, dressed);
            At(t + 0.3f, () => _held.Add(dir));
            At(t + 2.4f, () => _held.Remove(dir));
            Shot(t + 2.5f, name + "_dialog");
            At(t + 2.7f, () => { if (Play?.Overlay is DialogBox d) d.Skip(); if (Play != null) Play.Overlay = null; });
            At(t + 2.8f, () => _held.Add(GameAction.Attack));
            At(t + 4.6f, () => _held.Remove(GameAction.Attack));
            Shot(t + 5.0f, name);
            t += 6f;
        }
        Warp(t, "cit1", 'W', dressed);
        Tap(t + 0.5f, GameAction.Inventory);
        Shot(t + 1.0f, "14_wardrobe");
        Tap(t + 1.2f, GameAction.Inventory);
        Tap(t + 1.6f, GameAction.Map);
        Shot(t + 2.1f, "15_map");
        Tap(t + 2.3f, GameAction.Map);
        At(t + 2.6f, () => _g.ChangeScene(new CreditsScene(_g, dressed)));
        Shot(t + 7f, "16_credits");
        At(t + 7.5f, () => _g.Exit());
    }

    public void Update(float dt, Scene scene)
    {
        if (BossRush) { UpdateRush(dt, scene); return; }
        _t += dt;
        while (_next < _steps.Count && _steps.OrderBy(s => s.at).ElementAt(_next).at <= _t)
        {
            _steps.OrderBy(s => s.at).ElementAt(_next).act();
            _next++;
        }
    }

    public void AfterDraw(SpriteBatch sb)
    {
        if (_shot == null) return;
        PngWriter.Save(_g.GrabFrame(sb), Path.Combine(_dir, _shot + ".png"), 1);
        Console.WriteLine($"captured {_shot}");
        _shot = null;
    }
}

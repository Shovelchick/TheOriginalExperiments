using GloomAndGlitter.Core;
using GloomAndGlitter.Entities;
using GloomAndGlitter.Save;
using Microsoft.Xna.Framework;

namespace GloomAndGlitter.Scenes;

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
    }

    public bool BossRush { get; }
    public bool WantsFrame => _shot != null;

    // ------------------------------------------------------------ boss rush (automated balance/soft-lock check)

    private static readonly (string level, string boss)[] Rush =
    [
        ("cath2", "vesper"), ("cath3", "morrowgrave"), ("cata2", "warden"), ("cata3", "marrow"),
        ("cem2", "blackfang"), ("cem3", "selenne"), ("spire2", "hollowmere"), ("spire3", "vauclair"),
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
            _report.Add($"PASS vauclair in {_rushTime:0.0}s (credits reached)");
            Finish();
            return;
        }
        if (scene is not GameplayScene s) return;
        _rushTime += dt;
        if (_rushTime > 150) { _report.Add($"FAIL {Rush[_rushIndex].boss}: not defeated after 150s"); Finish(); return; }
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
        foreach (var id in new[] { "sashay", "strut", "bomb", "lipstick", "corset", "heels" }) s.Inventory.Add(id);
        foreach (var id in new[] { "lipstick", "corset", "heels" }) s.Inventory.Equip(id);
        return s;
    }

    private void Finish()
    {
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
        Shot(1.5f, "01_title");
        Tap(2.0f, GameAction.Confirm);                  // New Game
        Shot(3.2f, "02_intro_dialog");
        At(3.4f, () => { if (Play?.Overlay is DialogBox d) d.Skip(); if (Play != null) Play.Overlay = null; });
        At(3.6f, () => _held.Add(GameAction.Right));
        Shot(5.0f, "03_nave_run");
        At(5.2f, () => _held.Remove(GameAction.Right));
        Tap(5.3f, GameAction.Pose);
        Shot(5.7f, "04_pose");

        var dressed = Loaded("sashay", "strut", "bomb", "tiara", "corset", "heels", "boa", "sabre", "rapier", "cape", "rose", "tonic");
        foreach (var id in new[] { "tiara", "corset", "heels", "cape", "sabre" }) dressed.Inventory.Equip(id);
        dressed.Glitter = 420;
        Warp(7f, "cata2", 'W', dressed);
        At(7.5f, () => _held.Add(GameAction.Right));
        Tap(8.2f, GameAction.Attack);
        Shot(8.3f, "05_catacombs_attack");
        At(8.6f, () => _held.Remove(GameAction.Right));
        Tap(8.7f, GameAction.Inventory);
        Shot(9.4f, "06_wardrobe");
        Tap(9.6f, GameAction.Inventory);

        Warp(10.5f, "cem1", 'E', dressed);
        At(11f, () => _held.Add(GameAction.Left));
        Tap(11.6f, GameAction.Jump);
        Tap(11.85f, GameAction.Jump);
        Shot(12.0f, "07_cemetery_doublejump");
        Tap(12.6f, GameAction.Dash);
        Shot(12.68f, "08_cemetery_dash");
        At(13f, () => _held.Remove(GameAction.Left));

        // Boss fights: walk into each arena, skip the intro, let the fight begin.
        float t = 14;
        foreach (var (level, entry, dir, name) in new[]
                 {
                     ("cath3", 'S', GameAction.Right, "09_boss_morrowgrave"),
                     ("cem3", 'S', GameAction.Left, "10_boss_selenne"),
                     ("spire3", 'S', GameAction.Right, "11_boss_vauclair"),
                     ("cath2", 'W', GameAction.Right, "12_bell_tower"),
                 })
        {
            Warp(t, level, entry, dressed);
            At(t + 0.3f, () => _held.Add(dir));
            At(t + 1.6f, () => _held.Remove(dir));
            Shot(t + 1.7f, name + "_dialog");
            At(t + 1.9f, () => { if (Play?.Overlay is DialogBox d) d.Skip(); if (Play != null) Play.Overlay = null; });
            At(t + 2.0f, () => _held.Add(GameAction.Attack));
            At(t + 3.4f, () => _held.Remove(GameAction.Attack));
            Shot(t + 3.5f, name);
            t += 4.5f;
        }
        Warp(t, "spire1", '1', dressed);
        Tap(t + 0.5f, GameAction.Map);
        Shot(t + 1.0f, "13_map");
        Tap(t + 1.2f, GameAction.Map);
        Warp(t + 2, "cata1", '1', dressed);
        At(t + 2.6f, () => { _held.Add(GameAction.Right); });
        At(t + 2.8f, () => { _held.Remove(GameAction.Right); });
        At(t + 3.0f, () => _held.Add(GameAction.Interact));
        At(t + 3.1f, () => _held.Remove(GameAction.Interact));
        At(t + 3.2f, () => { if (Play?.Overlay is DialogBox d) d.Skip(); });
        Shot(t + 3.8f, "14_shop");
        At(t + 4.5f, () => _g.Exit());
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

    public void AfterDraw(Scene scene)
    {
        if (_shot == null) return;
        PngWriter.Save(_g.GrabFrame(), Path.Combine(_dir, _shot + ".png"), _g.IsFancy ? 1 : 2);
        Console.WriteLine($"captured {_shot}");
        _shot = null;
    }
}

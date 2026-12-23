using GloomAndGlitter2.Art;
using GloomAndGlitter2.Audio;
using GloomAndGlitter2.Core;
using GloomAndGlitter2.Dialog;
using GloomAndGlitter2.Entities;
using GloomAndGlitter2.Items;
using GloomAndGlitter2.Save;
using GloomAndGlitter2.World;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GloomAndGlitter2.Scenes;

/// <summary>
/// The game world: one level at a time, its monsters, the boss arena, loot, lighting and the HUD.
/// </summary>
public sealed partial class GameplayScene : Scene, IDisposable
{
    private sealed class FloatText
    {
        public Vector2 Pos;
        public string Text = "";
        public Color Color;
        public bool Rainbow;
        public float Life = 1.1f;
    }

    private sealed class Chest
    {
        public Marker M;
        public int Index;
        public bool Open;
    }

    private static readonly BlendState Multiply = new()
    {
        ColorSourceBlend = Blend.DestinationColor,
        ColorDestinationBlend = Blend.Zero,
        ColorBlendFunction = BlendFunction.Add,
        AlphaSourceBlend = Blend.One,
        AlphaDestinationBlend = Blend.Zero,
    };

    private RenderTarget2D _sceneRt, _lightRt;
    private readonly List<FloatText> _texts = new();
    private readonly List<Chest> _chests = new();
    private readonly List<(Vector2 pos, float radius, Color color)> _lights = new();
    private readonly Queue<string> _toasts = new();
    private string? _toast;
    private float _toastTime;
    private IOverlay? _overlay;
    private float _fade = 1, _fadeDir = -1;
    private Action? _afterFade;
    private float _banner;
    private string _bannerTitle = "", _bannerSub = "";
    private float _deathTimer;
    private float _bossDefeatTimer;
    private bool _bossDefeatHandled;
    private string _music = "";
    private float _hitStop, _slowMo, _comboTime, _fireworks, _fireworkGap;
    private int _combo, _rank;

    private static readonly (int At, string Name)[] Ranks = [(3, "CUTE"), (7, "FIERCE"), (12, "ICONIC"), (20, "LEGENDARY"), (32, "MOTHER")];

    public GameplayScene(GlitterGame game, GameState state, string levelId, char entry, bool intro = false) : base(game)
    {
        State = state;
        _sceneRt = new RenderTarget2D(game.GraphicsDevice, game.Final.Width, game.Final.Height);
        _lightRt = new RenderTarget2D(game.GraphicsDevice, game.Final.Width, game.Final.Height);
        Cam.ShakeEnabled = game.Settings.ScreenShake;
        Load(levelId, entry);
        Player.Hp = Player.MaxHp(this);
        Player.Mana = Player.MaxMana(this);
        if (intro) _overlay = new DialogBox(this, DialogScripts.Intro, () => ShowBanner());
    }

    public GameState State { get; }
    public Level Level { get; private set; } = null!;
    public AreaDef Area { get; private set; } = null!;
    public Player Player { get; } = new();
    public List<Enemy> Enemies { get; } = new();
    public List<Projectile> Projectiles { get; } = new();
    public List<Pickup> Pickups { get; } = new();
    public Boss? Boss { get; private set; }
    public Particles Fx { get; } = new();
    public Camera Cam { get; } = new();
    public Random Rng { get; } = new();
    public float Time { get; private set; }

    /// <summary>Exposed for the capture tool.</summary>
    internal IOverlay? Overlay { get => _overlay; set => _overlay = value; }

    // ------------------------------------------------------------------ loading

    private void Load(string levelId, char entry)
    {
        var def = WorldData.Level(levelId);
        bool newArea = Area == null || Area.Id != def.Area;
        var broken = State.Flags.Where(f => f.StartsWith($"wall:{levelId}:"))
            .Select(f => f.Split(':')).Select(p => new Point(int.Parse(p[2]), int.Parse(p[3])));
        Level = new Level(def, broken);
        Area = WorldData.Area(def.Area);
        Enemies.Clear();
        Projectiles.Clear();
        Pickups.Clear();
        _chests.Clear();
        Boss = null;
        _bossDefeatHandled = false;
        _bossDefeatTimer = 0;

        foreach (var m in Level.Markers)
        {
            var kind = m.Code switch
            {
                'b' => EnemyKind.Bat, 'g' => EnemyKind.Ghoul, 'k' => EnemyKind.Skeleton, 'r' => EnemyKind.Gargoyle,
                'w' => EnemyKind.Wraith, 's' => EnemyKind.Spider, 'h' => EnemyKind.Hound, 'i' => EnemyKind.Imp,
                'n' => EnemyKind.Knight, 'c' => EnemyKind.Crow, 'm' => EnemyKind.Mannequin, 'o' => EnemyKind.Moth,
                'p' => EnemyKind.Paparazzo, _ => (EnemyKind?)null,
            };
            if (kind is { } k) Enemies.Add(new Enemy(k, m.Feet));
        }
        int ci = 0;
        foreach (var m in Level.MarkersOf('K'))
        {
            _chests.Add(new Chest { M = m, Index = ci, Open = State.Flag($"chest:{levelId}:{ci}") });
            ci++;
        }
        if (def.Boss is { } bossId && !State.Flag($"boss:{bossId}") && Level.FindMarker('B') is { } bm && Level.ArenaCols is { } arena)
            Boss = new Boss(BossDefs.All[bossId], bm.Feet, arena);
        Level.BarrierActive = false;

        _combo = _rank = 0;
        _hitStop = _slowMo = _fireworks = 0;
        Fx.Clear();
        Game.Post.Reset();
        var spawn = Level.FindMarker(entry) ?? Level.FindMarker('P') ?? Level.FindMarker('W') ?? Level.Markers[0];
        Player.Spawn(spawn.Feet);
        Cam.Snap(Player.Center, Level.PixelWidth, Level.PixelHeight);
        State.Flags.Add($"visit:{levelId}");
        PlayMusic(Area.Id);
        if (newArea) ShowBanner();
    }

    private void ShowBanner()
    {
        _banner = 3.5f;
        _bannerTitle = Area.Name;
        _bannerSub = $"{Level.Def.Name}  -  {Area.Epithet}";
    }

    private void PlayMusic(string track)
    {
        _music = track;
        Game.Audio.PlayMusic(track);
    }

    private void TransitionTo(string levelId, char entry)
    {
        if (_fadeDir > 0) return;
        _fadeDir = 1;
        Game.Audio.Play(Audio.Sfx.Door, 0.5f);
        _afterFade = () =>
        {
            Load(levelId, entry);
            _fadeDir = -1;
        };
    }

    // ------------------------------------------------------------------ API used by entities

    public void Sfx(Sfx s, float volume = 1f, float pitch = 0f) => Game.Audio.Play(s, volume, pitch);

    public void Shake(float amount) => Cam.Shake(amount);

    public void BreakCombo()
    {
        _combo = _rank = 0;
        Game.Post.Impact(0.6f);
        Game.Post.Flash(new Color(255, 20, 60), 0.22f);
    }

    public void AddText(Vector2 pos, string text, Color color, bool rainbow = false) =>
        _texts.Add(new FloatText { Pos = pos, Text = text, Color = color, Rainbow = rainbow });

    public void Toast(string message) => _toasts.Enqueue(message);

    public void SpawnEnemy(EnemyKind kind, Vector2 feet, bool summoned = false)
    {
        if (summoned && Enemies.Count(e => !e.Dead) >= 6) return;
        var e = new Enemy(kind, feet);
        if (summoned && e.S.Flying) { e.State = 1; e.Home = e.Pos; }
        Enemies.Add(e);
    }

    public void DamageEnemy(Enemy e, int dmg, Vector2 from, bool crit)
    {
        int dealt = e.TakeHit(this, dmg, from, crit);
        Sfx(crit ? Audio.Sfx.Crit : Audio.Sfx.Hit, 0.7f, e.Center);
        Fx.Flash(Vector2.Lerp(e.Center, from, 0.3f), crit ? Color.White : new Color(255, 170, 230), crit ? 34 : 20);
        _hitStop = MathF.Max(_hitStop, crit ? 0.085f : 0.04f);
        if (crit) Game.Post.Impact(0.45f);
        Combo();
        AddText(e.Center + new Vector2(0, -10), crit ? $"SLAY! {dealt}" : dealt.ToString(), crit ? Color.White : new Color(255, 230, 250), crit);
        for (int i = 0; i < 6; i++) Fx.Spawn(e.Center, new Vector2(Fx.R(-70, 70), Fx.R(-70, 30)), e.S.Blood, 0.4f, ParticleKind.Pixel, 1, 200);
        Fx.Fabulous(e.Center, crit ? 14 : 5, 60);
        if (e.Hp <= 0) KillEnemy(e);
    }

    private void KillEnemy(Enemy e)
    {
        if (e.Dead) return;
        e.Dead = true;
        Sfx(Audio.Sfx.EnemyDie, 0.7f, e.Center);
        Fx.Shock(e.Center, e.S.Blood, 22);
        Fx.Gloom(e.Center, 16, e.S.Blood);
        Fx.Fabulous(e.Center, 10, 80);
        int coins = e.S.Glitter + Rng.Next(2) + _rank;
        for (int i = 0; i < coins; i++)
            Pickups.Add(new Pickup { Kind = PickupKind.Coin, Pos = e.Center, Vel = new Vector2(Fx.R(-60, 60), Fx.R(-160, -60)), Value = 1 });
        if (Rng.NextDouble() < 0.14)
            Pickups.Add(new Pickup { Kind = PickupKind.Heart, Pos = e.Center, Vel = new Vector2(Fx.R(-30, 30), -120), Value = 3 });
        else if (Rng.NextDouble() < 0.04)
            Pickups.Add(new Pickup { Kind = PickupKind.Item, ItemId = Rng.Next(2) == 0 ? "rose" : "tonic", Pos = e.Center, Vel = new Vector2(0, -150), Life = 20 });
    }

    public void DamageBoss(int dmg, bool crit, Vector2 at)
    {
        if (Boss == null || !Boss.Vulnerable) return;
        Boss.TakeHit(this, dmg);
        Sfx(crit ? Audio.Sfx.Crit : Audio.Sfx.Hit, 0.8f, at);
        Fx.Flash(at, crit ? Color.White : new Color(255, 170, 230), crit ? 40 : 24);
        _hitStop = MathF.Max(_hitStop, crit ? 0.085f : 0.045f);
        if (crit) Game.Post.Impact(0.5f);
        Combo();
        AddText(at + new Vector2(0, -12), crit ? $"SLAY! {dmg}" : dmg.ToString(), crit ? Color.White : new Color(255, 230, 250), crit);
        Fx.Fabulous(at, crit ? 16 : 6, 70);
    }

    public void OnBossEnraged(Boss b)
    {
        Sfx(Audio.Sfx.BossRoar);
        Shake(0.6f);
        Game.Post.Impact(1);
        Game.Post.Flash(new Color(255, 40, 90), 0.45f);
        Fx.Shock(b.Center, new Color(255, 60, 100), 120, 0.8f);
        if (b.Def.Id == "baroness")
            _overlay = new DialogBox(this, [new DialogLine("baroness", DialogScripts.EnragedLine), new DialogLine("lux", "Oh, she has WINGS now. Beige ones. Somehow that is worse.", "shock")], null);
        else AddText(b.Center + new Vector2(0, -b.Def.Height / 2f - 10), "ENRAGED", Ui.Blood);
    }

    /// <summary>Glitter Bomb detonation: damages monsters and shatters cracked walls.</summary>
    public void Explode(Vector2 at, float radius, int damage)
    {
        Sfx(Audio.Sfx.Bomb);
        Shake(0.45f);
        Game.Post.Impact(0.7f);
        Fx.Shock(at, Color.White, radius * 1.3f, 0.5f, rainbow: true);
        Fx.Fabulous(at, 60, 160);
        Fx.Spawn(at, Vector2.Zero, new Color(255, 120, 220), 0.4f, ParticleKind.Ring, 1.2f, additive: true);
        foreach (var e in Enemies)
            if (!e.Dead && Vector2.Distance(e.Center, at) < radius + 10) DamageEnemy(e, damage, at, false);
        if (Boss != null && Vector2.Distance(Boss.Center, at) < radius + Boss.Def.Width / 2f) DamageBoss(damage, false, at);
        var broken = Level.BreakCracked(at, radius);
        if (broken.Count > 0)
        {
            Sfx(Audio.Sfx.WallBreak);
            foreach (var p in broken)
            {
                State.Flags.Add($"wall:{Level.Def.Id}:{p.X}:{p.Y}");
                Fx.Gloom(new Vector2(p.X * 16 + 8, p.Y * 16 + 8), 8, Area.Stone);
            }
            AddText(at + new Vector2(0, -20), "SHATTERED!", Color.White, true);
        }
    }

    /// <summary>Plays a sound panned toward where it happened on screen.</summary>
    public void Sfx(Sfx s, float volume, Vector2 at) =>
        Game.Audio.Play(s, volume, 0, Math.Clamp((at.X - Cam.Position.X) / GlitterGame.VirtualWidth * 2 - 1, -1, 1) * 0.7f);

    private void Combo()
    {
        _combo++;
        _comboTime = 3.2f;
        if (_rank < Ranks.Length && _combo >= Ranks[_rank].At)
        {
            AddText(Player.Center + new Vector2(0, -34), Ranks[_rank].Name + "!", Color.White, true);
            Fx.Shock(Player.Center, Color.White, 46, 0.55f, rainbow: true);
            Sfx(Audio.Sfx.Rank, 0.7f);
            Player.Mana = Math.Min(Player.MaxMana(this), Player.Mana + 1);
            _rank++;
        }
    }

    /// <summary>Shatters cracked floor just ahead of a falling Death Drop so it never stalls on it.</summary>
    public void DropThrough(Player player, float dt)
    {
        var area = player.Bounds;
        area.Height += (int)(PlayerMotor.DropSpeed * dt) + 2;
        var broken = Level.BreakBrittle(area);
        if (broken.Count == 0) return;
        Sfx(Audio.Sfx.WallBreak);
        Shake(0.3f);
        foreach (var p in broken)
        {
            State.Flags.Add($"wall:{Level.Def.Id}:{p.X}:{p.Y}");
            var centre = new Vector2(p.X * 16 + 8, p.Y * 16 + 8);
            Fx.Gloom(centre, 6, Area.Stone);
            Fx.Fabulous(centre, 8, 90);
        }
        AddText(player.Center + new Vector2(0, -24), "THE FLOOR IS GONE!", Color.White, true);
    }

    public void DeathDropImpact(Player player)
    {
        var feet = player.Motor.Feet;
        Sfx(Audio.Sfx.DeathDrop);
        Shake(0.6f);
        Game.Post.Impact(1);
        _hitStop = 0.09f;
        player.Squash = 0.36f;
        Fx.Shock(feet, Color.White, 70, 0.55f, rainbow: true);
        Fx.Shock(feet, new Color(255, 120, 220), 44, 0.4f);
        Fx.Flash(feet, new Color(255, 190, 240), 70, 0.3f);
        for (int i = -12; i <= 12; i++)
            Fx.Spawn(feet, new Vector2(i * 17, -MathF.Abs(MathF.Sin(i * 1.3f)) * 130 - 30), ColorUtil.Pride[(i + 12) % 6], 0.8f,
                ParticleKind.Confetti, gravity: 320);
        AddText(player.Center + new Vector2(0, -30), "DEATH DROP!", Color.White, true);
        int damage = 9 + player.TotalStats(this).Attack;
        foreach (var e in Enemies.ToList())
            if (!e.Dead && Vector2.Distance(e.Center, feet) < 64) DamageEnemy(e, damage, feet, false);
        if (Boss != null && Vector2.Distance(Boss.Center, feet) < 56 + Boss.Def.Width / 2f) DamageBoss(damage, false, Boss.Center);
    }

    // ------------------------------------------------------------------ update

    public override void Update(float dt)
    {
        Time += dt;
        if (_fadeDir != 0)
        {
            _fade = Math.Clamp(_fade + _fadeDir * dt * 3.5f, 0, 1);
            if (_fadeDir > 0 && _fade >= 1) { var a = _afterFade; _afterFade = null; a?.Invoke(); }
            else if (_fadeDir < 0 && _fade <= 0) _fadeDir = 0;
        }
        // Heavy hits freeze the world for a few frames; a fallen boss goes down in slow motion.
        if (_hitStop > 0 && _overlay == null)
        {
            _hitStop -= dt;
            Game.Input.Carry();
            return;
        }
        if (_slowMo > 0) { _slowMo -= dt; dt *= 0.35f; }
        UpdateSpectacle(dt);
        Fx.Update(dt);
        UpdateTexts(dt);
        UpdateToast(dt);
        if (_banner > 0) _banner -= dt;

        if (_overlay != null)
        {
            var ov = _overlay;
            if (!ov.Update(dt))
            {
                if (_overlay == ov) _overlay = null;
                Game.Input.Consume();
                if (_overlay != null) return;
            }
            else if (ov.PausesWorld) return;
        }
        if (_fadeDir > 0) return;

        State.PlayTime += dt;
        var input = Game.Input;

        if (Player.Dead)
        {
            _deathTimer += dt;
            if (_deathTimer > 1.6f && _overlay == null)
                _overlay = new GameOverOverlay(this);
            UpdateWorld(dt, playerActive: false);
            return;
        }

        if (input.Pressed(Core.GameAction.Pause)) { Sfx(Audio.Sfx.MenuSelect); _overlay = new PauseMenu(this); return; }
        if (input.Pressed(Core.GameAction.Inventory)) { Sfx(Audio.Sfx.MenuSelect); _overlay = new InventoryMenu(this); return; }
        if (input.Pressed(Core.GameAction.Map)) { Sfx(Audio.Sfx.MenuSelect); _overlay = new MapMenu(this); return; }

        UpdateWorld(dt, playerActive: true);
        if (input.Pressed(Core.GameAction.Interact) && Player.Motor.OnGround) Interact();
        CheckExits();
        CheckBoss(dt);
    }

    private void UpdateSpectacle(float dt)
    {
        if (_comboTime > 0 && (_comboTime -= dt) <= 0) _combo = _rank = 0;
        if (_fireworks > 0)
        {
            _fireworks -= dt;
            _fireworkGap -= dt;
            if (_fireworkGap <= 0)
            {
                _fireworkGap = 0.22f;
                Fx.Firework(Cam.Position + new Vector2(Fx.R(50, 430), Fx.R(30, 140)), Fx.R(0, 1));
                Sfx(Audio.Sfx.Firework, 0.7f, Fx.R(-0.2f, 0.3f));
            }
        }
    }

    private void UpdateWorld(float dt, bool playerActive)
    {
        if (playerActive)
        {
            Player.Update(this, dt);
            if (Player.Motor.TouchingSpikes && !Player.Dead)
            {
                Player.Invuln = 0;
                Player.Hurt(this, 3, Player.Center + new Vector2(0, 10));
                if (!Player.Dead) { Player.Motor.PlaceFeet(Player.LastSafeFeet); Player.Invuln = 1.2f; }
            }
        }
        else if (Time % 0.1f < dt) Fx.Fabulous(Player.Center, 2, 40);

        foreach (var e in Enemies)
        {
            if (e.Dead) continue;
            e.Update(this, dt);
            if (playerActive && e.Stun <= 0 && e.Bounds.Intersects(Player.Bounds)) Player.Hurt(this, e.S.Damage, e.Center);
            if (e.Pos.Y > Level.PixelHeight + 50) e.Dead = true;
        }
        Enemies.RemoveAll(e => e.Dead);

        if (Boss != null)
        {
            Boss.Update(this, dt);
            if (playerActive && Boss.Harmful && Boss.Bounds.Intersects(Shrink(Player.Bounds, 2))) Player.Hurt(this, Boss.Def.ContactDamage, Boss.Center);
        }

        foreach (var p in Projectiles)
        {
            if (p.Dead) continue;
            p.Update(this, dt);
            if (p.Dead) continue;
            if (p.FromPlayer)
            {
                foreach (var e in Enemies)
                {
                    if (e.Dead || p.AlreadyHit.Contains(e) || !p.Bounds.Intersects(e.Bounds)) continue;
                    if (p.IsBomb) { p.Kill(this); break; }
                    p.AlreadyHit.Add(e);
                    DamageEnemy(e, p.Damage, p.Pos, p.Crit);
                    if (!p.Pierce) { p.Kill(this); break; }
                }
                if (!p.Dead && Boss != null && Boss.Vulnerable && !p.AlreadyHit.Contains(Boss) && p.Bounds.Intersects(Boss.Bounds))
                {
                    if (p.IsBomb) p.Kill(this);
                    else
                    {
                        p.AlreadyHit.Add(Boss);
                        DamageBoss(p.Damage, p.Crit, p.Pos);
                        if (!p.Pierce) p.Kill(this);
                    }
                }
            }
            else if (playerActive && p.Bounds.Intersects(Shrink(Player.Bounds, 2)) && Player.Invuln <= 0)
            {
                Player.Hurt(this, p.Damage, p.Pos);
                p.Kill(this);
            }
        }
        Projectiles.RemoveAll(p => p.Dead);

        foreach (var pk in Pickups)
        {
            pk.Update(this, dt);
            if (playerActive && !pk.Dead && pk.Age > 0.3f && Vector2.Distance(pk.Pos, Player.Center) < 12) Collect(pk);
        }
        Pickups.RemoveAll(p => p.Dead);

        float look = Player.Facing * 30 + Player.Motor.Vel.X * 0.15f;
        Cam.Follow(Player.Center, look, Level.PixelWidth, Level.PixelHeight, dt);

        if (Area.Rain)
            for (int i = 0; i < 3; i++)
                Fx.Spawn(Cam.Position + new Vector2(Fx.R(-20, GlitterGame.VirtualWidth + 40), -10), new Vector2(-40, 320), new Color(150, 170, 220, 120), 1.1f, ParticleKind.Rain);
        if (Area.Embers && Rng.Next(4) == 0)
            Fx.Spawn(Cam.Position + new Vector2(Fx.R(0, GlitterGame.VirtualWidth), GlitterGame.VirtualHeight + 4), new Vector2(Fx.R(-10, 10), Fx.R(-40, -20)), Area.TorchLight, 4f, ParticleKind.Ember, 1, 0, additive: true);
    }

    private static Rectangle Shrink(Rectangle r, int by) => new(r.X + by, r.Y + by, r.Width - by * 2, r.Height - by * 2);

    private void Collect(Pickup pk)
    {
        pk.Dead = true;
        switch (pk.Kind)
        {
            case PickupKind.Coin:
                State.Glitter += pk.Value;
                Sfx(Audio.Sfx.Coin, 0.4f, Fx.R(-0.1f, 0.3f));
                Fx.Spawn(pk.Pos, new Vector2(0, -30), Color.White, 0.4f, ParticleKind.Sparkle, rainbow: true);
                break;
            case PickupKind.Heart:
                Player.Hp = Math.Min(Player.MaxHp(this), Player.Hp + pk.Value);
                Sfx(Audio.Sfx.Heal, 0.6f);
                AddText(pk.Pos, $"+{pk.Value}", Ui.Good);
                break;
            default:
                if (pk.ItemId != null) GiveItem(pk.ItemId, announce: true);
                break;
        }
    }

    /// <summary>Adds an item to the inventory with fanfare, a toast and a quip.</summary>
    public void GiveItem(string id, bool announce)
    {
        var def = ItemDatabase.Get(id);
        State.Inventory.Add(id);
        if (id == "heart")
        {
            Player.Hp = Math.Min(Player.MaxHp(this), Player.Hp + 3);
            Fx.Fabulous(Player.Center, 40, 120);
        }
        if (announce)
        {
            Sfx(Audio.Sfx.ItemGet);
            Toast($"{def.Name}|{def.Quip}|{id}");
        }
    }

    private void Interact()
    {
        var feet = Player.Motor.Feet;
        bool Near(Marker m, float range = 16) => MathF.Abs(m.Feet.X - feet.X) < range && MathF.Abs(m.Feet.Y - feet.Y) < 20;

        foreach (var c in _chests)
        {
            if (c.Open || !Near(c.M)) continue;
            c.Open = true;
            State.Flags.Add($"chest:{Level.Def.Id}:{c.Index}");
            Sfx(Audio.Sfx.Chest);
            Fx.Fabulous(c.M.Feet + new Vector2(0, -8), 30, 90);
            var item = Level.Def.Chests![c.Index];
            GiveItem(item, announce: true);
            return;
        }
        foreach (var m in Level.MarkersOf('S'))
        {
            if (!Near(m, 20)) continue;
            Player.Hp = Player.MaxHp(this);
            Player.Mana = Player.MaxMana(this);
            State.SaveLevel = Level.Def.Id;
            State.SaveMarker = 'S';
            SaveSystem.Save(State);
            Sfx(Audio.Sfx.Save);
            Fx.Fabulous(m.Feet + new Vector2(0, -20), 40, 100);
            AddText(m.Feet + new Vector2(0, -44), "Saved! Still gorgeous.", Color.White, true);
            return;
        }
        if (Level.FindMarker('V') is { } v && Near(v, 22) && Level.Def.Shop is { } shop)
        {
            bool met = State.Flag("met:hemlock");
            State.Flags.Add("met:hemlock");
            Sfx(Audio.Sfx.MenuSelect);
            _overlay = met
                ? new ShopMenu(this, shop)
                : new DialogBox(this, DialogScripts.Shop, () => _overlay = new ShopMenu(this, shop));
            return;
        }
        foreach (var (door, link) in Level.Def.Doors ?? new Dictionary<char, DoorLink>())
        {
            if (Level.FindMarker(door) is { } dm && Near(dm, 12))
            {
                TransitionTo(link.Level, link.Door);
                return;
            }
        }
    }

    private void CheckExits()
    {
        float cx = Player.Center.X;
        if (cx < 0 && Level.Def.West is { } w) TransitionTo(w, 'E');
        else if (cx > Level.PixelWidth && Level.Def.East is { } e) TransitionTo(e, 'W');
    }

    private void CheckBoss(float dt)
    {
        if (Boss == null) return;
        if (!Boss.Active && !Boss.IsDying && Level.ArenaCols is { } arena)
        {
            int col = (int)(Player.Center.X / Level.Tile);
            if (col >= arena.Min && col <= arena.Max)
            {
                Level.BarrierActive = true;
                Sfx(Audio.Sfx.BossRoar);
                Shake(0.5f);
                PlayMusic(Boss.Def.Music);
                var b = Boss;
                _overlay = new DialogBox(this, DialogScripts.Bosses[b.Def.Id].Intro, () => b.Activate());
            }
        }
        if (Boss.IsDead && !_bossDefeatHandled)
        {
            _bossDefeatTimer += dt;
            if (_bossDefeatTimer < 0.6f) return;
            _bossDefeatHandled = true;
            var def = Boss.Def;
            State.Flags.Add($"boss:{def.Id}");
            Level.BarrierActive = false;
            Projectiles.Clear();
            foreach (var e in Enemies) KillEnemy(e);
            _slowMo = 1.1f;
            _fireworks = def.IsMiniBoss ? 1.4f : 2.8f;
            Game.Post.Flash(Color.White, 0.75f);
            Game.Post.Impact(1);
            Fx.Shock(Boss.Center, Color.White, 150, 0.9f, rainbow: true);
            Sfx(Audio.Sfx.Fanfare);
            Fx.Fabulous(Boss.Center, 120, 200);
            Player.PoseTime = 2.4f; // victory vogue
            Player.Hp = Player.MaxHp(this);
            PlayMusic(Area.Id);
            var defeat = DialogScripts.Bosses[def.Id].Defeat;
            _overlay = new DialogBox(this, defeat, () =>
            {
                foreach (var r in def.Rewards) GiveItem(r, announce: true);
                if (def.Id == "beigelux") Toast("Your reflection has joined you.|You were never boring. You were resting.|diary");
                if (def.Id == "baroness")
                    _overlay = new DialogBox(this, DialogScripts.Ending, () => Game.ChangeScene(new CreditsScene(Game, State)));
            });
            Boss = null;
        }
    }

    private void UpdateTexts(float dt)
    {
        foreach (var t in _texts) { t.Life -= dt; t.Pos.Y -= 18 * dt; }
        _texts.RemoveAll(t => t.Life <= 0);
    }

    private void UpdateToast(float dt)
    {
        if (_toast == null && _toasts.Count > 0) { _toast = _toasts.Dequeue(); _toastTime = 3.6f; }
        if (_toast != null)
        {
            _toastTime -= dt;
            if (_toastTime <= 0) _toast = null;
        }
    }

    /// <summary>Restores HP/Sparkle and reloads from the last save after a game over.</summary>
    public void Respawn()
    {
        var saved = SaveSystem.Load() ?? GameState.NewGame();
        saved.Deaths = State.Deaths + 1;
        Game.ChangeScene(new GameplayScene(Game, saved, saved.SaveLevel, saved.SaveMarker));
    }

    public void UseConsumable(ItemDef d)
    {
        if (!State.Inventory.Remove(d.Id)) return;
        if (d.HealHp > 0) Player.Hp = Math.Min(Player.MaxHp(this), Player.Hp + d.HealHp);
        if (d.HealMana > 0) Player.Mana = Math.Min(Player.MaxMana(this), Player.Mana + d.HealMana);
        if (d.BuffSeconds > 0) Player.BuffTime = d.BuffSeconds;
        Sfx(Audio.Sfx.Heal);
        Fx.Fabulous(Player.Center, 20, 70);
    }

    public void Dispose()
    {
        _sceneRt.Dispose();
        _lightRt.Dispose();
    }
}

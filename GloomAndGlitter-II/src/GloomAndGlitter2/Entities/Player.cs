using GloomAndGlitter2.Art;
using GloomAndGlitter2.Audio;
using GloomAndGlitter2.Core;
using GloomAndGlitter2.Items;
using GloomAndGlitter2.Scenes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GloomAndGlitter2.Entities;

/// <summary>Lux Valentine: vampire hunter, fashion icon, menace to the gloom.</summary>
public sealed class Player
{
    public const int BaseHp = 20, BaseMana = 10, BaseCrit = 5;

    public readonly PlayerMotor Motor = new() { CanDoubleJump = true };
    public int Hp, Mana;
    public float Invuln, HurtTime, AttackTime, AttackCooldown, PoseTime, IdleTime, BuffTime, ManaRegen;
    /// <summary>Positive just after landing (squash), negative just after take-off (stretch).</summary>
    public float Squash;
    private readonly Vector2[] _ribbon = new Vector2[18];
    public bool AttackUp;
    public bool Dead;
    public PlayerAnim Anim = PlayerAnim.Idle;
    public float AnimTime;
    private readonly HashSet<object> _hitThisSwing = new();
    private readonly List<(Vector2 pos, int frame, PlayerAnim anim, int facing, float life)> _afterimages = new();
    private Vector2 _lastSafeFeet;
    private float _twirl;

    public Vector2 Center => Motor.Center;
    public Rectangle Bounds => Motor.Bounds;
    public int Facing => Motor.Facing;
    public Vector2 LastSafeFeet => _lastSafeFeet;

    public Stats TotalStats(GameplayScene s) => new Stats(0, 0, BaseHp + s.State.HeartBonus, BaseMana, 0, BaseCrit) + s.State.Inventory.EquipmentStats();

    public int MaxHp(GameplayScene s) => TotalStats(s).MaxHp;
    public int MaxMana(GameplayScene s) => TotalStats(s).MaxMana;

    public WeaponDef Weapon(GameplayScene s) => s.State.Inventory.GetEquipped(EquipSlot.Weapon)?.Weapon ?? ItemDatabase.Get("crop").Weapon!;

    public void Spawn(Vector2 feet)
    {
        Motor.PlaceFeet(feet);
        _lastSafeFeet = feet;
        Dead = false;
        HurtTime = 0;
        AttackTime = 0;
        PoseTime = 0;
        Squash = 0;
        Array.Fill(_ribbon, feet - new Vector2(0, 17));
    }

    public void Update(GameplayScene s, float dt)
    {
        var input = s.Game.Input;
        var stats = TotalStats(s);
        AnimTime += dt;
        if (Invuln > 0) Invuln -= dt;
        if (HurtTime > 0) HurtTime -= dt;
        if (AttackCooldown > 0) AttackCooldown -= dt;
        if (BuffTime > 0) BuffTime -= dt;
        _twirl = MathF.Max(0, _twirl - dt);

        ManaRegen += dt;
        if (ManaRegen > 3f) { ManaRegen = 0; Mana = Math.Min(stats.MaxMana, Mana + 1); }

        Motor.CanDash = s.State.Has("strut");
        Motor.CanDrop = s.State.Has("deathdrop");
        Squash *= MathF.Exp(-dt * 11);
        Motor.SpeedMultiplier = 1 + stats.Speed / 100f + (BuffTime > 0 ? 0.2f : 0);

        bool locked = PoseTime > 0 || HurtTime > 0.25f || Dead;
        var mi = new MotorInput();
        if (!locked)
        {
            mi.MoveX = (input.Held(GameAction.Right) ? 1 : 0) - (input.Held(GameAction.Left) ? 1 : 0);
            mi.JumpPressed = input.Pressed(GameAction.Jump);
            mi.JumpHeld = input.Held(GameAction.Jump);
            mi.DashPressed = input.Pressed(GameAction.Dash);
            mi.DropPressed = input.Held(GameAction.Down) && input.Pressed(GameAction.Attack);
            mi.Down = input.Held(GameAction.Down);
        }
        if (HurtTime > 0.25f) Motor.Vel.X *= 0.9f;
        bool wasDropping = Motor.IsDropping;
        if (Motor.IsDropping) s.DropThrough(this, dt);
        Motor.Step(mi, dt, s.Level);
        if (!wasDropping && Motor.IsDropping)
        {
            AttackTime = 0;
            s.Sfx(Sfx.Dash, 0.9f, -0.7f);
            s.Fx.Shock(Center, Color.White, 16, 0.25f, rainbow: true);
        }
        if (Motor.IsDropping)
        {
            Invuln = MathF.Max(Invuln, 0.12f);
            _afterimages.Add((Motor.Pos, 0, PlayerAnim.Fall, Facing, 0.22f));
        }
        if (wasDropping && !Motor.IsDropping) s.DeathDropImpact(this);

        if (Motor.Jumped) { s.Sfx(Sfx.Jump, 0.6f); Dust(s, 4); Squash = -0.16f; }
        if (Motor.DoubleJumped)
        {
            s.Sfx(Sfx.DoubleJump, 0.8f);
            _twirl = 0.3f;
            Squash = -0.12f;
            s.Fx.Shock(Motor.Feet, Color.White, 13, 0.3f, rainbow: true);
            s.Fx.Fabulous(Motor.Feet, 18, 70);
        }
        if (Motor.Dashed) { s.Sfx(Sfx.Dash, 0.8f); Invuln = MathF.Max(Invuln, PlayerMotor.DashDuration); }
        if (Motor.Landed)
        {
            if (Motor.FallSpeedAtLanding > 200) s.Sfx(Sfx.Land, 0.5f);
            Squash = Math.Clamp(Motor.FallSpeedAtLanding / 1300, 0.05f, 0.3f);
            Dust(s, 3);
        }
        if (Motor.IsDashing && (int)(AnimTime * 60) % 2 == 0)
            _afterimages.Add((Motor.Pos, 0, PlayerAnim.Dash, Facing, 0.35f));
        if (Motor.OnGround && !Motor.TouchingSpikes && Motor.Vel.Y == 0) _lastSafeFeet = Motor.Feet;
        for (int i = _afterimages.Count - 1; i >= 0; i--)
        {
            var a = _afterimages[i];
            a.life -= dt;
            if (a.life <= 0) _afterimages.RemoveAt(i); else _afterimages[i] = a;
        }

        // Running leaves a faint glitter trail, as is tradition.
        if (Motor.OnGround && MathF.Abs(Motor.Vel.X) > 60 && s.Rng.Next(6) == 0)
            s.Fx.Spawn(Motor.Feet + new Vector2(-Facing * 4, -2), new Vector2(-Facing * 10, -15), ColorUtil.Rainbow(s.Time), 0.5f, ParticleKind.Sparkle, rainbow: true);

        if (!locked)
        {
            if (input.Pressed(GameAction.Attack) && AttackCooldown <= 0 && !Motor.IsDropping) StartAttack(s);
            if (input.Pressed(GameAction.Special)) TryBomb(s);
            if (input.Pressed(GameAction.Pose) && Motor.OnGround) TryPose(s);
        }

        if (AttackTime > 0)
        {
            AttackTime -= dt;
            ResolveMelee(s);
        }
        if (PoseTime > 0)
        {
            PoseTime -= dt;
            if (s.Rng.Next(3) == 0) s.Fx.Spawn(Center + new Vector2(s.Fx.R(-12, 12), s.Fx.R(-16, 8)), new Vector2(0, -30), Color.White, 0.6f, ParticleKind.Sparkle, rainbow: true);
        }

        UpdateRibbon(s.Time, dt);

        bool moving = MathF.Abs(Motor.Vel.X) > 10;
        IdleTime = Motor.OnGround && !moving && AttackTime <= 0 ? IdleTime + dt : 0;
        if (IdleTime > 7 && PoseTime <= 0) { PoseTime = 1.6f; IdleTime = 0; } // gets bored, strikes a pose

        var prev = Anim;
        Anim = HurtTime > 0.25f ? PlayerAnim.Hurt
            : PoseTime > 0 ? PlayerAnim.Pose
            : AttackTime > 0 ? PlayerAnim.Attack
            : Motor.IsDashing ? PlayerAnim.Dash
            : _twirl > 0 ? PlayerAnim.Twirl
            : !Motor.OnGround ? (Motor.Vel.Y < 0 ? PlayerAnim.Jump : PlayerAnim.Fall)
            : moving ? PlayerAnim.Run : PlayerAnim.Idle;
        if (prev != Anim) AnimTime = 0;
    }

    private void Dust(GameplayScene s, int n)
    {
        for (int i = 0; i < n; i++)
            s.Fx.Spawn(Motor.Feet + new Vector2(s.Fx.R(-4, 4), -1), new Vector2(s.Fx.R(-30, 30), s.Fx.R(-20, -5)), new Color(120, 110, 120), 0.4f, ParticleKind.Smoke, 1);
    }

    private void StartAttack(GameplayScene s)
    {
        var w = Weapon(s);
        AttackUp = s.Game.Input.Held(GameAction.Up);
        AttackCooldown = w.Cooldown * (BuffTime > 0 ? 0.8f : 1f);
        _hitThisSwing.Clear();
        if (w.Style == WeaponStyle.Shot)
        {
            AttackTime = 0.18f;
            var dir = AttackUp ? new Vector2(0, -1) : new Vector2(Facing, 0);
            for (int i = 0; i < w.Shots; i++)
            {
                float spread = (i - (w.Shots - 1) / 2f) * w.Spread;
                var v = Vector2.Transform(dir, Matrix.CreateRotationZ(spread)) * w.ProjectileSpeed;
                var (dmg, crit) = RollDamage(s, w.Damage);
                var id = s.State.Inventory.Equipped[EquipSlot.Weapon] ?? "crop";
                s.Projectiles.Add(new Projectile
                {
                    Pos = Center + new Vector2(AttackUp ? 0 : Facing * 8, AttackUp ? -12 : -3),
                    Vel = v, Damage = dmg, Crit = crit, FromPlayer = true, Pierce = w.Pierce, Life = 1.1f, Radius = w.Height / 2f + 2,
                    Look = id switch { "longbow" => ProjectileLook.Arrow, "microphone" => ProjectileLook.Note, _ => ProjectileLook.Glitter },
                    Rainbow = id != "lipstick", Tint = ItemDatabase.Get(id).Color, HitsWalls = id != "microphone",
                });
            }
            s.Sfx(Sfx.Shot, 0.6f);
        }
        else
        {
            AttackTime = 0.22f;
            s.Sfx(Sfx.Slash, 0.7f);
        }
    }

    /// <summary>Melee hitbox for the active weapon, relative to Lux.</summary>
    public Rectangle MeleeBox(GameplayScene s)
    {
        var w = Weapon(s);
        var c = Center;
        if (w.Style == WeaponStyle.Spin)
            return new Rectangle((int)(c.X - w.Reach), (int)(c.Y - w.Height / 2f), w.Reach * 2, w.Height);
        if (AttackUp)
            return new Rectangle((int)(c.X - w.Height / 2f), (int)(c.Y - 8 - w.Reach), w.Height, w.Reach);
        int x = Facing > 0 ? (int)c.X + 2 : (int)c.X - 2 - w.Reach;
        return new Rectangle(x, (int)(c.Y - 4 - w.Height / 2f), w.Reach, w.Height);
    }

    private void ResolveMelee(GameplayScene s)
    {
        var w = Weapon(s);
        if (w.Style == WeaponStyle.Shot || AttackTime > 0.17f || AttackTime < 0.04f) return;
        var box = MeleeBox(s);
        foreach (var e in s.Enemies)
        {
            if (e.Dead || _hitThisSwing.Contains(e) || !box.Intersects(e.Bounds)) continue;
            _hitThisSwing.Add(e);
            var (dmg, crit) = RollDamage(s, w.Damage);
            s.DamageEnemy(e, dmg, Center, crit);
        }
        if (s.Boss is { } b && !_hitThisSwing.Contains(b) && b.Vulnerable && box.Intersects(b.Bounds))
        {
            _hitThisSwing.Add(b);
            var (dmg, crit) = RollDamage(s, w.Damage);
            s.DamageBoss(dmg, crit, box.Center.ToVector2());
        }
        // Melee can also shatter projectiles. Very satisfying. Very camp.
        foreach (var p in s.Projectiles)
            if (!p.FromPlayer && !p.Dead && box.Intersects(p.Bounds) && p.Look != ProjectileLook.Shockwave)
            {
                p.Kill(s);
                s.Fx.Fabulous(p.Pos, 6, 40);
            }
    }

    public (int dmg, bool crit) RollDamage(GameplayScene s, int baseDamage)
    {
        var st = TotalStats(s);
        int dmg = baseDamage + st.Attack + (BuffTime > 0 ? 2 : 0);
        bool crit = s.Rng.Next(100) < st.Crit;
        if (crit) dmg *= 2;
        return (dmg, crit);
    }

    private void TryBomb(GameplayScene s)
    {
        if (!s.State.Has("bomb")) return;
        if (Mana < 4) { s.AddText(Center + new Vector2(0, -20), "Need 4 Sparkle!", new Color(180, 220, 255)); return; }
        Mana -= 4;
        s.Projectiles.Add(new Projectile
        {
            Pos = Center + new Vector2(Facing * 6, -6), Vel = new Vector2(Facing * 170 + Motor.Vel.X * 0.3f, -170), Gravity = 520,
            FromPlayer = true, IsBomb = true, Damage = 14, Look = ProjectileLook.Bomb, Radius = 4, Life = 1.0f,
        });
        s.Sfx(Sfx.Slash, 0.5f, 0.4f);
    }

    private void TryPose(GameplayScene s)
    {
        if (Mana < 3) { s.AddText(Center + new Vector2(0, -20), "Need 3 Sparkle to serve!", new Color(180, 220, 255)); return; }
        Mana -= 3;
        PoseTime = 1.4f;
        AnimTime = 0;
        s.Sfx(Sfx.Pose);
        s.Fx.Fabulous(Center, 50, 130);
        s.AddText(Center + new Vector2(0, -26), s.Rng.Next(4) switch { 0 => "SERVE!", 1 => "WERK!", 2 => "VOGUE!", _ => "YASSS!" }, Color.White, rainbow: true);
        foreach (var e in s.Enemies)
            if (Vector2.Distance(e.Center, Center) < 110) e.Stun = 2.0f; // stunned by sheer fabulousness
        s.Shake(0.15f);
    }

    public void Hurt(GameplayScene s, int rawDamage, Vector2 from)
    {
        if (Invuln > 0 || Dead) return;
        int def = TotalStats(s).Defense;
        int dmg = Math.Max(1, rawDamage - def / 2);
        Hp -= dmg;
        Invuln = 1.0f;
        s.BreakCombo();
        HurtTime = 0.45f;
        PoseTime = 0;
        AttackTime = 0;
        Motor.Vel = new Vector2(MathF.Sign(Center.X - from.X == 0 ? -Facing : Center.X - from.X) * 150, -170);
        Motor.DashTime = 0;
        s.Sfx(Sfx.Hurt);
        s.Shake(0.35f);
        s.AddText(Center + new Vector2(0, -18), $"-{dmg}", new Color(255, 90, 120));
        for (int i = 0; i < 10; i++) s.Fx.Spawn(Center, new Vector2(s.Fx.R(-80, 80), s.Fx.R(-80, 20)), ColorUtil.Pride[i % 6], 0.6f, ParticleKind.Confetti, gravity: 200);
        if (Hp <= 0) { Hp = 0; Dead = true; }
    }

    /// <summary>A rainbow ribbon that trails from Lux's shoulder: each link chases the one before it.</summary>
    private void UpdateRibbon(float time, float dt)
    {
        _ribbon[0] = Motor.Feet + new Vector2(-Facing * 2, -19);
        for (int i = 1; i < _ribbon.Length; i++)
        {
            var rest = _ribbon[i - 1] + new Vector2(-Facing * 2.1f, 0.35f + MathF.Sin(time * 7 - i * 0.55f) * 0.75f);
            _ribbon[i] = Vector2.Lerp(_ribbon[i], rest, 1 - MathF.Exp(-dt * 34));
            var link = _ribbon[i] - _ribbon[i - 1];
            if (link.Length() > 3.6f) _ribbon[i] = _ribbon[i - 1] + Vector2.Normalize(link) * 3.6f;
        }
    }

    private void DrawRibbon(SpriteBatch sb, Assets a, float time)
    {
        for (int i = 1; i < _ribbon.Length; i++)
        {
            var from = _ribbon[i - 1];
            var link = _ribbon[i] - from;
            float fade = 1 - i / (float)_ribbon.Length;
            sb.Draw(a.Pixel, from, null, ColorUtil.Rainbow(i / (float)_ribbon.Length - time * 0.6f) * (0.35f + fade * 0.65f),
                MathF.Atan2(link.Y, link.X), new Vector2(0, 0.5f), new Vector2(link.Length() + 0.6f, 0.7f + fade * 3), SpriteEffects.None, 0);
        }
    }

    public void Draw(SpriteBatch sb, Assets a, float time)
    {
        var fancy = a.Art;
        foreach (var img in _afterimages)
        {
            var color = ColorUtil.Rainbow(time * 3 + img.life * 4) * (img.life * 1.8f);
            color.A = 0;
            fancy.DrawLux(sb, img.anim, img.pos + new Vector2(PlayerMotor.Width / 2, PlayerMotor.Height),
                img.facing, time, 31, color);
        }
        float visibility = Invuln > 0 && HurtTime <= 0 && !Motor.IsDashing && !Motor.IsDropping
            ? 0.64f + 0.36f * MathF.Sin(time * 44) : 1;
        var tint = BuffTime > 0 ? ColorUtil.Lerp(Color.White, new Color(255, 200, 132), 0.4f) : Color.White;
        if (Motor.OnGround)
            FancyArt.Disc(sb, a.Light, Motor.Feet + new Vector2(0, 0.5f), new Vector2(20, 4), Color.Black * 0.56f);
        DrawRibbon(sb, a, time);
        fancy.DrawLux(sb, Motor.IsDropping ? PlayerAnim.Twirl : Anim, Motor.Feet, Facing, AnimTime, 31, tint * visibility, Squash);
    }
}

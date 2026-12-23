using GloomAndGlitter2.Audio;
using GloomAndGlitter2.Art;
using GloomAndGlitter2.Core;
using GloomAndGlitter2.Scenes;
using GloomAndGlitter2.World;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GloomAndGlitter2.Entities;

/// <summary>
/// Data-driven boss: idles, then performs a randomly chosen <see cref="BossAttack"/> with a
/// telegraph. Below half health it becomes enraged: faster, angrier, and (for the Count) winged.
/// </summary>
public sealed class Boss
{
    private enum Phase { Waiting, Idle, Telegraph, Attack, Recover, Dying, Dead }

    public readonly BossDef Def;
    public Vector2 Pos, Vel;
    public int Hp;
    public int Facing = -1;
    public float Flash, AnimTime;
    public bool Enraged;
    public bool Active;
    private Phase _phase = Phase.Waiting;
    private float _timer;
    private BossAttack _attack;
    private BossAttack? _last;
    private int _step;
    private bool _grounded;
    private float _invisible;
    private readonly (int Min, int Max) _arena;
    private float _beamY, _beamTime, _spin;
    private const float BeamWarn = 0.7f, BeamLive = 0.45f;

    public Boss(BossDef def, Vector2 spawnFeet, (int Min, int Max) arena)
    {
        Def = def;
        Hp = def.Hp;
        Pos = spawnFeet - new Vector2(def.Width / 2f, def.Height);
        _arena = arena;
    }

    public bool IsDying => _phase == Phase.Dying;
    public bool IsDead => _phase == Phase.Dead;
    public Rectangle Bounds => new((int)Pos.X, (int)Pos.Y, Def.Width, Def.Height);
    public Vector2 Center => Pos + new Vector2(Def.Width / 2f, Def.Height / 2f);
    public bool Vulnerable => Active && _phase is not (Phase.Dying or Phase.Dead or Phase.Waiting) && _invisible <= 0;
    public bool Harmful => Active && _phase is not (Phase.Dying or Phase.Dead or Phase.Waiting) && _invisible <= 0;
    private bool Flying => Def.Flying || (Enraged && Def.Id == "baroness" && _attack == BossAttack.Swoop);
    private float ArenaLeft => _arena.Min * Level.Tile + 4;
    private float ArenaRight => (_arena.Max + 1) * Level.Tile - 4;

    public void Activate()
    {
        Active = true;
        _phase = Phase.Idle;
        _timer = 1.0f;
    }

    public void Update(GameplayScene s, float dt)
    {
        AnimTime += dt;
        if (Flash > 0) Flash -= dt;
        if (_invisible > 0) _invisible -= dt;
        UpdateBeam(s, dt);
        if (!Active) { Gravity(s, dt); return; }
        var p = s.Player;
        var toP = p.Center - Center;
        float spd = Def.Speed * (Enraged ? 1.35f : 1f);
        _timer -= dt;

        switch (_phase)
        {
            case Phase.Idle:
                Facing = toP.X > 0 ? 1 : -1;
                if (Def.Flying)
                {
                    var target = new Vector2(p.Center.X - Facing * 70 + MathF.Sin(AnimTime * 1.3f) * 30, p.Center.Y - 70 + MathF.Sin(AnimTime * 2.1f) * 12);
                    target.Y = MathF.Max(target.Y, 2.5f * Level.Tile);
                    Vel = Vector2.Lerp(Vel, (target - Center) * 2.2f, dt * 3);
                    Pos += Vel * dt;
                }
                else
                {
                    Vel.X = MathF.Abs(toP.X) > 60 ? Facing * spd * 0.5f : 0;
                    Pos.X += Vel.X * dt;
                    Gravity(s, dt);
                }
                if (_timer <= 0) ChooseAttack(s);
                break;

            case Phase.Telegraph:
                Vel *= 0.85f;
                if (Def.Flying) Pos += Vel * dt; else Gravity(s, dt);
                if ((int)(_timer * 20) % 2 == 0) Flash = 0.03f;
                if (_timer <= 0) { _phase = Phase.Attack; _step = 0; StartAttack(s, toP); }
                break;

            case Phase.Attack:
                RunAttack(s, dt, toP, spd);
                break;

            case Phase.Recover:
                Vel *= 0.9f;
                if (Def.Flying) Pos += Vel * dt; else Gravity(s, dt);
                if (_timer <= 0) { _phase = Phase.Idle; _timer = Enraged ? 0.6f : 1.1f; }
                break;

            case Phase.Dying:
                if (s.Rng.Next(2) == 0) s.Fx.Fabulous(Center + new Vector2(s.Fx.R(-Def.Width / 2f, Def.Width / 2f), s.Fx.R(-Def.Height / 2f, Def.Height / 2f)), 3, 60);
                if (s.Rng.Next(3) == 0) s.Fx.Gloom(Center, 2, new Color(40, 20, 50));
                s.Shake(0.05f);
                if (_timer <= 0) _phase = Phase.Dead;
                break;
        }

        Pos.X = Math.Clamp(Pos.X, ArenaLeft, ArenaRight - Def.Width);
        if (Def.Flying || Flying) Pos.Y = Math.Clamp(Pos.Y, 2 * Level.Tile, s.Level.PixelHeight - Def.Height - 2 * Level.Tile);
    }

    private void ChooseAttack(GameplayScene s)
    {
        var options = Def.Attacks.Where(a => a != _last || Def.Attacks.Length == 1).ToArray();
        _attack = options[s.Rng.Next(options.Length)];
        if (_attack == BossAttack.Swoop && !Def.Flying && !(Def.Id == "baroness" && Enraged))
            _attack = BossAttack.Volley;
        _last = _attack;
        _phase = Phase.Telegraph;
        _timer = Enraged ? 0.35f : 0.55f;
        if (_attack is BossAttack.Charge or BossAttack.Leap) s.Sfx(Sfx.BlipVillain, 0.8f, -0.6f);
    }

    private void StartAttack(GameplayScene s, Vector2 toP)
    {
        switch (_attack)
        {
            case BossAttack.Charge:
                Facing = toP.X > 0 ? 1 : -1;
                _timer = 1.4f;
                s.Sfx(Sfx.BossRoar, 0.5f, 0.4f);
                break;
            case BossAttack.Leap:
                Facing = toP.X > 0 ? 1 : -1;
                Vel = new Vector2(Math.Clamp(toP.X * 1.2f, -260, 260), -430);
                _grounded = false;
                _timer = 2.5f;
                break;
            case BossAttack.Volley:
                _timer = 0.9f;
                break;
            case BossAttack.Rain:
                _timer = Enraged ? 2.4f : 1.8f;
                break;
            case BossAttack.Summon:
                int count = Enraged ? 3 : 2;
                for (int i = 0; i < count; i++)
                {
                    var at = new Vector2(Math.Clamp(Center.X + (i - count / 2f) * 50, ArenaLeft + 20, ArenaRight - 20), Pos.Y + Def.Height);
                    s.SpawnEnemy(Def.Minion, at, summoned: true);
                    s.Fx.Gloom(at + new Vector2(0, -10), 12, new Color(80, 20, 60));
                }
                s.Sfx(Sfx.BossRoar, 0.5f, 0.2f);
                _timer = 0.6f;
                break;
            case BossAttack.Teleport:
                s.Fx.Gloom(Center, 20, new Color(60, 10, 40));
                _invisible = 0.7f;
                _timer = 0.7f;
                s.Sfx(Sfx.Door, 0.6f, 0.5f);
                break;
            case BossAttack.Swoop:
                Vel = Vector2.Normalize(toP) * 260 * (Enraged ? 1.2f : 1);
                _timer = 1.0f;
                s.Sfx(Sfx.Dash, 0.6f, -0.6f);
                break;
            case BossAttack.Ring:
                Ring(s, Enraged ? 16 : 11, 0);
                _timer = 0.8f;
                break;
            case BossAttack.Beam:
                _beamY = s.Player.Center.Y;
                _beamTime = BeamWarn + BeamLive;
                _timer = BeamWarn + BeamLive;
                s.Sfx(Sfx.Charge, 0.8f);
                break;
            case BossAttack.Spiral:
                _spin = 0;
                _timer = Enraged ? 2.2f : 1.6f;
                break;
        }
    }

    private void RunAttack(GameplayScene s, float dt, Vector2 toP, float spd)
    {
        switch (_attack)
        {
            case BossAttack.Charge:
                Vel.X = Facing * spd * 3.2f;
                Pos.X += Vel.X * dt;
                Gravity(s, dt);
                if (s.Rng.Next(2) == 0) s.Fx.Spawn(new Vector2(Center.X, Pos.Y + Def.Height), new Vector2(-Facing * 40, -20), new Color(60, 50, 60), 0.4f, ParticleKind.Smoke, 2);
                if (Pos.X <= ArenaLeft + 1 || Pos.X + Def.Width >= ArenaRight - 1 || _timer <= 0)
                {
                    s.Shake(0.4f);
                    s.Sfx(Sfx.WallBreak, 0.7f);
                    if (Enraged) Shockwaves(s);
                    Recover(0.8f);
                }
                break;

            case BossAttack.Leap:
                Pos.X += Vel.X * dt;
                Gravity(s, dt);
                if (_grounded || _timer <= 0)
                {
                    s.Shake(0.5f);
                    s.Sfx(Sfx.Bomb, 0.6f, -0.5f);
                    Shockwaves(s);
                    Recover(0.7f);
                }
                break;

            case BossAttack.Volley:
                if (!Def.Flying) Gravity(s, dt);
                if (_step < (Enraged ? 3 : 2) && _timer < 0.9f - _step * 0.3f)
                {
                    int n = Enraged ? 5 : 3;
                    float baseAngle = MathF.Atan2(toP.Y, toP.X);
                    for (int i = 0; i < n; i++)
                    {
                        float a = baseAngle + (i - (n - 1) / 2f) * 0.22f;
                        Shoot(s, Center, new Vector2(MathF.Cos(a), MathF.Sin(a)) * 150);
                    }
                    s.Sfx(Sfx.EnemyShot, 0.8f);
                    _step++;
                }
                if (_timer <= 0) Recover(0.6f);
                break;

            case BossAttack.Rain:
                if (!Def.Flying) Gravity(s, dt);
                if (s.Rng.NextDouble() < dt * (Enraged ? 9 : 6))
                {
                    float x = s.Fx.R(ArenaLeft, ArenaRight);
                    s.Projectiles.Add(new Projectile
                    {
                        Pos = new Vector2(x, 2.5f * Level.Tile), Vel = new Vector2(0, 40), Gravity = 260, Damage = Def.ProjectileDamage,
                        Look = Def.ProjectileLook, Radius = 4, Life = 3, HitsWalls = true,
                    });
                }
                if (_timer <= 0) Recover(0.5f);
                break;

            case BossAttack.Summon:
                if (!Def.Flying) Gravity(s, dt);
                if (_timer <= 0) Recover(0.8f);
                break;

            case BossAttack.Teleport:
                if (_timer <= 0)
                {
                    float side = s.Rng.Next(2) == 0 ? -1 : 1;
                    float x = Math.Clamp(s.Player.Center.X + side * 90, ArenaLeft + Def.Width, ArenaRight - Def.Width);
                    Pos.X = x - Def.Width / 2f;
                    if (Def.Flying) Pos.Y = s.Player.Center.Y - 80;
                    s.Fx.Gloom(Center, 20, new Color(60, 10, 40));
                    Facing = s.Player.Center.X > Center.X ? 1 : -1;
                    _attack = BossAttack.Volley;
                    _timer = 0.9f;
                    _step = 0;
                }
                break;

            case BossAttack.Swoop:
                Pos += Vel * dt;
                Facing = Vel.X > 0 ? 1 : -1;
                Vel.Y -= 260 * dt; // arc back upward
                if (_timer <= 0 || s.Level.IsSolidAt(new Vector2(Center.X, Pos.Y + Def.Height))) { Vel = new Vector2(Vel.X * 0.3f, -120); Recover(0.7f); }
                break;

            case BossAttack.Ring:
                if (!Def.Flying) Gravity(s, dt);
                if (Enraged && _step == 0 && _timer < 0.4f) { Ring(s, 16, 0.2f); _step = 1; }
                if (_timer <= 0) Recover(0.6f);
                break;

            case BossAttack.Beam:
                if (!Def.Flying) Gravity(s, dt);
                if (_timer <= 0) Recover(0.6f);
                break;

            case BossAttack.Spiral:
                if (!Def.Flying) Gravity(s, dt);
                _spin += dt;
                if (_spin >= 0.09f)
                {
                    _spin -= 0.09f;
                    float turn = _step++ * 0.47f;
                    for (int arm = 0; arm < (Enraged ? 3 : 2); arm++)
                    {
                        float a = turn + arm * MathHelper.TwoPi / (Enraged ? 3 : 2);
                        Shoot(s, Center, new Vector2(MathF.Cos(a), MathF.Sin(a)) * 95);
                    }
                    if (_step % 4 == 0) s.Sfx(Sfx.EnemyShot, 0.4f, 0.4f);
                }
                if (_timer <= 0) Recover(0.8f);
                break;
        }
    }

    private void UpdateBeam(GameplayScene s, float dt)
    {
        if (_beamTime <= 0) return;
        float before = _beamTime;
        _beamTime -= dt;
        if (_phase is Phase.Dying or Phase.Dead) { _beamTime = 0; return; }
        if (before > BeamLive && _beamTime <= BeamLive)
        {
            s.Sfx(Sfx.Thunder, 0.8f);
            s.Shake(0.3f);
        }
        if (_beamTime > 0 && _beamTime <= BeamLive && MathF.Abs(s.Player.Center.Y - _beamY) < 14)
            s.Player.Hurt(s, Def.ProjectileDamage, new Vector2(Center.X, _beamY));
    }

    private void DrawBeam(SpriteBatch sb, Assets a, float time)
    {
        if (_beamTime <= 0) return;
        float left = ArenaLeft, width = ArenaRight - ArenaLeft;
        var at = new Vector2(left + width / 2, _beamY);
        if (_beamTime > BeamLive)
        {
            float blink = 0.35f + 0.35f * MathF.Sin(time * 30);
            sb.Draw(a.Pixel, new Vector2(left, _beamY - 0.5f), null, new Color(255, 90, 120) * blink, 0, Vector2.Zero, new Vector2(width, 1), SpriteEffects.None, 0);
            return;
        }
        float k = _beamTime / BeamLive;
        FancyArt.Disc(sb, a.Light, at, new Vector2(width * 1.5f, 70 * k), new Color(Def.Light.R, Def.Light.G, Def.Light.B, (byte)0));
        sb.Draw(a.Pixel, new Vector2(left, _beamY - 9 * k), null, new Color(Def.Light.R, Def.Light.G, Def.Light.B, (byte)60), 0, Vector2.Zero, new Vector2(width, 18 * k), SpriteEffects.None, 0);
        sb.Draw(a.Pixel, new Vector2(left, _beamY - 3 * k), null, Color.White * 0.95f, 0, Vector2.Zero, new Vector2(width, 6 * k), SpriteEffects.None, 0);
    }

    private void Recover(float t)
    {
        _phase = Phase.Recover;
        _timer = Enraged ? t * 0.7f : t;
    }

    private void Ring(GameplayScene s, int n, float offset)
    {
        for (int i = 0; i < n; i++)
        {
            float a = i / (float)n * MathHelper.TwoPi + offset;
            Shoot(s, Center, new Vector2(MathF.Cos(a), MathF.Sin(a)) * 110);
        }
        s.Sfx(Sfx.EnemyShot, 0.9f, -0.3f);
    }

    private void Shockwaves(GameplayScene s)
    {
        var floor = new Vector2(Center.X, Pos.Y + Def.Height - 6);
        foreach (int dir in new[] { -1, 1 })
            s.Projectiles.Add(new Projectile
            {
                Pos = floor, Vel = new Vector2(dir * 170, 0), Damage = Def.ProjectileDamage, Look = ProjectileLook.Shockwave,
                Radius = 6, Life = 1.6f, HitsWalls = true, Tint = new Color(220, 200, 255),
            });
        for (int i = 0; i < 12; i++) s.Fx.Spawn(floor, new Vector2(s.Fx.R(-80, 80), s.Fx.R(-80, -10)), new Color(80, 70, 80), 0.6f, ParticleKind.Smoke, 2, 100);
    }

    private void Shoot(GameplayScene s, Vector2 from, Vector2 vel) =>
        s.Projectiles.Add(new Projectile { Pos = from, Vel = vel, Damage = Def.ProjectileDamage, Look = Def.ProjectileLook, Radius = 4, Life = 4, HitsWalls = false });

    private void Gravity(GameplayScene s, float dt)
    {
        if (Def.Flying) return;
        Vel.Y = MathF.Min(Vel.Y + 1000 * dt, 420);
        Pos.Y += Vel.Y * dt;
        _grounded = false;
        float feet = Pos.Y + Def.Height;
        int ty = (int)MathF.Floor(feet / Level.Tile);
        for (float x = Pos.X + 2; x < Pos.X + Def.Width - 1; x += 8)
        {
            var t = s.Level.GetTile((int)MathF.Floor(x / Level.Tile), ty);
            if (Vel.Y >= 0 && t is TileType.Solid or TileType.Barrier or TileType.Cracked)
            {
                Pos.Y = ty * Level.Tile - Def.Height;
                Vel.Y = 0;
                _grounded = true;
                break;
            }
        }
    }

    public void TakeHit(GameplayScene s, int dmg)
    {
        if (!Vulnerable) return;
        Hp -= dmg;
        Flash = 0.1f;
        if (!Enraged && Hp <= Def.Hp / 2)
        {
            Enraged = true;
            s.OnBossEnraged(this);
        }
        if (Hp <= 0)
        {
            Hp = 0;
            _phase = Phase.Dying;
            _timer = 2.2f;
            s.Sfx(Sfx.BossDie);
            s.Shake(0.8f);
        }
    }

    public void Draw(SpriteBatch sb, Assets a, float time)
    {
        if (_phase == Phase.Dead) return;
        DrawBeam(sb, a, time);
        var fancy = a.Art;
        var feet = Pos + new Vector2(Def.Width / 2f, Def.Height);
        float opacity = _invisible > 0 ? 0.45f + 0.30f * MathF.Sin(time * 39) : 1;
        if (_phase == Phase.Dying) opacity *= Math.Clamp(_timer / 2.2f, 0.12f, 1);
        var color = Flash > 0 ? new Color(255, 131, 157) : Color.White;
        if (!Def.Flying)
            FancyArt.Disc(sb, a.Light, feet, new Vector2(Def.Width * 1.55f, 7), Color.Black * 0.62f);
        if (Enraged)
            FancyArt.Disc(sb, a.Light, Center, new Vector2(Def.Width * 2.1f, Def.Height * 1.5f),
                new Color(147, 15, 45, 0) * (0.55f + 0.16f * MathF.Sin(time * 6)));
        // A telegraph leans back and swells before the blow lands.
        float windUp = _phase == Phase.Telegraph ? 1.07f : 1;
        fancy.DrawBoss(sb, Def, feet, (Def.Height + 6) * windUp, Facing, AnimTime, _phase == Phase.Attack, Enraged, color * opacity);
    }
}

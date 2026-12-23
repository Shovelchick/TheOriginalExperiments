using GloomAndGlitter2.Art;
using GloomAndGlitter2.Audio;
using GloomAndGlitter2.Core;
using GloomAndGlitter2.Scenes;
using GloomAndGlitter2.World;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GloomAndGlitter2.Entities;

public enum EnemyKind { Bat, Ghoul, Skeleton, Gargoyle, Wraith, Spider, Hound, Imp, Knight, Crow, Mannequin, Moth, Paparazzo }

/// <summary>Per-kind tuning for the regular monsters.</summary>
public readonly record struct EnemyStats(int Hp, int Damage, float Speed, int Glitter, int W, int H, bool Flying, Color Blood);

/// <summary>A gothic monster with a small hand-written behaviour per <see cref="EnemyKind"/>.</summary>
public sealed class Enemy
{
    public static EnemyStats StatsFor(EnemyKind k) => k switch
    {
        EnemyKind.Bat => new(4, 2, 60, 2, 14, 10, true, new Color(90, 20, 60)),
        EnemyKind.Ghoul => new(9, 2, 32, 3, 12, 22, false, new Color(70, 90, 40)),
        EnemyKind.Skeleton => new(8, 2, 26, 3, 10, 24, false, new Color(200, 190, 160)),
        EnemyKind.Gargoyle => new(12, 3, 110, 4, 16, 18, true, new Color(110, 100, 120)),
        EnemyKind.Wraith => new(11, 3, 38, 5, 16, 24, true, new Color(120, 200, 230)),
        EnemyKind.Spider => new(7, 2, 90, 3, 16, 14, true, new Color(150, 10, 30)),
        EnemyKind.Hound => new(12, 3, 150, 4, 22, 14, false, new Color(60, 10, 20)),
        EnemyKind.Imp => new(8, 2, 40, 4, 12, 16, true, new Color(200, 60, 20)),
        EnemyKind.Knight => new(22, 4, 34, 8, 14, 28, false, new Color(120, 120, 140)),
        EnemyKind.Mannequin => new(18, 4, 105, 7, 12, 28, false, new Color(215, 195, 160)),
        EnemyKind.Moth => new(7, 2, 70, 3, 16, 12, true, new Color(200, 180, 130)),
        EnemyKind.Paparazzo => new(12, 2, 45, 6, 12, 16, true, new Color(230, 240, 255)),
        _ => new(4, 1, 100, 2, 14, 8, true, new Color(40, 30, 50)),
    };

    public EnemyKind Kind;
    public EnemyStats S;
    public Vector2 Pos, Vel, Home;
    public int Hp;
    public int Facing = -1;
    public float Timer, Flash, Stun, AnimTime, Knock;
    public int State;
    public bool Dead;
    public bool OnGround;

    public Enemy(EnemyKind kind, Vector2 feet)
    {
        Kind = kind;
        S = StatsFor(kind);
        Hp = S.Hp;
        Pos = feet - new Vector2(S.W / 2f, S.H);
        if (kind == EnemyKind.Spider) Pos.Y = feet.Y - 16; // hangs from the ceiling cell
        Home = Pos;
        Timer = (float)Random.Shared.NextDouble() * 2;
    }

    public Rectangle Bounds => new((int)Pos.X, (int)Pos.Y, S.W, S.H);
    public Vector2 Center => Pos + new Vector2(S.W / 2f, S.H / 2f);

    public void Update(GameplayScene s, float dt)
    {
        AnimTime += dt;
        if (Flash > 0) Flash -= dt;
        if (Stun > 0)
        {
            Stun -= dt;
            if (s.Rng.Next(8) == 0) s.Fx.Spawn(Center + new Vector2(s.Fx.R(-6, 6), -S.H / 2f), new Vector2(0, -20), ColorUtil.Rainbow(s.Fx.R(0, 1)), 0.6f, ParticleKind.Heart);
            if (!S.Flying) Fall(s, dt);
            return;
        }
        if (Knock > 0)
        {
            Knock -= dt;
            MoveX(s, Vel.X * dt);
            if (!S.Flying) Fall(s, dt); else Pos.Y += Vel.Y * dt;
            Vel *= 0.85f;
            return;
        }
        var player = s.Player;
        var toP = player.Center - Center;
        float dist = toP.Length();
        Timer -= dt;

        switch (Kind)
        {
            case EnemyKind.Bat:
            case EnemyKind.Crow:
                if (State == 0)
                {
                    if (dist < 140) State = 1;
                    Pos.Y = Home.Y + MathF.Sin(AnimTime * 2) * 2;
                }
                else
                {
                    var dir = Vector2.Normalize(toP + new Vector2(0, MathF.Sin(AnimTime * 4) * 30));
                    float spd = Kind == EnemyKind.Crow ? (MathF.Sin(AnimTime * 2) > 0 ? S.Speed * 1.6f : S.Speed * 0.4f) : S.Speed;
                    Vel = Vector2.Lerp(Vel, dir * spd, dt * 3);
                    Pos += Vel * dt;
                    Facing = Vel.X >= 0 ? 1 : -1;
                }
                break;

            case EnemyKind.Ghoul:
            case EnemyKind.Skeleton:
            case EnemyKind.Knight:
            {
                bool aggro = dist < 130 && MathF.Abs(toP.Y) < 40;
                if (aggro) Facing = toP.X > 0 ? 1 : -1;
                float speed = S.Speed * (aggro && Kind == EnemyKind.Ghoul ? 1.8f : 1f);
                if (Kind == EnemyKind.Skeleton && aggro && dist < 70) speed = -speed * 0.6f; // keeps its distance
                Walk(s, dt, speed);
                if (Kind == EnemyKind.Skeleton && Timer <= 0 && dist < 200)
                {
                    Timer = 2.4f;
                    State = 3;
                    var v = new Vector2(Math.Clamp(toP.X * 1.1f, -160, 160), -200);
                    s.Projectiles.Add(new Projectile { Pos = Center + new Vector2(0, -8), Vel = v, Gravity = 420, Damage = S.Damage, Look = ProjectileLook.Bone, Radius = 4, Life = 2.5f });
                    s.Sfx(Sfx.EnemyShot, 0.5f);
                }
                if (Kind == EnemyKind.Knight && Timer <= 0 && aggro && dist < 60)
                {
                    Timer = 2.2f;
                    Vel.X = Facing * 200; // lunge
                    Knock = 0.25f;
                }
                if (Timer < 1.8f) State = 0;
                break;
            }

            case EnemyKind.Hound:
                if (State == 0)
                {
                    Walk(s, dt, S.Speed * 0.25f);
                    if (dist < 170 && MathF.Abs(toP.Y) < 30 && Timer <= 0) { State = 1; Timer = 0.35f; Facing = toP.X > 0 ? 1 : -1; }
                }
                else if (State == 1)
                {
                    if (Timer <= 0) { State = 2; Timer = 0.8f; s.Sfx(Sfx.BlipVillain, 0.6f, -0.5f); }
                }
                else
                {
                    Walk(s, dt, S.Speed, turnAtEdges: false);
                    if (Timer <= 0) { State = 0; Timer = 1.2f; }
                }
                break;

            case EnemyKind.Gargoyle:
                if (State == 0)
                {
                    if (dist < 110) { State = 1; Timer = 0.4f; s.Sfx(Sfx.BlipVillain, 0.5f); }
                }
                else if (State == 1)
                {
                    Pos.X += MathF.Sin(AnimTime * 60) * 0.5f; // shudders awake
                    if (Timer <= 0) { State = 2; Vel = Vector2.Normalize(toP) * S.Speed; Timer = 1.2f; }
                }
                else if (State == 2)
                {
                    Pos += Vel * dt;
                    Facing = Vel.X >= 0 ? 1 : -1;
                    if (Timer <= 0 || s.Level.IsSolidAt(Center)) { State = 3; Timer = 1.5f; }
                }
                else
                {
                    Pos = Vector2.Lerp(Pos, Home, dt * 2);
                    if (Timer <= 0) State = 0;
                }
                break;

            case EnemyKind.Mannequin:
            {
                // Only moves while Lux is looking the other way.
                bool watched = MathF.Sign(-toP.X) == player.Facing;
                Facing = toP.X > 0 ? 1 : -1;
                State = !watched && dist < 220 && MathF.Abs(toP.Y) < 48 ? 1 : 0;
                Vel.X = State == 1 ? Facing * S.Speed : 0;
                if (State == 1) Walk(s, dt, S.Speed, turnAtEdges: true);
                else Fall(s, dt);
                break;
            }

            case EnemyKind.Moth:
            {
                if (State == 0) { if (dist < 170) State = 1; break; }
                var orbit = player.Center + new Vector2(MathF.Cos(AnimTime * 1.9f) * 56, -34 + MathF.Sin(AnimTime * 3.8f) * 22);
                if (AnimTime % 3.2f > 2.5f) orbit = player.Center; // dive
                Vel = Vector2.Lerp(Vel, Vector2.Normalize(orbit - Center + new Vector2(0.01f, 0)) * S.Speed * 1.5f, dt * 3);
                Pos += Vel * dt;
                Facing = Vel.X >= 0 ? 1 : -1;
                break;
            }

            case EnemyKind.Paparazzo:
                Pos = Vector2.Lerp(Pos, Home + new Vector2(MathF.Sin(AnimTime * 0.8f) * 40, MathF.Sin(AnimTime * 2.1f) * 14), dt * 2);
                Facing = toP.X > 0 ? 1 : -1;
                if (Timer <= 0 && dist < 210)
                {
                    Timer = 3f;
                    var aim = MathF.Atan2(toP.Y, toP.X);
                    for (int i = -1; i <= 1; i++)
                        s.Projectiles.Add(new Projectile
                        {
                            Pos = Center, Vel = new Vector2(MathF.Cos(aim + i * 0.3f), MathF.Sin(aim + i * 0.3f)) * 130,
                            Damage = S.Damage, Look = ProjectileLook.Moon, Radius = 3, Life = 2.2f,
                        });
                    s.Fx.Flash(Center, new Color(255, 255, 255), 90);
                    s.Sfx(Sfx.Camera, 0.6f);
                }
                break;

            case EnemyKind.Wraith:
                if (dist < 220)
                {
                    Vel = Vector2.Lerp(Vel, Vector2.Normalize(toP) * S.Speed, dt * 1.5f);
                    Facing = toP.X > 0 ? 1 : -1;
                }
                else Vel *= 0.95f;
                Pos += Vel * dt;
                break;

            case EnemyKind.Spider:
                if (State == 0)
                {
                    if (MathF.Abs(toP.X) < 30 && toP.Y > 0 && toP.Y < 200) { State = 1; s.Sfx(Sfx.BlipVillain, 0.4f, 0.5f); }
                }
                else if (State == 1)
                {
                    Pos.Y += S.Speed * 1.6f * dt;
                    if (s.Level.IsSolidAt(new Vector2(Center.X, Pos.Y + S.H + 1)) || Pos.Y - Home.Y > 180) { State = 2; Timer = 0.8f; }
                }
                else if (State == 2) { if (Timer <= 0) State = 3; }
                else
                {
                    Pos.Y -= S.Speed * 0.5f * dt;
                    if (Pos.Y <= Home.Y) { Pos.Y = Home.Y; State = 0; }
                }
                break;

            case EnemyKind.Imp:
                Pos = Vector2.Lerp(Pos, Home + new Vector2(MathF.Sin(AnimTime) * 24, MathF.Sin(AnimTime * 1.7f) * 10), dt * 2);
                Facing = toP.X > 0 ? 1 : -1;
                if (Timer <= 0 && dist < 190)
                {
                    Timer = 2.6f;
                    s.Projectiles.Add(new Projectile { Pos = Center, Vel = Vector2.Normalize(toP) * 110, Damage = S.Damage, Look = ProjectileLook.Fire, Radius = 4, Life = 3, Tint = Color.White });
                    s.Sfx(Sfx.EnemyShot, 0.5f, 0.3f);
                }
                break;
        }
    }

    private void Walk(GameplayScene s, float dt, float speed, bool turnAtEdges = true)
    {
        float dx = Facing * speed * dt;
        // turn around at walls and ledges
        var ahead = new Vector2(Facing > 0 ? Pos.X + S.W + 2 : Pos.X - 2, Pos.Y + S.H - 4);
        var below = new Vector2(ahead.X, Pos.Y + S.H + 4);
        var belowTile = s.Level.GetTile((int)MathF.Floor(below.X / Level.Tile), (int)MathF.Floor(below.Y / Level.Tile));
        bool ground = belowTile is TileType.Solid or TileType.Platform or TileType.Cracked or TileType.Barrier or TileType.Brittle;
        if (s.Level.IsSolidAt(ahead) || (turnAtEdges && OnGround && !ground) || belowTile == TileType.Spikes)
            Facing = -Facing;
        else MoveX(s, dx);
        Fall(s, dt);
    }

    private void MoveX(GameplayScene s, float dx)
    {
        Pos.X += dx;
        if (S.Flying) return;
        float edge = dx > 0 ? Pos.X + S.W : Pos.X;
        if (s.Level.IsSolidAt(new Vector2(edge, Pos.Y + S.H - 2)) || s.Level.IsSolidAt(new Vector2(edge, Pos.Y + 2)))
            Pos.X -= dx;
    }

    private void Fall(GameplayScene s, float dt)
    {
        Vel.Y = MathF.Min(Vel.Y + 900 * dt, 350);
        float ny = Pos.Y + Vel.Y * dt;
        int ty = (int)MathF.Floor((ny + S.H) / Level.Tile);
        OnGround = false;
        for (float x = Pos.X + 1; x <= Pos.X + S.W - 1; x += Math.Max(1, S.W - 2))
        {
            var t = s.Level.GetTile((int)MathF.Floor(x / Level.Tile), ty);
            if (Vel.Y >= 0 && (t is TileType.Solid or TileType.Cracked or TileType.Barrier or TileType.Brittle || (t == TileType.Platform && Pos.Y + S.H <= ty * Level.Tile + 1)))
            {
                ny = ty * Level.Tile - S.H;
                Vel.Y = 0;
                OnGround = true;
                break;
            }
        }
        Pos.Y = ny;
    }

    /// <summary>Applies damage; knights block frontal blows with their shields.</summary>
    public int TakeHit(GameplayScene s, int dmg, Vector2 from, bool crit)
    {
        if (Kind == EnemyKind.Knight && MathF.Sign(from.X - Center.X) == Facing && Knock <= 0 && !crit)
        {
            dmg = Math.Max(1, dmg / 3);
            s.AddText(Center + new Vector2(0, -16), "CLANG", new Color(200, 200, 220));
        }
        Hp -= dmg;
        Flash = 0.12f;
        Knock = 0.12f;
        Vel.X = MathF.Sign(Center.X - from.X) * 120;
        if (Kind == EnemyKind.Gargoyle && State == 0) State = 1;
        if (Kind is EnemyKind.Bat or EnemyKind.Crow or EnemyKind.Moth) State = 1;
        return dmg;
    }

    public void Draw(SpriteBatch sb, Assets a, float time)
    {
        var fancy = a.Art;
        bool centered = S.Flying || Kind == EnemyKind.Spider;
        if (Kind == EnemyKind.Spider && Pos.Y + 18 > Home.Y)
            sb.Draw(a.Pixel, new Vector2(Center.X, Home.Y - 8), null, new Color(200, 205, 223) * 0.58f,
                0, Vector2.Zero, new Vector2(0.45f, Pos.Y - Home.Y + 18), SpriteEffects.None, 0);
        var foot = Pos + new Vector2(S.W / 2f, S.H);
        var tint = Kind == EnemyKind.Wraith ? Color.White * (0.67f + 0.23f * MathF.Sin(time * 3)) : Color.White;
        if (Kind == EnemyKind.Gargoyle && State == 0) tint = new Color(170, 170, 184);
        if (Flash > 0) tint = ColorUtil.Lerp(tint, new Color(255, 141, 173), 0.68f);
        if (!centered)
            FancyArt.Disc(sb, a.Light, foot, new Vector2(S.W * 1.5f, 4), Color.Black * 0.50f);
        // Getting hit squashes a monster flat for a moment, then it springs back.
        float squash = MathF.Max(0, Flash) / 0.12f;
        bool active = Kind == EnemyKind.Gargoyle ? State != 0 : Kind != EnemyKind.Mannequin || State == 1;
        fancy.DrawEnemy(sb, Kind, centered ? Center : foot, Facing, AnimTime, (S.H + 3) * (1 - squash * 0.22f),
            centered, active, MathF.Abs(Vel.X), tint, 1 + squash * 0.3f);
        if (Stun > 0)
            for (int i = 0; i < 3; i++)
            {
                float angle = time * 6 + i * MathHelper.TwoPi / 3;
                fancy.DrawProp(sb, FancyArt.Prop.Heart, new Vector2(Center.X + MathF.Cos(angle) * 9, Pos.Y - 3 + MathF.Sin(angle) * 3),
                    4.5f, ColorUtil.Rainbow(i / 3f + time), anchor: 0.5f);
            }
    }
}

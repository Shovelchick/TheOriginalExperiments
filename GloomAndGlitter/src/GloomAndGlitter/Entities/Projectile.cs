using GloomAndGlitter.Art;
using GloomAndGlitter.Core;
using GloomAndGlitter.Scenes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GloomAndGlitter.Entities;

/// <summary>Sprite indices into <see cref="Assets.Projectiles"/>.</summary>
public static class ProjectileLook
{
    public const int Glitter = 0, Bone = 1, Fire = 2, Blood = 3, Moon = 4, Arrow = 5, Note = 6, Shockwave = 7, Bomb = 8, Thorn = 9;
}

public sealed class Projectile
{
    public Vector2 Pos, Vel;
    public float Radius = 4;
    public int Damage;
    public bool FromPlayer;
    public int Look;
    public float Life = 3;
    public float Gravity;
    public bool Pierce;
    public bool HitsWalls = true;
    public bool IsBomb;
    public bool Crit;
    public Color Tint = Color.White;
    public bool Rainbow;
    public bool Dead;
    public readonly HashSet<object> AlreadyHit = new();

    public Rectangle Bounds => new((int)(Pos.X - Radius), (int)(Pos.Y - Radius), (int)(Radius * 2), (int)(Radius * 2));

    public void Update(GameplayScene s, float dt)
    {
        Life -= dt;
        Vel.Y += Gravity * dt;
        Pos += Vel * dt;
        if (FromPlayer && s.Rng.Next(3) == 0)
            s.Fx.Spawn(Pos, -Vel * 0.1f, Rainbow ? ColorUtil.Rainbow(s.Time * 3) : Tint, 0.3f, ParticleKind.Sparkle, rainbow: Rainbow);
        else if (!FromPlayer && Look is ProjectileLook.Fire or ProjectileLook.Blood && s.Rng.Next(3) == 0)
            s.Fx.Spawn(Pos, Vector2.Zero, Look == ProjectileLook.Fire ? new Color(255, 120, 40) : new Color(140, 0, 20), 0.3f, ParticleKind.Ember, 1.5f, -30, additive: true);
        if ((HitsWalls && s.Level.IsSolidAt(Pos)) || Life <= 0) Kill(s);
    }

    public void Kill(GameplayScene s)
    {
        if (Dead) return;
        Dead = true;
        if (IsBomb) s.Explode(Pos, 36, Damage);
        else if (FromPlayer) for (int i = 0; i < 5; i++) s.Fx.Spawn(Pos, new Vector2(s.Fx.R(-40, 40), s.Fx.R(-40, 40)), ColorUtil.Rainbow(s.Fx.R(0, 1)), 0.3f, ParticleKind.Sparkle);
        else s.Fx.Gloom(Pos, 4, Tint);
    }

    public void Draw(SpriteBatch sb, Assets a, float time)
    {
        var tex = a.Projectiles[Look];
        float rot = Look is ProjectileLook.Bone or ProjectileLook.Bomb ? time * 12 : MathF.Atan2(Vel.Y, Vel.X);
        if (Look == ProjectileLook.Shockwave) rot = 0;
        var col = Rainbow ? ColorUtil.Rainbow(time * 3 + Pos.X * 0.01f) : Tint;
        if (a.Fancy is { } fancy)
        {
            var hue = Look switch
            {
                ProjectileLook.Fire => new Color(255, 128, 37),
                ProjectileLook.Blood => new Color(202, 32, 62),
                ProjectileLook.Moon => new Color(165, 194, 255),
                ProjectileLook.Shockwave => new Color(224, 181, 255),
                _ => col
            };
            if (Look is ProjectileLook.Bone or ProjectileLook.Arrow or ProjectileLook.Thorn or ProjectileLook.Bomb)
                sb.Draw(tex, Pos, null, col, rot, new Vector2(8), 1, SpriteEffects.None, 0);
            else
            {
                FancyArt.Disc(sb, a.Light, Pos, new Vector2(Radius * 5.5f, Radius * 2.6f), hue * 0.72f, rot);
                fancy.DrawProp(sb, FancyArt.Prop.Glint, Pos, Radius * 2.1f, ColorUtil.Lerp(hue, Color.White, 0.45f),
                    rot, anchor: 0.5f, widthScale: Look == ProjectileLook.Shockwave ? 2.5f : 1.35f);
            }
            return;
        }
        sb.Draw(tex, new Vector2(MathF.Round(Pos.X), MathF.Round(Pos.Y)), null, col, rot, new Vector2(8), Look == ProjectileLook.Shockwave ? 1.3f : 1f, SpriteEffects.None, 0);
    }
}

public enum PickupKind { Coin, Heart, Item }

/// <summary>Glitter coins, little hearts and dropped items that bounce and home in on Lux.</summary>
public sealed class Pickup
{
    public PickupKind Kind;
    public Vector2 Pos, Vel;
    public int Value;
    public string? ItemId;
    public float Life = 12, Age;
    public bool Dead;

    public void Update(GameplayScene s, float dt)
    {
        Age += dt;
        Life -= dt;
        if (Life <= 0) { Dead = true; return; }
        var toPlayer = s.Player.Center - Pos;
        if (Age > 0.4f && toPlayer.Length() < 48)
        {
            Vel = Vector2.Lerp(Vel, Vector2.Normalize(toPlayer) * 220, dt * 8);
            Pos += Vel * dt;
            return;
        }
        Vel.Y += 500 * dt;
        var next = Pos + Vel * dt;
        if (s.Level.IsSolidAt(new Vector2(next.X, Pos.Y + 3))) { Vel.X *= -0.5f; next.X = Pos.X; }
        if (Vel.Y > 0 && (s.Level.IsSolidAt(new Vector2(next.X, next.Y + 3)) || s.Level.GetTile((int)(next.X / 16), (int)((next.Y + 3) / 16)) == World.TileType.Platform))
        {
            Vel.Y *= -0.45f;
            Vel.X *= 0.7f;
            if (MathF.Abs(Vel.Y) < 30) Vel.Y = 0;
            next.Y = Pos.Y;
        }
        Pos = next;
    }

    public void Draw(SpriteBatch sb, Assets a, float time)
    {
        if (a.Fancy is { } fancy)
        {
            float alpha = Math.Clamp(Life * 0.7f, 0, 1);
            var floating = Pos + new Vector2(0, MathF.Sin(time * 4 + Age) * 1.2f);
            if (Kind == PickupKind.Coin)
                fancy.DrawProp(sb, FancyArt.Prop.Coin, floating, 8, Color.White * alpha,
                    anchor: 0.5f, widthScale: 0.25f + 0.75f * MathF.Abs(MathF.Cos(time * 7 + Pos.X)));
            else if (Kind == PickupKind.Heart)
                fancy.DrawProp(sb, FancyArt.Prop.Heart, floating, 9, Color.White * alpha, anchor: 0.5f);
            else if (ItemId != null)
                sb.Draw(a.Icons[ItemId], floating, null, Color.White * alpha, 0, new Vector2(8), 1, SpriteEffects.None, 0);
            return;
        }
        if (Life < 2 && (int)(time * 10) % 2 == 0) return;
        var p = new Vector2(MathF.Round(Pos.X), MathF.Round(Pos.Y));
        switch (Kind)
        {
            case PickupKind.Coin:
                sb.Draw(a.Coin[(int)(time * 8 + Pos.X) % 4], p, null, Color.White, 0, new Vector2(4), 1, SpriteEffects.None, 0);
                break;
            case PickupKind.Heart:
                sb.Draw(a.HeartPickup, p + new Vector2(0, MathF.Sin(time * 4) * 1.5f), null, Color.White, 0, new Vector2(4.5f, 4), 1, SpriteEffects.None, 0);
                break;
            default:
                if (ItemId != null) sb.Draw(a.Icons[ItemId], p + new Vector2(0, MathF.Sin(time * 3) * 2), null, Color.White, 0, new Vector2(8), 1, SpriteEffects.None, 0);
                break;
        }
    }
}

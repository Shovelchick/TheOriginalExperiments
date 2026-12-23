using GloomAndGlitter.Art;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GloomAndGlitter.Core;

public enum ParticleKind : byte { Pixel, Sparkle, Heart, Confetti, Smoke, Ember, Rain, Ring }

/// <summary>A fixed-size particle pool. Struct storage keeps the GC quiet even mid-glitter-explosion.</summary>
public sealed class Particles
{
    private struct P
    {
        public Vector2 Pos, Vel;
        public float Life, MaxLife, Size, Gravity, Spin, Rot;
        public Color Color;
        public ParticleKind Kind;
        public bool Rainbow, Additive;
    }

    private readonly P[] _p = new P[3000];
    private int _count;
    private readonly Random _rng = new();

    public int Count => _count;

    public void Spawn(Vector2 pos, Vector2 vel, Color color, float life, ParticleKind kind = ParticleKind.Pixel,
        float size = 1, float gravity = 0, bool rainbow = false, bool additive = false)
    {
        if (_count >= _p.Length) return;
        _p[_count++] = new P
        {
            Pos = pos, Vel = vel, Life = life, MaxLife = life, Color = color, Kind = kind, Size = size,
            Gravity = gravity, Rainbow = rainbow, Additive = additive,
            Spin = (float)(_rng.NextDouble() * 10 - 5), Rot = (float)(_rng.NextDouble() * 6.28),
        };
    }

    public float R(float min, float max) => min + (float)_rng.NextDouble() * (max - min);

    /// <summary>The signature Lux effect: a radial burst of rainbow sparkles, hearts and confetti.</summary>
    public void Fabulous(Vector2 at, int count, float speed = 90)
    {
        for (int i = 0; i < count; i++)
        {
            float a = R(0, MathHelper.TwoPi);
            var v = new Vector2(MathF.Cos(a), MathF.Sin(a)) * R(speed * 0.3f, speed);
            var kind = (i % 5) switch { 0 => ParticleKind.Heart, 1 or 2 => ParticleKind.Sparkle, _ => ParticleKind.Confetti };
            Spawn(at, v, ColorUtil.Rainbow(R(0, 1)), R(0.5f, 1.1f), kind, 1, kind == ParticleKind.Confetti ? 160 : 20, rainbow: kind == ParticleKind.Sparkle);
        }
    }

    /// <summary>Gloomy counterpart: dark ichor and smoke when a monster dies.</summary>
    public void Gloom(Vector2 at, int count, Color tint)
    {
        for (int i = 0; i < count; i++)
        {
            float a = R(0, MathHelper.TwoPi);
            var v = new Vector2(MathF.Cos(a), MathF.Sin(a)) * R(10, 70);
            Spawn(at, v, i % 3 == 0 ? tint : new Color(30, 20, 35), R(0.4f, 1.0f), i % 2 == 0 ? ParticleKind.Smoke : ParticleKind.Pixel, R(1, 3), i % 2 == 0 ? -20 : 200);
        }
    }

    public void Update(float dt)
    {
        for (int i = 0; i < _count; i++)
        {
            ref var p = ref _p[i];
            p.Life -= dt;
            if (p.Life <= 0) { _p[i] = _p[--_count]; i--; continue; }
            p.Vel.Y += p.Gravity * dt;
            if (p.Kind is ParticleKind.Confetti or ParticleKind.Smoke) p.Vel *= 1 - 2.2f * dt;
            p.Pos += p.Vel * dt;
            p.Rot += p.Spin * dt;
        }
    }

    public void Draw(SpriteBatch sb, Assets a, float time, bool additivePass)
    {
        for (int i = 0; i < _count; i++)
        {
            ref var p = ref _p[i];
            if (p.Additive != additivePass) continue;
            float t = p.Life / p.MaxLife;
            var col = p.Rainbow ? ColorUtil.Rainbow(time * 2 + i * 0.13f) : p.Color;
            float alpha = MathF.Min(1, t * 2);
            var pos = new Vector2(MathF.Round(p.Pos.X), MathF.Round(p.Pos.Y));
            if (a.Fancy is { } fancy)
            {
                pos = p.Pos;
                switch (p.Kind)
                {
                    case ParticleKind.Sparkle:
                    case ParticleKind.Ember:
                        fancy.DrawProp(sb, FancyArt.Prop.Glint, pos, p.Size * (3.5f + t * 5), col * alpha, p.Rot, 0.5f);
                        continue;
                    case ParticleKind.Heart:
                        fancy.DrawProp(sb, FancyArt.Prop.Heart, pos, p.Size * (4.5f + t * 2.5f), col * alpha, p.Rot * 0.2f, 0.5f);
                        continue;
                    case ParticleKind.Ring:
                        FancyArt.Disc(sb, a.Light, pos, new Vector2(170, 75) * p.Size * (1.25f - t), col * (alpha * 0.35f));
                        continue;
                }
            }
            switch (p.Kind)
            {
                case ParticleKind.Sparkle:
                    sb.Draw(a.Sparkle, pos, null, col * alpha, 0, new Vector2(3.5f), 0.6f + t * 0.6f, SpriteEffects.None, 0);
                    break;
                case ParticleKind.Heart:
                    sb.Draw(a.Heart, pos, null, col * alpha, 0, new Vector2(3.5f, 3), 1, SpriteEffects.None, 0);
                    break;
                case ParticleKind.Confetti:
                    sb.Draw(a.Pixel, pos, null, col * alpha, p.Rot, new Vector2(0.5f), new Vector2(3, 1.5f), SpriteEffects.None, 0);
                    break;
                case ParticleKind.Smoke:
                    sb.Draw(a.Light, pos, null, col * (alpha * 0.6f), 0, new Vector2(64), p.Size * 0.06f * (1.5f - t), SpriteEffects.None, 0);
                    break;
                case ParticleKind.Rain:
                    sb.Draw(a.Pixel, pos, null, col * alpha, 0, Vector2.Zero, new Vector2(1, 5), SpriteEffects.None, 0);
                    break;
                case ParticleKind.Ring:
                    sb.Draw(a.Light, pos, null, col * alpha, 0, new Vector2(64), p.Size * (1.2f - t), SpriteEffects.None, 0);
                    break;
                default:
                    sb.Draw(a.Pixel, pos, null, col * alpha, 0, Vector2.Zero, p.Size, SpriteEffects.None, 0);
                    break;
            }
        }
    }
}

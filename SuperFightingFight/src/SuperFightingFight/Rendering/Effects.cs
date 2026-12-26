using Microsoft.Xna.Framework;

namespace SuperFightingFight.Rendering;

/// <summary>Short-lived sparks, rings and dust in world draw space (Y down, floor at zero).</summary>
public sealed class Effects
{
    private enum Kind
    {
        Spark,
        Dot,
        Ring,
    }

    private record struct Particle(Kind Kind, Vector2 Position, Vector2 Velocity, Color Color, int Life, int MaxLife, float Size);

    private readonly List<Particle> _particles = [];
    private readonly Random _random = new(7);

    /// <summary>Strength of the current camera shake, in pixels.</summary>
    public float Shake { get; private set; }

    private float Range(float low, float high) => low + ((float)_random.NextDouble() * (high - low));

    public void Impact(Vector2 position, int strength, Color color)
    {
        _particles.Add(new(Kind.Ring, position, default, Color.White, 10, 10, 30 + (strength * 16)));
        for (var i = 0; i < 8 + (strength * 6); i++)
        {
            var (sin, cos) = MathF.SinCos(Range(0, MathF.Tau));
            var life = 10 + _random.Next(10);
            _particles.Add(new(Kind.Spark, position, new Vector2(cos, sin) * Range(5, 13 + (strength * 3)), i % 3 == 0 ? Color.White : color, life, life, Range(3, 6)));
        }

        Shake = MathF.Max(Shake, strength * 5);
    }

    public void Burst(Vector2 position, Color color, int count, float speed)
    {
        for (var i = 0; i < count; i++)
        {
            var life = 20 + _random.Next(18);
            var velocity = new Vector2(Range(-speed, speed), Range(-speed, speed * 0.4f));
            _particles.Add(new(Kind.Dot, position + new Vector2(Range(-20, 20), Range(-10, 10)), velocity, color, life, life, Range(3, 9)));
        }
    }

    public void Jolt(float strength) => Shake = MathF.Max(Shake, strength);

    public void Update()
    {
        for (var i = _particles.Count - 1; i >= 0; i--)
        {
            var p = _particles[i];
            if (--p.Life <= 0)
            {
                _particles.RemoveAt(i);
                continue;
            }

            p.Position += p.Velocity;
            p.Velocity *= 0.9f;
            _particles[i] = p;
        }

        Shake *= 0.82f;
    }

    public void Draw(Canvas canvas)
    {
        foreach (var p in _particles)
        {
            var t = p.Life / (float)p.MaxLife;
            switch (p.Kind)
            {
                case Kind.Spark:
                    canvas.Capsule(p.Position, p.Position - (p.Velocity * 2.4f), p.Size * t, 0.5f, p.Color);
                    break;
                case Kind.Dot:
                    canvas.Circle(p.Position, p.Size * t, p.Color * t);
                    break;
                case Kind.Ring:
                    canvas.Ring(p.Position, p.Size * (1.6f - t), 9 * t, p.Color * t);
                    break;
            }
        }
    }
}

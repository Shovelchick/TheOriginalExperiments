using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SurviveThis;

public abstract class Weapon
{
    public const int MaxLevel = 8;
    public int Level = 1;

    public abstract string Name { get; }
    public abstract string Blurb { get; }
    public abstract Color Accent { get; }
    public abstract string LevelNote(int nextLevel);
    public abstract void Update(World w, float dt);
    public virtual void DrawWorld(SpriteBatch sb, World w) { }
    public virtual void DrawGlow(SpriteBatch sb, World w) { }
}

/// <summary>Fires glowing embers at the nearest enemy.</summary>
public sealed class EmberBolt : Weapon
{
    private float _cd = 0.2f;
    public override string Name => "Ember Bolt";
    public override string Blurb => "Hurls glowing embers at the nearest foe.";
    public override Color Accent => new(255, 150, 60);
    public override string LevelNote(int l) => l switch
    {
        3 or 5 or 7 => "+1 ember per volley and more damage",
        4 => "Embers burn through 1 extra foe",
        8 => "Embers burn through 3 foes",
        _ => "More damage, faster volleys",
    };

    public override void Update(World w, float dt)
    {
        _cd -= dt;
        if (_cd > 0f) return;
        _cd += 0.85f * MathF.Pow(0.92f, Level - 1) * w.P.Cooldown;

        var target = w.Nearest(w.P.Pos, 650f, null);
        Vector2 dir = target != null ? Vec.Dir(target.Pos - w.P.Pos) : w.P.Face;
        int count = 1 + (Level - 1) / 2;
        int pierce = Level >= 8 ? 3 : Level >= 4 ? 1 : 0;
        for (int i = 0; i < count; i++)
        {
            float off = (i - (count - 1) / 2f) * 0.17f;
            float ang = MathF.Atan2(dir.Y, dir.X) + off;
            w.Projectiles.Add(new Projectile
            {
                Pos = w.P.Pos, Vel = Vec.FromAngle(ang) * 520f, Damage = (12 + 3.5f * Level) * w.P.Might,
                Pierce = pierce, Radius = 6f * (0.9f + 0.1f * w.P.Area), Hit = [],
            });
        }
        Sfx.Shoot();
    }
}

/// <summary>Wisps orbit the keeper, burning enemies and swallowing hostile shots.</summary>
public sealed class WispOrbit : Weapon
{
    private float _angle;
    public override string Name => "Spirit Wisps";
    public override string Blurb => "Wisps orbit you, scorching anything they touch and eating hostile shots.";
    public override Color Accent => new(120, 230, 255);
    public override string LevelNote(int l) => l % 2 == 0 ? "+1 wisp and more damage" : "More damage, wider orbit";

    private int Count(int level) => 1 + level / 2;
    private float OrbitRadius(World w) => (82f + 5f * Level) * w.P.Area;
    private Vector2 OrbPos(World w, int i) =>
        w.P.Pos + Vec.FromAngle(_angle + i * MathHelper.TwoPi / Count(Level)) * OrbitRadius(w);

    public override void Update(World w, float dt)
    {
        _angle += (2.3f + 0.12f * Level) * dt;
        int n = Count(Level);
        float dmg = (6 + 2.2f * Level) * w.P.Might;
        for (int i = 0; i < n; i++)
        {
            Vector2 p = OrbPos(w, i);
            foreach (var e in w.Enemies)
            {
                if (e.Dead || e.WispCd > 0f) continue;
                float r = e.Radius + 11f;
                if (Vector2.DistanceSquared(e.Pos, p) < r * r)
                {
                    e.WispCd = 0.45f;
                    w.Damage(e, dmg, Vec.Dir(e.Pos - w.P.Pos), 170f);
                }
            }
            foreach (var pr in w.Projectiles)
                if (pr.Hostile && !pr.Dead && Vector2.DistanceSquared(pr.Pos, p) < 24f * 24f)
                {
                    pr.Dead = true;
                    w.Burst(pr.Pos, new Color(150, 240, 255), 6, 80f);
                }
        }
    }

    public override void DrawWorld(SpriteBatch sb, World w)
    {
        for (int i = 0; i < Count(Level); i++)
        {
            Vector2 p = OrbPos(w, i);
            sb.Circle(p, 10f, new Color(190, 245, 255));
            sb.Circle(p, 6f, Color.White);
        }
    }

    public override void DrawGlow(SpriteBatch sb, World w)
    {
        for (int i = 0; i < Count(Level); i++)
            sb.Glow(OrbPos(w, i), 38f, new Color(60, 170, 220) * 0.9f);
    }
}

/// <summary>Sweeping arc slash in the facing direction.</summary>
public sealed class ThornSweep : Weapon
{
    private sealed class Slash { public Vector2 Origin; public float Angle, Range, Life; }
    private float _cd = 0.3f;
    private bool _flip;
    private readonly List<Slash> _slashes = [];

    public override string Name => "Thorn Sweep";
    public override string Blurb => "A sweeping thorn lash that cuts through crowds in front of you.";
    public override Color Accent => new(130, 235, 110);
    public override string LevelNote(int l) => l == 4 ? "Also lashes behind you" : "More damage and reach";

    public override void Update(World w, float dt)
    {
        for (int i = _slashes.Count - 1; i >= 0; i--)
        {
            _slashes[i].Life -= dt;
            if (_slashes[i].Life <= 0) _slashes.RemoveAt(i);
        }

        _cd -= dt;
        if (_cd > 0f) return;
        _cd += 1.45f * MathF.Pow(0.93f, Level - 1) * w.P.Cooldown;

        float face = MathF.Atan2(w.P.Face.Y, w.P.Face.X);
        Swing(w, face);
        if (Level >= 4) Swing(w, face + MathF.PI);
        _flip = !_flip;
        Sfx.Shoot();
    }

    private void Swing(World w, float angle)
    {
        float range = (88f + 7f * Level) * w.P.Area;
        float half = MathHelper.ToRadians(55f);
        float dmg = (13 + 4.5f * Level) * w.P.Might;
        _slashes.Add(new Slash { Origin = w.P.Pos, Angle = angle, Range = range, Life = 0.2f });
        foreach (var e in w.Enemies)
        {
            if (e.Dead) continue;
            Vector2 to = e.Pos - w.P.Pos;
            float d = to.Length();
            if (d > range + e.Radius) continue;
            float diff = MathF.Abs(MathHelper.WrapAngle(MathF.Atan2(to.Y, to.X) - angle));
            if (d < e.Radius + 20f || diff < half + e.Radius / Math.Max(d, 1f))
                w.Damage(e, dmg, Vec.Dir(to), 190f);
        }
    }

    public override void DrawGlow(SpriteBatch sb, World w)
    {
        foreach (var s in _slashes)
        {
            float t = s.Life / 0.2f;
            float half = MathHelper.ToRadians(55f);
            Vector2 prev = default;
            const int steps = 14;
            for (int i = 0; i <= steps; i++)
            {
                float a = s.Angle - half + 2f * half * i / steps;
                Vector2 pt = w.P.Pos + Vec.FromAngle(a) * s.Range;
                if (i > 0)
                {
                    sb.Line(prev, pt, 9f * t + 2f, new Color(90, 220, 80) * t);
                    sb.Line(w.P.Pos + Vec.FromAngle(a) * s.Range * 0.6f, pt, 2f, new Color(200, 255, 160) * (t * 0.7f));
                }
                prev = pt;
            }
        }
    }
}

/// <summary>Periodic expanding frost ring that damages and slows enemies.</summary>
public sealed class FrostPulse : Weapon
{
    private sealed class Pulse { public Vector2 Pos; public float Age, MaxRadius; public List<Enemy> Hit = []; }
    private float _cd = 1.2f;
    private readonly List<Pulse> _pulses = [];

    public override string Name => "Frost Pulse";
    public override string Blurb => "An icy ring bursts outward, wounding and slowing every foe it crosses.";
    public override Color Accent => new(150, 210, 255);
    public override string LevelNote(int l) => "Wider, colder pulse and more damage";

    public override void Update(World w, float dt)
    {
        _cd -= dt;
        if (_cd <= 0f)
        {
            _cd += 3.6f * MathF.Pow(0.93f, Level - 1) * w.P.Cooldown;
            _pulses.Add(new Pulse { Pos = w.P.Pos, MaxRadius = (115f + 16f * Level) * w.P.Area });
            Sfx.Zap();
        }

        float dmg = (8 + 3.2f * Level) * w.P.Might;
        for (int i = _pulses.Count - 1; i >= 0; i--)
        {
            var p = _pulses[i];
            p.Age += dt;
            float t = p.Age / 0.65f;
            if (t >= 1f) { _pulses.RemoveAt(i); continue; }
            float radius = p.MaxRadius * (1f - (1f - t) * (1f - t));
            foreach (var e in w.Enemies)
            {
                if (e.Dead || p.Hit.Contains(e)) continue;
                float d = Vector2.Distance(e.Pos, p.Pos);
                if (d <= radius + e.Radius && d >= radius - 36f - e.Radius)
                {
                    p.Hit.Add(e);
                    e.Slow = 2.0f + 0.2f * Level;
                    e.SlowFactor = Math.Max(0.25f, 0.6f - 0.04f * Level);
                    w.Damage(e, dmg, Vec.Dir(e.Pos - p.Pos), 120f);
                }
            }
        }
    }

    public override void DrawGlow(SpriteBatch sb, World w)
    {
        foreach (var p in _pulses)
        {
            float t = p.Age / 0.65f;
            float radius = p.MaxRadius * (1f - (1f - t) * (1f - t));
            float a = 1f - t;
            sb.Ring(p.Pos, radius, new Color(120, 200, 255) * a);
            sb.Ring(p.Pos, radius * 0.97f, new Color(200, 240, 255) * (a * 0.8f));
            sb.Glow(p.Pos, radius, new Color(40, 90, 160) * (a * 0.35f));
        }
    }
}

/// <summary>Lightning that arcs from enemy to enemy.</summary>
public sealed class ChainLightning : Weapon
{
    private sealed class Arc { public List<Vector2> Points = []; public float Life; }
    private float _cd = 0.8f;
    private readonly List<Arc> _arcs = [];

    public override string Name => "Storm Thread";
    public override string Blurb => "Lightning leaps from foe to foe, striking many in one blow.";
    public override Color Accent => new(255, 245, 120);
    public override string LevelNote(int l) => l % 4 == 0 ? "+1 bolt per strike and more damage" : "+1 chain jump and more damage";

    public override void Update(World w, float dt)
    {
        for (int i = _arcs.Count - 1; i >= 0; i--)
        {
            _arcs[i].Life -= dt;
            if (_arcs[i].Life <= 0) _arcs.RemoveAt(i);
        }

        _cd -= dt;
        if (_cd > 0f) return;
        _cd += 2.1f * MathF.Pow(0.93f, Level - 1) * w.P.Cooldown;

        var struck = new List<Enemy>();
        int bolts = 1 + Level / 4;
        for (int b = 0; b < bolts; b++)
        {
            var cur = w.Nearest(w.P.Pos, 480f, struck);
            if (cur == null) break;
            var arc = new Arc { Life = 0.22f };
            arc.Points.Add(w.P.Pos + new Vector2(0, -14));
            float dmg = (12 + 4f * Level) * w.P.Might;
            int jumps = 2 + Level;
            for (int j = 0; j <= jumps && cur != null; j++)
            {
                struck.Add(cur);
                arc.Points.Add(cur.Pos);
                Vector2 pos = cur.Pos;
                w.Damage(cur, dmg, Vec.Dir(cur.Pos - w.P.Pos), 60f);
                dmg *= 0.93f;
                cur = w.Nearest(pos, 175f * w.P.Area, struck);
            }
            _arcs.Add(arc);
            Sfx.Zap();
        }
    }

    public override void DrawGlow(SpriteBatch sb, World w)
    {
        foreach (var arc in _arcs)
        {
            float t = arc.Life / 0.22f;
            for (int i = 1; i < arc.Points.Count; i++)
            {
                Vector2 a = arc.Points[i - 1], b = arc.Points[i];
                Vector2 mid = (a + b) / 2f + Rand.OnCircle(Vector2.Distance(a, b) * 0.12f);
                sb.Line(a, mid, 6f * t + 1f, new Color(255, 230, 90) * t);
                sb.Line(mid, b, 6f * t + 1f, new Color(255, 230, 90) * t);
                sb.Line(a, mid, 2f, Color.White * t);
                sb.Line(mid, b, 2f, Color.White * t);
                sb.Glow(b, 30f, new Color(255, 220, 80) * (t * 0.8f));
            }
        }
    }
}

/// <summary>A constant aura of scorching light around the keeper.</summary>
public sealed class Hearthfire : Weapon
{
    private float _tick, _time;
    public override string Name => "Hearthfire";
    public override string Blurb => "A ring of fire around you that continuously burns nearby foes.";
    public override Color Accent => new(255, 110, 70);
    public override string LevelNote(int l) => "Wider aura and more damage";
    private float Radius(World w) => (66f + 9f * Level) * w.P.Area;

    public override void Update(World w, float dt)
    {
        _time += dt;
        _tick -= dt;
        if (_tick > 0f) return;
        _tick += 0.4f * w.P.Cooldown;
        float r = Radius(w);
        float dmg = (3 + 1.6f * Level) * w.P.Might;
        foreach (var e in w.Enemies)
        {
            if (e.Dead) continue;
            float rr = r + e.Radius;
            if (Vector2.DistanceSquared(e.Pos, w.P.Pos) < rr * rr)
                w.Damage(e, dmg, Vec.Dir(e.Pos - w.P.Pos), 25f);
        }
    }

    public override void DrawGlow(SpriteBatch sb, World w)
    {
        float r = Radius(w);
        float pulse = 0.85f + 0.15f * MathF.Sin(_time * 5f);
        sb.Glow(w.P.Pos, r * 1.1f, new Color(220, 80, 30) * (0.45f * pulse));
        sb.Ring(w.P.Pos, r, new Color(255, 140, 60) * (0.6f * pulse));
        for (int i = 0; i < 7; i++)
        {
            float a = _time * 1.7f + i * 0.9f;
            sb.Glow(w.P.Pos + Vec.FromAngle(a) * r * (0.55f + 0.4f * MathF.Sin(_time * 2f + i)), 16f, new Color(255, 150, 50) * 0.7f);
        }
    }
}

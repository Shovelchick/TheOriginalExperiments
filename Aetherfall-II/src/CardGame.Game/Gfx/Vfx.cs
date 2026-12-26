using Aetherfall.Client.Audio;
using CardGame.Core;
using Microsoft.Xna.Framework;

namespace Aetherfall.Client.Gfx;

/// <summary>
/// Match effects: particles, projectiles, area spells, name banners, screen shake and flash. Fancy mode draws them
/// with soft light; Procedural mode draws the same choreography as crisp vector shapes.
/// </summary>
internal sealed class Vfx
{
    private enum Shape { Spark, Glow, Ring, Shard, Leaf, Beam, Ray, Smoke }

    private sealed class Particle
    {
        public Vector2 Pos, Vel, Gravity;
        public Vector2? Target;          // projectiles travel to a target over their life
        public float Life, Age, Size, Spin, Drag = 1;
        public Color Color;
        public Shape Shape;
        public Action? OnEnd;
    }

    private readonly List<Particle> _particles = [];
    private readonly List<Particle> _pending = [];
    private readonly Random _rng = new(1234);
    private Color _flash;
    private float _flashAge = 9, _shake, _bannerAge = 9;
    private string _banner = "", _bannerSub = "";
    private Color _bannerColor;
    private float _time;

    public Vector2 Shake => _shake <= 0.05f ? Vector2.Zero
        : new Vector2(MathF.Sin(_time * 83) * _shake, MathF.Cos(_time * 71) * _shake);

    public void Clear()
    {
        _particles.Clear(); _pending.Clear();
        _flashAge = _bannerAge = 9; _shake = 0;
    }

    public void Update(float dt)
    {
        _time += dt;
        _flashAge += dt; _bannerAge += dt;
        _shake = MathF.Max(0, _shake - dt * 30) * MathF.Pow(0.2f, dt);
        _particles.AddRange(_pending); _pending.Clear();
        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            var p = _particles[i];
            p.Age += dt;
            if (p.Age < 0) continue;
            p.Vel += p.Gravity * dt;
            p.Vel *= MathF.Pow(p.Drag, dt);
            p.Pos += p.Vel * dt;
            if (p.Age >= p.Life) { p.OnEnd?.Invoke(); _particles.RemoveAt(i); }
        }
    }

    private float R(float a, float b) => a + (float)_rng.NextDouble() * (b - a);
    private Vector2 Dir(float a) => new(MathF.Cos(a), MathF.Sin(a));

    private void Add(Particle p, float delay = 0) { p.Age = -delay; _pending.Add(p); }

    private void Scatter(Vector2 at, Color color, int count, float speed, Shape shape, float size, float gravity = 0, float delay = 0, float life = 0.8f)
    {
        for (int i = 0; i < count; i++)
            Add(new Particle
            {
                Pos = at, Vel = Dir(R(0, MathF.Tau)) * R(speed * 0.25f, speed), Gravity = new Vector2(0, gravity), Drag = 0.12f,
                Life = R(life * 0.5f, life), Size = R(size * 0.5f, size), Spin = R(-7, 7), Color = color, Shape = shape,
            }, delay);
    }

    private void Ring(Vector2 at, Color color, float size, float delay = 0, float life = 0.55f) =>
        Add(new Particle { Pos = at, Life = life, Size = size, Color = color, Shape = Shape.Ring }, delay);

    public void Burst(Vector2 at, Color color)
    {
        Ring(at, color, 90);
        Add(new Particle { Pos = at, Life = 0.45f, Size = 90, Color = color, Shape = Shape.Glow });
        Scatter(at, color, 18, 420, Shape.Spark, 10);
    }

    public bool BannerActive => _bannerAge < 1.8f;

    public void Flash(Color color) { _flash = color; _flashAge = 0; }
    public void Quake(float strength) => _shake = MathF.Max(_shake, strength);

    public void Banner(string title, string subtitle, Color color)
    {
        _banner = title; _bannerSub = subtitle; _bannerColor = color; _bannerAge = 0;
    }

    public void Death(Vector2 at, Color color)
    {
        Scatter(at, color, 26, 260, Shape.Shard, 20, 520, 0, 1.0f);
        Scatter(at, new Color(30, 20, 40), 10, 90, Shape.Smoke, 46, -60, 0, 0.9f);
    }

    public void Slash(Vector2 at)
    {
        for (int i = -1; i <= 1; i++)
            Add(new Particle { Pos = at + new Vector2(i * 16, -i * 10), Vel = new Vector2(60, 60), Life = 0.25f, Size = 90, Spin = MathF.PI * 0.75f, Color = Color.White, Shape = Shape.Beam });
        Scatter(at, new Color(255, 190, 110), 14, 480, Shape.Spark, 9, 600);
    }

    /// <summary>A shard flying from the hand to its socket.</summary>
    public void ShardFlight(Vector2 from, Vector2 to, Color color)
    {
        Add(new Particle { Pos = from, Target = to, Life = 0.5f, Size = 26, Spin = 9, Color = color, Shape = Shape.Shard,
            OnEnd = () => { Ring(to, color, 46); Scatter(to, color, 12, 200, Shape.Spark, 7); } });
    }

    /// <summary>A line of light from a shard to something that resonates with it.</summary>
    public void Resonance(Vector2 from, Vector2 to, Color color)
    {
        Add(new Particle { Pos = from, Target = to, Life = 0.55f, Size = 9, Color = Color.Lerp(color, Color.White, 0.4f), Shape = Shape.Glow,
            OnEnd = () => Ring(to, color, 70) }, 0.25f);
    }

    private static Color ElementColor(Faction f) => f switch
    {
        Faction.Cinderborn => new Color(255, 130, 45),
        Faction.Tidecallers => new Color(90, 200, 255),
        Faction.Thornwild => new Color(130, 220, 90),
        Faction.Gravesong => new Color(170, 110, 240),
        Faction.Sunforged => new Color(255, 225, 120),
        Faction.Riftborn => new Color(235, 80, 215),
        _ => new Color(205, 215, 240),
    };

    public static Cue CueFor(Faction f) => f switch
    {
        Faction.Cinderborn => Cue.Fire,
        Faction.Tidecallers => Cue.Water,
        Faction.Thornwild => Cue.Nature,
        Faction.Gravesong => Cue.Death,
        Faction.Sunforged => Cue.Light,
        Faction.Riftborn => Cue.Rift,
        _ => Cue.Card,
    };

    /// <summary>Which cards put on a show, and what kind.</summary>
    public static bool HasSignature(CardDef def) =>
        !def.IsToken && (def.IsInstant || def.Type == CardType.Champion || def.Rarity == Rarity.Mythic
            || def.Abilities.Any(a => a.Kind == AbilityKind.Triggered && a.Trigger == Trigger.OnPlay
                && a.Effects.Any(e => e.Kind is EffectKind.Damage or EffectKind.Drain or EffectKind.Destroy or EffectKind.Freeze or EffectKind.Bounce or EffectKind.Steal)));

    /// <summary>Plays a card's effect from <paramref name="from"/> onto its targets and returns the sound to make.</summary>
    public Cue Signature(CardDef def, Vector2 from, Vector2? target, IReadOnlyList<Vector2> enemies, IReadOnlyList<Vector2> allies, Rectangle enemyRow)
    {
        var color = ElementColor(def.Faction);
        var cue = CueFor(def.Faction);
        var effects = def.Abilities.Where(a => a.Kind == AbilityKind.Triggered && a.Trigger == Trigger.OnPlay).SelectMany(a => a.Effects).ToList();
        bool sweepsEnemies = effects.Any(e => e.Target is TargetSpec.AllEnemy or TargetSpec.All or TargetSpec.AllOther);
        bool blessesAllies = effects.Any(e => e.Target is TargetSpec.AllAlly or TargetSpec.AllyOthers);
        bool grand = def.Rarity == Rarity.Mythic || def.Type == CardType.Champion;

        Add(new Particle { Pos = from, Life = 0.5f, Size = grand ? 200 : 110, Color = color, Shape = Shape.Glow });
        Ring(from, color, grand ? 190 : 100);
        Scatter(from, color, grand ? 40 : 18, grand ? 620 : 360, def.Faction == Faction.Thornwild ? Shape.Leaf : Shape.Spark, 12);

        if (grand)
        {
            Banner(def.Name, def.Type == CardType.Champion ? $"{def.Faction.Title()} champion" : $"{def.Faction.Title()} mythic", color);
            Quake(def.Rarity == Rarity.Mythic ? 14 : 8);
            Flash(color * 0.3f);
            for (int i = 0; i < 16; i++)
                Add(new Particle { Pos = from, Life = 0.7f, Size = 420, Spin = i * MathF.Tau / 16, Color = color * 0.7f, Shape = Shape.Ray });
            cue = Cue.Fanfare;
        }

        if (sweepsEnemies)
        {
            AreaSweep(def.Faction, color, enemyRow, enemies);
            if (!grand && def.Cost >= 5) { Quake(12); Flash(color * 0.3f); cue = def.Faction is Faction.Cinderborn or Faction.Unbound or Faction.Riftborn ? Cue.Quake : cue; }
        }
        else if (target is { } to) Projectile(def.Faction, color, from, to);
        else if (effects.Any(e => e.Target == TargetSpec.Opponent && e.Kind is EffectKind.Damage or EffectKind.Drain))
            Projectile(def.Faction, color, from, new Vector2(800, enemyRow.Y < 320 ? 45 : 610));

        if (blessesAllies)
            foreach (var ally in allies)
            {
                Ring(ally, color, 80, 0.3f);
                for (int i = 0; i < 8; i++)
                    Add(new Particle { Pos = ally + new Vector2(R(-45, 45), R(20, 70)), Vel = new Vector2(0, R(-160, -70)), Life = 0.9f, Size = R(5, 11), Color = color, Shape = Shape.Glow }, R(0.2f, 0.5f));
            }

        if (effects.Any(e => e.Kind is EffectKind.Reanimate or EffectKind.Recall))
            for (int i = 0; i < 24; i++)
                Add(new Particle { Pos = new Vector2(from.X + R(-260, 260), 900), Target = from + new Vector2(R(-30, 30), R(-30, 30)), Life = R(0.5f, 1.1f), Size = R(8, 16), Color = color, Shape = Shape.Glow }, R(0, 0.3f));
        return cue;
    }

    private void Projectile(Faction faction, Color color, Vector2 from, Vector2 to)
    {
        var shape = faction switch { Faction.Thornwild => Shape.Leaf, Faction.Unbound or Faction.Riftborn => Shape.Shard, _ => Shape.Glow };
        for (int i = 0; i < 9; i++)
        {
            var jitter = new Vector2(R(-14, 14), R(-14, 14)) * (i == 0 ? 0 : 1);
            Add(new Particle
            {
                Pos = from + jitter, Target = to, Life = 0.38f, Size = i == 0 ? 34 : R(9, 20), Spin = R(-9, 9), Color = color, Shape = shape,
                OnEnd = i == 0 ? () => { Burst(to, color); Quake(6); } : null,
            }, i * 0.025f);
        }
    }

    private void AreaSweep(Faction faction, Color color, Rectangle row, IReadOnlyList<Vector2> targets)
    {
        switch (faction)
        {
            case Faction.Cinderborn or Faction.Unbound: // falling fire or moonrock
                for (int i = 0; i < 14; i++)
                {
                    var to = targets.Count > 0 && i < targets.Count ? targets[i] : new Vector2(R(row.X, row.Right), R(row.Y + 30, row.Bottom - 20));
                    Add(new Particle { Pos = to + new Vector2(R(220, 380), -520), Target = to, Life = 0.42f, Size = R(24, 40), Spin = 6, Color = color, Shape = faction == Faction.Unbound ? Shape.Shard : Shape.Glow,
                        OnEnd = () => { Scatter(to, color, 16, 360, Shape.Spark, 10, 400); Ring(to, color, 80); Quake(9); } }, i * 0.07f);
                }
                break;
            case Faction.Tidecallers: // a wave rolls across
                for (int i = 0; i < 90; i++)
                {
                    float y = R(row.Y, row.Bottom), delay = R(0, 0.35f);
                    Add(new Particle { Pos = new Vector2(row.X - 60, y), Vel = new Vector2(R(950, 1150), 0), Gravity = new Vector2(0, R(-60, 60)), Life = R(0.8f, 1.0f), Size = R(14, 34), Color = i % 4 == 0 ? Color.White : color, Shape = i % 3 == 0 ? Shape.Glow : Shape.Ring }, delay);
                }
                break;
            case Faction.Thornwild:
                for (int i = 0; i < 70; i++)
                    Add(new Particle { Pos = new Vector2(row.X + i * row.Width / 70f, row.Bottom + 20), Vel = new Vector2(R(-40, 40), R(-420, -180)), Gravity = new Vector2(0, 320), Life = R(0.8f, 1.3f), Size = R(12, 24), Spin = R(-6, 6), Color = color, Shape = Shape.Leaf }, i * 0.006f);
                break;
            case Faction.Gravesong:
                for (int i = 0; i < 60; i++)
                    Add(new Particle { Pos = new Vector2(R(row.X, row.Right), row.Bottom + 10), Vel = new Vector2(R(-50, 50), R(-190, -60)), Life = R(0.8f, 1.5f), Size = R(14, 42), Color = i % 5 == 0 ? Color.White * 0.6f : color, Shape = Shape.Glow }, R(0, 0.5f));
                break;
            case Faction.Sunforged:
                for (int i = 0; i < 9; i++)
                {
                    float x = row.X + (i + 0.5f) * row.Width / 9f;
                    Add(new Particle { Pos = new Vector2(x, row.Y - 140), Life = 0.8f, Size = row.Height + 170, Spin = MathHelper.PiOver2, Color = color, Shape = Shape.Beam }, i * 0.06f);
                    Scatter(new Vector2(x, row.Center.Y), color, 8, 220, Shape.Spark, 9, 0, i * 0.06f);
                }
                break;
            default: // the rift opens across the row
                for (int i = 0; i < 26; i++)
                {
                    var a = new Vector2(row.X + i * row.Width / 26f, row.Center.Y + R(-40, 40));
                    Add(new Particle { Pos = a, Life = 0.9f, Size = R(50, 90), Spin = R(-0.7f, 0.7f), Color = color, Shape = Shape.Beam }, i * 0.014f);
                    Scatter(a, i % 2 == 0 ? new Color(90, 245, 225) : color, 4, 260, Shape.Shard, 16, 0, i * 0.014f);
                }
                Quake(12);
                break;
        }
    }

    public void Draw(Gx d)
    {
        bool fancy = d.IsFancy;
        foreach (var p in _particles)
        {
            if (p.Age < 0) continue;
            float k = p.Age / p.Life;
            var pos = p.Pos;
            if (p.Target is { } to)
            {
                float e = k * k * (3 - 2 * k);
                pos = Vector2.Lerp(p.Pos, to, e) + new Vector2(0, -MathF.Sin(k * MathF.PI) * 60);
                d.Line(Vector2.Lerp(p.Pos, to, MathF.Max(0, e - 0.16f)) + new Vector2(0, -MathF.Sin(MathF.Max(0, k - 0.12f) * MathF.PI) * 60), pos, fancy ? p.Size * 0.22f : 2, p.Color * 0.6f);
            }
            float fade = p.Target is null ? 1 - k : 1;
            var color = p.Color * fade;
            float angle = p.Spin * p.Age;
            switch (p.Shape)
            {
                case Shape.Spark:
                    var dir = p.Vel.LengthSquared() > 1 ? Vector2.Normalize(p.Vel) : Vector2.UnitX;
                    d.Line(pos, pos - dir * p.Size * (0.6f + fade), fancy ? 2.5f : 2, color);
                    if (fancy) d.GlowAt(pos, p.Size * 0.9f, color * 0.6f);
                    break;
                case Shape.Glow:
                    if (fancy) { d.GlowAt(pos, p.Size, color); d.Disc(pos, p.Size * 0.18f, Color.White * (fade * 0.8f)); }
                    else d.Dia(pos, p.Size * 0.8f, p.Age * 6, color);
                    break;
                case Shape.Smoke:
                    if (fancy) d.GlowAt(pos, p.Size, color);
                    else d.Dia(pos, p.Size * 0.5f, p.Age * 2, color * 0.6f);
                    break;
                case Shape.Ring:
                    d.RingAt(pos, p.Size * (0.15f + k), color * 0.7f);
                    break;
                case Shape.Shard:
                    d.Dia(pos, p.Size, angle, color);
                    d.Dia(pos, p.Size * 0.45f, angle, Color.White * (fade * 0.8f));
                    if (fancy) d.GlowAt(pos, p.Size * 1.3f, color * 0.5f);
                    break;
                case Shape.Leaf:
                    d.Dia(pos, p.Size, angle, color);
                    d.Line(pos - Dir(angle) * p.Size * 0.4f, pos + Dir(angle) * p.Size * 0.4f, 1, Color.Black * (fade * 0.5f));
                    break;
                case Shape.Beam:
                    var half = Dir(p.Spin) * p.Size * 0.5f;
                    var mid = p.Spin == MathHelper.PiOver2 ? pos + half : pos;
                    d.Line(mid - half, mid + half, (fancy ? 14 : 4) * fade, color);
                    d.Line(mid - half, mid + half, (fancy ? 4 : 1) * fade, Color.White * fade);
                    break;
                case Shape.Ray:
                    var ray = Dir(p.Spin + p.Age * 0.5f);
                    d.Line(pos + ray * (60 + p.Size * k * 0.5f), pos + ray * (60 + p.Size * MathF.Min(1, k * 1.8f)), fancy ? 7 * fade : 2, color);
                    break;
            }
        }
    }

    /// <summary>Flash and name banner, drawn over everything else.</summary>
    public void DrawOverlay(Gx d)
    {
        if (_flashAge < 0.4f) d.Rect(new Rectangle(0, 0, App.VW, App.VH), _flash * (1 - _flashAge / 0.4f));
        if (_bannerAge >= 1.8f) return;
        float inOut = MathF.Min(1, MathF.Min(_bannerAge / 0.22f, (1.8f - _bannerAge) / 0.35f));
        int height = (int)(116 * inOut);
        var band = new Rectangle(340, 262 - height / 2 + 58, 920, height);
        if (height < 4) return;
        d.Rect(band, new Color(6, 8, 16) * (0.88f * inOut));
        d.Rect(new Rectangle(band.X, band.Y, band.Width, 2), _bannerColor * inOut);
        d.Rect(new Rectangle(band.X, band.Bottom - 2, band.Width, 2), _bannerColor * inOut);
        if (inOut < 0.95f) return;
        float slide = MathF.Max(0, 0.35f - _bannerAge) * 260;
        d.TextC(_banner, new Rectangle(band.X + (int)slide, band.Y + 14, band.Width, 52), Color.Lerp(_bannerColor, Color.White, 0.55f), 4, shadow: true);
        d.TextC(_bannerSub, new Rectangle(band.X - (int)slide, band.Y + 74, band.Width, 24), _bannerColor, 2);
    }
}
